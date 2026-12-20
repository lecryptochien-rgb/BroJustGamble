using System.Collections;
using UnityEngine;

// Machine a consigne : rapporte tes canettes (0.25 $) et bouteilles (0.10 $) vides.
// Tu peux aussi les lancer dans la trappe.
public class RecycleMachine : Interactable
{
    public const float CanValue = 0.25f, BottleValue = 0.10f;
    TextMesh screen;
    Transform hatch;
    AudioSource src;
    AudioClip ding, crush;
    int total;

    public override bool UsableWhileHolding => true;
    public override float Reach => 2.4f;

    public static float ValueOf(string label)
    {
        if (string.IsNullOrEmpty(label)) return 0f;
        if (label.Contains("CANETTE")) return CanValue;
        if (label.Contains("BOUTEILLE")) return BottleValue;
        return 0f;
    }

    void Awake()
    {
        BuildModel();
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0.6f;
        ding = Proc.Beep(1800f, 0.12f, 0.35f);
        int rate = 44100, n = rate / 3;
        float[] d = new float[n];
        for (int i = 0; i < n; i++) { float t = (float)i / rate; d[i] = (Random.value * 2f - 1f) * Mathf.Exp(-t * 9f) * (Random.value < 0.3f ? 0.9f : 0.3f); }
        crush = AudioClip.Create("Ecrase", n, 1, rate, false);
        crush.SetData(d, 0);
    }

    public override string Prompt()
    {
        PlayerHands h = PlayerHands.Instance;
        string held = h != null ? h.HeldLabel : null;
        float v = ValueOf(held);
        if (v > 0f) return "RECYCLER " + held + "  (+" + v.ToString("0.00") + " $)";
        if (held != null) return "LA MACHINE PREND SEULEMENT LES CANETTES ET BOUTEILLES";
        return "CONSIGNE : RAMENE LES CANETTES (0.25 $) ET BOUTEILLES (0.10 $) VIDES";
    }

    public override void Interact()
    {
        PlayerHands h = PlayerHands.Instance;
        if (h == null || ValueOf(h.HeldLabel) <= 0f) return;
        Throwable t = h.Release();
        StartCoroutine(Swallow(t));
    }

    public void Accept(Collider c)
    {
        Throwable t = c.GetComponentInParent<Throwable>();
        if (t == null || t.held || ValueOf(t.label) <= 0f) return;
        StartCoroutine(Swallow(t));
    }

