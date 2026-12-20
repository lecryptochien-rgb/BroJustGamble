using UnityEngine;
using UnityEngine.InputSystem;

// Vider la caisse en douce : quand le vendeur est parti (reassort, dechets...), passe derriere le comptoir
// et MAINTIENS F sur la caisse. S'il te voit derriere son comptoir avec l'argent : il reprend tout,
// te colle une amende et refuse de te servir (tickets, tabac, boulots) pendant un moment.
public class RegisterRob : Interactable
{
    public static RegisterRob Instance { get; private set; }

    public float holdSeconds = 2.5f;
    public Vector2 cashRange = new Vector2(80f, 220f);
    public float refillSeconds = 240f;
    public float hotSeconds = 25f;      // pendant ce temps, s'il te voit derriere le comptoir, il comprend
    public float fine = 30f;

    float cash;
    float progress;
    float refillTimer;
    float stolen;
    float hotTimer;
    bool reported;
    AudioSource src;
    AudioClip rustle, alarm;

    public override float Reach => 1.6f;

    void Awake()
    {
        Instance = this;
        cash = Random.Range(cashRange.x, cashRange.y);
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        int rate = 44100, n = rate / 5;
        float[] d = new float[n];
        for (int i = 0; i < n; i++) { float t = (float)i / rate; d[i] = (Random.value * 2f - 1f) * 0.25f * Mathf.Sin(t / 0.2f * Mathf.PI); }
        rustle = AudioClip.Create("Billets", n, 1, rate, false);
        rustle.SetData(d, 0);
        alarm = Proc.Beep(950f, 0.35f, 0.5f);
    }

    public static bool PlayerBehindCounter(Vector3 p)
    {
        return StoreLayout.In(StoreLayout.BehindCounter, p);
    }

    bool ClerkAway => ClerkAI.Instance == null || !ClerkAI.Instance.Watching;

    FirstPersonController player;
    FirstPersonController Player => player != null ? player : (player = FindAnyObjectByType<FirstPersonController>());

    public override string Prompt()
    {
        FirstPersonController p = Player;
        if (p == null || !PlayerBehindCounter(p.transform.position)) return null;
        if (!ClerkAway) return "LE VENDEUR TE REGARDE...";
        if (cash < 1f) return "LA CAISSE EST VIDE";
        if (progress > 0f) return "#VOL EN COURS...  " + Mathf.RoundToInt(progress / holdSeconds * 100f) + " %";
        return "#MAINTIENS F : VIDER LA CAISSE  (~" + Mathf.Round(cash / 10f) * 10f + " $)   RISQUE !";
    }

    public override void Interact() { }

    void Update()
    {
        refillTimer += Time.deltaTime;
        if (refillTimer > refillSeconds) { refillTimer = 0f; cash = Random.Range(cashRange.x, cashRange.y); }
        if (hotTimer > 0f) hotTimer -= Time.deltaTime;

        bool holding = PlayerInteractor.Current == this && GameInput.InteractHeld && ClerkAway && cash >= 1f;
        if (holding)
        {
            if (progress <= 0f && src != null) src.PlayOneShot(rustle, 0.6f);
            progress += Time.deltaTime;
            if (Mathf.Repeat(progress, 0.5f) < Time.deltaTime && src != null) src.PlayOneShot(rustle, 0.5f);
            if (HeartRate.Instance != null) HeartRate.Instance.AddEffect(6f, Time.deltaTime);
            if (progress >= holdSeconds)
            {
                float got = Mathf.Round(cash);
                cash = 0f;
                progress = 0f;
                stolen += got;
                hotTimer = hotSeconds;
                reported = false;
                if (Wallet.Instance != null) Wallet.Instance.Add(got);
                if (Inventory.Instance != null) Inventory.Instance.Message("+" + got + " $  -  FILE AVANT QU'IL REVIENNE !");
                if (HeartRate.Instance != null) HeartRate.Instance.Spike(18f);
            }
        }
        else progress = Mathf.Max(0f, progress - Time.deltaTime * 2f);

        // le vendeur te surprend ?
        ClerkAI clerk = ClerkAI.Instance;
        FirstPersonController p = Player;
        if (clerk != null && p != null && clerk.Watching && PlayerBehindCounter(p.transform.position)
            && Vector3.Distance(clerk.transform.position, p.transform.position) < 8f)
        {
            if (hotTimer > 0f || progress > 0.2f) Caught(clerk, p);
            else clerk.ShooFromCounter();
        }

        // il s'en rend compte plus tard
        if (!reported && hotTimer <= 0f && stolen > 0f && clerk != null && clerk.AtRegister)
        {
            reported = true;
            stolen = 0f;
            clerk.Say("Hein ?! Qui a vide ma caisse ?!", 3.5f);
        }
    }

    void Caught(ClerkAI clerk, FirstPersonController p)
    {
        float take = stolen + fine;
        if (Wallet.Instance != null) Wallet.Instance.Pay(Mathf.Min(take, Wallet.Instance.Money));
        stolen = 0f;
        hotTimer = 0f;
        progress = 0f;
        reported = true;
        if (src != null) src.PlayOneShot(alarm, 0.8f);
        clerk.CatchThief();
        if (HeartRate.Instance != null) HeartRate.Instance.Spike(25f);
        if (Inventory.Instance != null) Inventory.Instance.Message("PRIS LA MAIN DANS LE SAC !  -" + take.ToString("0") + " $");
        CharacterController cc = p.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        p.transform.position = new Vector3(StoreLayout.CounterFront.x, p.transform.position.y, StoreLayout.CounterFront.z);
        if (cc != null) cc.enabled = true;
    }
}
