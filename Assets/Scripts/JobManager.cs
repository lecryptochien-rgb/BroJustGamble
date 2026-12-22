using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Gagner sa vie au Bro Market :
//  - Petits boulots donnes par le vendeur (parle-lui) : MENAGE (jeter les dechets) ou CARTONS (ranger la livraison)
//  - Consigne des canettes / bouteilles (RecycleMachine)
//  - Pieces et billets perdus par terre, de temps en temps
public class JobManager : MonoBehaviour
{
    public static JobManager Instance { get; private set; }

    public enum Job { None, Menage, Cartons }
    public Job Current { get; private set; }
    public bool Done { get; private set; }

    public int menageCount = 6;
    public float menagePay = 7f;
    public int cartonCount = 3;
    public float cartonPay = 12f;
    public float cooldown = 20f;

    Vector3 cartonSpawn => StoreLayout.CartonSpawn;
    Vector3 deliveryZone => StoreLayout.DeliveryZone;

    int progress;
    float cooldownLeft;
    float coinTimer = 25f;
    readonly List<GameObject> spawned = new List<GameObject>();
    GameObject zone;
    Text jobText;


    void Awake()
    {
        Instance = this;
        BuildHud();
    }

    public static Vector3 RandomFloorSpot(bool allowParking)
    {
        Vector4 a = allowParking && Random.value < 0.3f ? StoreLayout.Parking : StoreLayout.FloorAreas[Random.Range(0, StoreLayout.FloorAreas.Length)];
        return StoreLayout.RandomIn(a, 0.15f);
    }

    // ================= Dialogue avec le vendeur =================

    public string ClerkPrompt()
    {
        if (ClerkAI.Instance != null && ClerkAI.Instance.Banned) return ClerkAI.Instance.BanText;
        if (Current != Job.None)
        {
            if (Done) return "SE FAIRE PAYER  (+" + (Current == Job.Menage ? menagePay : cartonPay).ToString("0") + " $)";
            return null;
        }
        if (cooldownLeft > 0f) return "LE VENDEUR N'A PAS DE BOULOT POUR L'INSTANT";
        return "DEMANDER DU BOULOT AU VENDEUR";
    }

    public void TalkToClerk(ClerkAI clerk)
    {
        if (clerk != null && clerk.Banned) { clerk.Say("Je bosse pas avec les voleurs."); return; }
        if (Current != Job.None)
        {
            if (!Done) return;
            float pay = Current == Job.Menage ? menagePay : cartonPay;
            if (Wallet.Instance != null) Wallet.Instance.Add(pay);
            if (clerk != null) clerk.Say("Beau travail. Tiens, " + pay.ToString("0") + " $.", 3f);
            EndJob();
            cooldownLeft = cooldown;
            return;
        }
        if (cooldownLeft > 0f) return;
        if (Random.value < 0.5f) StartMenage(clerk); else StartCartons(clerk);
    }

    void StartMenage(ClerkAI clerk)
    {
        Current = Job.Menage;
        Done = false;
        progress = 0;
        if (clerk != null) clerk.Say("Tu veux bosser ? Ramasse " + menageCount + " dechets et jette-les a la poubelle.", 4f);
        for (int i = 0; i < menageCount; i++)
        {
            if (Inventory.Instance == null) break;
            spawned.Add(Inventory.Instance.SpawnLitter(RandomFloorSpot(false)));
        }
    }

    void StartCartons(ClerkAI clerk)
    {
        Current = Job.Cartons;
        Done = false;
        progress = 0;
        if (clerk != null) clerk.Say("La livraison est arrivee au fond. Ramene les " + cartonCount + " cartons au rayon marque.", 4f);
        for (int i = 0; i < cartonCount; i++)
            spawned.Add(MakeCarton(cartonSpawn + new Vector3((i - 1) * 0.5f, i * 0.05f, Random.Range(-0.1f, 0.1f))));
        zone = MakeZone(deliveryZone);
    }

