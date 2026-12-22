using UnityEngine;

// Un ticket expose. Regarder + F = l'acheter.
// viaClerk : il est derriere le comptoir, c'est le vendeur qui va le chercher.
public class TicketSlot : Interactable
{
    public int design;
    public Texture2D recto;
    public bool viaClerk;
    public float reach = 2.4f;

    public override float Reach => reach;

    public override bool ClickToUse => true;

    public override string Prompt()
    {
        ScratchTicket st = ScratchTicket.Instance;
        if (st == null) return null;
        int price = TicketCatalog.Prices[design];
        string name = TicketCatalog.Names[design];
        if (st.IsHolding) return "TU AS DEJA UN TICKET";
        if (ClerkAI.Instance != null && ClerkAI.Instance.Banned) return ClerkAI.Instance.BanText;
        if (Wallet.Instance != null && !Wallet.Instance.CanPay(price)) return "PAS ASSEZ D'ARGENT POUR « " + name + " » (" + TicketCatalog.PriceText(price) + ")";
        ClerkAI clerk = ClerkAI.Instance;
        if (viaClerk && clerk != null)
        {
            if (clerk.Busy) return "LE VENDEUR EST OCCUPE...";
            if (!clerk.AtRegister) return "APPELER LE VENDEUR";
            return "DEMANDER « " + name + " » AU VENDEUR  (" + TicketCatalog.PriceText(price) + ")";
        }
        return "ACHETER « " + name + " »  (" + TicketCatalog.PriceText(price) + ")";
    }

    public override void Interact()
    {
        ScratchTicket st = ScratchTicket.Instance;
        if (st == null || st.IsHolding) return;
        ClerkAI clerk = ClerkAI.Instance;
        if (clerk != null && clerk.Banned) { clerk.Say("T'as cru que j'allais te vendre des tickets ?!"); return; }
        if (viaClerk && clerk != null)
        {
            if (clerk.Busy) return;
            if (!clerk.AtRegister) { clerk.Call(); return; }
        }
        int price = TicketCatalog.Prices[design];
        if (Wallet.Instance != null && !Wallet.Instance.Pay(price)) return;
        if (viaClerk && clerk != null) st.OrderFromClerk(this, clerk);
        else
        {
            st.TakeFromDisplay(this);
            if (clerk != null && clerk.AtRegister) clerk.Say(price >= 20 ? "Oh, le gros jeu ! Bonne chance." : "Bonne chance, mon gars !");
        }
    }
}
