using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Le vendeur du Bro Market.
// - Reste a la caisse quand un client est la, encaisse, vend tabac et tickets (il va les chercher au mur).
// - Quand il n'y a personne, il part faire le reassort dans les rayons puis revient.
// - Si on l'appelle (F a la caisse), il revient.
public class ClerkAI : MonoBehaviour
{
    public static ClerkAI Instance { get; private set; }

    [Header("Points (places par le constructeur)")]
    public Transform registerPoint;          // derriere la caisse, face au client
    public Transform[] exitPath;             // de la caisse jusqu'a la sortie du comptoir
    public Transform[] restockPoints;        // devant les rayons a remplir
    public Transform handAnchor;             // main (mannequin provisoire)

    [Header("Reglages")]
    public float walkSpeed = 1.0f;
    public float turnSpeed = 360f;
    public Vector2 restockInterval = new Vector2(25f, 50f);
    public Vector2 boredInterval = new Vector2(14f, 28f);
    public float customerRadius = 3.2f;
    public float impatientAfter = 9f;

    static readonly string[] BoredLines = { "Pfff... quelle journee.", "Personne aujourd'hui...", "Je devrais ouvrir un casino.", "Encore 6 heures..." };
    static readonly string[] ImpatientLines = { "Alors ? Tu payes ou tu admires ?", "La caisse c'est ici, mon gars.", "J'ai pas toute la nuit !" };

    enum State { AtRegister, GoingOut, Restocking, ComingBack, Serving, Throwing }
    State state = State.AtRegister;

    public bool AtRegister => state == State.AtRegister;
    public bool Busy => state == State.Serving || state == State.Throwing;
    // il voit son comptoir (a la caisse, en revenant ou en servant)
    public bool Watching => state == State.AtRegister || state == State.ComingBack || state == State.Serving;

    // interdit de service apres s'etre fait prendre a voler la caisse
    float banLeft;
    float shooCooldown;
    public bool Banned => banLeft > 0f;
    public string BanText => "LE VENDEUR REFUSE DE TE SERVIR  (" + Mathf.CeilToInt(banLeft) + " s)";

    public void CatchThief()
    {
        banLeft = 120f;
        anger += 2;
        Say("AU VOLEUR !! Rends ca ! Et je te sers plus, degage !", 4f);
        Trigger("Bloquer");
    }

    public void ShooFromCounter()
    {
        if (shooCooldown > 0f) return;
        shooCooldown = 6f;
        Say("Eh ! Qu'est-ce que tu fous derriere mon comptoir ?! Degage !", 3f);
    }

    Animator anim;
    TextMesh bubble;
    float bubbleTimer;
    float restockTimer;
    bool called;
    bool greeted;
    Transform player;
    Camera cam;
    float speedNow;
    float boredTimer;
    float impatientTimer;
    float theftCooldown;
    float throwTimer = 25f;
    int anger;
    public Vector2 throwInterval = new Vector2(22f, 40f);

    static readonly string[] PickLines = { "Qui c'est qui laisse trainer ca ?!", "C'est pas une poubelle ici !", "Tu crois que je vais ramasser ?" };
    static readonly string[] ThrowLines = { "Tiens, c'est a toi ca !", "Attrape, mon gars !", "Cadeau !" };
    static readonly string[] LaughLines = { "HAHA ! Dans le mille !", "En pleine tete !", "Ca t'apprendra !" };
    static readonly string[] HurtLines = { "AIE ! Tu vas me le payer !", "Oh ! Tu te crois ou la ?!", "Recommence et tu vas voir !" };
    bool Human => anim != null && anim.isHuman;

    void Awake()
    {
        Instance = this;
        anim = GetComponentInChildren<Animator>();
        if (GetComponent<ClerkTalk>() == null) gameObject.AddComponent<ClerkTalk>();
        restockTimer = Random.Range(restockInterval.x, restockInterval.y);
        boredTimer = Random.Range(boredInterval.x, boredInterval.y);
        BuildBubble();
    }

