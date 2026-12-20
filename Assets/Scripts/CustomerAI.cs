using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Un client du Bro Market. Il arrive du parking, flane dans les rayons, achete un ticket au vendeur,
// le gratte devant toi (il gagne ou il rage et jette le ticket par terre), boit parfois une canette
// et la laisse trainer, puis repart. Certains volent un article...
//
// Avec lui tu peux (F) :
//   - de face : PARLER (astuces, rumeurs), puis lui DEMANDER UNE PIECE
//   - de dos  : MAINTENIR F pour lui FAIRE LES POCHES (risque !)
//   - si c'est un voleur qui s'enfuit : le PLAQUER (le vendeur te recompense)
public class CustomerAI : Interactable
{
    public static readonly List<CustomerAI> All = new List<CustomerAI>();

    public float walkSpeed = 1.25f;
    public float runSpeed = 3.6f;

    public string firstName;
    public float cash;
    public bool AtRegister { get; private set; }
    public bool WaitingClerk { get; private set; }
    public bool Fleeing { get; private set; }

    Animator anim;
    TextMesh bubble;
    float bubbleTimer;
    Transform player;
    Transform ticketProp;
    bool shoplifter;
    bool robbed;
    bool talked, begged;
    bool angry;
    float pickProgress;
    float detectTimer;
    float speedNow;

    static readonly string[] Names = { "Kevin", "Jessy", "Dylan", "Sonia", "Mehdi", "Brenda", "Tony", "Lola", "Steve", "Nadia", "Jordan", "Cindy" };
    static readonly string[] Tips =
    {
        "Le CASH BRO a 10 $, il parait qu'il a sorti 500 $ hier.",
        "Mon cousin dit : plus ton coeur bat vite, plus tu gagnes. Mais attention...",
        "Si t'as trop le coeur qui cogne, respire un coup. Ou une clope.",
        "Les canettes vides, la machine verte te les reprend. Petits sous.",
        "Mets ton fric a l'ATM, sinon tu le perds si tu fais un malaise.",
        "Le vendeur cherche toujours quelqu'un pour bosser. Demande-lui.",
        "Les tickets a 1 $ c'est pour les rats. Moi je joue gros.",
        "Le vendeur, quand il part ranger, il laisse sa caisse toute seule... je dis ca, je dis rien.",
        "Ice Kafe + Bro Rush, et tu sens la chance arriver. Ou la mort.",
        "Le loyer tombe toujours au pire moment, hein.",
    };
    static readonly string[] Wins = { "OUAIIIS !! J'AI GAGNE !", "LE TICKET EST GAGNANT !!", "MERCI BRO MARKET !!" };
    static readonly string[] Losses = { "Arnaque...", "Encore perdu, sa mere.", "Plus jamais. Enfin... demain.", "C'est truque ce truc." };

    public override float Reach => 2.2f;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Init(bool isShoplifter)
    {
        anim = GetComponentInChildren<Animator>();
        firstName = Names[Random.Range(0, Names.Length)];
        cash = Mathf.Round(Random.Range(5f, 45f));
        shoplifter = isShoplifter;
        BuildBubble();
        FirstPersonController p = FindAnyObjectByType<FirstPersonController>();
        if (p != null) player = p.transform;
        StartCoroutine(Life());
    }

    // ================= Interactions avec le joueur =================

    bool PlayerBehind
    {
        get
        {
            if (player == null) return false;
            Vector3 d = player.position - transform.position;
            d.y = 0f;
            return Vector3.Dot(transform.forward, d.normalized) < -0.35f;
        }
    }

    public override string Prompt()
    {
        if (Fleeing && shoplifter) return "PLAQUER LE VOLEUR !";
        if (angry || Fleeing) return null;
        if (PlayerBehind && !robbed && cash > 0f) return pickProgress > 0f ? "#FAIRE LES POCHES...  " + Mathf.RoundToInt(pickProgress / 1.6f * 100f) + " %" : "#MAINTIENS F : FAIRE LES POCHES DE " + firstName.ToUpperInvariant();
        if (!talked) return "PARLER A " + firstName.ToUpperInvariant();
        if (!begged) return "DEMANDER UNE PIECE A " + firstName.ToUpperInvariant();
        return null;
    }

