using UnityEngine;

// Sur le joueur : donne la vitesse de marche a l'animation du personnage Mixamo,
// et joue les gestes (prendre en rayon, payer, ramasser, lancer, sauter).
public class PlayerBody : MonoBehaviour
{
    public static PlayerBody Instance { get; private set; }

    Animator anim;
    CharacterController cc;
    bool wasGrounded = true;

    void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
        Transform body = transform.Find("Joueur_Mixamo");   // le corps (pas les bras de la camera)
        if (body != null) anim = body.GetComponent<Animator>();
    }

    // Joue un geste. start = ou commencer dans l'animation (0-1), pour sauter la preparation.
    public void Gesture(string state, float start = 0f)
    {
        if (anim == null || !anim.isHuman) return;
        int hash = Animator.StringToHash(state);
        if (!anim.HasState(0, hash)) return;
        anim.CrossFade(hash, 0.12f, 0, start);
    }

    void Update()
    {
        if (anim == null || cc == null) return;
        Vector3 v = cc.velocity;
        bool grounded = cc.isGrounded;
        if (wasGrounded && !grounded && v.y > 1f) Gesture("Saut", 0.25f);
        wasGrounded = grounded;
        v.y = 0f;
        anim.SetFloat("Speed", v.magnitude, 0.1f, Time.deltaTime);
    }
}
