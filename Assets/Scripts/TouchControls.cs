using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Commandes tactiles (telephone) : joystick a gauche, regard en glissant a droite, gros boutons d'action.
// Dans l'editeur : F1 pour les afficher et les tester a la souris.
[DefaultExecutionOrder(-900)]
public class TouchControls : MonoBehaviour
{
    public float lookSensitivity = 0.12f;
    public float stickRadius = 110f;

    class Btn
    {
        public RectTransform rt;
        public Image img;
        public Text label;
        public bool pressed;
        public System.Action<bool> set;
        public bool visible = true;
    }

    Canvas canvas;
    RectTransform root;
    readonly List<Btn> buttons = new List<Btn>();
    Btn bInteract, bPrimary, bSecondary, bDrop, bBreathe, bRun;
    readonly Btn[] bSlots = new Btn[4];
    RectTransform stickBase, stickKnob;

    int stickId = int.MinValue, lookId = int.MinValue;
    Vector2 stickStart, lookLast;
    bool runToggle;

    void Awake()
    {
        Build();
    }

    void Update()
    {
        bool on = GameInput.TouchMode;
        if (canvas.enabled != on) canvas.enabled = on;
        if (!on) { GameInput.touchMove = Vector2.zero; return; }

        UpdateLabels();

        // liste des doigts (ou de la souris dans l'editeur)
        List<(int id, Vector2 pos, bool began, bool down)> pts = new List<(int, Vector2, bool, bool)>();
        Touchscreen ts = Touchscreen.current;
        if (ts != null)
        {
            foreach (var t in ts.touches)
            {
                var ph = t.phase.ReadValue();
                if (ph == UnityEngine.InputSystem.TouchPhase.None) continue;
                bool down = ph == UnityEngine.InputSystem.TouchPhase.Began || ph == UnityEngine.InputSystem.TouchPhase.Moved || ph == UnityEngine.InputSystem.TouchPhase.Stationary;
                pts.Add((t.touchId.ReadValue(), t.position.ReadValue(), ph == UnityEngine.InputSystem.TouchPhase.Began, down));
            }
        }
        Mouse m = Mouse.current;
        if (m != null && (ts == null || pts.Count == 0))
            pts.Add((-1, m.position.ReadValue(), m.leftButton.wasPressedThisFrame, m.leftButton.isPressed));

        foreach (Btn b in buttons) b.pressed = false;
        bool stickAlive = false, lookAlive = false;
        Vector2 look = Vector2.zero;

        foreach (var p in pts)
        {
            if (!p.down) continue;
            Btn hit = null;
            foreach (Btn b in buttons)
                if (b.visible && RectTransformUtility.RectangleContainsScreenPoint(b.rt, p.pos, null)) { hit = b; break; }

            if (p.id == stickId) { stickAlive = true; UpdateStick(p.pos); continue; }
            if (p.id == lookId) { lookAlive = true; look += (p.pos - lookLast) * lookSensitivity; lookLast = p.pos; continue; }
            if (hit != null) { hit.pressed = true; continue; }
            if (p.began)
            {
                if (p.pos.x < Screen.width * 0.42f && stickId == int.MinValue) { stickId = p.id; stickStart = p.pos; stickAlive = true; UpdateStick(p.pos); }
                else if (lookId == int.MinValue) { lookId = p.id; lookLast = p.pos; lookAlive = true; }
            }
        }
        if (!stickAlive) { stickId = int.MinValue; GameInput.touchMove = Vector2.zero; stickBase.gameObject.SetActive(false); }
        if (!lookAlive) lookId = int.MinValue;
        GameInput.touchLook += look;

        foreach (Btn b in buttons) b.set?.Invoke(b.pressed);
        if (bRun.pressed && !bRunWas) runToggle = !runToggle;
        bRunWas = bRun.pressed;
        GameInput.tRun = runToggle;
        foreach (Btn b in buttons) b.img.color = b.pressed ? new Color(1f, 0.85f, 0.2f, 0.85f) : new Color(0f, 0f, 0f, 0.45f);
        int act = Inventory.Instance != null ? Inventory.Instance.ActiveIndex : -1;
        if (act >= 0 && act < 4 && !bSlots[act].pressed) bSlots[act].img.color = new Color(1f, 0.85f, 0.2f, 0.55f);   // l'objet en main
        if (runToggle) bRun.img.color = new Color(0.4f, 0.8f, 1f, 0.75f);
    }
    bool bRunWas;

    void UpdateStick(Vector2 pos)
    {
        Vector2 d = pos - stickStart;
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        float r = stickRadius * scale;
        Vector2 v = Vector2.ClampMagnitude(d, r);
        GameInput.touchMove = v / r;
        stickBase.gameObject.SetActive(true);
        stickBase.position = stickStart;
        stickKnob.position = stickStart + v;
    }