    public override void Interact()
    {
        if (Fleeing && shoplifter) { Tackled(); return; }
        if (!talked)
        {
            talked = true;
            FacePlayerNow();
            Objectives.talkedToCustomer = true;
            Say(Tips[Random.Range(0, Tips.Length)], 5f);
            return;
        }
        if (!begged)
        {
            begged = true;
            FacePlayerNow();
            if (Random.value < 0.4f && cash > 1f)
            {
                float give = Random.value < 0.8f ? 0.5f : 2f;
                cash -= give;
                if (Wallet.Instance != null) Wallet.Instance.Add(give);
                Say("Tiens, va. Joue pas tout.", 3f);
            }
            else Say(Random.value < 0.5f ? "Va bosser, toi." : "J'ai pas de monnaie, desole.", 3f);
        }
    }

    void Update()
    {
        if (anim != null) anim.SetFloat("Speed", speedNow, 0.1f, Time.deltaTime);
        if (bubbleTimer > 0f) { bubbleTimer -= Time.deltaTime; if (bubbleTimer <= 0f) bubble.text = ""; }
        Camera cam = Camera.main;
        if (bubble != null && cam != null) bubble.transform.rotation = Quaternion.LookRotation(bubble.transform.position - cam.transform.position);

        // faire les poches (maintenir F)
        bool picking = PlayerInteractor.Current == this && GameInput.InteractHeld && PlayerBehind && !robbed && !angry && !Fleeing;
        if (picking)
        {
            pickProgress += Time.deltaTime;
            if (HeartRate.Instance != null) HeartRate.Instance.AddEffect(5f, Time.deltaTime);
            detectTimer -= Time.deltaTime;
            if (detectTimer <= 0f)
            {
                detectTimer = 0.4f;
                if (Random.value < 0.1f) { CaughtPickpocket(); return; }
            }
            if (pickProgress >= 1.6f)
            {
                robbed = true;
                pickProgress = 0f;
                float got = cash;
                cash = 0f;
                if (Wallet.Instance != null) Wallet.Instance.Add(got);
                if (Inventory.Instance != null) Inventory.Instance.Message("+" + got.ToString("0") + " $  PIQUES A " + firstName.ToUpperInvariant() + " !");
                if (HeartRate.Instance != null) HeartRate.Instance.Spike(10f);
            }
        }
        else pickProgress = Mathf.Max(0f, pickProgress - Time.deltaTime * 2f);
    }

    void CaughtPickpocket()
    {
        pickProgress = 0f;
        angry = true;
        FacePlayerNow();
        Say("AU VOLEUR !! Il me fait les poches !", 3.5f);
        if (HeartRate.Instance != null) HeartRate.Instance.Spike(20f);
        ClerkAI clerk = ClerkAI.Instance;
        if (clerk != null && clerk.Watching && Vector3.Distance(clerk.transform.position, transform.position) < 10f)
        {
            clerk.CatchThief();
            if (Wallet.Instance != null) Wallet.Instance.Pay(Mathf.Min(20f, Wallet.Instance.Money));
            if (Inventory.Instance != null) Inventory.Instance.Message("LE VENDEUR A TOUT VU  -20 $");
        }
        StopAllCoroutines();
        StartCoroutine(LeaveRoutine(true));
    }

    void Tackled()
    {
        Fleeing = false;
        shoplifter = false;
        StopAllCoroutines();
        speedNow = 0f;
        Say("Ok ok ! Je le rends !", 3f);
        if (HeartRate.Instance != null) HeartRate.Instance.Spike(8f);
        ClerkAI clerk = ClerkAI.Instance;
        if (clerk != null) clerk.Say("Bien joue ! Tiens, 15 $ pour toi.", 3f);
        if (Wallet.Instance != null) Wallet.Instance.Add(15f);
        StartCoroutine(LeaveRoutine(false));
    }

    // touche par un objet lance
    public void OnHit()
    {
        if (Fleeing && shoplifter) { Tackled(); return; }
        angry = true;
        FacePlayerNow();
        Say(Random.value < 0.5f ? "AIE ! T'es malade ?!" : "Oh ! Tu veux te battre ?!", 3f);
        StopAllCoroutines();
        StartCoroutine(LeaveRoutine(true));
    }

    // ================= Vie du client =================

    IEnumerator Life()
    {
        yield return WalkTo(new Vector3(Random.Range(-0.4f, 0.4f), 0f, -1.2f));
        yield return WalkTo(new Vector3(Random.Range(-0.3f, 0.3f), 0f, 1.0f));
        if (Random.value < 0.5f) Say(Random.value < 0.5f ? "Salut !" : "Yo.", 2f);
        yield return WalkTo(new Vector3(Random.Range(-1f, 1f), 0f, 1.8f));

        int acts = Random.Range(1, 3);
        bool bought = false;
        for (int i = 0; i < acts; i++)
        {
            if (!bought && Random.value < 0.75f) { bought = true; yield return BuyAndScratch(); }
            else yield return Browse();
        }
        if (!bought && Random.value < 0.5f) yield return BuyAndScratch();
        if (shoplifter) yield return Browse();
        yield return LeaveRoutine(false);
    }

