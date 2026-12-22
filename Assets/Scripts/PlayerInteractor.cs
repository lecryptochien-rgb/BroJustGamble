using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Sur le joueur : regarde ce qu'il y a au centre de l'ecran, affiche "F  ACHETER ..." et declenche l'action.
[DefaultExecutionOrder(0)]
public class PlayerInteractor : MonoBehaviour
{
    public float reach = 2.4f;

    Camera cam;
    Text promptText;
    Image crosshair;
    Interactable current;
    public static Interactable Current { get; private set; }
    public static string CurrentPrompt { get; private set; }

    void Awake()
    {
        BuildHud();
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        current = null;
        bool busy = ScratchTicket.Instance != null && ScratchTicket.Instance.IsBusy;
        bool catching = PlayerHands.Instance != null && PlayerHands.Instance.CatchWindow;
        bool holding = PlayerHands.Instance != null && PlayerHands.Instance.Holding;
        if (cam != null && !busy && !catching && GameInput.Active)
        {
            Vector3 origin = FirstPersonArms.ThirdPerson ? FirstPersonArms.Instance.EyePosition : cam.transform.position;
            Ray ray = new Ray(origin, cam.transform.forward);
            // on prend le premier objet (du plus proche au plus loin) qui propose vraiment une action,
            // pour que la caisse ou une zone invisible ne cache pas le vendeur, un article...
            RaycastHit[] hits = Physics.RaycastAll(ray, 4f, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            foreach (RaycastHit hit in hits)
            {
                Interactable it = hit.collider.GetComponentInParent<Interactable>();
                if (it == null)
                {
                    if (!hit.collider.isTrigger) break;   // un mur ou un meuble bloque la vue
                    continue;
                }
                if (hit.distance > it.Reach || (holding && !it.UsableWhileHolding)) continue;
                if (string.IsNullOrEmpty(it.Prompt())) continue;
                current = it;
                break;
            }
        }

        Current = current;
        string p = current != null ? current.Prompt() : null;
        CurrentPrompt = p;
        promptText.text = string.IsNullOrEmpty(p) ? "" : p.StartsWith("#") ? p.Substring(1) : GameInput.TouchMode ? p : (current.ClickToUse ? "CLIC   " : "F   ") + p;
        crosshair.enabled = !busy;
        crosshair.color = string.IsNullOrEmpty(p) ? new Color(1f, 1f, 1f, 0.55f) : new Color(1f, 0.85f, 0.2f, 0.95f);

        if (current != null && !string.IsNullOrEmpty(p) && !p.StartsWith("#") && (GameInput.TakeInteract() || (current.ClickToUse && GameInput.TakePrimary())))
            current.Interact();
    }

    void BuildHud()
    {
        GameObject hud = new GameObject("HUD_Interaction", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 45;
        CanvasScaler s = hud.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;

        // le nom de ce qu'on vise, juste sous le viseur (comme KEEP GAMBLING)
        promptText = HudText.Make(hud.transform, "Action", 28, new Vector2(0.5f, 0.5f), new Vector2(0f, -55f), TextAnchor.MiddleCenter, Color.white);
        promptText.text = "";

        GameObject ch = new GameObject("Viseur", typeof(RectTransform), typeof(Image));
        ch.transform.SetParent(hud.transform, false);
        RectTransform r = ch.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(8f, 8f);
        crosshair = ch.GetComponent<Image>();
        crosshair.raycastTarget = false;
    }
}
