using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTrackingManager : MonoBehaviour
{
    private ARTrackedImageManager ourTrackedImages;
    public GameObject[] ourModelPrefabs;

    [Header("References")]
    public CombatManager    combatManager;
    public GameStateManager gameStateManager;

    [Header("Tracking Settings")]
    [Tooltip("Seconds to keep showing a card after tracking is lost")]
    public float trackingLostGracePeriod = 2.0f;

    private const float ScanCooldown = 2.0f;

    // Key = cardName + "_P" + playerIndex (e.g. "BirdKnight_P0", "BirdKnight_P1")
    private readonly Dictionary<string, GameObject>    spawnedObjects    = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, CardCharacter> spawnedCharacters = new Dictionary<string, CardCharacter>();
    private readonly Dictionary<string, float>         lostTimers        = new Dictionary<string, float>();
    private readonly Dictionary<string, float>         scanCooldowns     = new Dictionary<string, float>();

    // Tracks which cards have been detached from AR (placed on field)
    private readonly HashSet<string> detachedKeys = new HashSet<string>();

    void Awake()
    {
        ourTrackedImages = GetComponent<ARTrackedImageManager>();
    }

    void OnEnable()
    {
        if (ourTrackedImages != null)
            ourTrackedImages.trackedImagesChanged += WhenTrackedImagesChange;
    }

    void OnDisable()
    {
        if (ourTrackedImages != null)
            ourTrackedImages.trackedImagesChanged -= WhenTrackedImagesChange;
    }

    void Update()
    {
        foreach (var key in new List<string>(lostTimers.Keys))
        {
            lostTimers[key] -= Time.deltaTime;
            if (lostTimers[key] <= 0f) lostTimers.Remove(key);
        }

        foreach (var key in new List<string>(scanCooldowns.Keys))
        {
            scanCooldowns[key] -= Time.deltaTime;
            if (scanCooldowns[key] <= 0f) scanCooldowns.Remove(key);
        }
    }

    private void WhenTrackedImagesChange(ARTrackedImagesChangedEventArgs eventArgs)
    {
        // ── New card detected ──────────────────────────────────────────────
        foreach (var trackedImage in eventArgs.added)
        {
            string cardName    = trackedImage.referenceImage.name;
            string instanceKey = GetAvailableInstanceKey(cardName);

            if (instanceKey == null)
            {
                // Both slots taken — check if revival needed
                TryPlaceForCurrentPlayer(cardName);
                continue;
            }

            GameObject matchingPrefab = FindMatchingPrefab(cardName);
            if (matchingPrefab == null)
            {
                Debug.LogWarning($"[ImageTrackingManager] No prefab for '{cardName}'.");
                continue;
            }

            // Spawn parented to tracked image initially
            GameObject spawned = Instantiate(matchingPrefab, trackedImage.transform);

            // Reset local position and fix orientation
            // Models should stand upright on the card regardless of how the card is held
            spawned.transform.localPosition = Vector3.zero;
            spawned.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            spawned.SetActive(false);
            spawnedObjects[instanceKey] = spawned;

            CardCharacter character = spawned.GetComponent<CardCharacter>();
            if (character != null)
            {
                spawnedCharacters[instanceKey] = character;
                if (combatManager != null && !combatManager.characters.Contains(character))
                    combatManager.characters.Add(character);

                Debug.Log($"[ImageTrackingManager] Card scanned: {cardName} ({instanceKey})");
                TriggerScan(instanceKey, character);
            }
            else
            {
                Debug.LogWarning($"[ImageTrackingManager] {cardName} has no CardCharacter!");
            }
        }

        // ── Card updated ───────────────────────────────────────────────────
        foreach (var trackedImage in eventArgs.updated)
        {
            string cardName = trackedImage.referenceImage.name;

            if (trackedImage.trackingState == TrackingState.Tracking)
            {
                // Check if a new instance needs placing for current player
                TryPlaceForCurrentPlayer(cardName);

                // Update position only for NON-detached instances
                foreach (var kvp in spawnedCharacters)
                {
                    if (!kvp.Key.StartsWith(cardName + "_P")) continue;
                    if (detachedKeys.Contains(kvp.Key)) continue; // skip detached

                    CardCharacter character = kvp.Value;
                    if (character != null && character.IsAlive && !character.gameObject.activeSelf)
                        character.gameObject.SetActive(true);

                    lostTimers.Remove(kvp.Key);
                }
            }
            else
            {
                // Tracking lost — only affect non-detached instances
                foreach (var kvp in spawnedCharacters)
                {
                    if (!kvp.Key.StartsWith(cardName + "_P")) continue;
                    if (detachedKeys.Contains(kvp.Key)) continue; // detached stays visible

                    if (!lostTimers.ContainsKey(kvp.Key))
                    {
                        lostTimers[kvp.Key] = trackingLostGracePeriod;
                        Debug.Log($"[ImageTrackingManager] Tracking lost: {cardName}.");
                    }
                }
            }
        }
    }

    /// <summary>
    /// Called by GameStateManager after a card is successfully placed.
    /// Detaches the model from the AR tracked image so it stays in world space.
    /// This allows the same physical card to be scanned again for the other player.
    /// </summary>
    public void DetachPlacedCard(CardCharacter character)
    {
        string instanceKey = FindInstanceKey(character);
        if (instanceKey == null) return;
        if (detachedKeys.Contains(instanceKey)) return;

        GameObject go = character.gameObject;

        // Store world position and rotation before detaching
        Vector3    worldPos = go.transform.position;
        Quaternion worldRot = go.transform.rotation;

        // Detach from AR tracked image — now a free-standing world object
        go.transform.SetParent(null, true);
        go.transform.position = worldPos;
        go.transform.rotation = worldRot;

        detachedKeys.Add(instanceKey);
        Debug.Log($"[ImageTrackingManager] Detached {character.characterName} ({instanceKey}) from AR tracking.");
    }

    /// <summary>
    /// Returns the first available instance key for this card name.
    /// Returns null if both slots (P0, P1) are filled.
    /// </summary>
    private string GetAvailableInstanceKey(string cardName)
    {
        string key0 = cardName + "_P0";
        string key1 = cardName + "_P1";
        if (!spawnedObjects.ContainsKey(key0)) return key0;
        if (!spawnedObjects.ContainsKey(key1)) return key1;
        return null;
    }

    /// <summary>
    /// Checks if the card is in the current player's hand and triggers placement.
    /// Used for revival re-scanning.
    /// </summary>
    private void TryPlaceForCurrentPlayer(string cardName)
    {
        if (gameStateManager == null) return;
        PlayerState currentPlayer = gameStateManager.CurrentPlayer;
        if (currentPlayer == null) return;

        foreach (var kvp in spawnedCharacters)
        {
            if (!kvp.Key.StartsWith(cardName + "_P")) continue;
            CardCharacter character = kvp.Value;
            if (character == null) continue;
            if (!currentPlayer.HandCards.Contains(character)) continue;
            if (scanCooldowns.ContainsKey(kvp.Key)) continue;

            Debug.Log($"[ImageTrackingManager] Revival scan: {cardName} in {currentPlayer.PlayerName}'s hand.");
            TriggerScan(kvp.Key, character);
            return;
        }
    }

    private void TriggerScan(string instanceKey, CardCharacter character)
    {
        scanCooldowns[instanceKey] = ScanCooldown;
        gameStateManager?.OnCardScanned(character);
    }

    private string FindInstanceKey(CardCharacter character)
    {
        foreach (var kvp in spawnedCharacters)
            if (kvp.Value == character) return kvp.Key;
        return null;
    }

    private GameObject FindMatchingPrefab(string cardName)
    {
        foreach (GameObject prefab in ourModelPrefabs)
            if (prefab != null && prefab.name == cardName)
                return prefab;
        return null;
    }
}