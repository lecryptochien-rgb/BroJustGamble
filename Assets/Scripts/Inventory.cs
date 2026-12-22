using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Sac a dos (4 places) : on prend des articles en rayon, on les paie a la caisse, puis touches 1-4 pour les utiliser.
// Boissons energisantes : coeur + chance. Jus, eau, glace : calment. Cigarettes : on fume bouffee par bouffee (clic maintenu).
public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    public int capacity = 4;
    public Texture2D cansTex, bottlesTex, productsTex, cigsTex, bagsTex, candyTex, boxesTex;

    public class Slot
    {
        public int item;
        public bool paid;
        public int cigsLeft;
        public int brand;
    }

    readonly List<Slot> slots = new List<Slot>();
    public IReadOnlyList<Slot> Slots => slots;

    Camera cam;
    bool busy;
    readonly Vector3 handPose = new Vector3(0.12f, -0.13f, 0.3f);
    readonly Vector3 mouthPose = new Vector3(0.0f, -0.06f, 0.14f);

    // cigarette en cours
    GameObject cig;
    Transform cigPaper;
    Renderer ember;
    Material emberMat;
    int puffsLeft;
    bool puffing;
    ParticleSystem smoke;

    readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    readonly Queue<GameObject> litter = new Queue<GameObject>();

    Text messageText, hintText;
    int active = -1;                 // l'article tenu en main (comme dans KEEP GAMBLING)
    GameObject activeVisual;
    int activeVisualFor = -2;
    public int ActiveIndex => active;
    float messageTimer;
    AudioSource sfx;
    AudioClip gulpClip, flickClip, crunchClip, clickClip, fizzClip;
    ParticleSystem splash;

    void Awake()
    {
        Instance = this;
        BuildHud();
        BuildAudio();
        BuildSmoke();
        BuildSplash();
    }

    Transform heldNow;
    // Point ou la main droite tient l'objet en cours (pour le personnage Mixamo)
    public Transform Grip => cig != null ? cig.transform : heldNow != null ? heldNow
        : (activeVisual != null && activeVisual.activeSelf ? activeVisual.transform : (PlayerHands.Instance != null ? PlayerHands.Instance.Grip : null));
    public bool HasActiveItem => active >= 0 && active < slots.Count;
    public string ActiveName
    {
        get
        {
            if (!HasActiveItem) return null;
            Slot s = slots[active];
            ItemDef d = ItemCatalog.Items[s.item];
            return d.kind == ItemKind.CigarettePack ? ItemCatalog.CigBrands[s.brand] + " (" + s.cigsLeft + ")" : d.name;
        }
    }

    public bool IsFull => slots.Count >= capacity;
    public bool HasCigarette => cig != null;

    public float UnpaidTotal
    {
        get
        {
            float t = 0f;
            foreach (Slot s in slots) if (!s.paid) t += ItemCatalog.Items[s.item].price;
            return t;
        }
    }

    public int UnpaidCount
    {
        get
        {
            int n = 0;
            foreach (Slot s in slots) if (!s.paid) n++;
            return n;
        }
    }

    public bool Add(int item, bool paid, int brand = 0)
    {
        if (IsFull) { Message("MAINS PLEINES (4 OBJETS MAX) - UTILISE OU LACHE QUELQUE CHOSE"); return false; }
        Slot s = new Slot { item = item, paid = paid, brand = brand };
        if (ItemCatalog.Items[item].kind == ItemKind.CigarettePack) s.cigsLeft = ItemCatalog.CigarettesPerPack;
        slots.Add(s);
        active = slots.Count - 1;     // le nouvel objet arrive dans la main
        RefreshHud();
        return true;
    }

    public bool PayAll()
    {
        float total = UnpaidTotal;
        if (total <= 0f) return false;
        if (Wallet.Instance == null || !Wallet.Instance.Pay(total)) { Message("PAS ASSEZ D'ARGENT"); return false; }
        foreach (Slot s in slots) s.paid = true;
        Message("PAYE : " + total.ToString("0.00") + " $");
        RefreshHud();
        return true;
    }

    public void OnCardiacArrest()
    {
        slots.RemoveAll(s => !s.paid);
        DropCigarette();
        RefreshHud();
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f) messageText.text = "";
        }
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool ticketBusy = ScratchTicket.Instance != null && ScratchTicket.Instance.IsHolding;

        bool handsBusy = PlayerHands.Instance != null && PlayerHands.Instance.Holding;
        if (slots.Count > 0)
        {
            if (GameInput.SlotDown >= 0 && GameInput.SlotDown < slots.Count) active = GameInput.SlotDown;
            if (GameInput.Cycle != 0 && !busy) active = ((active < 0 ? 0 : active) + GameInput.Cycle + slots.Count) % slots.Count;
            if (active >= slots.Count) active = slots.Count - 1;
            if (active < 0) active = 0;
        }
        else active = -1;

        // utiliser / lacher l'objet tenu
        if (!busy && cig == null && !ticketBusy && !handsBusy && HasActiveItem)
        {
            if (GameInput.TakeSecondary()) Use(active);
            else if (GameInput.TakeDrop()) DropActive();
        }
        UpdateActiveVisual(ticketBusy || handsBusy || busy || cig != null || FirstPersonArms.ThirdPerson);
        UpdateHints(ticketBusy, handsBusy);

        if (cig != null)
        {
            if (!puffing)
            {
                cig.transform.localPosition = Vector3.Lerp(cig.transform.localPosition, handPose + new Vector3(0.02f, 0.01f, 0f), Time.deltaTime * 8f);
                cig.transform.localRotation = Quaternion.Slerp(cig.transform.localRotation, Quaternion.Euler(10f, -70f, 15f), Time.deltaTime * 8f);
            }
            if (smoke != null && Random.value < Time.deltaTime * 6f) EmitSmoke(ember.transform.position, Vector3.up * 0.08f, 0.012f, 1);
            if (!ticketBusy && !puffing && GameInput.TakeSecondary()) StartCoroutine(Puff());
            if (!ticketBusy && !puffing && GameInput.TakeDrop()) DropCigarette();
        }
    }

    void Use(int index)
    {
        if (index >= slots.Count) return;
        Slot s = slots[index];
        ItemDef d = ItemCatalog.Items[s.item];
        if (ScratchTicket.Instance != null && ScratchTicket.Instance.IsHolding) { Message("RANGE TON TICKET D'ABORD (SCANNE-LE OU G)"); return; }
        if (PlayerHands.Instance != null && PlayerHands.Instance.Holding) { Message("TU AS DEJA QUELQUE CHOSE EN MAIN (G POUR POSER)"); return; }
        if (cam == null) return;

        if (d.kind == ItemKind.CigarettePack)
        {
            if (cig != null) { Message("TU FUMES DEJA"); return; }
            s.cigsLeft--;
            if (s.cigsLeft <= 0) RemoveSlot(index);
            RefreshHud();
            StartCoroutine(LightCigarette(s.brand));
            return;
        }
        if (d.kind == ItemKind.Misc)
        {
            // pas a manger : on le sort du sac et on l'a en main, pret a etre lance
            if (PlayerHands.Instance == null || !PlayerHands.Instance.CanPick) { Message("TES MAINS SONT OCCUPEES"); return; }
            RemoveSlot(index);
            RefreshHud();
            GameObject box = BuildHeld(d);
            Throwable th = Throwable.Make(box, d.name);
            PlayerHands.Instance.Hold(th);
            return;
        }
        if (cig != null) DropCigarette();
        RemoveSlot(index);
        RefreshHud();
        StartCoroutine(Consume(d));
    }

    // ================= Boire / manger =================

    IEnumerator Consume(ItemDef d)
    {
        busy = true;
        GameObject go = BuildHeld(d);
        Transform t = go.transform;
        heldNow = t;
        t.SetParent(cam.transform, false);
        Vector3 start = handPose + new Vector3(0f, -0.03f, 0f);   // il etait deja dans la main
        Quaternion handRot = Quaternion.Euler(0f, -15f, 5f);
        yield return Move(t, start, handPose, handRot, handRot, 0.3f);
        CanModel can = go.GetComponent<CanModel>();
        if (can != null) yield return OpenCan(t, can, ref_handRot: handRot);
        bool drink = d.kind == ItemKind.Can || d.kind == ItemKind.Bottle;
        Quaternion mouthRot = drink ? Quaternion.Euler(-65f, 0f, 0f) : Quaternion.Euler(-20f, 0f, 0f);
        yield return Move(t, handPose, mouthPose, handRot, mouthRot, 0.45f);
        if (HeartRate.Instance != null) { HeartRate.Instance.AddEffect(d.bpmPerSecond, d.duration); if (d.bpmPerSecond < 0f) HeartRate.Instance.CalmDanger(4f); }
        Message(d.name + " : " + d.effectText);
        for (int i = 0; i < 3; i++)
        {
            sfx.PlayOneShot(drink ? gulpClip : crunchClip, 0.7f);
            t.localPosition = mouthPose + new Vector3(0f, Mathf.Sin(i) * 0.004f, 0f);
            yield return new WaitForSeconds(0.45f);
        }
        yield return Move(t, mouthPose, handPose, mouthRot, handRot, 0.35f);
        // on jette l'emballage vide
        heldNow = null;
        t.SetParent(null, true);
        AddLitter(go, d.kind == ItemKind.Can ? "LA CANETTE VIDE" : d.kind == ItemKind.Bottle ? "LA BOUTEILLE VIDE" : d.kind == ItemKind.Snack ? "LE PAQUET VIDE" : d.kind == ItemKind.Candy ? "L'EMBALLAGE" : "LE BATON DE GLACE");
        Rigidbody rb = go.GetComponent<Rigidbody>();
        rb.linearVelocity = cam.transform.forward * 1.2f + Vector3.up * 0.8f + cam.transform.right * 0.6f;
        rb.angularVelocity = Random.insideUnitSphere * 8f;
        busy = false;
    }

    // On amene la canette devant soi, le doigt souleve la languette : clic, pschhht, ca gicle.
    IEnumerator OpenCan(Transform t, CanModel can, Quaternion ref_handRot)
    {
        Vector3 showPos = new Vector3(0.035f, -0.075f, 0.24f);
        Quaternion showRot = Quaternion.Euler(-38f, 8f, 0f);     // couvercle visible
        yield return Move(t, handPose, showPos, ref_handRot, showRot, 0.35f);
        yield return new WaitForSeconds(0.12f);

        // le doigt souleve l'anneau
        float k = 0f;
        while (k < 1f)
        {
            k = Mathf.Min(1f, k + Time.deltaTime / 0.18f);
            can.tab.localRotation = Quaternion.Euler(-Mathf.Lerp(0f, 12f, k), 0f, 0f);
            yield return null;
        }
        sfx.PlayOneShot(clickClip, 0.9f);
        sfx.PlayOneShot(fizzClip, 0.75f);
        k = 0f;
        float spray = 0f;
        while (k < 1f)
        {
            k = Mathf.Min(1f, k + Time.deltaTime / 0.22f);
            float e = 1f - (1f - k) * (1f - k);
            can.tab.localRotation = Quaternion.Euler(-Mathf.Lerp(12f, 80f, e), 0f, 0f);
            can.hole.localScale = new Vector3(0.012f, 0.0085f, 1f) * Mathf.Clamp01(k * 1.6f);
            t.localPosition = showPos + Random.insideUnitSphere * 0.0025f * (1f - k);   // petit sursaut
            spray += Time.deltaTime * 140f;
            int nDrops = (int)spray;
            spray -= nDrops;
            Splash(can.mouth, nDrops);
            yield return null;
        }
        // la mousse continue un peu
        for (int i = 0; i < 10; i++) { Splash(can.mouth, 2); yield return new WaitForSeconds(0.03f); }
        // on rabat la languette
        k = 0f;
        while (k < 1f)
        {
            k = Mathf.Min(1f, k + Time.deltaTime / 0.2f);
            can.tab.localRotation = Quaternion.Euler(-Mathf.Lerp(80f, 18f, k), 0f, 0f);
            yield return null;
        }
        yield return Move(t, showPos, handPose, showRot, ref_handRot, 0.25f);
    }

    void Splash(Transform from, int count)
    {
        if (splash == null || count <= 0) return;
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams();
        Vector3 up = from.up;
        for (int i = 0; i < count; i++)
        {
            bool mist = Random.value < 0.35f;
            p.position = from.position + Random.insideUnitSphere * 0.003f;
            p.velocity = (up * Random.Range(0.35f, 1.1f) + Random.insideUnitSphere * 0.35f) * (mist ? 0.4f : 1f);
            p.startSize = mist ? Random.Range(0.006f, 0.012f) : Random.Range(0.0015f, 0.0035f);
            p.startLifetime = mist ? Random.Range(0.25f, 0.5f) : Random.Range(0.35f, 0.7f);
            p.startColor = mist ? new Color(1f, 1f, 0.95f, 0.35f) : new Color(1f, 0.95f, 0.6f, 0.9f);
            splash.Emit(p, 1);
        }
    }

    void BuildSplash()
    {
        GameObject go = new GameObject("Eclaboussures");
        go.transform.SetParent(transform, false);
        splash = go.AddComponent<ParticleSystem>();
        splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = splash.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.9f;
        main.maxParticles = 400;
        ParticleSystem.EmissionModule em = splash.emission;
        em.enabled = false;
        ParticleSystem.ShapeModule sh = splash.shape;
        sh.enabled = false;
        ParticleSystem.ColorOverLifetimeModule col = splash.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        if (smoke != null) r.sharedMaterial = smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial;
    }

    IEnumerator Move(Transform t, Vector3 a, Vector3 b, Quaternion ra, Quaternion rb, float dur)
    {
        float k = 0f;
        while (k < 1f)
        {
            k = Mathf.Min(1f, k + Time.deltaTime / dur);
            float e = k * k * (3f - 2f * k);
            t.localPosition = Vector3.Lerp(a, b, e);
            t.localRotation = Quaternion.Slerp(ra, rb, e);
            yield return null;
        }
    }

    GameObject BuildHeld(ItemDef d)
    {
        // le vrai modele du rayon si on l'a (sachet, barre, bouteille, boite) -> meme forme, meme aspect
        int idx = System.Array.IndexOf(ItemCatalog.Items, d);
        bool useShelfModel = d.kind == ItemKind.Bottle || d.kind == ItemKind.Snack || d.kind == ItemKind.Candy || d.kind == ItemKind.Misc;
        if (useShelfModel && ItemVisuals.Instance != null && ItemVisuals.Instance.Has(idx))
        {
            GameObject real = ItemVisuals.Instance.Build(idx);
            Bounds mb = ItemVisuals.Instance.meshes[idx].bounds;
            BoxCollider rbc = real.AddComponent<BoxCollider>();
            rbc.size = mb.size;
            FirstPersonController fp = FindAnyObjectByType<FirstPersonController>();
            if (fp != null && fp.GetComponent<Collider>() != null) Physics.IgnoreCollision(rbc, fp.GetComponent<Collider>());
            return real;
        }
        Material m = AtlasMat(d.atlas, d.cell);
        GameObject root = new GameObject("Article_" + d.name);
        switch (d.kind)
        {
            case ItemKind.Can:
            {
                Destroy(root);
                CanModel cm = CanModel.Build(CanLabelMat(), Plain("AluCanette", new Color(0.82f, 0.83f, 0.86f), 0.85f, 1f), Plain("NoirCanette", new Color(0.03f, 0.03f, 0.03f), 0.3f), ItemCatalog.CellRect(d.atlas, d.cell));
                root = cm.gameObject;
                root.name = "Article_" + d.name;
                break;
            }
            case ItemKind.Bottle:
                Part(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.065f, 0.075f, 0.065f), m);
                Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.028f, 0.03f, 0.028f), m);
                break;
            case ItemKind.Snack:
                Part(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.12f, 0.17f, 0.035f), m).localRotation = Quaternion.Euler(0f, 180f, 0f);
                break;
            case ItemKind.Candy:
                Part(root.transform, PrimitiveType.Cube, Vector3.zero, d.atlas == 5 ? new Vector3(0.03f, 0.12f, 0.014f) : new Vector3(0.07f, 0.1f, 0.03f), m).localRotation = Quaternion.Euler(0f, 180f, d.atlas == 5 ? 90f : 0f);
                break;
            case ItemKind.Misc:
                Part(root.transform, PrimitiveType.Cube, Vector3.zero, d.cell == 7 ? new Vector3(0.2f, 0.24f, 0.1f) : new Vector3(0.16f, 0.24f, 0.06f), m).localRotation = Quaternion.Euler(0f, 180f, 0f);
                break;
            default:
                Part(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.05f, 0.08f, 0.02f), m);
                Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0.008f, 0.05f, 0.004f), Plain("Baton", new Color(0.85f, 0.7f, 0.45f), 0.2f));
                break;
        }
        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.size = d.kind == ItemKind.Snack ? new Vector3(0.12f, 0.17f, 0.035f) : d.kind == ItemKind.Candy ? new Vector3(0.07f, 0.11f, 0.03f) : d.kind == ItemKind.Misc ? new Vector3(0.18f, 0.24f, 0.08f) : d.kind == ItemKind.IceCream ? new Vector3(0.05f, 0.13f, 0.02f) : d.kind == ItemKind.Can ? new Vector3(0.066f, 0.118f, 0.066f) : new Vector3(0.066f, 0.15f, 0.066f);
        bc.enabled = true;
        FirstPersonController p = FindAnyObjectByType<FirstPersonController>();
        if (p != null && p.GetComponent<Collider>() != null) Physics.IgnoreCollision(bc, p.GetComponent<Collider>());
        return root;
    }

    // Article de facade (sans collision, pour ne pas gener le viseur)
    public GameObject BuildDisplayItem(int item)
    {
        GameObject go = BuildHeld(ItemCatalog.Items[item]);
        foreach (Collider c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        return go;
    }

    public void SetLastCigs(int n)
    {
        if (slots.Count > 0 && n > 0) slots[slots.Count - 1].cigsLeft = n;
    }

    public void PlayPickSound()
    {
        if (sfx != null) sfx.PlayOneShot(crunchClip, 0.35f);
    }

    // Un dechet par terre (pour le boulot de menage)
    public GameObject SpawnLitter(Vector3 pos)
    {
        int[] pool = { 0, 1, 2, 3, 13, 14, 9, 10, 11 };
        ItemDef d = ItemCatalog.Items[pool[Random.Range(0, pool.Length)]];
        GameObject go = BuildHeld(d);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
        AddLitter(go, d.kind == ItemKind.Can ? "LA CANETTE VIDE" : d.kind == ItemKind.Snack ? "LE PAQUET VIDE" : "L'EMBALLAGE");
        CanModel cm = go.GetComponent<CanModel>();
        if (cm != null) { cm.hole.localScale = new Vector3(0.012f, 0.0085f, 1f); cm.tab.localRotation = Quaternion.Euler(-18f, 0f, 0f); }
        return go;
    }

    Transform Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        Renderer r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    // Les emballages vides restent par terre : on peut les ramasser et les lancer (et le vendeur aussi...)
    void AddLitter(GameObject go, string label = "LA CANETTE VIDE")
    {
        Throwable.Make(go, label);
        litter.Enqueue(go);
        while (litter.Count > 25)
        {
            GameObject old = litter.Dequeue();
            if (old == null) continue;
            Throwable th = old.GetComponent<Throwable>();
            if (th != null && th.held) { litter.Enqueue(old); break; }
            Destroy(old);
        }
    }

    // ================= Cigarette =================

    IEnumerator LightCigarette(int brand)
    {
        busy = true;
        cig = new GameObject("Cigarette");
        cig.transform.SetParent(cam.transform, false);
        cig.transform.localPosition = handPose + new Vector3(0f, -0.2f, 0f);
        cig.transform.localRotation = Quaternion.Euler(10f, -70f, 15f);
        // la cigarette est couchee le long de son axe Z local
        Transform filter = Part(cig.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.0125f), new Vector3(0.0085f, 0.0125f, 0.0085f), Plain("Filtre", new Color(0.82f, 0.52f, 0.25f), 0.3f));
        filter.localRotation = Quaternion.Euler(90f, 0f, 0f);
        GameObject paperRoot = new GameObject("Papier");
        paperRoot.transform.SetParent(cig.transform, false);
        paperRoot.transform.localPosition = new Vector3(0f, 0f, 0.025f);
        cigPaper = paperRoot.transform;
        Transform paper = Part(cigPaper, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.03f), new Vector3(0.0082f, 0.03f, 0.0082f), Plain("PapierBlanc", new Color(0.96f, 0.95f, 0.92f), 0.2f));
        paper.localRotation = Quaternion.Euler(90f, 0f, 0f);
        emberMat = Plain("Braise", new Color(0.2f, 0.05f, 0f), 0.4f);
        emberMat = new Material(emberMat);
        emberMat.EnableKeyword("_EMISSION");
        Transform tip = Part(cigPaper, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.06f), new Vector3(0.0085f, 0.0085f, 0.004f), emberMat);
        ember = tip.GetComponent<Renderer>();
        SetEmber(0.6f);
        puffsLeft = ItemCatalog.PuffsPerCigarette;
        sfx.PlayOneShot(flickClip, 0.8f);
        Message("CLIC : TIRER UNE TAFFE   •   G : JETER");
        yield return new WaitForSeconds(0.35f);
        busy = false;
    }

    IEnumerator Puff()
    {
        puffing = true;
        Transform t = cig.transform;
        Quaternion hand = Quaternion.Euler(10f, -70f, 15f);
        Quaternion lip = Quaternion.Euler(5f, -10f, 0f);
        Vector3 lipPos = mouthPose + new Vector3(0.015f, -0.01f, -0.06f);
        yield return Move(t, t.localPosition, lipPos, t.localRotation, lip, 0.35f);
        float k = 0f;
        while (k < 1f)
        {
            k += Time.deltaTime / 0.8f;
            SetEmber(Mathf.Lerp(0.6f, 4f, Mathf.Sin(k * Mathf.PI)));
            yield return null;
        }
        if (HeartRate.Instance != null) { HeartRate.Instance.Spike(ItemCatalog.BpmPerPuff); HeartRate.Instance.CalmDanger(2f); }
        puffsLeft--;
        float frac = Mathf.Max(0.15f, (float)puffsLeft / ItemCatalog.PuffsPerCigarette);
        cigPaper.localScale = new Vector3(1f, 1f, frac);
        yield return Move(t, lipPos, handPose, lip, hand, 0.35f);
        // on souffle la fumee
        for (int i = 0; i < 18; i++)
        {
            Vector3 mouth = cam.transform.position + cam.transform.forward * 0.12f - cam.transform.up * 0.05f;
            EmitSmoke(mouth, cam.transform.forward * Random.Range(0.25f, 0.5f) + Random.insideUnitSphere * 0.05f, 0.05f, 1);
            yield return null;
        }
        SetEmber(0.6f);
        puffing = false;
        if (puffsLeft <= 0) DropCigarette();
    }

    void SetEmber(float intensity)
    {
        if (emberMat == null) return;
        emberMat.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.05f) * intensity);
    }

    void DropCigarette()
    {
        if (cig == null) return;
        StopAllCoroutines();
        puffing = false;
        busy = false;
        GameObject go = cig;
        cig = null;
        go.transform.SetParent(null, true);
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.009f, 0.009f, 0.08f);
        bc.center = new Vector3(0f, 0f, 0.04f);
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.01f;
        if (cam != null) rb.linearVelocity = cam.transform.forward * 1.5f + Vector3.up * 0.5f;
        rb.angularVelocity = Random.insideUnitSphere * 10f;
        SetEmber(0.4f);
        emberMat = null;
        AddLitter(go);
    }

    // ================= Effets, materiaux, interface =================

    void EmitSmoke(Vector3 pos, Vector3 vel, float size, int count)
    {
        if (smoke == null) return;
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            p.position = pos;
            p.velocity = vel;
            p.startSize = size * Random.Range(0.7f, 1.4f);
            p.startLifetime = Random.Range(1.5f, 3f);
            p.startColor = new Color(0.85f, 0.85f, 0.88f, Random.Range(0.25f, 0.5f));
            p.rotation = Random.Range(0f, 360f);
            smoke.Emit(p, 1);
        }
    }

    void BuildSmoke()
    {
        GameObject go = new GameObject("Fumee");
        go.transform.SetParent(transform, false);
        smoke = go.AddComponent<ParticleSystem>();
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = smoke.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.012f;
        main.maxParticles = 600;
        ParticleSystem.EmissionModule em = smoke.emission;
        em.enabled = false;
        ParticleSystem.ShapeModule sh = smoke.shape;
        sh.enabled = false;
        ParticleSystem.SizeOverLifetimeModule sol = smoke.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 4f));
        ParticleSystem.ColorOverLifetimeModule col = smoke.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.3f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (s != null)
        {
            Material m = new Material(s);
            Texture2D tex = Resources.Load<Texture2D>("UI/smoke");
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            r.sharedMaterial = m;
        }
        smoke.Play();
    }

    Material AtlasMat(int atlas, int cell)
    {
        string key = "A" + atlas + "_" + cell;
        if (mats.TryGetValue(key, out Material m)) return m;
        Texture2D tex = atlas == 0 ? cansTex : atlas == 1 ? bottlesTex : atlas == 2 ? productsTex : atlas == 4 ? bagsTex : atlas == 5 ? candyTex : atlas == 6 ? boxesTex : cigsTex;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Rect r = ItemCatalog.CellRect(atlas, cell);
        if (tex != null)
        {
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", new Vector2(r.width, r.height));
            m.SetTextureOffset("_BaseMap", new Vector2(r.x, r.y));
        }
        m.SetFloat("_Smoothness", atlas == 0 ? 0.75f : 0.6f);
        m.SetFloat("_Metallic", atlas == 0 ? 0.5f : 0f);
        mats[key] = m;
        return m;
    }

    Material Plain(string name, Color c, float smooth, float metallic = 0f)
    {
        if (mats.TryGetValue(name, out Material m)) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        mats[name] = m;
        return m;
    }

    // Etiquette des canettes : tout l'atlas, les UV de la canette choisissent la bonne case
    Material CanLabelMat()
    {
        if (mats.TryGetValue("EtiquetteCanette", out Material m)) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (cansTex != null) m.SetTexture("_BaseMap", cansTex);
        m.SetFloat("_Smoothness", 0.8f);
        m.SetFloat("_Metallic", 0.45f);
        mats["EtiquetteCanette"] = m;
        return m;
    }

    public void Message(string text)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageTimer = 2.5f;
    }

    void RefreshHud()
    {
        activeVisualFor = -2;   // reconstruire l'objet en main
    }

    void RemoveSlot(int index)
    {
        slots.RemoveAt(index);
        if (active >= slots.Count) active = slots.Count - 1;
        activeVisualFor = -2;
    }

    // L'objet tenu est toujours visible dans la main (cache pendant qu'on boit, gratte, fume ou lance)
    void UpdateActiveVisual(bool hide)
    {
        if (cam == null) return;
        int want = HasActiveItem ? slots[active].item * 1000 + active : -1;
        if (want != activeVisualFor)
        {
            if (activeVisual != null) Destroy(activeVisual);
            activeVisual = null;
            activeVisualFor = want;
            if (want >= 0)
            {
                activeVisual = BuildDisplayItem(slots[active].item);
                activeVisual.transform.SetParent(cam.transform, false);
                activeVisual.transform.localPosition = handPose + new Vector3(0f, -0.04f, 0f);
                activeVisual.transform.localRotation = Quaternion.Euler(0f, -15f, 5f);
            }
        }
        if (activeVisual == null) return;
        if (activeVisual.activeSelf == hide) activeVisual.SetActive(!hide);
        if (hide) return;
        // petit balancement de marche
        float bob = Mathf.Sin(Time.time * 7f) * 0.004f * GameInput.Move.magnitude;
        Vector3 target = handPose + new Vector3(0f, bob, 0f);
        activeVisual.transform.localPosition = Vector3.Lerp(activeVisual.transform.localPosition, target, Time.deltaTime * 10f);
        activeVisual.transform.localRotation = Quaternion.Slerp(activeVisual.transform.localRotation, Quaternion.Euler(0f, -15f, 5f), Time.deltaTime * 10f);
    }

    // G : on lache l'objet tenu par terre (on peut le reprendre)
    void DropActive()
    {
        Slot s = slots[active];
        ItemDef d = ItemCatalog.Items[s.item];
        GameObject go = BuildHeld(d);
        go.transform.position = cam.transform.TransformPoint(handPose);
        go.transform.rotation = cam.transform.rotation;
        Throwable t = Throwable.Make(go, d.name);
        t.itemId = s.item;
        t.itemBrand = s.brand;
        t.itemCigs = s.cigsLeft;
        t.Body.linearVelocity = cam.transform.forward * 1.5f + Vector3.up * 0.5f;
        RemoveSlot(active);
    }

    // une ligne d'aide en bas, comme dans KEEP GAMBLING (cachee en tactile : les boutons suffisent)
    void UpdateHints(bool ticketBusy, bool handsBusy)
    {
        if (hintText == null) return;
        string h = "";
        if (!GameInput.TouchMode)
        {
            if (ticketBusy) h = ScratchTicket.Instance.Revealed ? "F  SCANNER        G  POSER" : "CLIC  GRATTER        CLIC DROIT  BAISSER        G  POSER";
            else if (cig != null) h = "CLIC DROIT  TIRER UNE TAFFE        G  JETER";
            else if (handsBusy) h = "CLIC  LANCER        G  POSER";
            else if (HasActiveItem) h = ActiveName + "        CLIC DROIT  UTILISER        G  LACHER" + (slots.Count > 1 ? "        MOLETTE  CHANGER (" + (active + 1) + "/" + slots.Count + ")" : "");
        }
        hintText.text = h;
    }

    void BuildHud()
    {
        GameObject hud = new GameObject("HUD_Sac", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 42;
        CanvasScaler s = hud.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;

        hintText = HudText.Make(hud.transform, "Aide", 24, new Vector2(0.5f, 0f), new Vector2(0f, 40f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.85f));
        hintText.text = "";
        messageText = HudText.Make(hud.transform, "Message", 36, new Vector2(0.5f, 0f), new Vector2(0f, 300f), TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.6f));
        messageText.text = "";
    }

    void BuildAudio()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        int rate = 44100;
        gulpClip = Make(rate, 0.25f, (t, i) => Mathf.Sin(2f * Mathf.PI * (180f - t * 300f) * t) * Mathf.Exp(-t * 14f) * 0.6f);
        flickClip = Make(rate, 0.3f, (t, i) => (Random.value * 2f - 1f) * Mathf.Exp(-t * 25f) * 0.7f + (t > 0.08f ? (Random.value * 2f - 1f) * 0.15f * Mathf.Exp(-(t - 0.08f) * 6f) : 0f));
        clickClip = Make(rate, 0.06f, (t, i) => (Random.value * 2f - 1f) * Mathf.Exp(-t * 120f) + Mathf.Sin(2f * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 90f) * 0.5f);
        float lpf = 0f;
        fizzClip = Make(rate, 1.1f, (t, i) => { lpf += ((Random.value * 2f - 1f) - lpf) * 0.6f; float env = t < 0.03f ? t / 0.03f : Mathf.Exp(-(t - 0.03f) * 3.2f); return lpf * env * 0.55f + (Random.value < 0.004f * env ? 0.6f : 0f); });
        crunchClip = Make(rate, 0.2f, (t, i) => (Random.value * 2f - 1f) * (Random.value < 0.2f ? 1f : 0.3f) * Mathf.Exp(-t * 18f) * 0.6f);
    }

    static AudioClip Make(int rate, float dur, System.Func<float, int, float> f)
    {
        int n = Mathf.CeilToInt(rate * dur);
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = f((float)i / rate, i);
        AudioClip c = AudioClip.Create("Son", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }
}
