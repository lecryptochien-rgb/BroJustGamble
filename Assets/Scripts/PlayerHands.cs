using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Les mains du joueur pour les dechets :
// - F : ramasser un dechet par terre      - CLIC : le lancer      - G : le poser
// - Quand le vendeur te lance un truc : F au bon moment pour l'ATTRAPER, sinon tu le prends dans la tete.
[DefaultExecutionOrder(-50)]
public class PlayerHands : MonoBehaviour
{
    public static PlayerHands Instance { get; private set; }

    public float throwSpeed = 11f;
    public float catchDistance = 2.3f;
    public float hitDistance = 0.45f;

    Camera cam;
    Throwable holding;
    Throwable incoming;
    readonly Vector3 holdPose = new Vector3(0.17f, -0.15f, 0.42f);

    Text catchText;
    Image hitFlash;
    float flashAlpha;
    float shakeTime;
    Vector3 camBase;
    bool shaking;
    AudioSource sfx;
    AudioClip bonkClip, whooshClip, catchClip;

    public bool Holding => holding != null;
    public bool CatchWindow => incoming != null;
    public bool BlocksInteract => Holding || CatchWindow;
    public Transform Grip => holding != null ? holding.transform : null;

    public bool CanPick
    {
        get
        {
            if (holding != null) return false;
            if (ScratchTicket.Instance != null && ScratchTicket.Instance.IsHolding) return false;
            if (Inventory.Instance != null && Inventory.Instance.HasCigarette) return false;
            return true;
        }
    }

    void Awake()
    {
        Instance = this;
        BuildHud();
        BuildAudio();
    }

    // Donne l'objet en main a quelqu'un (consigne, poubelle...) et libere la main
    public Throwable Release()
    {
        Throwable t = holding;
        holding = null;
        return t;
    }

    public string HeldLabel => holding != null ? holding.label : null;

