using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Rythme cardiaque, comme dans KEEP GAMBLING mais en plus controlable :
// plus le coeur bat vite, plus on a de chance aux tickets. Au-dessus de 200 BPM : 20 secondes pour redescendre,
// sinon arret cardiaque (on perd la moitie de son argent et on se reveille devant le magasin).
// Pour contrer : maintenir R pour RESPIRER (le coeur descend vite et le decompte se fige),
// fumer (chaque bouffee rend du temps), boire un jus ou manger une glace.
public class HeartRate : MonoBehaviour
{
    public static HeartRate Instance { get; private set; }

    [Header("Rythme")]
    public float restingBpm = 72f;
    public float decayPerSecond = 0.9f;      // retour naturel vers le repos
    public float dangerBpm = 200f;
    public float deathBpm = 250f;
    public float dangerSeconds = 20f;
    public float breathPerSecond = 14f;     // R maintenu

    public bool Breathing { get; private set; }

    public float Bpm { get; private set; }
    public bool InDanger => Bpm >= dangerBpm;

    class Effect { public float perSecond; public float timeLeft; }
    readonly List<Effect> effects = new List<Effect>();

    float dangerTimer;
    bool arrested;
    float beatPhase;

    RectTransform heartRect;
    Image heartImg;
    Text bpmText, luckText, zoneText, warningText, breathText;
    Image flash;
    AudioSource beatSrc, alarmSrc, breathSrc;
    AudioClip beatClip, alarmClip, breathClip;
    float breathTime;
    float baseFov = -1f;

    void Awake()
    {
        Instance = this;
        Bpm = restingBpm;
        BuildHud();
        BuildAudio();
    }

    // Chance aux tickets selon la zone
    public float LuckMultiplier
    {
        get
        {
            if (Bpm < 110f) return 1f;
            if (Bpm < 160f) return Mathf.Lerp(1.2f, 1.6f, (Bpm - 110f) / 50f);
            if (Bpm < dangerBpm) return Mathf.Lerp(1.8f, 2.4f, (Bpm - 160f) / 40f);
            return 3f;
        }
    }

    public string ZoneName
    {
        get
        {
            if (Bpm < 110f) return "CALME";
            if (Bpm < 160f) return "EXCITE";
            if (Bpm < dangerBpm) return "EN FEU";
            return "DANGER";
        }
    }

    Color ZoneColor
    {
        get
        {
            if (Bpm < 110f) return new Color(0.55f, 1f, 0.35f);
            if (Bpm < 160f) return new Color(1f, 0.8f, 0.2f);
            if (Bpm < dangerBpm) return new Color(1f, 0.45f, 0.15f);
            return new Color(1f, 0.15f, 0.15f);
        }
    }

    // Effet progressif : perSecond BPM par seconde pendant duration secondes (negatif = calme)
    public void AddEffect(float perSecond, float duration)
    {
        effects.Add(new Effect { perSecond = perSecond, timeLeft = duration });
    }

    // Coup immediat (gain, perte, frayeur)
    public void Spike(float amount)
    {
        AddEffect(amount * 2f, 0.5f);
    }

    // Rend du temps sur le decompte (bouffee de cigarette, jus...)
    public void CalmDanger(float seconds)
    {
        dangerTimer = Mathf.Max(0f, dangerTimer - seconds);
    }

    void Update()
    {
        if (arrested) return;
        float dt = Time.deltaTime;
        Breathing = GameInput.BreatheHeld;
        float rate = Breathing ? -breathPerSecond * (InDanger ? 1.3f : 1f) : 0f;
        UpdateBreathing(dt);
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            Effect e = effects[i];
            float step = Mathf.Min(dt, e.timeLeft);
            rate += e.perSecond * step / Mathf.Max(dt, 0.0001f);
            e.timeLeft -= dt;
            if (e.timeLeft <= 0f) effects.RemoveAt(i);
        }
        float b = Bpm + rate * dt;
        b = Mathf.MoveTowards(b, restingBpm, decayPerSecond * (b > 130f ? 1.4f : 1f) * dt);
        Bpm = Mathf.Clamp(b, 55f, 260f);

        if (Bpm >= deathBpm) StartCoroutine(Arrest());
        else if (InDanger)
        {
            if (!Breathing) dangerTimer += dt;   // respirer fige le decompte
            if (dangerTimer >= dangerSeconds) StartCoroutine(Arrest());
        }
        else dangerTimer = Mathf.Max(0f, dangerTimer - dt * 2f);

