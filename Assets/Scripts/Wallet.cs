using UnityEngine;
using UnityEngine.UI;

// Argent du joueur + affichage en haut a droite (style KEEP GAMBLING).
// Liquide : ce qu'on a en poche (on en perd la moitie en cas d'arret cardiaque).
// Banque : depose a l'ATM, jamais perdu. Les deux sont sauvegardes entre les parties.
public class Wallet : MonoBehaviour
{
    public static Wallet Instance { get; private set; }

    public const float StartCapital = 250f;   // constante : la scene ne peut plus garder une vieille valeur
    const int SaveVersion = 3;   // changer ce numero remet l'argent a zero
    public float Money { get; private set; }
    public float Bank { get; private set; }

    const string KeyCash = "bjg_cash", KeyBank = "bjg_bank";

    Text moneyText, bankText;
    Text deltaText;
    float deltaTimer;

    void Awake()
    {
        Instance = this;
        if (PlayerPrefs.GetInt("bjg_version", 0) != SaveVersion)
        {
            PlayerPrefs.SetInt("bjg_version", SaveVersion);
            PlayerPrefs.SetFloat(KeyCash, StartCapital);
            PlayerPrefs.SetFloat(KeyBank, 0f);
        }
        Money = PlayerPrefs.HasKey(KeyCash) ? PlayerPrefs.GetFloat(KeyCash) : StartCapital;
        Bank = PlayerPrefs.GetFloat(KeyBank, 0f);
        BuildHud();
        Refresh();
    }

    public bool CanPay(float amount) { return Money + 0.001f >= amount; }

    public bool Pay(float amount)
    {
        if (!CanPay(amount)) return false;
        Money -= amount;
        ShowDelta(-amount);
        Refresh();
        return true;
    }

    public void Add(float amount)
    {
        Money += amount;
        ShowDelta(amount);
        Refresh();
    }

    // ATM : du liquide vers la banque
    public float Deposit(float amount)
    {
        amount = Mathf.Min(amount, Money);
        if (amount <= 0f) return 0f;
        Money -= amount;
        Bank += amount;
        Refresh();
        return amount;
    }

    // ATM : de la banque vers le liquide
    public float Withdraw(float amount)
    {
        amount = Mathf.Min(amount, Bank);
        if (amount <= 0f) return 0f;
        Bank -= amount;
        Money += amount;
        Refresh();
        return amount;
    }

    // nouvelle partie apres une expulsion
    public void ResetRun(float cash)
    {
        Money = cash;
        Bank = 0f;
        Refresh();
    }

    void Save()
    {
        PlayerPrefs.SetFloat(KeyCash, Money);
        PlayerPrefs.SetFloat(KeyBank, Bank);
    }

    void OnApplicationQuit() { PlayerPrefs.Save(); }
    void OnApplicationPause(bool p) { if (p) PlayerPrefs.Save(); }

    void Update()
    {
        if (deltaTimer > 0f)
        {
            deltaTimer -= Time.deltaTime;
            Color c = deltaText.color;
            c.a = Mathf.Clamp01(deltaTimer / 0.5f);
            deltaText.color = c;
            deltaText.rectTransform.anchoredPosition = new Vector2(-60f, -150f + (1.6f - deltaTimer) * 30f);
        }
    }

    void Refresh()
    {
        if (moneyText != null) moneyText.text = "$" + Money.ToString("0.00");
        if (bankText != null) bankText.text = "BANQUE  $" + Bank.ToString("0.00");
        Save();
    }

    void ShowDelta(float amount)
    {
        if (deltaText == null) return;
        deltaText.text = (amount >= 0f ? "+$" : "-$") + Mathf.Abs(amount).ToString("0.00");
        deltaText.color = amount >= 0f ? new Color(0.55f, 1f, 0.3f) : new Color(1f, 0.35f, 0.3f);
        deltaTimer = 1.6f;
    }

    void BuildHud()
    {
        GameObject hud = new GameObject("HUD_Argent", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 40;
        CanvasScaler s = hud.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;

        moneyText = HudText.Make(hud.transform, "Argent", 92, new Vector2(1f, 1f), new Vector2(-60f, -80f), TextAnchor.MiddleRight, new Color(0.65f, 1f, 0.25f));
        deltaText = HudText.Make(hud.transform, "Variation", 54, new Vector2(1f, 1f), new Vector2(-60f, -150f), TextAnchor.MiddleRight, Color.white);
        deltaText.text = "";
        bankText = HudText.Make(hud.transform, "Banque", 36, new Vector2(1f, 1f), new Vector2(-62f, -200f), TextAnchor.MiddleRight, new Color(0.55f, 0.8f, 1f));
        Refresh();
    }
}

// Petit outil commun pour creer des textes d'interface avec la police du jeu.
public static class HudText
{
    static Font font;

    public static Font GameFont
    {
        get
        {
            if (font == null) font = Resources.Load<Font>("Fonts/Anton-Regular");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Text Make(Transform parent, string name, int size, Vector2 anchor, Vector2 pos, TextAnchor align, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = new Vector2(align == TextAnchor.MiddleRight ? 1f : align == TextAnchor.MiddleLeft ? 0f : 0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(1600f, 160f);
        Text t = go.GetComponent<Text>();
        t.font = GameFont;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Outline o = go.GetComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.95f);
        o.effectDistance = new Vector2(4f, -4f);
        return t;
    }
}