    public void Hold(Throwable t)
    {
        if (t == null || !CanPick || cam == null) return;
        bool fromFloor = t.transform.position.y < cam.transform.position.y - 1f && !t.InFlight;
        if (fromFloor && PlayerBody.Instance != null) PlayerBody.Instance.Gesture("Ramasser", 0.12f);
        t.SetHeld(cam.transform, holdPose);
        t.transform.localRotation = Quaternion.Euler(10f, -20f, 0f);
        holding = t;
        if (Inventory.Instance != null) Inventory.Instance.Message("CLIC : LANCER   •   G : POSER");
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // --- objet en main
        if (holding != null)
        {
            holding.transform.localPosition = Vector3.Lerp(holding.transform.localPosition, holdPose, Time.deltaTime * 10f);
            if (GameInput.TakePrimary()) ThrowHeld(throwSpeed);
            else if (GameInput.TakeDrop()) ThrowHeld(1.2f);
        }

        // --- un objet arrive vers moi ?
        incoming = null;
        float best = float.MaxValue;
        Vector3 head = cam.transform.position;
        foreach (Throwable t in Throwable.All)
        {
            if (t.thrownBy != Throwable.Owner.Clerk || t.held) continue;
            Vector3 toHead = head - t.transform.position;
            float d = toHead.magnitude;
            if (Vector3.Dot(t.Body.linearVelocity, toHead) <= 0f) continue;
            if (d < hitDistance) { GetHit(t); break; }
            if (d < catchDistance && d < best) { best = d; incoming = t; }
        }
        if (incoming != null && holding == null && GameInput.TakeInteract())
        {
            Throwable t = incoming;
            incoming = null;
            Hold(t);
            sfx.PlayOneShot(catchClip, 0.8f);
            if (HeartRate.Instance != null) HeartRate.Instance.Spike(4f);
            if (Inventory.Instance != null) Inventory.Instance.Message("BIEN ATTRAPE !  CLIC POUR LUI RENVOYER");
            if (ClerkAI.Instance != null) ClerkAI.Instance.Say("Quoi ?! Il l'a attrape !");
        }

        catchText.text = incoming != null && holding == null ? "F  ATTRAPER !" : "";
        if (incoming != null) catchText.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * 30f));

        // --- effets du coup
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 1.5f);
        hitFlash.color = new Color(0.8f, 0f, 0f, flashAlpha * 0.45f);
    }

    void LateUpdate()
    {
        if (cam == null) return;
        if (shakeTime > 0f)
        {
            if (!shaking) { camBase = cam.transform.localPosition; shaking = true; }
            shakeTime -= Time.deltaTime;
            cam.transform.localPosition = camBase + Random.insideUnitSphere * 0.03f * Mathf.Clamp01(shakeTime / 0.35f);
        }
        else if (shaking)
        {
            cam.transform.localPosition = camBase;
            shaking = false;
        }
    }

    void ThrowHeld(float speed)
    {
        Throwable t = holding;
        holding = null;
        Vector3 v = cam.transform.forward * speed + cam.transform.up * (speed > 3f ? 1.2f : 0.5f);
        t.transform.position = cam.transform.position + cam.transform.forward * 0.45f - cam.transform.up * 0.05f;
        t.Launch(v, speed > 3f ? Throwable.Owner.Player : Throwable.Owner.None);
        IgnorePlayer(t);
        if (speed > 3f)
        {
            sfx.PlayOneShot(whooshClip, 0.6f);
            if (PlayerBody.Instance != null) PlayerBody.Instance.Gesture("Lancer", 0.4f);
        }
    }

    void IgnorePlayer(Throwable t)
    {
        Collider pc = GetPlayerCollider();
        Collider tc = t.GetComponent<Collider>();
        if (pc != null && tc != null) Physics.IgnoreCollision(pc, tc);
    }

    Collider GetPlayerCollider()
    {
        FirstPersonController p = FindAnyObjectByType<FirstPersonController>();
        return p != null ? p.GetComponent<Collider>() : null;
    }

    void GetHit(Throwable t)
    {
        Vector3 v = t.Body.linearVelocity;
        t.thrownBy = Throwable.Owner.None;
        t.Body.linearVelocity = -v * 0.25f + Vector3.up * 0.8f;
        flashAlpha = 1f;
        shakeTime = 0.35f;
        PlayBonk(t.transform.position, 1f);
        if (HeartRate.Instance != null) HeartRate.Instance.Spike(14f);
        if (Inventory.Instance != null) Inventory.Instance.Message("AIE ! EN PLEINE TETE");
        if (ClerkAI.Instance != null) ClerkAI.Instance.OnHitPlayer();
    }

    public void PlayBonk(Vector3 at, float strength)
    {
        if (sfx != null) sfx.PlayOneShot(bonkClip, 0.3f + 0.6f * strength);
    }

    void BuildHud()
    {
        GameObject hud = new GameObject("HUD_Mains", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 55;
        CanvasScaler s = hud.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;

        GameObject fl = new GameObject("FlashCoup", typeof(RectTransform), typeof(Image));
        fl.transform.SetParent(hud.transform, false);
        RectTransform fr = fl.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        hitFlash = fl.GetComponent<Image>();
        hitFlash.raycastTarget = false;
        hitFlash.color = new Color(0f, 0f, 0f, 0f);

        catchText = HudText.Make(hud.transform, "Attraper", 90, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.2f));
        catchText.text = "";
    }

    void BuildAudio()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        int rate = 44100;
        bonkClip = Clip(rate, 0.25f, (t) => Mathf.Sin(2f * Mathf.PI * (420f - t * 900f) * t) * Mathf.Exp(-t * 22f) * 0.8f + (Random.value * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.5f);
        whooshClip = Clip(rate, 0.3f, (t) => (Random.value * 2f - 1f) * Mathf.Sin(t / 0.3f * Mathf.PI) * 0.35f);
        catchClip = Clip(rate, 0.12f, (t) => (Random.value * 2f - 1f) * Mathf.Exp(-t * 50f) * 0.7f);
    }

    static AudioClip Clip(int rate, float dur, System.Func<float, float> f)
    {
        int n = Mathf.CeilToInt(rate * dur);
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = f((float)i / rate);
        AudioClip c = AudioClip.Create("Son", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }
}
