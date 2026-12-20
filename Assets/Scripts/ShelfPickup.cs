using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Zone d'un rayon, d'un frigo ou du tabac ou l'on prend un article (F).
// En rayon : de vrais articles sont poses en facade. Quand on en prend un, il quitte l'etagere,
// arrive dans la main, puis descend dans le sac. Le rayon se vide jusqu'au reassort du vendeur.
// Au tabac (paidAtPickup) : c'est le vendeur qui le donne.
public class ShelfPickup : Interactable
{
    public static readonly List<ShelfPickup> All = new List<ShelfPickup>();

    public int item;
    public bool paidAtPickup;
    public int brand = -1;
    public float reach = 2.4f;

    [Header("Facade (posee par le constructeur)")]
    public float shelfY = -1f;          // hauteur de l'etagere ou poser les articles (-1 = pas de facade)
    public Vector3 outward = Vector3.zero;
    public int maxStock = 4;

    bool serving;
    bool taking;
    int stock;
    readonly List<GameObject> display = new List<GameObject>();

    public override float Reach => reach;
    bool HasDisplay => shelfY > 0f && !paidAtPickup;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        stock = maxStock;
        if (HasDisplay) StartCoroutine(BuildDisplayWhenReady());
    }

    IEnumerator BuildDisplayWhenReady()
    {
        while (Inventory.Instance == null) yield return null;
        yield return null;
        RebuildDisplay();
    }

    string ItemName
    {
        get
        {
            ItemDef d = ItemCatalog.Items[item];
            return d.kind == ItemKind.CigarettePack && brand >= 0 ? "PAQUET DE " + ItemCatalog.CigBrands[brand] : d.name;
        }
    }

    public override string Prompt()
    {
        Inventory inv = Inventory.Instance;
        if (inv == null || taking) return null;
        ItemDef d = ItemCatalog.Items[item];
        if (inv.IsFull) return "SAC PLEIN";
        if (paidAtPickup)
        {
            ClerkAI clerk = ClerkAI.Instance;
            if (clerk != null && clerk.Banned) return clerk.BanText;
            if (serving || (clerk != null && clerk.Busy)) return "LE VENDEUR EST OCCUPE...";
            if (clerk != null && !clerk.AtRegister) return "APPELER LE VENDEUR";
            return "DEMANDER UN " + ItemName + "  (" + d.price.ToString("0.00") + " $)   " + d.effectText;
        }
        if (HasDisplay && stock <= 0) return "RAYON VIDE - LE VENDEUR VA REMPLIR";
        return "PRENDRE " + ItemName + "  (" + d.price.ToString("0.00") + " $)   " + d.effectText;
    }

    public override void Interact()
    {
        Inventory inv = Inventory.Instance;
        if (inv == null || inv.IsFull || serving || taking) return;
        ItemDef d = ItemCatalog.Items[item];
        int b = brand >= 0 ? brand : Random.Range(0, ItemCatalog.CigBrands.Length);
        if (!paidAtPickup)
        {
            if (HasDisplay && stock <= 0) return;
            StartCoroutine(TakeRoutine(b));
            return;
        }

        ClerkAI clerk = ClerkAI.Instance;
        if (clerk != null && (clerk.Busy || clerk.Banned)) return;
        if (clerk != null && !clerk.AtRegister) { clerk.Call(); return; }
        if (Wallet.Instance == null || !Wallet.Instance.Pay(d.price)) { inv.Message("PAS ASSEZ D'ARGENT"); return; }
        if (clerk == null) { inv.Add(item, true, b); return; }
        StartCoroutine(Serve(clerk, b));
    }

    // L'article quitte l'etagere -> main -> on le regarde -> il descend dans le sac
    IEnumerator TakeRoutine(int b)
    {
        taking = true;
        Inventory inv = Inventory.Instance;
        Camera cam = Camera.main;
        if (PlayerBody.Instance != null) PlayerBody.Instance.Gesture("Prendre", 0.15f);

        GameObject go = TakeNearestDisplay(cam);
        if (go == null)
        {
            go = inv.BuildDisplayItem(item);
            Vector3 p = transform.position;
            if (cam != null)
            {
                Vector3 dir = cam.transform.forward;
                float dist = Vector3.Dot(p - cam.transform.position, dir);
                p = cam.transform.position + dir * Mathf.Max(0.5f, dist);
            }
            go.transform.position = p;
        }
        else stock--;
        inv.PlayPickSound();

        if (cam != null)
        {
            Transform t = go.transform;
            Vector3 p0 = t.position;
            Quaternion r0 = t.rotation;
            Vector3 handLocal = new Vector3(0.12f, -0.12f, 0.36f);
            Quaternion handRotLocal = Quaternion.Euler(-10f, 165f, 0f);   // etiquette tournee vers soi
            float k = 0f;
            while (k < 1f)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / 0.38f);
                float e = 1f - (1f - k) * (1f - k) * (1f - k);
                Vector3 hand = cam.transform.TransformPoint(handLocal);
                Vector3 mid = Vector3.Lerp(p0, hand, 0.5f) + Vector3.up * 0.08f;
                t.position = Vector3.Lerp(Vector3.Lerp(p0, mid, e), Vector3.Lerp(mid, hand, e), e);
                t.rotation = Quaternion.Slerp(r0, cam.transform.rotation * handRotLocal, e);
                yield return null;
            }
            t.SetParent(cam.transform, true);
            yield return new WaitForSeconds(0.35f);
            Vector3 a = t.localPosition;
            Vector3 down = a + new Vector3(0.05f, -0.35f, -0.05f);
            k = 0f;
            while (k < 1f)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / 0.25f);
                t.localPosition = Vector3.Lerp(a, down, k * k);
                yield return null;
            }
        }
        Destroy(go);
        inv.Add(item, false, b);
        taking = false;
    }

    GameObject TakeNearestDisplay(Camera cam)
    {
        if (!HasDisplay || display.Count == 0) return null;
        int best = -1;
        float bestD = float.MaxValue;
        for (int i = 0; i < display.Count; i++)
        {
            if (display[i] == null || !display[i].activeSelf) continue;
            float d = i;
            if (cam != null)
            {
                Vector3 v = display[i].transform.position - cam.transform.position;
                d = Vector3.Cross(cam.transform.forward, v).magnitude;   // distance au regard
            }
            if (d < bestD) { bestD = d; best = i; }
        }
        if (best < 0) return null;
        GameObject src = display[best];
        src.SetActive(false);
        GameObject copy = Inventory.Instance.BuildDisplayItem(item);
        copy.transform.position = src.transform.position;
        copy.transform.rotation = src.transform.rotation;
        return copy;
    }

    // Le vendeur remplit le rayon
    public void Restock()
    {
        stock = maxStock;
        foreach (GameObject g in display) if (g != null) g.SetActive(true);
    }

    public static int RestockAll()
    {
        int n = 0;
        foreach (ShelfPickup s in All)
        {
            if (s.HasDisplay && s.stock < s.maxStock) n++;
            s.Restock();
        }
        return n;
    }

    void RebuildDisplay()
    {
        foreach (GameObject g in display) if (g != null) Destroy(g);
        display.Clear();
        BoxCollider bc = GetComponent<BoxCollider>();
        if (bc == null || Inventory.Instance == null) return;
        Vector3 size = Vector3.Scale(bc.size, transform.lossyScale);
        Vector3 along = size.x > size.z ? Vector3.right : Vector3.forward;
        float len = Mathf.Max(size.x, size.z);
        Vector3 o = outward.sqrMagnitude > 0.01f ? outward.normalized : Vector3.Cross(along, Vector3.up);
        Vector3 c = transform.position;
        c.y = shelfY;
        c -= o * 0.16f;   // dans l'espace laisse libre a l'avant de l'etagere
        int n = maxStock;
        float step = Mathf.Min(0.22f, (len - 0.1f) / n);
        for (int i = 0; i < n; i++)
        {
            GameObject g = Inventory.Instance.BuildDisplayItem(item);
            Bounds bb = GetBounds(g);
            float off = (i - (n - 1) / 2f) * step;
            g.transform.rotation = Quaternion.LookRotation(-o, Vector3.up);
            g.transform.position = c + along * off + Vector3.up * (bb.extents.y + 0.002f);
            g.transform.SetParent(transform, true);
            display.Add(g);
        }
    }

    static Bounds GetBounds(GameObject g)
    {
        Renderer[] rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one * 0.1f);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    IEnumerator Serve(ClerkAI clerk, int b)
    {
        serving = true;
        yield return clerk.ServeFrom(transform.position, null, "Un " + ItemName + " ? Ca marche.");
        Inventory.Instance.Add(item, true, b);
        clerk.Say("Tiens. Fume pas tout d'un coup !");
        serving = false;
    }
}