    IEnumerator Browse()
    {
        float[] aisles = { -4.8f, -2.5f, -0.25f };
        float ax = aisles[Random.Range(0, aisles.Length)];
        yield return WalkTo(new Vector3(ax, 0f, 2.2f));
        yield return WalkTo(new Vector3(ax, 0f, Random.Range(3.2f, 7.2f)));
        yield return TurnTo(Random.value < 0.5f ? Vector3.left : Vector3.right);
        Gesture("Prendre", 0.15f);
        yield return Wait(Random.Range(3f, 6f));
        yield return WalkTo(new Vector3(ax, 0f, 2.2f));
    }

    IEnumerator BuyAndScratch()
    {
        // regarde la vitrine
        yield return WalkTo(new Vector3(2.45f, 0f, Random.Range(1.3f, 2.4f)));
        yield return TurnTo(Vector3.right);
        yield return Wait(Random.Range(1.5f, 3f));

        // file d'attente a la caisse
        Vector3 spot = new Vector3(2.45f, 0f, 3.4f);
        foreach (CustomerAI c in All) if (c != this && c.AtRegister) spot = new Vector3(1.9f, 0f, 3.0f);
        yield return WalkTo(spot);
        yield return TurnTo(Vector3.right);
        AtRegister = true;
        WaitingClerk = true;
        float wait = 0f;
        ClerkAI clerk = ClerkAI.Instance;
        while (clerk != null && (!clerk.AtRegister || clerk.Busy) && wait < 25f)
        {
            if (wait > 6f && Mathf.Repeat(wait, 8f) < Time.deltaTime) clerk.Call();
            wait += Time.deltaTime;
            yield return null;
        }
        WaitingClerk = false;
        if (wait >= 25f)
        {
            Say("Y'a jamais personne ici !", 3f);
            AtRegister = false;
            yield break;
        }
        int price = new[] { 1, 2, 5, 5, 10, 20 }[Random.Range(0, 6)];
        if (robbed || cash < price)
        {
            Say(robbed ? "Hein ?! Mon portefeuille ! On m'a vole !" : "Ah... j'ai pas assez.", 3.5f);
            if (clerk != null) clerk.Say(robbed ? "Fais gaffe aux pickpockets..." : "Reviens quand t'auras des sous.", 3f);
            AtRegister = false;
            yield break;
        }
        cash -= price;
        if (clerk != null) clerk.Say("Un ticket a " + price + " $ ? Bonne chance mon gars.", 3f);
        Gesture("Prendre", 0.15f);
        yield return Wait(1f);
        HoldTicket(true);
        AtRegister = false;

        // il gratte un peu plus loin
        yield return WalkTo(new Vector3(Random.Range(-0.8f, 1.8f), 0f, Random.Range(1.4f, 2.4f)));
        float t = Random.Range(4f, 7f);
        while (t > 0f)
        {
            t -= Time.deltaTime;
            if (ticketProp != null) ticketProp.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 25f) * 4f, 0f, 0f);
            yield return null;
        }
        bool win = Random.value < 0.25f;
        if (win)
        {
            int prize = price * new[] { 1, 2, 2, 4, 10 }[Random.Range(0, 5)];
            Say(Wins[Random.Range(0, Wins.Length)] + "  +" + prize + " $", 3.5f);
            Gesture("Saut", 0.25f);
            if (player != null && Vector3.Distance(player.position, transform.position) < 6f && HeartRate.Instance != null) HeartRate.Instance.Spike(6f);
            yield return Wait(1.5f);
            HoldTicket(false);
            cash += prize;
        }
        else
        {
            Say(Losses[Random.Range(0, Losses.Length)], 3f);
            yield return Wait(0.8f);
            HoldTicket(false);
            DropLitterPaper();
        }
    }

    IEnumerator LeaveRoutine(bool hurry)
    {
        float speed = hurry ? runSpeed * 0.8f : walkSpeed;
        if (shoplifter && !angry)
        {
            // le voleur : il file sans payer
            ClerkAI clerk = ClerkAI.Instance;
            if (clerk != null) clerk.Say("EH ! Tu payes ca ! AU VOLEUR !", 3.5f);
            Say("Ciao les nazes !", 2f);
            Fleeing = true;
            speed = runSpeed;
        }
        else if (Random.value < 0.3f && Inventory.Instance != null)
        {
            // il a bu une canette, il la laisse par terre
            Inventory.Instance.SpawnLitter(transform.position + transform.forward * 0.4f + Vector3.up * 0.3f);
        }
        yield return WalkTo(new Vector3(Random.Range(-0.3f, 0.3f), 0f, 1.0f), speed);
        yield return WalkTo(new Vector3(Random.Range(-0.3f, 0.3f), 0f, -1.2f), speed);
        yield return WalkTo(new Vector3(Random.Range(-5f, 5f), 0f, -7f), speed);
        Destroy(gameObject);
    }

    // ================= Deplacement =================

    IEnumerator WalkTo(Vector3 target, float speed = -1f)
    {
        if (speed < 0f) speed = walkSpeed;
        target.y = transform.position.y;
        float stuck = 0f;
        while (true)
        {
            Vector3 d = target - transform.position;
            d.y = 0f;
            if (d.magnitude < 0.08f) break;
            // ne marche pas dans le joueur : il attend ("pardon")
            if (player != null && !Fleeing)
            {
                Vector3 toP = player.position - transform.position;
                toP.y = 0f;
                if (toP.magnitude < 0.75f && Vector3.Dot(d.normalized, toP.normalized) > 0.5f)
                {
                    speedNow = Mathf.MoveTowards(speedNow, 0f, Time.deltaTime * 6f);
                    stuck += Time.deltaTime;
                    if (stuck > 1.5f && bubbleTimer <= 0f) Say("Pardon...", 1.5f);
                    if (stuck < 4f) { yield return null; continue; }
                }
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 420f * Time.deltaTime);
            speedNow = Mathf.MoveTowards(speedNow, speed, Time.deltaTime * 5f);
            transform.position = Vector3.MoveTowards(transform.position, target, speedNow * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator TurnTo(Vector3 dir)
    {
        Quaternion q = Quaternion.LookRotation(dir);
        while (Quaternion.Angle(transform.rotation, q) > 3f)
        {
            speedNow = Mathf.MoveTowards(speedNow, 0f, Time.deltaTime * 6f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, q, 360f * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator Wait(float s)
    {
        while (s > 0f) { s -= Time.deltaTime; speedNow = Mathf.MoveTowards(speedNow, 0f, Time.deltaTime * 6f); yield return null; }
    }

    void FacePlayerNow()
    {
        if (player == null) return;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
    }

    void Gesture(string state, float start)
    {
        if (anim == null || !anim.isHuman) return;
        int h = Animator.StringToHash(state);
        if (anim.HasState(0, h)) anim.CrossFade(h, 0.12f, 0, start);
    }

    // ================= Accessoires =================

    void HoldTicket(bool on)
    {
        if (!on) { if (ticketProp != null) Destroy(ticketProp.gameObject); ticketProp = null; return; }
        Transform hand = transform;
        Vector3 off = new Vector3(0.25f, 1.15f, 0.3f);
        if (anim != null && anim.isHuman && anim.GetBoneTransform(HumanBodyBones.RightHand) != null)
        {
            hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            off = Vector3.zero;
        }
        GameObject g = Proc.Box(null, "TicketClient", Vector3.zero, new Vector3(0.1f, 0.15f, 0.003f),
            Proc.Mat(Color.HSVToRGB(Random.value, 0.7f, 0.95f), 0.4f));
        g.transform.position = hand == transform ? transform.TransformPoint(off) : hand.position;
        g.transform.rotation = transform.rotation;
        g.transform.SetParent(hand, true);
        ticketProp = g.transform;
    }

    void DropLitterPaper()
    {
        GameObject g = new GameObject("TicketFroisse");
        g.transform.position = transform.position + transform.forward * 0.4f + Vector3.up * 1f;
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ball.GetComponent<Collider>());
        ball.transform.SetParent(g.transform, false);
        ball.transform.localScale = new Vector3(0.06f, 0.05f, 0.055f);
        ball.GetComponent<Renderer>().sharedMaterial = Proc.Mat(new Color(0.9f, 0.85f, 0.6f), 0.2f);
        SphereCollider sc = g.AddComponent<SphereCollider>();
        sc.radius = 0.03f;
        Throwable t = Throwable.Make(g, "LE TICKET FROISSE");
        t.Body.linearVelocity = transform.forward * 1.5f + Vector3.up * 1f;
    }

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
        bubble.characterSize = 0.011f;
        bubble.fontSize = 64;
        bubble.color = new Color(1f, 0.95f, 0.8f);
        bubble.text = "";
    }

    public void Say(string text, float seconds)
    {
        if (bubble == null) return;
        bubble.text = firstName != null ? firstName + " : " + text : text;
        bubbleTimer = seconds;
    }
}