    void Start()
    {
        FirstPersonController p = FindAnyObjectByType<FirstPersonController>();
        if (p != null) player = p.transform;
        if (registerPoint != null)
        {
            transform.position = registerPoint.position;
            transform.rotation = registerPoint.rotation;
        }
    }

    // Main du vendeur (os de la main si personnage Mixamo, sinon point du mannequin)
    public Transform Hand
    {
        get
        {
            if (anim != null && anim.isHuman)
            {
                Transform h = anim.GetBoneTransform(HumanBodyBones.RightHand);
                if (h != null) return h;
            }
            return handAnchor != null ? handAnchor : transform;
        }
    }

    bool CustomerNear
    {
        get
        {
            if (player == null || registerPoint == null) return false;
            Vector3 d = player.position - registerPoint.position;
            d.y = 0f;
            return d.magnitude < customerRadius || (CustomerManager.Instance != null && CustomerManager.Instance.AnyWaitingAtRegister);
        }
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (anim != null) anim.SetFloat("Speed", speedNow / Mathf.Max(0.1f, walkSpeed));
        CheckTheft();
        if (banLeft > 0f) banLeft -= Time.deltaTime;
        if (shooCooldown > 0f) shooCooldown -= Time.deltaTime;

        // accueil quand on entre dans le magasin
        if (!greeted && player != null && player.position.z > 0.4f && player.position.z < 3f && Mathf.Abs(player.position.x) < 2f)
        {
            greeted = true;
            Say("Salut ! Bienvenue au Bro Market !");
        }
        if (player != null && player.position.z < -1f) greeted = false;

        switch (state)
        {
            case State.AtRegister:
                FacePlayerIfNear();
                bool unpaid = Inventory.Instance != null && Inventory.Instance.UnpaidCount > 0;
                bool needed = CustomerNear || unpaid;
                if (!needed && restockPoints != null && restockPoints.Length > 0)
                {
                    restockTimer -= Time.deltaTime;
                    if (restockTimer <= 0f) { StartCoroutine(RestockRoutine()); break; }
                }
                // il s'ennuie quand il n'y a personne
                if (!CustomerNear)
                {
                    boredTimer -= Time.deltaTime;
                    if (boredTimer <= 0f)
                    {
                        boredTimer = Random.Range(boredInterval.x, boredInterval.y);
                        if (Random.value < 0.4f) { Trigger("Fume"); Say("Petite pause clope...", 3f); }
                        else { Trigger("Ennui"); Say(BoredLines[Random.Range(0, BoredLines.Length)], 3.5f); }
                    }
                }
                // il s'impatiente si tu restes devant lui sans payer
                if (CustomerNear && unpaid)
                {
                    impatientTimer += Time.deltaTime;
                    if (impatientTimer > impatientAfter)
                    {
                        impatientTimer = -impatientAfter;
                        Trigger("Impatient");
                        Say(ImpatientLines[Random.Range(0, ImpatientLines.Length)], 3f);
                    }
                }
                else impatientTimer = 0f;
                // les dechets qui trainent : il en ramasse un et te le lance
                throwTimer -= Time.deltaTime;
                if (throwTimer <= 0f)
                {
                    Throwable target = FindLitter();
                    if (target != null && player != null) { StartCoroutine(ThrowRoutine(target)); break; }
                    throwTimer = 3f;
                }
                break;
            case State.Restocking:
            case State.GoingOut:
                if (called || CustomerNear) { called = false; StopAllCoroutines(); StartCoroutine(ReturnRoutine()); }
                break;
        }

        if (bubbleTimer > 0f)
        {
            bubbleTimer -= Time.deltaTime;
            if (bubbleTimer <= 0f) bubble.text = "";
        }
        if (bubble != null && cam != null)
            bubble.transform.rotation = Quaternion.LookRotation(bubble.transform.position - cam.transform.position);
    }

    public void Call()
    {
        if (state == State.AtRegister || state == State.ComingBack) return;
        called = true;
        Say("J'arrive, j'arrive !");
    }

    public void Say(string text, float seconds = 2.8f)
    {
        if (bubble == null) return;
        bubble.text = text;
        bubbleTimer = seconds;
    }

