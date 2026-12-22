using System.Collections.Generic;
using UnityEngine;

// Un dechet par terre (canette vide, bouteille, baton de glace...).
// Il reste au sol. On peut le ramasser (F) et le lancer (clic). Le vendeur peut aussi le ramasser et te le lancer.
[RequireComponent(typeof(Rigidbody))]
public class Throwable : Interactable
{
    public static readonly List<Throwable> All = new List<Throwable>();

    public enum Owner { None, Player, Clerk }
    public Owner thrownBy = Owner.None;    // qui l'a lance (pendant le vol)
    public bool held;                       // dans une main
    public string label = "DECHET";
    // un article lache (pas un dechet) : on le remet dans les mains en le reprenant
    public int itemId = -1;
    public int itemBrand;
    public int itemCigs;

    Rigidbody rb;
    float flightTime;

    public Rigidbody Body => rb != null ? rb : (rb = GetComponent<Rigidbody>());
    public bool InFlight => thrownBy != Owner.None && !held;
    public bool Resting => !held && thrownBy == Owner.None && Body.linearVelocity.sqrMagnitude < 0.02f;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public override float Reach => 2.6f;
    public override bool ClickToUse => true;

    public override string Prompt()
    {
        if (held) return null;
        if (itemId >= 0) return "REPRENDRE " + label;
        if (PlayerHands.Instance == null || !PlayerHands.Instance.CanPick) return null;
        return "RAMASSER " + label;
    }

    public override void Interact()
    {
        if (itemId >= 0)
        {
            Inventory inv = Inventory.Instance;
            if (inv != null && inv.Add(itemId, true, itemBrand))
            {
                if (ItemCatalog.Items[itemId].kind == ItemKind.CigarettePack) inv.SetLastCigs(itemCigs);
                inv.PlayPickSound();
                Destroy(gameObject);
            }
            return;
        }
        if (PlayerHands.Instance != null) PlayerHands.Instance.Hold(this);
    }

    public void SetHeld(Transform parent, Vector3 localPos)
    {
        held = true;
        thrownBy = Owner.None;
        Body.isKinematic = true;
        Body.detectCollisions = false;
        transform.SetParent(parent, false);
        transform.localPosition = localPos;
    }

    // Tenu par le vendeur : on garde la taille du monde (l'os de la main peut etre mis a l'echelle)
    public void SetHeldWorld(Transform hand)
    {
        held = true;
        thrownBy = Owner.None;
        Body.isKinematic = true;
        Body.detectCollisions = false;
        transform.position = hand.position;
        transform.SetParent(hand, true);
    }

    public void Launch(Vector3 velocity, Owner who)
    {
        held = false;
        transform.SetParent(null, true);
        Body.isKinematic = false;
        Body.detectCollisions = true;
        Body.linearVelocity = velocity;
        Body.angularVelocity = Random.insideUnitSphere * 10f;
        thrownBy = who;
        flightTime = 0f;
    }

    void Update()
    {
        if (!InFlight) return;
        flightTime += Time.deltaTime;
        if (flightTime > 4f || (flightTime > 0.4f && Body.linearVelocity.sqrMagnitude < 0.05f)) thrownBy = Owner.None;
    }

    void OnCollisionEnter(Collision c)
    {
        if (thrownBy == Owner.Player && c.collider.GetComponentInParent<ClerkAI>() is ClerkAI clerk)
            clerk.OnHitByPlayer(this);
        if (thrownBy == Owner.Player && c.collider.GetComponentInParent<CustomerAI>() is CustomerAI cust)
            cust.OnHit();
        if (thrownBy != Owner.None && flightTime > 0.15f && c.relativeVelocity.magnitude > 1.5f && PlayerHands.Instance != null)
            PlayerHands.Instance.PlayBonk(transform.position, Mathf.Clamp01(c.relativeVelocity.magnitude / 8f));
        if (thrownBy == Owner.Player) thrownBy = Owner.None;   // un seul impact compte
    }

    // Transforme n'importe quel objet en dechet lancable
    public static Throwable Make(GameObject go, string label)
    {
        Rigidbody r = go.GetComponent<Rigidbody>();
        if (r == null) r = go.AddComponent<Rigidbody>();
        r.mass = 0.1f;
        r.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Throwable t = go.GetComponent<Throwable>();
        if (t == null) t = go.AddComponent<Throwable>();
        t.label = label;
        return t;
    }
}