    IEnumerator Swallow(Throwable t)
    {
        if (t == null) yield break;
        float v = ValueOf(t.label);
        t.held = true;
        t.Body.isKinematic = true;
        t.Body.detectCollisions = false;
        t.transform.SetParent(null, true);
        Vector3 a = t.transform.position, b = hatch.position;
        float k = 0f;
        while (k < 1f)
        {
            k = Mathf.Min(1f, k + Time.deltaTime / 0.3f);
            t.transform.position = Vector3.Lerp(a, b, k * k);
            t.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, k);
            yield return null;
        }
        Destroy(t.gameObject);
        src.PlayOneShot(crush, 0.6f);
        yield return new WaitForSeconds(0.25f);
        src.PlayOneShot(ding, 0.6f);
        total++;
        if (Wallet.Instance != null) Wallet.Instance.Add(v);
        if (screen != null) screen.text = "MERCI !\n+" + v.ToString("0.00") + " $\n\n" + total + " RECYCLES";
    }

    void BuildModel()
    {
        if (transform.Find("Modele") != null) return;
        Transform m = new GameObject("Modele").transform;
        m.SetParent(transform, false);
        Material green = Proc.Mat(new Color(0.1f, 0.45f, 0.22f), 0.55f, 0.3f);
        Material white = Proc.Mat(new Color(0.92f, 0.93f, 0.9f), 0.5f, 0.1f);
        Material black = Proc.Mat(new Color(0.02f, 0.02f, 0.02f), 0.6f, 0.1f);
        Material glow = Proc.Mat(new Color(0.3f, 1f, 0.45f), 0.5f, 0f, 2.5f);
        Material scr = Proc.Mat(new Color(0.02f, 0.08f, 0.04f), 0.9f, 0f, 1f);

        Proc.Box(m, "Corps", new Vector3(0f, 0.85f, 0f), new Vector3(0.7f, 1.7f, 0.55f), green);
        Proc.Box(m, "Facade", new Vector3(0f, 0.85f, 0.278f), new Vector3(0.62f, 1.6f, 0.006f), white);
        Proc.Box(m, "Bandeau", new Vector3(0f, 1.58f, 0.283f), new Vector3(0.62f, 0.14f, 0.004f), glow);
        Proc.Text(m, "Titre", new Vector3(0f, 1.58f, 0.287f), "CONSIGNE", 0.008f, new Color(0.02f, 0.2f, 0.06f));
        Proc.Box(m, "CadreEcran", new Vector3(0f, 1.3f, 0.283f), new Vector3(0.36f, 0.24f, 0.01f), black);
        Proc.Box(m, "Ecran", new Vector3(0f, 1.3f, 0.29f), new Vector3(0.31f, 0.19f, 0.003f), scr);
        screen = Proc.Text(m, "TexteEcran", new Vector3(0f, 1.3f, 0.293f), "CANETTE  0.25 $\nBOUTEILLE  0.10 $", 0.0036f, new Color(0.5f, 1f, 0.6f));
        // trappe ronde
        Proc.Cyl(m, "Bague", new Vector3(0f, 0.95f, 0.285f), new Vector3(0.2f, 0.01f, 0.2f), Proc.Mat(new Color(0.8f, 0.8f, 0.82f), 0.9f, 1f), Quaternion.Euler(90f, 0f, 0f));
        Proc.Cyl(m, "Trou", new Vector3(0f, 0.95f, 0.29f), new Vector3(0.16f, 0.006f, 0.16f), black, Quaternion.Euler(90f, 0f, 0f));
        GameObject h = new GameObject("Trappe");
        h.transform.SetParent(m, false);
        h.transform.localPosition = new Vector3(0f, 0.95f, 0.1f);
        hatch = h.transform;
        Proc.Text(m, "Fleche", new Vector3(0f, 0.78f, 0.287f), "^ INSERE ICI ^", 0.0035f, new Color(0.1f, 0.35f, 0.15f));
        Proc.Box(m, "Bac", new Vector3(0f, 0.35f, 0.282f), new Vector3(0.5f, 0.4f, 0.006f), Proc.Mat(new Color(0.85f, 0.86f, 0.84f), 0.4f, 0.2f));
        Proc.Text(m, "Recycle", new Vector3(0f, 0.38f, 0.287f), "RECYCLE\n& GAGNE", 0.006f, new Color(0.1f, 0.45f, 0.22f));

        BoxCollider bc = gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.85f, 0f);
        bc.size = new Vector3(0.7f, 1.7f, 0.55f);
        // trappe : on peut y lancer les canettes
        GameObject trig = new GameObject("ZoneTrappe");
        trig.transform.SetParent(transform, false);
        trig.transform.localPosition = new Vector3(0f, 0.95f, 0.34f);
        BoxCollider tc = trig.AddComponent<BoxCollider>();
        tc.isTrigger = true;
        tc.size = new Vector3(0.24f, 0.24f, 0.14f);
        trig.AddComponent<TriggerRelay>().target = this;
    }
}

// Transmet le OnTriggerEnter d'un enfant a son parent
public class TriggerRelay : MonoBehaviour
{
    public MonoBehaviour target;
    void OnTriggerEnter(Collider c)
    {
        if (target is RecycleMachine r) r.Accept(c);
        else if (target is TrashBin b) b.Accept(c);
    }
}