    void FacePlayerIfNear()
    {
        if (player == null || registerPoint == null) return;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        Quaternion target = CustomerNear && d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : registerPoint.rotation;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * 0.5f * Time.deltaTime);
        speedNow = Mathf.MoveTowards(speedNow, 0f, Time.deltaTime * 4f);
    }

    // ================= Deplacements =================

    void Trigger(string name)
    {
        if (Human) anim.SetTrigger(name);
    }

    // coupe une animation en cours (ennui, impatience...) avant de marcher
    void BackToLocomotion()
    {
        if (!Human) return;
        foreach (string t in new[] { "Ennui", "Impatient", "Lancer", "Bloquer", "Prendre", "Fume", "Fermer" }) anim.ResetTrigger(t);
        if (anim.GetCurrentAnimatorStateInfo(0).IsName("Deplacement") && !anim.IsInTransition(0)) return;
        anim.CrossFadeInFixedTime("Deplacement", 0.25f, 0);
    }

    IEnumerator WalkTo(Vector3 target)
    {
        BackToLocomotion();
        target.y = transform.position.y;
        float blocked = 0f;
        while (true)
        {
            Vector3 d = target - transform.position;
            d.y = 0f;
            if (d.magnitude < 0.05f) break;
            // il ne te rentre pas dedans : il attend que tu bouges
            if (player != null && blocked < 4f)
            {
                Vector3 toP = player.position - transform.position;
                toP.y = 0f;
                if (toP.magnitude < 1.0f && Vector3.Dot(d.normalized, toP.normalized) > 0.4f)
                {
                    blocked += Time.deltaTime;
                    speedNow = Mathf.MoveTowards(speedNow, 0f, Time.deltaTime * 8f);
                    if (anim != null) anim.SetFloat("Speed", 0f);
                    if (blocked > 1.2f && blocked - Time.deltaTime <= 1.2f) Say("Pousse-toi, mon gars.", 2f);
                    yield return null;
                    continue;
                }
            }
            Quaternion look = Quaternion.LookRotation(d);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
            speedNow = Mathf.MoveTowards(speedNow, walkSpeed, Time.deltaTime * 4f);
            transform.position = Vector3.MoveTowards(transform.position, target, speedNow * Time.deltaTime);
            yield return null;
        }
        transform.position = target;
    }

    IEnumerator TurnTo(Quaternion rot)
    {
        while (Quaternion.Angle(transform.rotation, rot) > 2f)
        {
            speedNow = Mathf.MoveTowards(speedNow, 0f, Time.deltaTime * 6f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, turnSpeed * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator RestockRoutine()
    {
        state = State.GoingOut;
        Say("Bon... un peu de reassort.");
        foreach (Transform w in exitPath) yield return WalkTo(w.position);
        Transform spot = restockPoints[Random.Range(0, restockPoints.Length)];
        yield return WalkTo(spot.position);
        yield return TurnTo(spot.rotation);
        state = State.Restocking;
        string pose = Random.value < 0.5f ? "RangeBas" : "Range";   // en bas ou en hauteur
        if (Human) anim.SetBool(pose, true);
        float t = Random.Range(5f, 9f);
        while (t > 0f)
        {
            t -= Time.deltaTime;
            speedNow = Mathf.MoveTowards(speedNow, 0f, Time.deltaTime * 6f);
            yield return null;
        }
        StopRestockPose();
        if (ShelfPickup.RestockAll() > 0) Say("Voila, les rayons sont pleins.", 2.5f);
        // il referme le meuble avant de repartir
        if (Human)
        {
            Trigger("Fermer");
            yield return new WaitForSeconds(2.5f);
        }
        yield return ReturnRoutine();
    }

    void StopRestockPose()
    {
        if (!Human) return;
        anim.SetBool("Range", false);
        anim.SetBool("RangeBas", false);
    }

    IEnumerator ReturnRoutine()
    {
        state = State.ComingBack;
        StopRestockPose();
        for (int i = exitPath.Length - 1; i >= 0; i--) yield return WalkTo(exitPath[i].position);
        yield return WalkTo(registerPoint.position);
        yield return TurnTo(registerPoint.rotation);
        state = State.AtRegister;
        restockTimer = Random.Range(restockInterval.x, restockInterval.y);
    }

    // Va chercher un article au mur derriere lui (ticket ou paquet), puis revient a la caisse.
    // onPicked est appele quand il a l'article en main.
    public IEnumerator ServeFrom(Vector3 wallPoint, System.Action onPicked, string line)
    {
        state = State.Serving;
        Say(line);
        Vector3 standAt = new Vector3(StoreLimits(wallPoint.x - 0.45f), registerPoint.position.y, wallPoint.z);
        yield return WalkTo(standAt);
        yield return TurnTo(Quaternion.LookRotation(new Vector3(1f, 0f, 0f)));
        Trigger("Prendre");
        yield return new WaitForSeconds(Human ? 1.0f : 0.5f);   // main tendue vers le mur
        onPicked?.Invoke();
        yield return new WaitForSeconds(Human ? 0.7f : 0.3f);
        yield return WalkTo(registerPoint.position);
        yield return TurnTo(registerPoint.rotation);
        state = State.AtRegister;
    }

    // Il te lance l'article par-dessus le comptoir
    public IEnumerator TossToPlayer(string line)
    {
        state = State.Serving;
        if (player != null)
        {
            Vector3 d = player.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) yield return TurnTo(Quaternion.LookRotation(d));
        }
        Say(line);
        Trigger("Lancer");
        yield return new WaitForSeconds(Human ? 2.2f : 0.4f);   // moment ou il lache l'objet
        state = State.AtRegister;
    }

    // ================= Dechets lances =================

    static bool BehindCounter(Vector3 p) { return StoreLayout.In(StoreLayout.BehindCounter, p); }
    static bool FrontZone(Vector3 p) { return StoreLayout.InAny(StoreLayout.ClerkReachable, p); }

    Throwable FindLitter()
    {
        Throwable best = null;
        float bestD = float.MaxValue;
        foreach (Throwable t in Throwable.All)
        {
            if (!t.Resting) continue;
            Vector3 p = t.transform.position;
            if (p.y > 0.6f || !(BehindCounter(p) || FrontZone(p))) continue;
            if (player != null && Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(player.position.x, 0f, player.position.z)) < 1.4f) continue;
            float d = (p - transform.position).sqrMagnitude;
            if (d < bestD) { bestD = d; best = t; }
        }
        return best;
    }

    IEnumerator ThrowRoutine(Throwable target)
    {
        state = State.Throwing;
        bool behind = BehindCounter(target.transform.position);
        bool viaWaypoint = !behind && target.transform.position.z < 2.5f;
        Vector3 waypoint = new Vector3(StoreLayout.ClerkWaypoint.x, transform.position.y, StoreLayout.ClerkWaypoint.z);
        Say(PickLines[Random.Range(0, PickLines.Length)], 3f);

        if (!behind) foreach (Transform w in exitPath) yield return WalkTo(w.position);
        if (viaWaypoint) yield return WalkTo(waypoint);

        bool ok = target != null && target.Resting;
        if (ok)
        {
            Vector3 tp = target.transform.position;
            Vector3 dir = tp - transform.position;
            dir.y = 0f;
            Vector3 stand = tp - (dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward) * 0.35f;
            yield return WalkTo(stand);
            ok = target != null && target.Resting && player != null && (player.position - transform.position).magnitude < 9f;
        }
        if (ok)
        {
            yield return FacePlayer();
            Trigger("Lancer");
            float pickAt = Human ? 0.85f : 0.2f;
            float releaseAt = Human ? 2.2f : 0.6f;
            float t = 0f;
            bool picked = false;
            while (t < releaseAt)
            {
                t += Time.deltaTime;
                FaceTowards(player.position, turnSpeed * 0.5f);
                if (!picked && t >= pickAt && target != null)
                {
                    if (!target.Resting) break;   // le joueur l'a pris avant lui
                    target.SetHeldWorld(Hand);
                    picked = true;
                }
                yield return null;
            }
            if (picked && target != null)
            {
                Vector3 from = Hand.position;
                Vector3 aim = Camera.main != null ? Camera.main.transform.position : player.position + Vector3.up * 1.6f;
                float T = Mathf.Clamp((aim - from).magnitude / 7f, 0.35f, 0.9f);
                Vector3 v = (aim - from) / T - 0.5f * Physics.gravity * T;
                target.transform.position = from;
                target.Launch(v, Throwable.Owner.Clerk);
                Collider mine = GetComponent<Collider>();
                Collider its = target.GetComponent<Collider>();
                if (mine != null && its != null) Physics.IgnoreCollision(mine, its);
                Say(ThrowLines[Random.Range(0, ThrowLines.Length)], 2.5f);
            }
            yield return new WaitForSeconds(0.8f);
        }

        // retour a la caisse
        if (!behind)
        {
            if (viaWaypoint) yield return WalkTo(waypoint);
            for (int i = exitPath.Length - 1; i >= 0; i--) yield return WalkTo(exitPath[i].position);
        }
        yield return WalkTo(registerPoint.position);
        yield return TurnTo(registerPoint.rotation);
        state = State.AtRegister;
        throwTimer = anger > 0 ? Random.Range(4f, 8f) : Random.Range(throwInterval.x, throwInterval.y) / Mathf.Max(1, Throwable.All.Count / 3);
        anger = Mathf.Max(0, anger - 1);
    }

    IEnumerator FacePlayer()
    {
        if (player == null) yield break;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f) yield return TurnTo(Quaternion.LookRotation(d));
    }

    void FaceTowards(Vector3 p, float speed)
    {
        Vector3 d = p - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), speed * Time.deltaTime);
    }

    // Le joueur m'a touche avec un dechet
    public void OnHitByPlayer(Throwable t)
    {
        Say(HurtLines[Random.Range(0, HurtLines.Length)], 3f);
        anger++;
        throwTimer = Mathf.Min(throwTimer, Random.Range(2.5f, 5f));
        if (state == State.AtRegister) Trigger("Bloquer");
        if (HeartRate.Instance != null) HeartRate.Instance.Spike(5f);
    }

    // J'ai touche le joueur
    public void OnHitPlayer()
    {
        Say(LaughLines[Random.Range(0, LaughLines.Length)], 2.5f);
    }

    // ================= Anti-vol =================
    // Si tu essaies de sortir avec des articles non payes, il te bloque.
    void CheckTheft()
    {
        if (theftCooldown > 0f) { theftCooldown -= Time.deltaTime; return; }
        if (player == null || Inventory.Instance == null || Inventory.Instance.UnpaidCount == 0) return;
        Vector3 p = player.position;
        if (!StoreLayout.In(StoreLayout.DoorZone, p)) return;

        theftCooldown = 2.5f;
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.position = new Vector3(Mathf.Clamp(p.x, -0.8f, 0.8f), p.y, StoreLayout.DoorPushBack.z);
        if (cc != null) cc.enabled = true;

        Say("EH ! Tu payes d'abord, mon gars !", 3f);
        Inventory.Instance.Message("PAYE TES ARTICLES A LA CAISSE");
        if (HeartRate.Instance != null) HeartRate.Instance.Spike(15f);
        if (state == State.AtRegister)
        {
            Vector3 d = player.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
            Trigger("Bloquer");
        }
        else Call();
    }

    static float StoreLimits(float x) { return Mathf.Clamp(x, 4.0f, 5.35f); }

    void BuildBubble()
    {
        GameObject go = new GameObject("Bulle");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 2.05f, 0f);
        bubble = go.AddComponent<TextMesh>();
        Font f = HudText.GameFont;
        bubble.font = f;
        go.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        bubble.anchor = TextAnchor.MiddleCenter;
        bubble.alignment = TextAlignment.Center;
        bubble.characterSize = 0.012f;
        bubble.fontSize = 64;
        bubble.color = Color.white;
        bubble.text = "";
    }
}
