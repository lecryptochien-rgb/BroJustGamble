using UnityEngine;
using UnityEngine.UI;

// La pression du jeu : le temps passe (1 journee = 6 minutes, de 8h a minuit),
// et a la fin du 7e jour il faut payer le LOYER (liquide + banque). Il augmente chaque semaine.
// Pas assez ? EXPULSE : la partie recommence a 250 $. Ton record (semaines tenues) est garde.
public class RentManager : MonoBehaviour
{
    public static RentManager Instance { get; private set; }

    public float dayLengthSeconds = 360f;
    static readonly float[] RentByWeek = { 300f, 450f, 650f, 900f, 1200f };

    public int Day { get; private set; } = 1;       // 1..7
    public int Week { get; private set; } = 1;
    public float Rent => Week <= RentByWeek.Length ? RentByWeek[Week - 1] : RentByWeek[RentByWeek.Length - 1] + 400f * (Week - RentByWeek.Length);

    float t;            // 0..1 dans la journee
    float dayStartTotal;
    bool evicted;

    Text clockText, rentText, bannerText, bannerSub;
    Image bannerBg;
    float bannerTimer;
    GameObject evictPanel;
    Text evictText;

    const string KDay = "bjg_jour", KWeek = "bjg_semaine", KTime = "bjg_heure", KBest = "bjg_record";

    float Total => Wallet.Instance != null ? Wallet.Instance.Money + Wallet.Instance.Bank : 0f;

    void Awake()
    {
        Instance = this;
        Day = Mathf.Max(1, PlayerPrefs.GetInt(KDay, 1));
        Week = Mathf.Max(1, PlayerPrefs.GetInt(KWeek, 1));
        t = PlayerPrefs.GetFloat(KTime, 0f);
        BuildHud();
    }

    void Start()
    {
        dayStartTotal = Total;
        Banner("JOUR " + Day + "  -  SEMAINE " + Week, "Loyer : " + Rent.ToString("0") + " $ a payer a la fin du jour 7", 3.5f);
    }

