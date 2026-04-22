using UnityEngine;
using UnityEngine.UI;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;

/// <summary>
/// Editor utility — right-click the component and click "Generate UI".
/// Compact layout: UI hugs top and bottom edges, AR camera visible in middle.
/// Delete this script after generation is complete.
/// </summary>
public class UIGenerator : MonoBehaviour
{
    [Header("Assign before generating")]
    public GameStateManager gameStateManager;
    public Canvas targetCanvas;

    // ── Design Tokens ──────────────────────────────────────────────────────
    static readonly Color BG_DARK       = new Color(0.08f, 0.08f, 0.12f, 0.93f);
    static readonly Color BG_PANEL      = new Color(0.12f, 0.12f, 0.18f, 0.90f);
    static readonly Color BG_CARD       = new Color(0.18f, 0.18f, 0.26f, 0.95f);
    static readonly Color ACCENT_GREEN  = new Color(0.20f, 0.72f, 0.40f, 1f);
    static readonly Color ACCENT_RED    = new Color(0.85f, 0.25f, 0.25f, 1f);
    static readonly Color ACCENT_BLUE   = new Color(0.20f, 0.44f, 0.90f, 1f);
    static readonly Color ACCENT_GOLD   = new Color(0.95f, 0.78f, 0.25f, 1f);
    static readonly Color ACCENT_PURPLE = new Color(0.55f, 0.25f, 0.85f, 1f);
    static readonly Color TEXT_PRIMARY  = new Color(0.95f, 0.95f, 0.95f, 1f);
    static readonly Color TEXT_DIM      = new Color(0.60f, 0.60f, 0.67f, 1f);

    // ── Layout constants (fraction of screen height) ───────────────────────
    // Top strip:    0.88 → 1.00  (12%)
    // Instr strip:  0.82 → 0.88  (6%)
    // [AR CAMERA visible from ~0.35 to 0.82]
    // Card rows:    0.22 → 0.35  (13%) — your field cards
    // Bottom bar:   0.07 → 0.22  (15%) — stats + buttons
    // Safe zone:    0.00 → 0.07  (iOS home bar buffer)

    [ContextMenu("Generate UI")]
    public void GenerateUI()
    {
        if (targetCanvas == null)
        {
            Debug.LogError("[UIGenerator] Assign the Canvas first!");
            return;
        }

        foreach (Transform child in targetCanvas.transform)
            DestroyImmediate(child.gameObject);

        GameUI gameUI = targetCanvas.GetComponent<GameUI>();
        if (gameUI == null)
            gameUI = targetCanvas.gameObject.AddComponent<GameUI>();

        gameUI.passDevicePanel  = BuildPassDevicePanel(targetCanvas.transform, gameUI);
        gameUI.turnPanel        = BuildTurnPanel(targetCanvas.transform, gameUI);
        gameUI.endGamePanel     = BuildEndGamePanel(targetCanvas.transform, gameUI);
        gameUI.messageText      = BuildMessageToast(targetCanvas.transform);
        gameUI.cardButtonPrefab = BuildCardButtonPrefab();

        Debug.Log("[UIGenerator] UI generated!");
        EditorUtility.SetDirty(targetCanvas.gameObject);
    }

    // ── Pass Device Panel ──────────────────────────────────────────────────
    private GameObject BuildPassDevicePanel(Transform parent, GameUI gameUI)
    {
        GameObject panel = CreatePanel(parent, "PassDevicePanel", BG_DARK);
        SetRT(panel, Vector2.zero, Vector2.one); NoRaycast(panel);

        TextMeshProUGUI title = CreateText(panel.transform, "PassDeviceText",
            "Pass the Device", 34, TEXT_PRIMARY, true);
        SetRT(title.gameObject, new Vector2(0.1f, 0.52f), new Vector2(0.9f, 0.62f));
        title.alignment = TextAlignmentOptions.Center;
        gameUI.passDeviceText = title;

        TextMeshProUGUI sub = CreateText(panel.transform, "Sub",
            "Get ready for your turn!", 20, TEXT_DIM, false);
        SetRT(sub.gameObject, new Vector2(0.1f, 0.45f), new Vector2(0.9f, 0.52f));
        sub.alignment = TextAlignmentOptions.Center;

        Button readyBtn = CreateStyledButton(panel.transform, "PassDeviceButton",
            "I'm Ready", ACCENT_GREEN, TEXT_PRIMARY, 22);
        SetRT(readyBtn.gameObject, new Vector2(0.2f, 0.32f), new Vector2(0.8f, 0.42f));
        gameUI.passDeviceButton = readyBtn;

        panel.SetActive(false);
        return panel;
    }

