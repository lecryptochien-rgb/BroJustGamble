using UnityEngine;

// Tout objet avec lequel on peut interagir (touche F) herite de cette classe.
public abstract class Interactable : MonoBehaviour
{
    // Texte affiche en bas de l'ecran quand on regarde l'objet. null = rien a faire.
    public abstract string Prompt();
    public abstract void Interact();
    // Distance max pour interagir
    public virtual float Reach => 2.4f;
    // true = on peut l'utiliser meme avec un objet en main (consigne, poubelle...)
    public virtual bool UsableWhileHolding => false;
    // true = un simple clic suffit (acheter, ramasser), comme dans KEEP GAMBLING ; F marche aussi
    public virtual bool ClickToUse => false;
}
