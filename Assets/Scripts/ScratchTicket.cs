using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Ticket a gratter en main, comme dans KEEP GAMBLING :
// 1. on l'achete au presentoir (F) -> il vole du presentoir jusque devant les yeux
// 2. clic maintenu = gratter ; clic droit = baisser le ticket pour marcher
// 3. on va au scanner du comptoir (F) -> le ticket est pose, scanne, et le gain est encaisse
// G = jeter le ticket
public class TicketState : MonoBehaviour
{
    public int design, prize, clearedCount;
    public bool revealed, scanned;
    public float w, h;
    public Texture2D foilTex;
    public Material foilMat;
    public Renderer foilRenderer;
    public MeshCollider foilCollider;
}

[DefaultExecutionOrder(-40)]
public class ScratchTicket : MonoBehaviour
{
    public static ScratchTicket Instance { get; private set; }

    [Header("Ticket en main")]
    public Vector3 holdPosition = new Vector3(0f, -0.005f, 0.24f);
    public Vector3 carryPosition = new Vector3(0.085f, -0.1f, 0.27f);
    public Vector3 carryEuler = new Vector3(-32f, -14f, 9f);
    public float ticketWidth = 0.10f;
    public float ticketHeight = 0.15f;
    public float tiltAmount = 7f;

    [Header("Grattage")]
    public int foilResolution = 384;
    public float brushRadius = 15f;
    [Tooltip("Ce qu'un passage de piece enleve (0-255) : plus petit = il faut gratter plus longtemps")]
    public int scratchStrength = 120;
    [Range(0.3f, 1f)] public float revealThreshold = 0.68f;
    public float scratchVolume = 0.35f;

    [Header("Tickets jetes")]
    public int maxThrownTickets = 15;

    enum State { None, Ordered, Flying, Scratching, Carrying, Scanning }
    State state = State.None;

    class ThrownTicket
    {
        public GameObject go;
        public Material mat;
        public Texture2D tex;
    }

    Camera cam;
    FirstPersonController player;
    Collider playerCollider;

    Texture2D versoTex;
    Material versoMat;
    readonly Dictionary<Texture2D, Material> rectoMats = new Dictionary<Texture2D, Material>();
    readonly Dictionary<int, Material> valueMats = new Dictionary<int, Material>();

    GameObject ticket;
    Transform ticketT;
    int design;
    readonly Renderer[] cellRenderers = new Renderer[9];
    MeshCollider foilCollider;
    Renderer foilRenderer;
    Material foilMat;
    Texture2D foilTex;
    NativeArray<Color32> foilPixels;
    float curW = 0.1f, curH = 0.15f;
    int clearedCount;
    bool dirty;
    bool revealed;
    int prize;
    Vector2? lastTexel;
    float walkPhase;

    ParticleSystem dust;
    AudioSource scratchAudio;
    AudioSource sfx;
    AudioClip tearClip;
    float scratchIntensity;

    GameObject hud;
    Text resultText;
    Text hintText;

    readonly Queue<ThrownTicket> thrown = new Queue<ThrownTicket>();

    public bool IsHolding => ticket != null;
    public bool Revealed => revealed;
    // Pendant le vol, le grattage ou le scan : pas d'autre interaction
    public bool IsBusy => state == State.Flying || state == State.Scratching || state == State.Scanning;

    // Plus le ticket est grand, plus on le tient loin des yeux
    Vector3 HoldPos => holdPosition * (curH / 0.15f);
    Vector3 CarryPos => new Vector3(carryPosition.x, carryPosition.y, carryPosition.z * Mathf.Lerp(1f, curH / 0.15f, 0.7f));