    // ── Turn Panel ─────────────────────────────────────────────────────────
    private GameObject BuildTurnPanel(Transform parent, GameUI gameUI)
    {
        GameObject panel = CreatePanelNoImage(parent, "TurnPanel");
        SetRT(panel, Vector2.zero, Vector2.one);

        // ── TOP STRIP (88%–100%) ───────────────────────────────────────────
        GameObject topStrip = CreatePanel(panel.transform, "TopStrip", BG_DARK);
        SetRT(topStrip, new Vector2(0f, 0.88f), new Vector2(1f, 1.0f));
        NoRaycast(topStrip);

        TextMeshProUGUI turnText = CreateText(topStrip.transform, "TurnBannerText",
            "Player 1's Turn", 19, ACCENT_GOLD, true);
        SetRT(turnText.gameObject, new Vector2(0.03f, 0f), new Vector2(0.52f, 1f));
        turnText.alignment = TextAlignmentOptions.MidlineLeft;
        gameUI.turnBannerText = turnText;

        TextMeshProUGUI oppHP = CreateText(topStrip.transform, "OpponentPlayerHP",
            "P2  HP: 20/20", 16, ACCENT_RED, false);
        SetRT(oppHP.gameObject, new Vector2(0.53f, 0f), new Vector2(0.97f, 1f));
        oppHP.alignment = TextAlignmentOptions.MidlineRight;
        gameUI.opponentPlayerHP = oppHP;

        // ── INSTRUCTIONS STRIP (82%–88%) ──────────────────────────────────
        GameObject instrStrip = CreatePanel(panel.transform, "InstrStrip",
            new Color(0.10f, 0.10f, 0.16f, 0.88f));
        SetRT(instrStrip, new Vector2(0f, 0.82f), new Vector2(1f, 0.88f));
        NoRaycast(instrStrip);

        TextMeshProUGUI instr = CreateText(instrStrip.transform, "InstructionsText",
            "Scan a card to place it.", 14, TEXT_DIM, false);
        SetRT(instr.gameObject, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));
        instr.alignment = TextAlignmentOptions.MidlineLeft;
        gameUI.instructionsText = instr;

        // ── ATTACK SELECTION — compact strip just above field cards ───────
        // Sits from 68%–82% — only 14% of screen height
        GameObject atkSelPanel = CreatePanel(panel.transform, "AttackSelectionPanel",
            new Color(0.08f, 0.06f, 0.15f, 0.96f));
        SetRT(atkSelPanel, new Vector2(0f, 0.68f), new Vector2(1f, 0.82f));
        NoRaycast(atkSelPanel);
        gameUI.attackSelectionPanel = atkSelPanel;

        // "Choose an attack" label on the left
        TextMeshProUGUI chooseLabel = CreateText(atkSelPanel.transform, "ChooseLabel",
            "CHOOSE:", 13, ACCENT_PURPLE, true);
        SetRT(chooseLabel.gameObject, new Vector2(0.02f, 0f), new Vector2(0.18f, 1f));
        chooseLabel.alignment = TextAlignmentOptions.MidlineLeft;

        // Attack 1 button — left side
        Button atk1Btn = CreateStyledButton(atkSelPanel.transform, "Attack1Button",
            "", ACCENT_GREEN, TEXT_PRIMARY, 13);
        SetRT(atk1Btn.gameObject, new Vector2(0.19f, 0.06f), new Vector2(0.58f, 0.94f));
        ClearButtonText(atk1Btn);
        TextMeshProUGUI atk1Lbl = CreateText(atk1Btn.transform, "Attack1Label",
            "Attack 1\n20 dmg  |  2 mana", 12, TEXT_PRIMARY, false);
        SetRT(atk1Lbl.gameObject, Vector2.zero, Vector2.one);
        atk1Lbl.alignment = TextAlignmentOptions.Center;
        gameUI.attack1Button = atk1Btn;
        gameUI.attack1Label  = atk1Lbl;

        // Attack 2 button — right side
        Button atk2Btn = CreateStyledButton(atkSelPanel.transform, "Attack2Button",
            "", ACCENT_PURPLE, TEXT_PRIMARY, 13);
        SetRT(atk2Btn.gameObject, new Vector2(0.60f, 0.06f), new Vector2(0.98f, 0.94f));
        ClearButtonText(atk2Btn);
        TextMeshProUGUI atk2Lbl = CreateText(atk2Btn.transform, "Attack2Label",
            "Attack 2\n40 dmg  |  4 mana", 12, TEXT_PRIMARY, false);
        SetRT(atk2Lbl.gameObject, Vector2.zero, Vector2.one);
        atk2Lbl.alignment = TextAlignmentOptions.Center;
        gameUI.attack2Button = atk2Btn;
        gameUI.attack2Label  = atk2Lbl;

