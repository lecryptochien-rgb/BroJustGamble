using UnityEngine;

// Fait venir des clients au Bro Market, de temps en temps (jusqu'a 3 en meme temps).
public class CustomerManager : MonoBehaviour
{
    public static CustomerManager Instance { get; private set; }

    public GameObject template;          // personnage modele (pose par le constructeur), desactive
    public int maxCustomers = 3;
    public Vector2 interval = new Vector2(18f, 40f);
    [Range(0f, 1f)] public float shoplifterChance = 0.12f;

    float timer = 6f;

    public bool AnyWaitingAtRegister
    {
        get
        {
            foreach (CustomerAI c in CustomerAI.All) if (c.WaitingClerk) return true;
            return false;
        }
    }

    void Awake() { Instance = this; }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(interval.x, interval.y);
        if (CustomerAI.All.Count >= maxCustomers) return;
        Spawn();
    }

    void Spawn()
    {
        Vector3 pos = new Vector3(Random.Range(-4f, 4f), 0f, -7f);
        GameObject go;
        if (template != null)
        {
            go = Instantiate(template);
            go.SetActive(true);
            Tint(go);
        }
        else go = Mannequin();
        go.name = "Client";
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(Vector3.forward);
        float s = Random.Range(0.94f, 1.06f);
        go.transform.localScale = Vector3.one * s;

        CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.height = 1.8f;
        cc.radius = 0.25f;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        CustomerAI ai = go.AddComponent<CustomerAI>();
        ai.Init(Random.value < shoplifterChance);
    }

    // chaque client un peu different (teinte des vetements)
    static void Tint(GameObject go)
    {
        Color c = new Color(Random.Range(0.75f, 1.05f), Random.Range(0.75f, 1.05f), Random.Range(0.75f, 1.05f));
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] ms = r.materials;
            foreach (Material m in ms)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            }
            r.materials = ms;
        }
    }

    // client provisoire si le personnage Mixamo n'est pas installe
    static GameObject Mannequin()
    {
        GameObject root = new GameObject("Client");
        Color shirt = Color.HSVToRGB(Random.value, 0.6f, 0.8f);
        Material top = Proc.Mat(shirt, 0.3f);
        Material jean = Proc.Mat(new Color(0.15f, 0.2f, 0.35f), 0.3f);
        Material skin = Proc.Mat(new Color(0.85f, 0.65f, 0.5f), 0.3f);
        Part(root.transform, PrimitiveType.Capsule, new Vector3(0f, 0.45f, 0f), new Vector3(0.3f, 0.45f, 0.25f), jean);
        Part(root.transform, PrimitiveType.Capsule, new Vector3(0f, 1.2f, 0f), new Vector3(0.42f, 0.36f, 0.26f), top);
        Part(root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.68f, 0f), new Vector3(0.22f, 0.25f, 0.22f), skin);
        return root;
    }

    static void Part(Transform p, PrimitiveType t, Vector3 pos, Vector3 scale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(t);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
    }
}
