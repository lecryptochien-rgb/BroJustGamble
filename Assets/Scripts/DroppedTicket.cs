using UnityEngine;

// Un ticket pose ou jete par terre : on peut le ramasser (F) tant qu'il n'a pas ete encaisse.
public class DroppedTicket : Interactable
{
    public override float Reach => 3f;

    public override string Prompt()
    {
        ScratchTicket st = ScratchTicket.Instance;
        if (st == null) return null;
        if (st.IsHolding) return "TU TIENS DEJA UN TICKET";
        return "RAMASSER LE TICKET";
    }

    public override void Interact()
    {
        ScratchTicket st = ScratchTicket.Instance;
        if (st != null && !st.IsHolding) st.PickUp(gameObject);
    }
}
