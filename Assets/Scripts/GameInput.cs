using UnityEngine;
using UnityEngine.InputSystem;

// Toutes les commandes du jeu passent par ici (clavier/souris OU boutons tactiles).
// Chaque appui n'est donne qu'a UN seul systeme : celui qui le "prend" en premier (Take...).
// L'ordre est fixe par les DefaultExecutionOrder : attraper > scanner > interagir.
[DefaultExecutionOrder(-1000)]
public class GameInput : MonoBehaviour
{
    public static GameInput Instance { get; private set; }

    public static Vector2 Move;          // -1..1
    public static Vector2 Look;          // degres a appliquer cette image
    public static bool Run;
    public static bool InteractDown, InteractHeld;
    public static bool PrimaryDown, PrimaryHeld;      // clic gauche / bouton ACTION
    public static bool SecondaryDown, SecondaryHeld;  // clic droit / bouton RETOUR
    public static bool DropDown;                      // G / bouton LACHER
    public static bool BreatheHeld;                   // R / bouton RESPIRER
    public static int SlotDown = -1;                  // 1-4 : choisir l'objet en main
    public static int Cycle;
    public static bool ViewToggleDown;                // V / bouton VUE : 1re ou 3e personne                          // molette : objet suivant / precedent
    public static bool TouchMode;                     // commandes tactiles affichees

    // le jeu accepte les commandes (souris capturee, ou tactile)
    public static bool Active => TouchMode || Cursor.lockState == CursorLockMode.Locked;

    public float mouseSensitivity = 0.1f;

    static bool interactTaken, primaryTaken, secondaryTaken, dropTaken;

    // boutons tactiles (remplis par TouchControls)
    public static Vector2 touchMove, touchLook;
    public static bool tInteract, tPrimary, tSecondary, tDrop, tBreathe, tRun, tView;
    static bool ptInteract, ptPrimary, ptSecondary, ptDrop, ptView;
    public static int tSlot = -1;

    void Awake()
    {
        Instance = this;
        TouchMode = Application.isMobilePlatform;
    }

    void Update()
    {
        interactTaken = primaryTaken = secondaryTaken = dropTaken = false;
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        // F1 dans l'editeur : afficher / cacher les commandes tactiles pour tester
        if (kb != null && kb.f1Key.wasPressedThisFrame) TouchMode = !TouchMode;

        Vector2 mv = Vector2.zero;
        Vector2 lk = Vector2.zero;
        bool run = false, iD = false, iH = false, pD = false, pH = false, sD = false, sH = false, dD = false, br = false;
        int slot = -1;
        int cycle = 0;
        bool view = false;

        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.zKey.isPressed) mv.y += 1f;
            if (kb.sKey.isPressed) mv.y -= 1f;
            if (kb.dKey.isPressed) mv.x += 1f;
            if (kb.aKey.isPressed || kb.qKey.isPressed) mv.x -= 1f;
            run = kb.leftShiftKey.isPressed;
            iD = kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
            iH = kb.fKey.isPressed || kb.eKey.isPressed;
            dD = kb.gKey.wasPressedThisFrame;
            view = kb.vKey.wasPressedThisFrame;
            br = kb.rKey.isPressed;
            sD = kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
            if (kb.digit1Key.wasPressedThisFrame) slot = 0;
            if (kb.digit2Key.wasPressedThisFrame) slot = 1;
            if (kb.digit3Key.wasPressedThisFrame) slot = 2;
            if (kb.digit4Key.wasPressedThisFrame) slot = 3;
        }
        if (mouse != null && !TouchMode)
        {
            if (Cursor.lockState == CursorLockMode.Locked) lk = mouse.delta.ReadValue() * mouseSensitivity;
            pD = mouse.leftButton.wasPressedThisFrame;
            pH = mouse.leftButton.isPressed;
            sD |= mouse.rightButton.wasPressedThisFrame;
            sH = mouse.rightButton.isPressed;
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel > 0.1f) cycle = -1; else if (wheel < -0.1f) cycle = 1;
        }

        if (TouchMode)
        {
            mv += touchMove;
            lk += touchLook;
            run |= tRun;
            iD |= tInteract && !ptInteract; iH |= tInteract;
            pD |= tPrimary && !ptPrimary; pH |= tPrimary;
            sD |= tSecondary && !ptSecondary; sH |= tSecondary;
            dD |= tDrop && !ptDrop;
            br |= tBreathe;
            if (tSlot >= 0) slot = tSlot;
            view |= tView && !ptView;
        }
        ptInteract = tInteract; ptPrimary = tPrimary; ptSecondary = tSecondary; ptDrop = tDrop; ptView = tView;
        tSlot = -1;
        touchLook = Vector2.zero;

        Move = Vector2.ClampMagnitude(mv, 1f);
        Look = lk;
        Run = run;
        InteractDown = iD; InteractHeld = iH;
        PrimaryDown = pD; PrimaryHeld = pH;
        SecondaryDown = sD; SecondaryHeld = sH;
        DropDown = dD;
        BreatheHeld = br;
        SlotDown = slot;
        Cycle = cycle;
        ViewToggleDown = view;
    }

    // Un appui n'est utilise qu'une fois par image
    public static bool TakeInteract() { if (!InteractDown || interactTaken) return false; interactTaken = true; return true; }
    public static bool TakePrimary() { if (!PrimaryDown || primaryTaken || !Active) return false; primaryTaken = true; return true; }
    public static bool TakeSecondary() { if (!SecondaryDown || secondaryTaken) return false; secondaryTaken = true; return true; }
    public static bool TakeDrop() { if (!DropDown || dropTaken) return false; dropTaken = true; return true; }
}