    void Update()
    {
        if (evicted)
        {
            if (GameInput.TakeInteract() || GameInput.TakePrimary()) Restart();
            return;
        }

        t += Time.deltaTime / dayLengthSeconds;
        if (t >= 1f) { t = 0f; EndOfDay(); }

        // horloge style KEEP GAMBLING
        float hours = 8f + t * 16f;
        int h = Mathf.FloorToInt(hours) % 24, m = Mathf.FloorToInt((hours - Mathf.Floor(hours)) * 60f);
        clockText.text = "JOUR " + Day + "/7   " + h.ToString("00") + ":" + m.ToString("00");
        int daysLeft = 7 - Day;
        string when = daysLeft == 0 ? "CE SOIR A MINUIT" : "DANS " + daysLeft + " JOUR" + (daysLeft > 1 ? "S" : "");
        rentText.text = "LOYER  " + Rent.ToString("0") + " $  " + when;
        bool urgent = daysLeft == 0;
        rentText.color = urgent ? Color.Lerp(new Color(1f, 0.3f, 0.2f), Color.white, Mathf.PingPong(Time.time * 2f, 1f) * 0.4f)
                                : (Total >= Rent ? new Color(0.55f, 1f, 0.35f) : new Color(1f, 0.8f, 0.3f));

        if (Time.frameCount % 120 == 0) Save();

        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.deltaTime;
            float a = Mathf.Clamp01(bannerTimer / 0.5f);
            bannerText.color = new Color(1f, 1f, 1f, a);
            bannerSub.color = new Color(1f, 0.85f, 0.3f, a);
            bannerBg.color = new Color(0f, 0f, 0f, 0.55f * a);
        }
    }

    void EndOfDay()
    {
        float gained = Total - dayStartTotal;
        if (Day >= 7)
        {
            PayRent();
            return;
        }
        Day++;
        dayStartTotal = Total;
        Save();
        string sub = (gained >= 0 ? "+" : "") + gained.ToString("0") + " $ hier   •   Loyer " + Rent.ToString("0") + " $ dans " + (7 - Day + 1) + " jours";
        Banner("JOUR " + Day, sub, 3.5f);
        if (Day == 7 && ClerkAI.Instance != null) ClerkAI.Instance.Say("C'est le jour du loyer, hein ? Bonne chance.", 3f);
    }

    void PayRent()
    {
        Wallet w = Wallet.Instance;
        float rent = Rent;
        if (w != null && w.Money + w.Bank >= rent)
        {
            float fromCash = Mathf.Min(w.Money, rent);
            w.Pay(fromCash);
            if (rent - fromCash > 0f) w.Withdraw(rent - fromCash);
            w.Pay(rent - fromCash);
            Week++;
            Day = 1;
            dayStartTotal = Total;
            PlayerPrefs.SetInt(KBest, Mathf.Max(PlayerPrefs.GetInt(KBest, 0), Week - 1));
            Save();
            Banner("LOYER PAYE  -" + rent.ToString("0") + " $", "SEMAINE " + Week + " : le loyer passe a " + Rent.ToString("0") + " $", 4.5f);
        }
        else Evict();
    }

    void Evict()
    {
        evicted = true;
        int weeks = Week - 1;
        int best = Mathf.Max(PlayerPrefs.GetInt(KBest, 0), weeks);
        PlayerPrefs.SetInt(KBest, best);
        evictText.text = "EXPULSE !\n\n<size=46>Pas assez pour le loyer de " + Rent.ToString("0") + " $\nTu as tenu " + weeks + " semaine" + (weeks > 1 ? "s" : "") + "   •   Record : " + best + "</size>\n\n<size=40>F / ACTION pour recommencer</size>";
        evictPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    void Restart()
    {
        evicted = false;
        Time.timeScale = 1f;
        evictPanel.SetActive(false);
        Week = 1;
        Day = 1;
        t = 0f;
        if (Wallet.Instance != null) Wallet.Instance.ResetRun(Wallet.StartCapital);
        dayStartTotal = Total;
        Save();
        Banner("NOUVELLE VIE", "Semaine 1  •  Loyer " + Rent.ToString("0") + " $", 3.5f);
    }

    void Save()
    {
        PlayerPrefs.SetInt(KDay, Day);
        PlayerPrefs.SetInt(KWeek, Week);
        PlayerPrefs.SetFloat(KTime, t);
    }

    void OnApplicationQuit() { Save(); PlayerPrefs.Save(); }

    void Banner(string title, string sub, float seconds)
    {
        bannerText.text = title;
        bannerSub.text = sub;
        bannerTimer = seconds;
    }

    void BuildHud()
    {
        GameObject hud = new GameObject("HUD_Loyer", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 60;
        CanvasScaler sc = hud.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;

        clockText = HudText.Make(hud.transform, "Horloge", 52, new Vector2(0.5f, 1f), new Vector2(0f, -42f), TextAnchor.MiddleCenter, Color.white);
        rentText = HudText.Make(hud.transform, "Loyer", 36, new Vector2(0.5f, 1f), new Vector2(0f, -88f), TextAnchor.MiddleCenter, new Color(1f, 0.8f, 0.3f));

        GameObject bg = new GameObject("FondBanniere", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(hud.transform, false);
        RectTransform br = bg.GetComponent<RectTransform>();
        br.anchorMin = new Vector2(0f, 0.5f);
        br.anchorMax = new Vector2(1f, 0.5f);
        br.sizeDelta = new Vector2(0f, 230f);
        br.anchoredPosition = new Vector2(0f, 120f);
        bannerBg = bg.GetComponent<Image>();
        bannerBg.color = new Color(0f, 0f, 0f, 0f);
        bannerBg.raycastTarget = false;
        bannerText = HudText.Make(hud.transform, "Banniere", 110, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0f));
        bannerSub = HudText.Make(hud.transform, "BanniereSous", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f, 0f));

        evictPanel = new GameObject("Expulsion", typeof(RectTransform), typeof(Image));
        evictPanel.transform.SetParent(hud.transform, false);
        RectTransform er = evictPanel.GetComponent<RectTransform>();
        er.anchorMin = Vector2.zero;
        er.anchorMax = Vector2.one;
        er.offsetMin = er.offsetMax = Vector2.zero;
        evictPanel.GetComponent<Image>().color = new Color(0.08f, 0f, 0f, 0.92f);
        evictText = HudText.Make(evictPanel.transform, "TexteExpulsion", 120, new Vector2(0.5f, 0.5f), Vector2.zero, TextAnchor.MiddleCenter, new Color(1f, 0.3f, 0.25f));
        evictText.supportRichText = true;
        evictText.rectTransform.sizeDelta = new Vector2(1800f, 900f);
        evictPanel.SetActive(false);
    }
}
