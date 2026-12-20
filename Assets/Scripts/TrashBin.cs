using System.Collections;
using UnityEngine;

// Poubelle : F pour y jeter ce que tu tiens, ou lance-le dedans (PANIER !).
// Compte pour le boulot de menage.
public class TrashBin : Interactable
{
    Transform mouth;
    AudioSource src;
    AudioClip thud;

    public override bool UsableWhileHolding => true;
    public override float Reach => 2.4f;

    void Awake()
    {
        BuildModel();
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0.6f;
        int rate = 44100, n = rate / 4;
        float[] d = new float[n];
        for (int i = 0; i < n; i++) { float t = (float)i / rate; d[i] = (Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.7f + (Random.value * 2f - 1f) * 0.3f) * Mathf.Exp(-t * 18f); }
        thud = AudioClip.Create("Poubelle", n, 1, rate, false);
        thud.SetData(d, 0);
    }

    public override string Prompt()
    {
        PlayerHands h = PlayerHands.Instance;
        if (h == null || !h.Holding) return null;
        if (h.HeldLabel == "LE CARTON") return "C'EST PAS UN DECHET, C'EST UN CARTON A RANGER !";
        return "JETER " + h.HeldLabel + (RecycleMachine.ValueOf(h.HeldLabel) > 0f ? "   (ou rapporte-la a la consigne)" : "");
    }

    public override void Interact()
    {
        PlayerHands h = PlayerHands.Instance;
        if (h == null || !h.Holding || h.HeldLabel == "LE CARTON") return;
        StartCoroutine(Swallow(h.Release(), false));
    }

    public void Accept(Collider c)
    {
        Throwable t = c.GetComponentInParent<Throwable>();
        if (t == null || t.held || t.label == "LE CARTON") return;
        StartCoroutine(Swallow(t, true));
    }

    IEnumerator Swallow(Throwable t, bool thrown)
    {
        if (t == null) yield break;
        t.held = true;
        t.Body.isKinematic = true;
        t.Body.detectCollisions = false;
        t.transform.SetParent(null, true);
        Vector3 a = t.transform.position, b = mouth.position;
        float k = 0f;
        while (k < 1f)
        {
            k = Mathf.Min(1f, k + Time.deltaTime / 0.25f);
            t.transform.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.1f;
            yield return null;
        }
        Destroy(t.gameObject);
        src.PlayOneShot(thud, 0.7f);
        if (thrown && Inventory.Instance != null) Inventory.Instance.Message("PANIER !");
        if (JobManager.Instance != null) JobManager.Instance.OnTrashed();
    }

    void BuildModel()
    {
        if (transform.Find("Modele") != null) return;
        Transform m = new GameObject("Modele").transform;
        m.SetParent(transform, false);
        Material grey = Proc.Mat(new Color(0.25f, 0.27f, 0.3f), 0.6f, 0.7f);
        Material dark = Proc.Mat(new Color(0.03f, 0.03f, 0.03f), 0.3f, 0f);
        Material yellow = Proc.Mat(new Color(1f, 0.8f, 0.1f), 0.5f, 0f, 0.6f);
        Proc.Cyl(m, "Cuve", new Vector3(0f, 0.42f, 0f), new Vector3(0.46f, 0.42f, 0.46f), grey, Quaternion.identity);
        Proc.Cyl(m, "Rebord", new Vector3(0f, 0.85f, 0f), new Vector3(0.5f, 0.02f, 0.5f), grey, Quaternion.identity);
        Proc.Cyl(m, "Sac", new Vector3(0f, 0.86f, 0f), new Vector3(0.42f, 0.005f, 0.42f), dark, Quaternion.identity);
        Proc.Box(m, "Bande", new Vector3(0f, 0.6f, 0.232f), new Vector3(0.2f, 0.08f, 0.004f), yellow);
        Proc.Text(m, "Texte", new Vector3(0f, 0.6f, 0.236f), "DECHETS", 0.0035f, Color.black);
        GameObject mo = new GameObject("Bouche");
        mo.transform.SetParent(m, false);
        mo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        mouth = mo.transform;

        CapsuleCollider cc = gameObject.AddComponent<CapsuleCollider>();
        cc.center = new Vector3(0f, 0.43f, 0f);
        cc.height = 0.86f;
        cc.radius = 0.25f;
        GameObject trig = new GameObject("ZoneOuverture");
        trig.transform.SetParent(transform, false);
        trig.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        BoxCollider tc = trig.AddComponent<BoxCollider>();
        tc.isTrigger = true;
        tc.size = new Vector3(0.42f, 0.2f, 0.42f);
        trig.AddComponent<TriggerRelay>().target = this;
    }
}