    void UpdateLabels()
    {
        string prompt = PlayerInteractor.CurrentPrompt;
        bInteract.label.text = string.IsNullOrEmpty(prompt) ? "F" : Short(prompt);
        bInteract.img.transform.localScale = string.IsNullOrEmpty(prompt) ? Vector3.one * 0.85f : Vector3.one;

        bool ticket = ScratchTicket.Instance != null && ScratchTicket.Instance.IsHolding;
        bool holding = PlayerHands.Instance != null && PlayerHands.Instance.Holding;
        bool cig = Inventory.Instance != null && Inventory.Instance.HasCigarette;
        bool atm = PlayerInteractor.Current is AtmMachine;
        bool item = Inventory.Instance != null && Inventory.Instance.HasActiveItem;
        bool clickTarget = PlayerInteractor.Current != null && PlayerInteractor.Current.ClickToUse;
        bPrimary.label.text = holding ? "LANCER" : atm ? "DEPOSER" : ticket ? "GRATTER" : clickTarget ? "PRENDRE" : "ACTION";
        bSecondary.label.text = atm ? "RETIRER" : ticket ? "BAISSER" : cig ? "TIRER" : "UTILISER";
        bSecondary.visible = ticket || atm || cig || (item && !holding);
        bSecondary.rt.gameObject.SetActive(bSecondary.visible);
        bDrop.visible = ticket || holding || cig || item;
        bDrop.rt.gameObject.SetActive(bDrop.visible);
        for (int i = 0; i < 4; i++)
        {
            bool has = Inventory.Instance != null && i < Inventory.Instance.Slots.Count;
            bSlots[i].visible = has;
            bSlots[i].rt.gameObject.SetActive(has);
            if (has)
            {
                bSlots[i].label.text = Short(ItemCatalog.Items[Inventory.Instance.Slots[i].item].name);
            }
        }
    }

    static string Short(string s)
    {
        s = s.Replace("#", "");
        int cut = s.IndexOf("  ");
        if (cut > 0) s = s.Substring(0, cut);
        return s.Length > 18 ? s.Substring(0, 18) : s;
    }

    // ================= Construction =================

    void Build()
    {
        GameObject go = new GameObject("HUD_Tactile", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        CanvasScaler s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;
        root = go.GetComponent<RectTransform>();

        bInteract = MakeButton("Interagir", new Vector2(1f, 0f), new Vector2(-230f, 260f), new Vector2(260f, 260f), 34, v => GameInput.tInteract = v);
        bPrimary = MakeButton("Action", new Vector2(1f, 0f), new Vector2(-470f, 170f), new Vector2(190f, 190f), 32, v => GameInput.tPrimary = v);
        bSecondary = MakeButton("Retour", new Vector2(1f, 0f), new Vector2(-470f, 390f), new Vector2(160f, 120f), 28, v => GameInput.tSecondary = v);
        bDrop = MakeButton("Lacher", new Vector2(1f, 0f), new Vector2(-120f, 480f), new Vector2(150f, 110f), 28, v => GameInput.tDrop = v);
        bDrop.label.text = "LACHER";
        bBreathe = MakeButton("Respirer", new Vector2(1f, 0f), new Vector2(-120f, 620f), new Vector2(150f, 110f), 26, v => GameInput.tBreathe = v);
        bBreathe.label.text = "RESPIRER";
        bRun = MakeButton("Courir", new Vector2(0f, 0f), new Vector2(130f, 470f), new Vector2(150f, 100f), 26, null);
        bRun.label.text = "COURIR";
        Btn bView = MakeButton("Vue", new Vector2(1f, 1f), new Vector2(-260f, -200f), new Vector2(130f, 90f), 24, v => GameInput.tView = v);
        bView.label.text = "VUE";
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            bSlots[i] = MakeButton("Case" + i, new Vector2(0.5f, 0f), new Vector2(-330f + i * 220f, 90f), new Vector2(200f, 110f), 24, v => { if (v) GameInput.tSlot = idx; });
        }

        stickBase = MakeCircle("JoystickBase", 240f, new Color(1f, 1f, 1f, 0.12f));
        stickKnob = MakeCircle("JoystickBouton", 110f, new Color(1f, 1f, 1f, 0.35f));
        stickKnob.SetParent(stickBase, false);
        stickBase.gameObject.SetActive(false);
        canvas.enabled = GameInput.TouchMode;
    }

    Btn MakeButton(string name, Vector2 anchor, Vector2 pos, Vector2 size, int font, System.Action<bool> set)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(root, false);
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = g.GetComponent<Image>();
        img.sprite = RoundSprite();
        img.type = Image.Type.Sliced;
        img.color = new Color(0f, 0f, 0f, 0.45f);
        img.raycastTarget = false;
        Text t = HudText.Make(g.transform, "Texte", font, new Vector2(0.5f, 0.5f), Vector2.zero, TextAnchor.MiddleCenter, Color.white);
        t.rectTransform.sizeDelta = size;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.text = name.ToUpperInvariant();
        Btn b = new Btn { rt = rt, img = img, label = t, set = set };
        buttons.Add(b);
        return b;
    }

    RectTransform MakeCircle(string name, float size, Color c)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(root, false);
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(size, size);
        Image img = g.GetComponent<Image>();
        img.sprite = RoundSprite();
        img.color = c;
        img.raycastTarget = false;
        return rt;
    }

    static Sprite round;
    static Sprite RoundSprite()
    {
        if (round != null) return round;
        int n = 128;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
        tex.Apply();
        round = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(48, 48, 48, 48));
        return round;
    }
}
