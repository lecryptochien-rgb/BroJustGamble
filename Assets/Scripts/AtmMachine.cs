using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Distributeur BRO BANK. Regarde-le :
//   CLIC GAUCHE maintenu = deposer ton liquide (de plus en plus vite)
//   CLIC DROIT maintenu  = retirer
// L'argent en banque ne se perd jamais (meme en cas d'arret cardiaque) et reste d'une partie a l'autre.
public class AtmMachine : Interactable
{
    TextMesh screen;
    Transform slot;
    Renderer led;
    Material ledOn, ledOff;
    AudioSource src;
    AudioClip beep, beepLow;
    float holdTime;
    float carry;
    float billTimer;
    float idleBlink;
    int mode;   // 0 rien, 1 depot, -1 retrait

    public override float Reach => 2.2f;

    void Awake()
    {
        BuildModel();
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0.6f;
        beep = Proc.Beep(1400f, 0.05f, 0.35f);
        beepLow = Proc.Beep(700f, 0.08f, 0.35f);
        BoxCollider bc = GetComponent<BoxCollider>();
        if (bc == null) bc = gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.85f, 0f);
        bc.size = new Vector3(0.64f, 1.75f, 0.52f);
    }

    public override string Prompt()
    {
        if (Wallet.Instance == null) return null;
        return "#ATM   CLIC GAUCHE MAINTENU : DEPOSER   •   CLIC DROIT MAINTENU : RETIRER";
    }

    public override void Interact() { }

    void Update()
    {
        Wallet w = Wallet.Instance;
        if (w == null || screen == null) return;
        bool looking = PlayerInteractor.Current == this && GameInput.Active
                       && (Inventory.Instance == null || !Inventory.Instance.HasCigarette);
        int want = 0;
        if (looking)
        {
            if (GameInput.PrimaryHeld) want = 1;
            else if (GameInput.SecondaryHeld) want = -1;
        }
        if (want != mode) { holdTime = 0f; carry = 0f; billTimer = 0f; }
        mode = want;

        if (mode != 0)
        {
            holdTime += Time.deltaTime;
            float rate = Mathf.Min(250f, 2f * Mathf.Pow(2.2f, holdTime));   // de 2 $/s jusqu'a 250 $/s
            carry += rate * Time.deltaTime;
            if (carry >= 0.25f)
            {
                float amount = carry;
                carry = 0f;
                float done = mode > 0 ? w.Deposit(amount) : w.Withdraw(amount);
                if (done > 0f && src != null && Random.value < 0.5f) src.PlayOneShot(beep, 0.5f);
            }
            billTimer -= Time.deltaTime;
            bool hasMoney = mode > 0 ? w.Money > 0.001f : w.Bank > 0.001f;
            if (billTimer <= 0f && hasMoney)
            {
                billTimer = Mathf.Lerp(0.18f, 0.05f, Mathf.Clamp01(holdTime / 3f));
                StartCoroutine(FlyBill(mode > 0));
            }
            if (!hasMoney && holdTime > 0.1f && Mathf.Repeat(holdTime, 0.6f) < Time.deltaTime && src != null) src.PlayOneShot(beepLow, 0.5f);
            screen.text = (mode > 0 ? "DEPOT EN COURS" : "RETRAIT EN COURS") + "\n\nSOLDE  $" + w.Bank.ToString("0.00") + "\nPOCHE  $" + w.Money.ToString("0.00");
            screen.color = mode > 0 ? new Color(0.55f, 1f, 0.5f) : new Color(1f, 0.85f, 0.4f);
            if (led != null) led.sharedMaterial = Mathf.Repeat(Time.time, 0.2f) < 0.1f ? ledOn : ledOff;
        }
        else
        {
            idleBlink += Time.deltaTime;
            screen.color = new Color(0.6f, 0.85f, 1f);
            screen.text = looking
                ? "BRO BANK\n\nSOLDE  $" + w.Bank.ToString("0.00") + "\nPOCHE  $" + w.Money.ToString("0.00") + "\n\nGAUCHE : DEPOT   DROIT : RETRAIT"
                : "BRO BANK\n\nBIENVENUE\n" + (Mathf.Repeat(idleBlink, 1.2f) < 0.8f ? "TOUCHEZ L'ECRAN" : "");
            if (led != null) led.sharedMaterial = Mathf.Repeat(Time.time, 1.5f) < 0.75f ? ledOn : ledOff;
        }
    }

    // Un billet part de la main vers la fente (depot) ou sort de la fente vers la main (retrait)
    IEnumerator FlyBill(bool deposit)
    {
        Camera cam = Camera.main;
        if (cam == null || slot == null) yield break;
        GameObject bill = Proc.Box(null, "Billet", Vector3.zero, new Vector3(0.14f, 0.065f, 0.002f), Proc.Mat(new Color(0.35f, 0.62f, 0.3f), 0.2f));
        Proc.Box(bill.transform, "Motif", new Vector3(0f, 0f, -0.6f), new Vector3(0.35f, 0.6f, 0.4f), Proc.Mat(new Color(0.85f, 0.9f, 0.75f), 0.2f));
        Transform t = bill.transform;
        float k = 0f;
        while (k < 1f)
        {
            k = Mathf.Min(1f, k + Time.deltaTime / 0.28f);
            Vector3 hand = cam.transform.TransformPoint(new Vector3(0.14f + Random.Range(-0.01f, 0.01f), -0.16f, 0.35f));
            Vector3 a = deposit ? hand : slot.position, b = deposit ? slot.position : hand;
            float e = k * k * (3f - 2f * k);
            t.position = Vector3.Lerp(a, b, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.05f;
            t.rotation = Quaternion.LookRotation(transform.forward) * Quaternion.Euler(70f, 0f, Mathf.Sin(k * 8f) * 6f);
            yield return null;
        }
        Destroy(bill);
    }

    void BuildModel()
    {
        if (transform.Find("Modele") != null) return;
        Transform m = new GameObject("Modele").transform;
        m.SetParent(transform, false);
        Material body = Proc.Mat(new Color(0.09f, 0.12f, 0.2f), 0.65f, 0.6f);
        Material panel = Proc.Mat(new Color(0.16f, 0.17f, 0.2f), 0.5f, 0.4f);
        Material black = Proc.Mat(new Color(0.02f, 0.02f, 0.025f), 0.7f, 0.2f);
        Material chrome = Proc.Mat(new Color(0.8f, 0.82f, 0.85f), 0.9f, 1f);
        Material key = Proc.Mat(new Color(0.75f, 0.76f, 0.78f), 0.6f, 0.8f);
        Material blueGlow = Proc.Mat(new Color(0.2f, 0.5f, 1f), 0.5f, 0f, 3f);
        Material screenMat = Proc.Mat(new Color(0.02f, 0.06f, 0.14f), 0.9f, 0f, 1.2f);
        ledOn = Proc.Mat(new Color(0.2f, 1f, 0.3f), 0.5f, 0f, 4f);
        ledOff = Proc.Mat(new Color(0.05f, 0.2f, 0.06f), 0.5f, 0f);

        Proc.Box(m, "Socle", new Vector3(0f, 0.05f, 0f), new Vector3(0.66f, 0.1f, 0.54f), black);
        Proc.Box(m, "Corps", new Vector3(0f, 0.8f, 0f), new Vector3(0.62f, 1.4f, 0.5f), body);
        Proc.Box(m, "Facade", new Vector3(0f, 0.8f, 0.252f), new Vector3(0.54f, 1.32f, 0.006f), panel);
        // ecran
        Proc.Box(m, "Cadre", new Vector3(0f, 1.24f, 0.258f), new Vector3(0.44f, 0.32f, 0.012f), black);
        Proc.Box(m, "Ecran", new Vector3(0f, 1.24f, 0.265f), new Vector3(0.37f, 0.25f, 0.003f), screenMat);
        screen = Proc.Text(m, "TexteEcran", new Vector3(0f, 1.24f, 0.268f), "BRO BANK", 0.0042f, new Color(0.6f, 0.85f, 1f));
        for (int i = 0; i < 4; i++)
        {
            float y = 1.15f + i * 0.06f;
            Proc.Box(m, "BoutonG" + i, new Vector3(-0.245f, y, 0.262f), new Vector3(0.035f, 0.025f, 0.012f), key);
            Proc.Box(m, "BoutonD" + i, new Vector3(0.245f, y, 0.262f), new Vector3(0.035f, 0.025f, 0.012f), key);
        }
        // tablette + clavier incline
        GameObject shelf = Proc.Box(m, "Tablette", new Vector3(0f, 0.99f, 0.32f), new Vector3(0.5f, 0.025f, 0.16f), panel);
        shelf.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        Transform pad = new GameObject("Clavier").transform;
        pad.SetParent(m, false);
        pad.localPosition = new Vector3(-0.06f, 1.005f, 0.33f);
        pad.localRotation = Quaternion.Euler(12f, 0f, 0f);
        Proc.Box(pad, "Fond", Vector3.zero, new Vector3(0.17f, 0.008f, 0.13f), black);
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 3; c++)
                Proc.Box(pad, "Touche", new Vector3(-0.05f + c * 0.05f, 0.008f, -0.045f + r * 0.03f), new Vector3(0.038f, 0.008f, 0.022f), r == 3 && c == 2 ? ledOn : key);
        // lecteur de carte
        Proc.Box(m, "LecteurCarte", new Vector3(0.14f, 1.04f, 0.285f), new Vector3(0.1f, 0.06f, 0.05f), black);
        GameObject l = Proc.Box(m, "Led", new Vector3(0.14f, 1.075f, 0.31f), new Vector3(0.06f, 0.008f, 0.004f), ledOn);
        led = l.GetComponent<Renderer>();
        // fente a billets
        Proc.Box(m, "Distributeur", new Vector3(0f, 0.82f, 0.262f), new Vector3(0.34f, 0.08f, 0.02f), chrome);
        Proc.Box(m, "Fente", new Vector3(0f, 0.82f, 0.273f), new Vector3(0.3f, 0.018f, 0.004f), black);
        GameObject s = new GameObject("FenteBillets");
        s.transform.SetParent(m, false);
        s.transform.localPosition = new Vector3(0f, 0.82f, 0.29f);
        slot = s.transform;
        Proc.Box(m, "Recu", new Vector3(0.16f, 0.72f, 0.258f), new Vector3(0.1f, 0.012f, 0.01f), black);
        // enseigne lumineuse
        Proc.Box(m, "Enseigne", new Vector3(0f, 1.6f, 0.02f), new Vector3(0.62f, 0.2f, 0.46f), body);
        Proc.Box(m, "EnseigneFace", new Vector3(0f, 1.6f, 0.252f), new Vector3(0.58f, 0.16f, 0.004f), blueGlow);
        Proc.Text(m, "Logo", new Vector3(0f, 1.6f, 0.256f), "BRO BANK  ATM", 0.0075f, Color.white);
        Proc.Text(m, "Slogan", new Vector3(0f, 0.6f, 0.256f), "24/7  •  TON ARGENT EN SECURITE", 0.0028f, new Color(0.7f, 0.8f, 1f));
        Proc.Box(m, "LisereG", new Vector3(-0.312f, 0.8f, 0.2f), new Vector3(0.006f, 1.3f, 0.06f), blueGlow);
        Proc.Box(m, "LisereD", new Vector3(0.312f, 0.8f, 0.2f), new Vector3(0.006f, 1.3f, 0.06f), blueGlow);
        GameObject lightGo = new GameObject("Lumiere");
        lightGo.transform.SetParent(m, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.6f, 0.5f);
        Light li = lightGo.AddComponent<Light>();
        li.type = LightType.Point;
        li.color = new Color(0.4f, 0.6f, 1f);
        li.range = 2.2f;
        li.intensity = 1.2f;
    }
}
