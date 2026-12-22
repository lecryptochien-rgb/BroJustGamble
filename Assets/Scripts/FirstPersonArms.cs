using UnityEngine;

// Les bras du joueur a la premiere personne (comme dans tous les FPS) :
// une copie du personnage Mixamo est accrochee a la camera, la tete cachee, et sa main droite
// tient l'objet en main / la clope / le ticket. Elle suit le regard, donc on la voit toujours.
// V (ou le bouton VUE) : passer en vue a la 3e personne pour voir tout son personnage.
public class FirstPersonArms : MonoBehaviour
{
    public static FirstPersonArms Instance { get; private set; }
    public static bool ThirdPerson => Instance != null && Instance.third;

    public Vector3 armsOffset = new Vector3(0f, -1.58f, -0.07f);   // la tete du perso sur la camera
    public Vector3 thirdPersonOffset = new Vector3(0.45f, 1.85f, -2.4f);
    public float eyeHeight = 1.6f;

    Camera cam;
    GameObject arms;
    Renderer[] bodyRenderers;
    HandIK bodyIK;
    bool third;
    bool built;

    void Awake() { Instance = this; }

    void Start()
    {
        cam = Camera.main;
        Transform body = transform.Find("Joueur_Mixamo");
        if (body != null)
        {
            bodyRenderers = body.GetComponentsInChildren<Renderer>(true);
            bodyIK = body.GetComponent<HandIK>();
            if (bodyIK != null) bodyIK.enabled = false;   // ce sont les bras de la camera qui tiennent les objets
        }
        ApplyView();
    }

    void BuildArms()
    {
        built = true;
        if (cam == null || CustomerManager.Instance == null || CustomerManager.Instance.template == null) return;
        arms = Instantiate(CustomerManager.Instance.template, cam.transform);
        arms.name = "BrasFPS";
        arms.transform.localPosition = armsOffset;
        arms.transform.localRotation = Quaternion.identity;
        arms.transform.localScale = Vector3.one;
        arms.SetActive(true);
        foreach (Renderer r in arms.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;   // jamais coupe par la camera
        }
        Animator a = arms.GetComponent<Animator>();
        if (a != null) { a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
        if (arms.GetComponent<HandIK>() == null) arms.AddComponent<HandIK>();
        ApplyView();
    }

    bool HandsBusy =>
        (ScratchTicket.Instance != null && ScratchTicket.Instance.IsHolding)
        || (Inventory.Instance != null && Inventory.Instance.HasCigarette)
        || (PlayerHands.Instance != null && PlayerHands.Instance.Holding);

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (!built && cam != null) BuildArms();

        if (GameInput.ViewToggleDown) { third = !third; ApplyView(); }
        if (third && HandsBusy) { third = false; ApplyView(); }   // gratter, fumer, lancer : toujours a la 1re personne
    }

    void LateUpdate()
    {
        if (cam == null || cam.transform.parent != transform) return;
        Vector3 target = third ? thirdPersonOffset : new Vector3(0f, eyeHeight, 0f);
        cam.transform.localPosition = Vector3.Lerp(cam.transform.localPosition, target, Time.deltaTime * 10f);
    }

    void ApplyView()
    {
        if (arms != null) arms.SetActive(!third);
        if (bodyRenderers != null)
            foreach (Renderer r in bodyRenderers)
                if (r != null) r.shadowCastingMode = third ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
    }

    // point de depart du regard (pour viser les objets meme en vue 3e personne)
    public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;
}