    void EndJob()
    {
        Current = Job.None;
        Done = false;
        foreach (GameObject g in spawned) if (g != null && g.GetComponent<Throwable>() is Throwable t && t.label == "LE CARTON") Destroy(g);
        spawned.Clear();
        if (zone != null) Destroy(zone);
    }

    public void OnTrashed()
    {
        if (Current != Job.Menage || Done) return;
        progress++;
        if (progress >= menageCount) Finish();
    }

    public void OnCartonDelivered(Throwable t)
    {
        if (Current != Job.Cartons || Done) return;
        progress++;
        StartCoroutine(Vanish(t));
        if (progress >= cartonCount) Finish();
    }

    void Finish()
    {
        Done = true;
        if (Inventory.Instance != null) Inventory.Instance.Message("BOULOT TERMINE !  VA TE FAIRE PAYER");
        if (zone != null) Destroy(zone);
        ShelfPickup.RestockAll();
    }

    IEnumerator Vanish(Throwable t)
    {
        if (t == null) yield break;
        t.held = true;
        t.Body.isKinematic = true;
        Vector3 s = t.transform.localScale;
        float k = 0f;
        while (k < 1f && t != null)
        {
            k += Time.deltaTime / 0.4f;
            t.transform.localScale = s * (1f - k);
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    void Update()
    {
        if (cooldownLeft > 0f) cooldownLeft -= Time.deltaTime;

        // pieces trouvees par terre
        coinTimer -= Time.deltaTime;
        if (coinTimer <= 0f)
        {
            coinTimer = Random.Range(35f, 70f);
            if (Coin.Count < 3) Coin.Spawn(RandomFloorSpot(true));
        }

        if (jobText == null) return;
        switch (Current)
        {
            case Job.Menage:
                jobText.text = Done ? "BOULOT : TERMINE -> PARLE AU VENDEUR" : "BOULOT : MENAGE  " + progress + " / " + menageCount + "   (F pour ramasser, jette a la poubelle)";
                break;
            case Job.Cartons:
                jobText.text = Done ? "BOULOT : TERMINE -> PARLE AU VENDEUR" : "BOULOT : CARTONS  " + progress + " / " + cartonCount + "   (au fond du magasin -> zone jaune)";
                break;
            default:
                jobText.text = "";
                break;
        }
    }

    // ================= Objets =================

    GameObject MakeCarton(Vector3 pos)
    {
        GameObject go = new GameObject("Carton");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(-20f, 20f), 0f);
        Material card = Proc.Mat(new Color(0.66f, 0.5f, 0.32f), 0.15f);
        Material tape = Proc.Mat(new Color(0.75f, 0.6f, 0.4f), 0.6f);
        Proc.Box(go.transform, "Boite", Vector3.zero, new Vector3(0.42f, 0.3f, 0.32f), card);
        Proc.Box(go.transform, "Scotch", new Vector3(0f, 0.151f, 0f), new Vector3(0.06f, 0.003f, 0.33f), tape);
        Proc.Text(go.transform, "Marque", new Vector3(0f, 0f, 0.162f), "BRO MARKET\nFRAGILE", 0.004f, new Color(0.15f, 0.1f, 0.05f));
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.42f, 0.3f, 0.32f);
        Throwable t = Throwable.Make(go, "LE CARTON");
        t.Body.mass = 2f;
        return go;
    }

    GameObject MakeZone(Vector3 pos)
    {
        GameObject go = new GameObject("ZoneLivraison");
        go.transform.position = pos;
        Material glow = Proc.Mat(new Color(1f, 0.8f, 0.1f), 0.3f, 0f, 2f);
        float s = 0.9f;
        Proc.Box(go.transform, "BordA", new Vector3(0f, 0.005f, s / 2f), new Vector3(s, 0.01f, 0.04f), glow);
        Proc.Box(go.transform, "BordB", new Vector3(0f, 0.005f, -s / 2f), new Vector3(s, 0.01f, 0.04f), glow);
        Proc.Box(go.transform, "BordC", new Vector3(s / 2f, 0.005f, 0f), new Vector3(0.04f, 0.01f, s), glow);
        Proc.Box(go.transform, "BordD", new Vector3(-s / 2f, 0.005f, 0f), new Vector3(0.04f, 0.01f, s), glow);
        TextMesh tm = Proc.Text(go.transform, "Texte", new Vector3(0f, 1.2f, 0f), "POSE LES\nCARTONS ICI", 0.01f, new Color(1f, 0.85f, 0.2f));
        tm.gameObject.AddComponent<Billboard>();
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = new Vector3(0f, 0.4f, 0f);
        bc.size = new Vector3(s, 0.8f, s);
        go.AddComponent<DeliveryZone>();
        return go;
    }