    void Awake()
    {
        Instance = this;
        cam = Camera.main;
        player = FindAnyObjectByType<FirstPersonController>();
        if (player != null) playerCollider = player.GetComponent<Collider>();
        if (cam != null) cam.nearClipPlane = 0.02f;
        versoTex = Resources.Load<Texture2D>("Tickets/bro_cash_verso");

        BuildDust();
        BuildAudio();
        BuildHud();
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (ticket == null) return;
        Keyboard kb = Keyboard.current;
        Pointer pointer = Pointer.current;
        Mouse mouse = Mouse.current;
        bool scratchedThisFrame = false;

        switch (state)
        {
            case State.Scratching:
                AnimateHold();
                UpdateShimmer();
                if (!revealed && pointer != null)
                {
                    if (pointer.press.isPressed) scratchedThisFrame = TryScratch(pointer.position.ReadValue());
                    if (scratchedThisFrame && HeartRate.Instance != null) HeartRate.Instance.AddEffect(1.6f, Time.deltaTime);
                    else lastTexel = null;
                }
                if (GameInput.TakeSecondary()) EnterCarry();
                break;

            case State.Carrying:
                AnimateCarry();
                UpdateShimmer();
                if (!revealed && GameInput.TakePrimary()) EnterScratch();
                break;
        }

        if ((state == State.Carrying || state == State.Scratching) && GameInput.TakeDrop()) ThrowTicket(true, true);

        // Comme dans KEEP GAMBLING : une fois gratte, F l'envoie direct sur le scanner du comptoir (si on est assez pres)
        if (revealed && (state == State.Carrying || state == State.Scratching))
        {
            TicketScanner sc = NearestScanner(4.5f);
            if (sc != null && GameInput.TakeInteract()) { ScanAt(sc); return; }
            if (hintText != null)
                hintText.text = sc != null ? "F : SCANNER LE TICKET   •   G : POSER"
                                           : "RAPPROCHE-TOI DU COMPTOIR POUR SCANNER (F)   •   G : POSER";
        }

        if (dirty && foilTex != null)
        {
            foilTex.Apply(false);
            dirty = false;
            if (!revealed && (float)clearedCount / foilPixels.Length >= revealThreshold) Reveal();
        }

        float target = scratchedThisFrame ? 1f : 0f;
        scratchIntensity = Mathf.MoveTowards(scratchIntensity, target, Time.deltaTime * 8f);
        if (scratchAudio != null) scratchAudio.volume = scratchIntensity * scratchVolume;
    }

    // ================= Achat au presentoir =================

    public void TakeFromDisplay(TicketSlot slot)
    {
        if (ticket != null || cam == null) return;
        design = slot.design;
        BuildTicket(slot.recto);
        GenerateGrid();
        revealed = false;
        lastTexel = null;
        hud.SetActive(true);
        resultText.text = "";
        hintText.text = "";
        if (player != null) player.enabled = false;
        sfx.PlayOneShot(tearClip, 0.8f);
        StartCoroutine(FlyFromDisplay(slot.transform));
    }

    // Commande au vendeur : il va chercher le ticket au mur, revient a la caisse et te le tend
    public void OrderFromClerk(TicketSlot slot, ClerkAI clerk)
    {
        if (ticket != null || cam == null) return;
        design = slot.design;
        BuildTicket(slot.recto);
        GenerateGrid();
        revealed = false;
        lastTexel = null;
        ticket.SetActive(false);
        state = State.Ordered;
        StartCoroutine(OrderRoutine(slot, clerk));
    }

    IEnumerator OrderRoutine(TicketSlot slot, ClerkAI clerk)
    {
        string n = TicketCatalog.Names[design];
        yield return clerk.ServeFrom(slot.transform.position, () =>
        {
            if (ticket == null) return;
            ticket.SetActive(true);
            sfx.PlayOneShot(tearClip, 0.6f);
            ticketT.SetParent(clerk.Hand, false);
            ticketT.localPosition = new Vector3(0f, 0.08f, 0.03f);
            ticketT.localRotation = Quaternion.identity;
            ticketT.localScale = Vector3.one;
        }, "Un « " + n + " », je te le prends !");
        if (ticket == null) yield break;
        clerk.Say("Et voila ! Bonne chance.");
        hud.SetActive(true);
        resultText.text = "";
        hintText.text = "";
        if (player != null) player.enabled = false;
        yield return FlyToEyes(ticketT.position, ticketT.rotation, ticketT.lossyScale.y);
    }

    IEnumerator FlyFromDisplay(Transform slot)
    {
        yield return FlyToEyes(slot.position, slot.rotation, slot.lossyScale.y / curH);
    }