        UpdateHud(dt);
    }

    IEnumerator Arrest()
    {
        if (arrested) yield break;
        arrested = true;
        effects.Clear();
        warningText.text = "ARRET CARDIAQUE";
        warningText.color = Color.white;
        alarmSrc.Stop();
        beatSrc.Stop();
        FirstPersonController p = FindAnyObjectByType<FirstPersonController>();
        if (p != null) p.enabled = false;
        if (ScratchTicket.Instance != null) ScratchTicket.Instance.ForceDrop();
        if (Inventory.Instance != null) Inventory.Instance.OnCardiacArrest();

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 1.2f;
            flash.color = new Color(0.25f, 0f, 0f, Mathf.Clamp01(t));
            yield return null;
        }
        flash.color = Color.black;
        float lost = 0f;
        if (Wallet.Instance != null)
        {
            lost = Mathf.Floor(Wallet.Instance.Money * 0.5f);
            if (lost > 0f) Wallet.Instance.Pay(lost);
        }
        warningText.text = "ARRET CARDIAQUE\n<size=40>Tu as perdu " + lost.ToString("0") + " $ pendant que tu etais par terre...</size>";
        yield return new WaitForSeconds(3f);

        if (p != null)
        {
            CharacterController cc = p.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            p.transform.position = StoreLayout.OutsideRespawn;
            p.transform.rotation = Quaternion.identity;
            if (cc != null) cc.enabled = true;
            p.enabled = true;
        }
        Bpm = 85f;
        dangerTimer = 0f;
        warningText.text = "";
        t = 1f;
        while (t > 0f)
        {
            t -= Time.deltaTime / 1.5f;
            flash.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t));
            yield return null;
        }
        arrested = false;
    }

    // ================= Interface =================

    void UpdateHud(float dt)
    {
        beatPhase += dt * Bpm / 60f;
        float k = beatPhase % 1f;
        float pulse = 1f + (k < 0.15f ? Mathf.Sin(k / 0.15f * Mathf.PI) * 0.18f : 0f);
        if (k < dt * Bpm / 60f + 0.001f) beatSrc.PlayOneShot(beatClip, Mathf.InverseLerp(90f, 210f, Bpm) * 0.8f);
        heartRect.localScale = Vector3.one * pulse;
        Color zc = ZoneColor;
        heartImg.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.55f), Mathf.InverseLerp(110f, 220f, Bpm));
        bpmText.text = Mathf.RoundToInt(Bpm) + " BPM";
        bpmText.color = zc;
        luckText.text = "CHANCE x" + LuckMultiplier.ToString("0.0");
        zoneText.text = ZoneName;
        zoneText.color = zc;

        if (InDanger && !arrested)
        {
            float left = Mathf.Max(0f, dangerSeconds - dangerTimer);
            warningText.text = "ARRET CARDIAQUE DANS " + Mathf.CeilToInt(left) + "\n<size=40>MAINTIENS R POUR RESPIRER  -  ou fume, bois un jus, mange une glace</size>";
            warningText.color = (Time.time % 0.5f) < 0.25f ? new Color(1f, 0.2f, 0.2f) : Color.white;
            if (!alarmSrc.isPlaying) alarmSrc.Play();
            flash.color = new Color(0.6f, 0f, 0f, 0.15f + 0.1f * Mathf.Sin(Time.time * 8f));
        }
        else if (!arrested)
        {
            warningText.text = "";
            if (alarmSrc.isPlaying) alarmSrc.Stop();
            flash.color = new Color(0f, 0f, 0f, 0f);
        }
    }

    void BuildHud()
    {
        GameObject hud = new GameObject("HUD_Coeur", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 60;
        CanvasScaler s = hud.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;

        GameObject fl = new GameObject("Flash", typeof(RectTransform), typeof(Image));
        fl.transform.SetParent(hud.transform, false);
        RectTransform fr = fl.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        flash = fl.GetComponent<Image>();
        flash.raycastTarget = false;
        flash.color = new Color(0f, 0f, 0f, 0f);

        GameObject h = new GameObject("Coeur", typeof(RectTransform), typeof(Image));
        h.transform.SetParent(hud.transform, false);
        heartRect = h.GetComponent<RectTransform>();
        heartRect.anchorMin = heartRect.anchorMax = new Vector2(0f, 1f);
        heartRect.anchoredPosition = new Vector2(130f, -130f);
        heartRect.sizeDelta = new Vector2(190f, 190f);
        heartImg = h.GetComponent<Image>();
        heartImg.raycastTarget = false;
        Texture2D tex = Resources.Load<Texture2D>("UI/heart");
        if (tex != null) heartImg.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));

        bpmText = HudText.Make(hud.transform, "BPM", 60, new Vector2(0f, 1f), new Vector2(240f, -95f), TextAnchor.MiddleLeft, Color.white);
        luckText = HudText.Make(hud.transform, "Chance", 40, new Vector2(0f, 1f), new Vector2(240f, -155f), TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.4f));
        zoneText = HudText.Make(hud.transform, "Zone", 30, new Vector2(0f, 1f), new Vector2(240f, -200f), TextAnchor.MiddleLeft, Color.white);
        warningText = HudText.Make(hud.transform, "Alerte", 80, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), TextAnchor.MiddleCenter, Color.white);
        warningText.supportRichText = true;
        warningText.text = "";
        breathText = HudText.Make(hud.transform, "Respiration", 44, new Vector2(0.5f, 0f), new Vector2(0f, 300f), TextAnchor.MiddleCenter, new Color(0.6f, 0.9f, 1f));
        breathText.text = "";
    }

    // Respiration : HUD "INSPIRE / EXPIRE", souffle, champ de vision qui respire
    void UpdateBreathing(float dt)
    {
        if (breathText == null) return;
        if (Breathing)
        {
            breathTime += dt;
            float cycle = (breathTime % 3f) / 3f;
            bool inhale = cycle < 0.5f;
            breathText.text = inhale ? "INSPIRE..." : "EXPIRE...";
            float a = 0.55f + 0.45f * Mathf.Sin(cycle * Mathf.PI * 2f);
            breathText.color = new Color(0.6f, 0.9f, 1f, a);
            if (!breathSrc.isPlaying) breathSrc.Play();
            breathSrc.volume = Mathf.MoveTowards(breathSrc.volume, 0.35f, dt * 2f);
            Camera cam = Camera.main;
            if (cam != null) { if (baseFov < 0f) baseFov = cam.fieldOfView; cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov - 4f + Mathf.Sin(cycle * Mathf.PI * 2f) * 2f, dt * 3f); }
        }
        else
        {
            breathTime = 0f;
            breathText.text = Bpm >= 160f ? "R  RESPIRER" : "";
            breathText.color = new Color(0.6f, 0.9f, 1f, 0.8f);
            breathSrc.volume = Mathf.MoveTowards(breathSrc.volume, 0f, dt * 2f);
            if (breathSrc.isPlaying && breathSrc.volume <= 0.001f) breathSrc.Stop();
            Camera cam = Camera.main;
            if (cam != null && baseFov > 0f) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov, dt * 3f);
        }
    }

    void BuildAudio()
    {
        beatSrc = gameObject.AddComponent<AudioSource>();
        beatSrc.playOnAwake = false;
        alarmSrc = gameObject.AddComponent<AudioSource>();
        alarmSrc.playOnAwake = false;
        alarmSrc.loop = true;
        alarmSrc.volume = 0.25f;

        int rate = 44100;
        int n = rate / 4;
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float env1 = Mathf.Exp(-t * 30f);
            float env2 = t > 0.12f ? Mathf.Exp(-(t - 0.12f) * 35f) * 0.7f : 0f;
            d[i] = Mathf.Sin(2f * Mathf.PI * 55f * t) * (env1 + env2);
        }
        beatClip = AudioClip.Create("Battement", n, 1, rate, false);
        beatClip.SetData(d, 0);

        int m = rate / 2;
        float[] a = new float[m];
        for (int i = 0; i < m; i++)
        {
            float t = (float)i / rate;
            a[i] = (t < 0.18f ? Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 1000f * t)) * 0.3f : 0f);
        }
        alarmClip = AudioClip.Create("Alarme", m, 1, rate, false);
        alarmClip.SetData(a, 0);
        alarmSrc.clip = alarmClip;

        // souffle : bruit filtre, inspiration puis expiration sur 3 s
        breathSrc = gameObject.AddComponent<AudioSource>();
        breathSrc.playOnAwake = false;
        breathSrc.loop = true;
        breathSrc.volume = 0f;
        int bn = rate * 3;
        float[] bd = new float[bn];
        float lp = 0f;
        System.Random rnd = new System.Random(7);
        for (int i = 0; i < bn; i++)
        {
            float t = (float)i / rate;
            float env = t < 1.5f ? Mathf.Sin(t / 1.5f * Mathf.PI) * 0.6f : Mathf.Sin((t - 1.5f) / 1.5f * Mathf.PI);
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * (t < 1.5f ? 0.08f : 0.05f);
            bd[i] = lp * env * 1.6f;
        }
        breathClip = AudioClip.Create("Souffle", bn, 1, rate, false);
        breathClip.SetData(bd, 0);
        breathSrc.clip = breathClip;
    }
}