    void BuildHud()
    {
        GameObject hud = new GameObject("HUD_Boulot", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 42;
        CanvasScaler sc = hud.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;
        jobText = HudText.Make(hud.transform, "Boulot", 36, new Vector2(0.5f, 1f), new Vector2(0f, -125f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f));
        jobText.text = "";
    }
}

// Zone ou poser les cartons du boulot
public class DeliveryZone : MonoBehaviour
{
    void OnTriggerStay(Collider c)
    {
        Throwable t = c.GetComponentInParent<Throwable>();
        if (t == null || t.held || t.label != "LE CARTON") return;
        if (t.Body.linearVelocity.sqrMagnitude > 0.3f) return;
        if (JobManager.Instance != null) JobManager.Instance.OnCartonDelivered(t);
    }
}

// Texte qui fait toujours face a la camera
public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
    }
}

// Le joueur parle au vendeur (boulots)
public class ClerkTalk : Interactable
{
    public override float Reach => 3.2f;

    public override string Prompt()
    {
        ClerkAI clerk = GetComponent<ClerkAI>();
        if (JobManager.Instance == null) return null;
        if (clerk != null && clerk.Busy) return null;
        return JobManager.Instance.ClerkPrompt();
    }

    public override void Interact()
    {
        if (JobManager.Instance != null) JobManager.Instance.TalkToClerk(GetComponent<ClerkAI>());
    }
}

// Piece ou billet perdu par terre
public class Coin : Interactable
{
    public static int Count;
    public float value = 0.5f;

    public override float Reach => 2.4f;

    public static void Spawn(Vector3 pos)
    {
        float r = Random.value;
        float v = r < 0.5f ? 0.25f : r < 0.8f ? 0.5f : r < 0.95f ? 1f : 5f;
        GameObject go = new GameObject(v >= 5f ? "Billet" : "Piece");
        go.transform.position = new Vector3(pos.x, 0.012f, pos.z);
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        if (v >= 5f)
            Proc.Box(go.transform, "Billet", Vector3.zero, new Vector3(0.14f, 0.002f, 0.065f), Proc.Mat(new Color(0.35f, 0.62f, 0.3f), 0.2f));
        else
            Proc.Cyl(go.transform, "Piece", Vector3.zero, new Vector3(0.028f, 0.002f, 0.028f), Proc.Mat(new Color(0.95f, 0.75f, 0.3f), 0.85f, 1f), Quaternion.identity);
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(0.25f, 0.12f, 0.25f);
        Coin c = go.AddComponent<Coin>();
        c.value = v;
    }

    void OnEnable() { Count++; }
    void OnDisable() { Count--; }

    void Update()
    {
        // petit reflet qui attire l'oeil
        transform.GetChild(0).localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 2f)) * 0.004f, 0f);
    }

    public override bool ClickToUse => true;
    public override string Prompt() { return "RAMASSER " + value.ToString("0.00") + " $"; }

    public override void Interact()
    {
        if (Wallet.Instance != null) Wallet.Instance.Add(value);
        if (Inventory.Instance != null) Inventory.Instance.Message(value >= 5f ? "UN BILLET DE 5 $ PAR TERRE !" : "UNE PIECE PAR TERRE !");
        if (Inventory.Instance != null) Inventory.Instance.PlayPickSound();
        Destroy(gameObject);
    }
}