    IEnumerator FlyToEyes(Vector3 p0, Quaternion r0, float s0)
    {
        state = State.Flying;
        ticketT.SetParent(null, true);
        float t = 0f;
        const float dur = 0.75f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / dur);
            float e = t * t * (3f - 2f * t);
            Vector3 end = cam.transform.TransformPoint(HoldPos);
            Vector3 mid = (p0 + end) * 0.5f + Vector3.up * 0.18f;
            ticketT.position = Bezier(p0, mid, end, e);
            Quaternion flip = Quaternion.AngleAxis(Mathf.Sin(e * Mathf.PI) * 25f, cam.transform.right);
            ticketT.rotation = flip * Quaternion.Slerp(r0, cam.transform.rotation, e);
            ticketT.localScale = Vector3.one * Mathf.Lerp(s0, 1f, e);
            yield return null;
        }
        ticketT.SetParent(cam.transform, false);
        ticketT.localPosition = HoldPos;
        ticketT.localRotation = Quaternion.identity;
        ticketT.localScale = Vector3.one;
        EnterScratch();
    }

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    void EnterScratch()
    {
        state = State.Scratching;
        if (player != null) player.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (!scratchAudio.isPlaying) scratchAudio.Play();
        hintText.text = revealed ? "CLIC DROIT : BAISSER LE TICKET   •   G : JETER"
                                 : "CLIC MAINTENU : GRATTER   •   CLIC DROIT : BAISSER LE TICKET   •   G : JETER";
    }

    void EnterCarry()
    {
        state = State.Carrying;
        lastTexel = null;
        if (player != null) player.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        scratchAudio.Stop();
        scratchIntensity = 0f;
        hintText.text = revealed ? "VA AU SCANNER DU COMPTOIR POUR ENCAISSER   •   G : POSER (TU POURRAS LE RAMASSER)"
                                 : "CLIC : REPRENDRE LE GRATTAGE   •   SCANNER DU COMPTOIR : VERIFIER   •   G : JETER";
    }

    void Reveal()
    {
        revealed = true;
        if (foilRenderer != null)
        {
            EmitBurst(foilRenderer.bounds);
            foilRenderer.enabled = false;
        }
        if (foilCollider != null) foilCollider.enabled = false;

        if (HeartRate.Instance != null)
        {
            int price = TicketCatalog.Prices[design];
            HeartRate.Instance.Spike(prize > 0 ? Mathf.Clamp(8f + 6f * Mathf.Log(prize / (float)price + 1f, 2f), 8f, 45f) : 3f);
        }
        if (prize > 0)
        {
            resultText.text = "TICKET GAGNANT : " + prize + " $ !";
            resultText.color = new Color(1f, 0.88f, 0.2f);
        }
        else
        {
            resultText.text = "PERDU...";
            resultText.color = new Color(1f, 0.35f, 0.35f);
        }
        StartCoroutine(AutoLower());
    }

    TicketScanner[] scanners;
    TicketScanner NearestScanner(float maxDist)
    {
        if (scanners == null || scanners.Length == 0) scanners = FindObjectsByType<TicketScanner>(FindObjectsSortMode.None);
        Camera c = Camera.main;
        if (c == null) return null;
        TicketScanner best = null;
        float bd = maxDist;
        foreach (TicketScanner s in scanners)
        {
            if (s == null) continue;
            float d = Vector3.Distance(c.transform.position, s.transform.position);
            if (d < bd) { bd = d; best = s; }
        }
        return best;
    }

    IEnumerator AutoLower()
    {
        yield return new WaitForSeconds(0.7f);
        if (state == State.Scratching) EnterCarry();
    }

    // ================= Scanner =================

    public void ScanAt(TicketScanner scanner)
    {
        if (ticket == null || state == State.Flying || state == State.Scanning) return;
        StartCoroutine(ScanRoutine(scanner));
    }

    IEnumerator ScanRoutine(TicketScanner scanner)
    {
        state = State.Scanning;
        if (player != null) player.enabled = false;
        scratchAudio.Stop();
        hintText.text = "";
        ticketT.SetParent(null, true);
        Vector3 p0 = ticketT.position;
        Quaternion r0 = ticketT.rotation;
        Transform slot = scanner.SlotPoint;
        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / 0.5f);
            float e = t * t * (3f - 2f * t);
            Vector3 mid = (p0 + slot.position) * 0.5f + Vector3.up * 0.1f;
            ticketT.position = Bezier(p0, mid, slot.position, e);
            ticketT.rotation = Quaternion.Slerp(r0, slot.rotation, e);
            yield return null;
        }

        // le scanner revele le resultat meme si le ticket n'est pas gratte
        if (!revealed && foilRenderer != null) foilRenderer.enabled = false;
        revealed = true;
        resultText.text = "";
        yield return scanner.ScanRoutine(prize);
        if (prize > 0 && Wallet.Instance != null) Wallet.Instance.Add(prize);

        yield return new WaitForSeconds(0.3f);
        ThrowTicket(false, false);
    }

    // ================= Construction du ticket 3D =================

    void BuildTicket(Texture2D recto)
    {
        ticket = new GameObject("Ticket_" + TicketCatalog.Names[design]);
        ticketT = ticket.transform;
        ticketT.SetParent(cam.transform, false);

        curW = TicketCatalog.Widths[design];
        curH = TicketCatalog.Heights[design];
        Vector2 size = new Vector2(curW, curH);
        CreateQuad("Recto", Vector3.zero, size, Quaternion.identity, GetRectoMat(recto), false);
        CreateQuad("Verso", new Vector3(0f, 0f, 0.0005f), size, Quaternion.Euler(0f, 180f, 0f), GetVersoMat(), false);

        Vector4 area = TicketCatalog.Areas[design];
        float playW = curW * area.z;
        float playH = curH * area.w;
        float playX = -(area.x - 0.5f) * curW;
        float playY = (area.y - 0.5f) * curH;
        float cellW = playW / 3f;
        float cellH = playH / 3f;
        for (int i = 0; i < 9; i++)
        {
            int col = i % 3;
            int row = i / 3;
            Vector3 pos = new Vector3(playX + (col - 1) * cellW, playY + (1 - row) * cellH, -0.0006f);
            float s = Mathf.Min(cellW, cellH) * 0.95f;
            cellRenderers[i] = CreateQuad("Case" + i, pos, new Vector2(s, s), Quaternion.identity, null, false);
        }

        foilTex = new Texture2D(foilResolution, foilResolution, TextureFormat.RGBA32, false);
        foilTex.wrapMode = TextureWrapMode.Clamp;
        foilTex.filterMode = FilterMode.Bilinear;
        foilPixels = foilTex.GetRawTextureData<Color32>();
        PaintFoil();

        foilMat = MakeLit(foilTex, Color.white, 0.85f, 0.6f, true, 0f);
        foilRenderer = CreateQuad("CoucheArgentee", new Vector3(playX, playY, -0.0012f), new Vector2(playW, playH), Quaternion.identity, foilMat, true);
        foilCollider = foilRenderer.GetComponent<MeshCollider>();
        ticket.AddComponent<TicketState>();
        GameObject g = new GameObject("PriseMain");
        g.transform.SetParent(ticketT, false);
        g.transform.localPosition = new Vector3(curW * 0.36f, -curH * 0.34f, 0.012f);
        g.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
    }

    // Point ou la main droite tient le ticket (pour le personnage Mixamo)
    public Transform Grip
    {
        get
        {
            if (ticket == null || state == State.Ordered || state == State.Scanning || !ticket.activeSelf) return null;
            Transform g = ticketT.Find("PriseMain");
            return g;
        }
    }

    void SaveState()
    {
        if (ticket == null) return;
        TicketState st = ticket.GetComponent<TicketState>();
        if (st == null) return;
        st.design = design; st.prize = prize; st.clearedCount = clearedCount; st.revealed = revealed;
        st.w = curW; st.h = curH; st.foilTex = foilTex; st.foilMat = foilMat; st.foilRenderer = foilRenderer; st.foilCollider = foilCollider;
    }

    // Ramasser un ticket pose ou jete (non encaisse)
    public void PickUp(GameObject go)
    {
        if (ticket != null || go == null) return;
        TicketState st = go.GetComponent<TicketState>();
        if (st == null || st.scanned) return;
        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb != null) Destroy(rb);
        BoxCollider bc = go.GetComponent<BoxCollider>();
        if (bc != null) Destroy(bc);
        DroppedTicket dt = go.GetComponent<DroppedTicket>();
        if (dt != null) Destroy(dt);
        ticket = go;
        ticketT = go.transform;
        design = st.design; prize = st.prize; clearedCount = st.clearedCount; revealed = st.revealed;
        curW = st.w; curH = st.h; foilTex = st.foilTex; foilMat = st.foilMat; foilRenderer = st.foilRenderer; foilCollider = st.foilCollider;
        if (foilTex != null) foilPixels = foilTex.GetRawTextureData<Color32>();
        if (foilCollider != null) foilCollider.enabled = !revealed;
        lastTexel = null;
        ticketT.SetParent(cam.transform, true);
        hud.SetActive(true);
        resultText.text = "";
        sfx.PlayOneShot(tearClip, 0.5f);
        EnterCarry();
    }

    // Arret cardiaque : on lache le ticket par terre (on pourra le ramasser)
    public void ForceDrop()
    {
        StopAllCoroutines();
        if (ticket == null) return;
        if (!ticket.activeSelf || state == State.Ordered)
        {
            if (Wallet.Instance != null) Wallet.Instance.Add(TicketCatalog.Prices[design]);
            Destroy(ticket);
            ticket = null;
            ticketT = null;
            state = State.None;
            hud.SetActive(false);
            return;
        }
        ThrowTicket(false, true);
    }

    Renderer CreateQuad(string name, Vector3 localPos, Vector2 size, Quaternion rot, Material mat, bool keepCollider)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        if (!keepCollider) Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(ticketT, false);
        q.transform.localPosition = localPos;
        q.transform.localRotation = rot;
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        Renderer r = q.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (mat != null) r.sharedMaterial = mat;
        return r;
    }

    void PaintFoil()
    {
        int n = foilResolution;
        for (int y = 0; y < n; y++)
        {
            float streak = Mathf.PerlinNoise(0.5f, y * 0.35f) * 30f;
            for (int x = 0; x < n; x++)
            {
                float noise = Random.Range(-12f, 12f);
                bool stripe = ((x + y) / 16) % 2 == 0;
                float g = 160f + streak + noise + (stripe ? 12f : 0f);
                byte v = (byte)Mathf.Clamp(g, 0f, 255f);
                byte b = (byte)Mathf.Clamp(g + 8f, 0f, 255f);
                foilPixels[y * n + x] = new Color32(v, v, b, 255);
            }
        }
        clearedCount = 0;
        foilTex.Apply(false);
    }

    void GenerateGrid()
    {
        int price = TicketCatalog.Prices[design];
        List<int> values = new List<int>();
        foreach (int m in TicketCatalog.Multipliers) values.Add(price * m);

        List<int> grid = new List<int>();
        prize = 0;
        float luck = HeartRate.Instance != null ? HeartRate.Instance.LuckMultiplier : 1f;
        if (Random.value < TicketCatalog.WinChance * (1f + (luck - 1f) * 0.2f))
        {
            prize = values[WeightedIndex(luck)];
            for (int i = 0; i < 3; i++) grid.Add(prize);
            List<int> pool = new List<int>();
            foreach (int a in values) if (a != prize) { pool.Add(a); pool.Add(a); }
            Shuffle(pool);
            for (int i = 0; i < 6; i++) grid.Add(pool[i]);
        }
        else
        {
            List<int> pool = new List<int>();
            foreach (int a in values) { pool.Add(a); pool.Add(a); }
            Shuffle(pool);
            for (int i = 0; i < 9; i++) grid.Add(pool[i]);
        }
        Shuffle(grid);
        for (int i = 0; i < 9; i++) cellRenderers[i].sharedMaterial = GetValueMat(grid[i]);
    }

    // plus la chance est haute, plus les gros lots sont frequents
    int WeightedIndex(float luck)
    {
        int n = TicketCatalog.Weights.Length;
        float[] w = new float[n];
        float total = 0f;
        for (int i = 0; i < n; i++)
        {
            w[i] = TicketCatalog.Weights[i] * Mathf.Pow(luck, i * 0.12f);   // equilibre : ~0.8x le prix au calme, ~1.45x au max (mais risque d'arret)
            total += w[i];
        }
        float roll = Random.value * total;
        for (int i = 0; i < n; i++)
        {
            if (roll < w[i]) return i;
            roll -= w[i];
        }
        return 0;
    }

    static void Shuffle(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    // ================= Grattage =================

    bool TryScratch(Vector2 screenPos)
    {
        Physics.SyncTransforms();
        Ray ray = cam.ScreenPointToRay(screenPos);
        if (!Physics.Raycast(ray, out RaycastHit hit, 1f) || hit.collider != foilCollider)
        {
            lastTexel = null;
            return false;
        }

        Vector2 texel = hit.textureCoord * foilResolution;
        int before = clearedCount;
        if (lastTexel.HasValue) ScratchLine(lastTexel.Value, texel);
        else ScratchAt(texel);

        bool moved = lastTexel.HasValue && (texel - lastTexel.Value).sqrMagnitude > 0.5f;
        lastTexel = texel;

        int newlyCleared = clearedCount - before;
        if (newlyCleared > 0) EmitDust(hit.point, newlyCleared);
        return moved || newlyCleared > 0;
    }

    void ScratchLine(Vector2 a, Vector2 b)
    {
        float dist = Vector2.Distance(a, b);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / (brushRadius * 0.3f)));
        for (int i = 1; i <= steps; i++) ScratchAt(Vector2.Lerp(a, b, (float)i / steps));
    }

    // Chaque passage enleve une partie de la couche : il faut repasser 2-3 fois, comme une vraie piece
    void ScratchAt(Vector2 p)
    {
        float radius = brushRadius * foilResolution / 256f;
        int r = Mathf.CeilToInt(radius);
        int cx = Mathf.RoundToInt(p.x);
        int cy = Mathf.RoundToInt(p.y);
        float r2 = radius * radius;
        for (int y = cy - r; y <= cy + r; y++)
        {
            if (y < 0 || y >= foilResolution) continue;
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (x < 0 || x >= foilResolution) continue;
                int dx = x - cx;
                int dy = y - cy;
                float d2 = dx * dx + dy * dy;
                if (d2 > r2) continue;
                int idx = y * foilResolution + x;
                Color32 c = foilPixels[idx];
                if (c.a == 0) continue;
                float edge = 1f - d2 / r2;
                int take = Mathf.RoundToInt(scratchStrength * (0.35f + 0.65f * edge) * Random.Range(0.6f, 1.2f));
                int a = c.a - take;
                if (a < 40)
                {
                    a = 0;
                    clearedCount++;
                }
                c.a = (byte)a;
                foilPixels[idx] = c;
                dirty = true;
            }
        }
    }

    // ================= Poses et effets =================

    void AnimateHold()
    {
        float t = Time.time;
        bool down = Pointer.current != null && Pointer.current.press.isPressed;
        float bobAmp = down ? 0.15f : 1f;
        Vector3 bob = new Vector3(Mathf.Sin(t * 1.3f) * 0.0015f, Mathf.Sin(t * 1.9f) * 0.0012f, 0f) * bobAmp;
        ticketT.localPosition = Vector3.Lerp(ticketT.localPosition, HoldPos + bob, Time.deltaTime * 12f);

        Vector2 n = Vector2.zero;
        bool pressed = false;
        if (Pointer.current != null && Screen.width > 0 && Screen.height > 0)
        {
            Vector2 p = Pointer.current.position.ReadValue();
            n = new Vector2(p.x / Screen.width - 0.5f, p.y / Screen.height - 0.5f);
            pressed = Pointer.current.press.isPressed;
        }
        // pendant le grattage le ticket reste immobile sous la piece (plus fluide)
        if (pressed) return;
        Quaternion target = Quaternion.Euler(n.y * tiltAmount, -n.x * tiltAmount, 0f);
        ticketT.localRotation = Quaternion.Slerp(ticketT.localRotation, target, Time.deltaTime * 4f);
    }

    void AnimateCarry()
    {
        float speed = 0f;
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude;
        }
        walkPhase += Time.deltaTime * (2f + speed * 2.2f);
        float amp = Mathf.Clamp01(speed / 3.5f);
        Vector3 bob = new Vector3(Mathf.Sin(walkPhase) * 0.006f * amp, Mathf.Abs(Mathf.Sin(walkPhase)) * 0.008f * amp, 0f);
        ticketT.localPosition = Vector3.Lerp(ticketT.localPosition, CarryPos + bob, Time.deltaTime * 9f);
        ticketT.localRotation = Quaternion.Slerp(ticketT.localRotation, Quaternion.Euler(carryEuler), Time.deltaTime * 9f);
    }

    void UpdateShimmer()
    {
        if (foilMat == null || revealed) return;
        Vector3 e = ticketT.localRotation.eulerAngles;
        float hue = Mathf.Repeat((e.x + e.y) / 40f + Time.time * 0.05f, 1f);
        foilMat.SetColor("_BaseColor", Color.HSVToRGB(hue, 0.18f, 1f));
    }

    void ThrowTicket(bool toss, bool keepable = true)
    {
        if (ticket == null) return;
        SaveState();
        TicketState st = ticket.GetComponent<TicketState>();
        if (st != null) st.scanned = !keepable;
        if (foilCollider != null) foilCollider.enabled = false;
        ticketT.SetParent(null, true);

        BoxCollider box = ticket.AddComponent<BoxCollider>();
        box.size = new Vector3(curW, curH, 0.004f);
        if (playerCollider != null) Physics.IgnoreCollision(box, playerCollider);

        Rigidbody rb = ticket.AddComponent<Rigidbody>();
        rb.mass = 0.02f;
        rb.linearDamping = 1.2f;
        rb.angularDamping = 0.4f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        if (toss)
        {
            rb.linearVelocity = cam.transform.forward * 0.9f + Vector3.up * 0.5f + cam.transform.right * Random.Range(-0.3f, 0.3f);
            rb.angularVelocity = Random.insideUnitSphere * 8f;
        }
        else
        {
            rb.linearVelocity = Vector3.up * 0.6f + Random.insideUnitSphere * 0.3f;
            rb.angularVelocity = Random.insideUnitSphere * 4f;
        }

        if (keepable) ticket.AddComponent<DroppedTicket>();
        else thrown.Enqueue(new ThrownTicket { go = ticket, mat = foilMat, tex = foilTex });
        while (thrown.Count > maxThrownTickets)
        {
            ThrownTicket old = thrown.Dequeue();
            if (old.go != null) Destroy(old.go);
            if (old.mat != null) Destroy(old.mat);
            if (old.tex != null) Destroy(old.tex);
        }

        ticket = null;
        ticketT = null;
        foilCollider = null;
        foilRenderer = null;
        foilMat = null;
        foilTex = null;
        foilPixels = default(NativeArray<Color32>);
        dirty = false;
        state = State.None;

        hud.SetActive(false);
        scratchAudio.Stop();
        scratchIntensity = 0f;
        if (player != null) player.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void EmitDust(Vector3 point, int amount)
    {
        if (dust == null) return;
        int count = Mathf.Clamp(amount / 25, 1, 6);
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams();
        Vector3 fwd = cam.transform.forward;
        for (int i = 0; i < count; i++)
        {
            p.position = point - fwd * 0.002f + Random.insideUnitSphere * 0.002f;
            p.velocity = new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(0f, 0.06f), Random.Range(-0.05f, 0.05f)) - fwd * Random.Range(0f, 0.05f);
            p.startSize = Random.Range(0.0012f, 0.003f);
            float g = Random.Range(0.55f, 0.85f);
            p.startColor = new Color(g, g, Mathf.Min(1f, g * 1.04f), 1f);
            p.startLifetime = Random.Range(0.8f, 1.6f);
            p.rotation = Random.Range(0f, 360f);
            dust.Emit(p, 1);
        }
    }

    void EmitBurst(Bounds b)
    {
        for (int i = 0; i < 40; i++)
        {
            Vector3 pt = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
            EmitDust(pt, 25);
        }
    }

    void BuildDust()
    {
        GameObject go = new GameObject("PoussiereGrattage");
        go.transform.SetParent(transform, false);
        dust = go.AddComponent<ParticleSystem>();
        dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = dust.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.5f;
        main.maxParticles = 2000;
        ParticleSystem.EmissionModule emission = dust.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = dust.shape;
        shape.enabled = false;
        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh != null) psr.sharedMaterial = new Material(sh);
        psr.minParticleSize = 0f;
        dust.Play();
    }

    void BuildAudio()
    {
        GameObject go = new GameObject("SonGrattage");
        go.transform.SetParent(transform, false);
        scratchAudio = go.AddComponent<AudioSource>();
        sfx = go.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        int rate = 44100;
        float[] data = new float[rate];
        float prev = 0f;
        for (int i = 0; i < rate; i++)
        {
            float white = Random.value * 2f - 1f;
            float bright = white - prev * 0.6f;
            prev = white;
            float crackle = Random.value < 0.015f ? 1f : 0.3f;
            data[i] = bright * crackle * 0.6f;
        }
        AudioClip clip = AudioClip.Create("Grattage", rate, 1, rate, false);
        clip.SetData(data, 0);
        scratchAudio.clip = clip;
        scratchAudio.loop = true;
        scratchAudio.volume = 0f;
        scratchAudio.spatialBlend = 0f;
        scratchAudio.playOnAwake = false;

        // petit bruit de papier detache
        int n = rate / 5;
        float[] tear = new float[n];
        for (int i = 0; i < n; i++)
        {
            float env = Mathf.Exp(-i / (float)(n / 4));
            tear[i] = (Random.value * 2f - 1f) * env * (Random.value < 0.3f ? 1f : 0.4f) * 0.7f;
        }
        tearClip = AudioClip.Create("Papier", n, 1, rate, false);
        tearClip.SetData(tear, 0);
    }

    // ================= Interface =================

    void BuildHud()
    {
        hud = new GameObject("TicketHUD", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 50;
        CanvasScaler s = hud.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;

        resultText = HudText.Make(hud.transform, "Resultat", 96, new Vector2(0.5f, 1f), new Vector2(0f, -170f), TextAnchor.MiddleCenter, Color.white);
        hintText = HudText.Make(hud.transform, "Aide", 34, new Vector2(0.5f, 0f), new Vector2(0f, 120f), TextAnchor.MiddleCenter, Color.white);
        hud.SetActive(false);
    }

    // ================= Materiaux =================

    Material GetRectoMat(Texture2D recto)
    {
        if (recto == null) recto = Resources.Load<Texture2D>("Tickets/bro_cash_recto");
        if (recto == null) return MakeLit(null, new Color(0.2f, 0.6f, 0.3f), 0f, 0.35f, false, 0f);
        if (!rectoMats.TryGetValue(recto, out Material m))
        {
            m = MakeLit(recto, Color.white, 0f, 0.4f, false, 0.25f);
            rectoMats[recto] = m;
        }
        return m;
    }

    Material GetVersoMat()
    {
        if (versoMat == null)
            versoMat = MakeLit(versoTex, versoTex != null ? Color.white : new Color(0.9f, 0.88f, 0.82f), 0f, 0.2f, false, 0.15f);
        return versoMat;
    }

    Material GetValueMat(int amount)
    {
        if (valueMats.TryGetValue(amount, out Material m)) return m;
        Texture2D t = Resources.Load<Texture2D>("Tickets/val_" + amount);
        m = MakeLit(t, t != null ? Color.white : new Color(0.2f, 0.2f, 0.2f), 0f, 0.3f, t != null, 0.25f);
        valueMats[amount] = m;
        return m;
    }

    Material MakeLit(Texture tex, Color color, float metallic, float smoothness, bool alphaClip, float emission)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        if (alphaClip)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450;
        }
        if (emission > 0f && tex != null)
        {
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", Color.white * emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return m;
    }
}