        atkSelPanel.SetActive(false);

        // ── ENEMY CARD PANEL (same slot as attack selection) ───────────────
        GameObject enemyPanel = CreatePanel(panel.transform, "EnemyCardPanel", BG_PANEL);
        SetRT(enemyPanel, new Vector2(0f, 0.55f), new Vector2(1f, 0.82f));
        NoRaycast(enemyPanel);
        gameUI.enemyCardPanel = enemyPanel;

        TextMeshProUGUI enemyLbl = CreateText(enemyPanel.transform, "EnemyLabel",
            "SELECT TARGET", 13, ACCENT_RED, true);
        SetRT(enemyLbl.gameObject, new Vector2(0.03f, 0.80f), new Vector2(0.97f, 1f));
        enemyLbl.alignment = TextAlignmentOptions.MidlineLeft;

        GameObject enemyCont = CreateLayoutContainer(enemyPanel.transform, "EnemyCardContainer");
        SetRT(enemyCont, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.80f));
        gameUI.enemyCardContainer = enemyCont.transform;

        enemyPanel.SetActive(false);

        // ── YOUR CARDS ROW (22%–35%) ───────────────────────────────────────
        GameObject fieldStrip = CreatePanel(panel.transform, "FieldStrip",
            new Color(0.08f, 0.12f, 0.08f, 0.90f));
        SetRT(fieldStrip, new Vector2(0f, 0.22f), new Vector2(1f, 0.35f));
        NoRaycast(fieldStrip);

        TextMeshProUGUI fieldLbl = CreateText(fieldStrip.transform, "FieldLabel",
            "YOUR CARDS", 12, ACCENT_GREEN, true);
        SetRT(fieldLbl.gameObject, new Vector2(0.03f, 0.72f), new Vector2(0.6f, 1f));
        fieldLbl.alignment = TextAlignmentOptions.MidlineLeft;

        GameObject fieldCont = CreateLayoutContainer(fieldStrip.transform, "FieldCardContainer");
        SetRT(fieldCont, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.72f));
        gameUI.fieldCardContainer = fieldCont.transform;

        // ── DEAD CARDS ROW (same slot — shown only when cards are dead) ────
        // Overlaps field strip when needed
        GameObject deadPanel = CreatePanel(panel.transform, "DeadCardPanel",
            new Color(0.14f, 0.06f, 0.06f, 0.90f));
        SetRT(deadPanel, new Vector2(0f, 0.22f), new Vector2(1f, 0.35f));
        NoRaycast(deadPanel);
        gameUI.deadCardPanel = deadPanel;

        TextMeshProUGUI deadLbl = CreateText(deadPanel.transform, "DeadLabel",
            $"DEFEATED  —  {PlayerState.ReviveCost} mana to revive", 12, ACCENT_RED, false);
        SetRT(deadLbl.gameObject, new Vector2(0.03f, 0.72f), new Vector2(0.97f, 1f));
        deadLbl.alignment = TextAlignmentOptions.MidlineLeft;

        GameObject deadCont = CreateLayoutContainer(deadPanel.transform, "DeadCardContainer");
        SetRT(deadCont, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.72f));
        gameUI.deadCardContainer = deadCont.transform;

        deadPanel.SetActive(false);

        // ── BOTTOM BAR (7%–22%) ───────────────────────────────────────────
        GameObject bottomBar = CreatePanel(panel.transform, "BottomBar", BG_DARK);
        SetRT(bottomBar, new Vector2(0f, 0.07f), new Vector2(1f, 0.22f));
        NoRaycast(bottomBar);

        // Stats row (top half of bottom bar)
        GameObject statsRow = CreatePanelNoImage(bottomBar.transform, "StatsRow");
        SetRT(statsRow, new Vector2(0f, 0.52f), new Vector2(1f, 1f));
        NoRaycast(statsRow);

        // HP pill
        GameObject hpPill = CreatePanel(statsRow.transform, "HPPill",
            new Color(0.45f, 0.08f, 0.08f, 0.7f));
        SetRT(hpPill, new Vector2(0.02f, 0.08f), new Vector2(0.30f, 0.92f));
        NoRaycast(hpPill);
        TextMeshProUGUI hpTxt = CreateText(hpPill.transform, "CurrentPlayerHP",
            "HP: 20/20", 15, new Color(1f, 0.65f, 0.65f), true);
        SetRT(hpTxt.gameObject, Vector2.zero, Vector2.one);
        hpTxt.alignment = TextAlignmentOptions.Center;
        gameUI.currentPlayerHP = hpTxt;

        // Mana pill
        GameObject manaPill = CreatePanel(statsRow.transform, "ManaPill",
            new Color(0.08f, 0.18f, 0.48f, 0.7f));
        SetRT(manaPill, new Vector2(0.33f, 0.08f), new Vector2(0.61f, 0.92f));
        NoRaycast(manaPill);
        TextMeshProUGUI manaTxt = CreateText(manaPill.transform, "CurrentPlayerMana",
            "Mana: 10/10", 15, new Color(0.65f, 0.82f, 1f), true);
        SetRT(manaTxt.gameObject, Vector2.zero, Vector2.one);
        manaTxt.alignment = TextAlignmentOptions.Center;
        gameUI.currentPlayerMana = manaTxt;

        // Buttons row (bottom half of bottom bar)
        GameObject btnRow = CreatePanelNoImage(bottomBar.transform, "BtnRow");
        SetRT(btnRow, new Vector2(0f, 0f), new Vector2(1f, 0.52f));
        NoRaycast(btnRow);

        Button confirmBtn = CreateStyledButton(btnRow.transform, "ConfirmAttackButton",
            "Confirm Attack", ACCENT_GREEN, TEXT_PRIMARY, 16);
        SetRT(confirmBtn.gameObject, new Vector2(0.02f, 0.08f), new Vector2(0.47f, 0.92f));
        gameUI.confirmAttackButton = confirmBtn;
        confirmBtn.gameObject.SetActive(false);

        Button endTurnBtn = CreateStyledButton(btnRow.transform, "EndTurnButton",
            "End Turn", ACCENT_BLUE, TEXT_PRIMARY, 16);
        SetRT(endTurnBtn.gameObject, new Vector2(0.52f, 0.08f), new Vector2(0.98f, 0.92f));
        gameUI.endTurnButton = endTurnBtn;

        panel.SetActive(false);
        return panel;
    }

    // ── End Game Panel ─────────────────────────────────────────────────────
    private GameObject BuildEndGamePanel(Transform parent, GameUI gameUI)
    {
        GameObject panel = CreatePanel(parent, "EndGamePanel", BG_DARK);
        SetRT(panel, Vector2.zero, Vector2.one); NoRaycast(panel);

        TextMeshProUGUI winnerText = CreateText(panel.transform, "WinnerText",
            "Player 1 Wins!", 44, TEXT_PRIMARY, true);
        SetRT(winnerText.gameObject, new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.64f));
        winnerText.alignment = TextAlignmentOptions.Center;
        gameUI.winnerText = winnerText;

        TextMeshProUGUI sub = CreateText(panel.transform, "SubText",
            "Congratulations!", 22, TEXT_DIM, false);
        SetRT(sub.gameObject, new Vector2(0.1f, 0.43f), new Vector2(0.9f, 0.51f));
        sub.alignment = TextAlignmentOptions.Center;

        Button restartBtn = CreateStyledButton(panel.transform, "RestartButton",
            "Play Again", ACCENT_GOLD, new Color(0.08f, 0.08f, 0.08f), 24);
        SetRT(restartBtn.gameObject, new Vector2(0.2f, 0.29f), new Vector2(0.8f, 0.39f));
        gameUI.restartButton = restartBtn;

        panel.SetActive(false);
        return panel;
    }

    // ── Message Toast ──────────────────────────────────────────────────────
    private TextMeshProUGUI BuildMessageToast(Transform parent)
    {
        GameObject go = CreatePanel(parent, "MessageToast",
            new Color(0.06f, 0.06f, 0.10f, 0.96f));
        SetRT(go, new Vector2(0.04f, 0.46f), new Vector2(0.96f, 0.54f));
        NoRaycast(go);

        // Gold left bar
        GameObject bar = CreatePanel(go.transform, "Bar", ACCENT_GOLD);
        SetRT(bar, Vector2.zero, new Vector2(0.012f, 1f)); NoRaycast(bar);

        TextMeshProUGUI txt = CreateText(go.transform, "MessageText", "", 17, TEXT_PRIMARY, false);
        SetRT(txt.gameObject, new Vector2(0.025f, 0f), new Vector2(0.975f, 1f));
        txt.alignment = TextAlignmentOptions.MidlineLeft;

        go.SetActive(false);
        return txt;
    }

    // ── Card Button Prefab ─────────────────────────────────────────────────
    private GameObject BuildCardButtonPrefab()
    {
        GameObject go = new GameObject("CardButtonPrefab");
        go.AddComponent<RectTransform>().sizeDelta = new Vector2(120f, 52f);

        Image img = go.AddComponent<Image>();
        img.color = BG_CARD;

        Button btn = go.AddComponent<Button>();
        ColorBlock c = btn.colors;
        c.normalColor      = BG_CARD;
        c.highlightedColor = new Color(0.26f, 0.26f, 0.36f, 0.95f);
        c.pressedColor     = new Color(0.13f, 0.13f, 0.20f, 0.95f);
        c.disabledColor    = new Color(0.10f, 0.10f, 0.14f, 0.55f);
        btn.colors = c;

        // Green left stripe
        GameObject stripe = new GameObject("Stripe");
        stripe.transform.SetParent(go.transform, false);
        RectTransform srt = stripe.AddComponent<RectTransform>();
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = new Vector2(0.05f, 1f);
        srt.offsetMin = srt.offsetMax = Vector2.zero;
        Image si = stripe.AddComponent<Image>();
        si.color = ACCENT_GREEN;
        si.raycastTarget = false;

        // Card name
        TextMeshProUGUI name = CreateText(go.transform, "CardName", "Card", 13, TEXT_PRIMARY, true);
        RectTransform nrt = name.GetComponent<RectTransform>();
        nrt.anchorMin = new Vector2(0.07f, 0.46f);
        nrt.anchorMax = new Vector2(0.97f, 0.94f);
        nrt.offsetMin = nrt.offsetMax = Vector2.zero;
        name.alignment = TextAlignmentOptions.MidlineLeft;

        // Action label
        TextMeshProUGUI action = CreateText(go.transform, "ActionLabel", "Action", 11, TEXT_DIM, false);
        RectTransform art = action.GetComponent<RectTransform>();
        art.anchorMin = new Vector2(0.07f, 0.06f);
        art.anchorMax = new Vector2(0.97f, 0.46f);
        art.offsetMin = art.offsetMax = Vector2.zero;
        action.alignment = TextAlignmentOptions.MidlineLeft;

        string path = "Assets/Resources/Prefabs/CardButtonPrefab.prefab";
        GameObject pf = PrefabUtility.SaveAsPrefabAsset(go, path);
        DestroyImmediate(go);
        Debug.Log($"[UIGenerator] Card button prefab saved to {path}");
        return pf;
    }

    // ── Helpers ────────────────────────────────────────────────────────────
    private Button CreateStyledButton(Transform parent, string name, string label,
        Color bg, Color fg, int fontSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        go.AddComponent<Image>().color = bg;
        Button btn = go.AddComponent<Button>();
        ColorBlock c = btn.colors;
        c.normalColor      = bg;
        c.highlightedColor = Brighten(bg, 0.12f);
        c.pressedColor     = Darken(bg, 0.25f);
        btn.colors = c;
        if (!string.IsNullOrEmpty(label))
        {
            TextMeshProUGUI t = CreateText(go.transform, "Text", label, fontSize, fg, true);
            RectTransform rt = t.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            t.alignment = TextAlignmentOptions.Center;
        }
        return btn;
    }

    private void ClearButtonText(Button btn)
    {
        foreach (Transform child in btn.transform)
            DestroyImmediate(child.gameObject);
    }

    private GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        go.AddComponent<Image>().color = color;
        return go;
    }

    private GameObject CreatePanelNoImage(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    private GameObject CreateLayoutContainer(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 8f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childForceExpandWidth  = false;
        h.childForceExpandHeight = true;
        h.padding = new RectOffset(6, 6, 3, 3);
        return go;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string content,
        int fontSize, Color color, bool bold)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = content; t.fontSize = fontSize; t.color = color;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        return t;
    }

    private void SetRT(GameObject go, Vector2 min, Vector2 max)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private void NoRaycast(GameObject go)
    {
        Image img = go.GetComponent<Image>();
        if (img != null) img.raycastTarget = false;
    }

    private Color Brighten(Color c, float amount) =>
        new Color(Mathf.Min(c.r + amount, 1f), Mathf.Min(c.g + amount, 1f),
                  Mathf.Min(c.b + amount, 1f), c.a);

    private Color Darken(Color c, float amount) =>
        new Color(c.r * (1f - amount), c.g * (1f - amount), c.b * (1f - amount), c.a);
}
#endif