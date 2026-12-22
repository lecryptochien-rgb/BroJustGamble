using UnityEngine;

// La caisse : on y paie les articles pris en rayon (F). Le vendeur doit etre la.
public class CheckoutCounter : Interactable
{
    public override string Prompt()
    {
        Inventory inv = Inventory.Instance;
        if (inv == null) return null;
        int n = inv.UnpaidCount;
        ClerkAI clerk = ClerkAI.Instance;
        if (n == 0) return null;   // on paie directement en prenant les articles
        if (clerk != null && !clerk.AtRegister) return clerk.Busy ? "LE VENDEUR EST OCCUPE..." : "APPELER LE VENDEUR";
        return "PAYER " + n + " ARTICLE" + (n > 1 ? "S" : "") + "  (" + inv.UnpaidTotal.ToString("0.00") + " $)";
    }

    public override void Interact()
    {
        Inventory inv = Inventory.Instance;
        if (inv == null || inv.UnpaidCount == 0) return;
        ClerkAI clerk = ClerkAI.Instance;
        if (clerk != null && !clerk.AtRegister) { if (!clerk.Busy) clerk.Call(); return; }
        float total = inv.UnpaidTotal;
        if (inv.PayAll() && PlayerBody.Instance != null) PlayerBody.Instance.Gesture("Payer", 0.2f);
        if (inv.UnpaidCount == 0 && total > 0f && clerk != null) clerk.Say("Ca fera " + total.ToString("0.00") + " $. Merci !");
    }
}
