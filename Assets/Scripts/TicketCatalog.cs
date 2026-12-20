using UnityEngine;

// Liste des tickets a gratter du Bro Market : nom, prix, format (taille reelle) et zone a gratter.
// Les images sont dans Assets/Art/Store/ticket_N.png. Tickets ranges par prix : 1, 2, 3, 5, 10, 20, 30 $ (6 jeux par prix).
public static class TicketCatalog
{
    public static readonly int[] PriceTiers = { 1, 2, 3, 5, 10, 20, 30 };

    public static readonly string[] Names = { "LUCKY 7", "CERISE WILD", "HOT CASH", "BANCO !", "PIGGY BANK", "MINI BRO", "CASH BLAST", "BRO CASH", "BINGO BRO", "LUCKY CLOVER", "NEON NIGHTS", "DOUBLE DOUBLE", "TRIPLE 7", "CROSSWORD", "TIC TAC CASH", "FRUIT MACHINE", "LUCKY DICE", "3X LE CASH", "FAT CASH PAYOUT", "DIAMANT RUSH", "POKER FACE", "MONEY BAGS", "SUPER BONUS", "MEGA x100", "FAT STACK", "GOLD RUSH", "DIAMONDS", "CASINO NIGHT", "BLACK JACK", "CASH VAULT", "GOLDEN BRO", "JACKPOT ROYAL", "PLATINUM", "MILLION $ DREAM", "BIG SPIN", "HIGH ROLLER", "MILLIONNAIRE", "500 000 $ CASH", "ROYAL FLUSH", "DIAMOND KING", "GOLD LEGEND", "THE BIG ONE" };

    public static readonly int[] Prices = { 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 5, 5, 5, 5, 5, 5, 10, 10, 10, 10, 10, 10, 20, 20, 20, 20, 20, 20, 30, 30, 30, 30, 30, 30 };

    // Taille reelle du ticket en metres
    public static readonly float[] Widths = { 0.075f, 0.075f, 0.075f, 0.075f, 0.075f, 0.075f, 0.1f, 0.1f, 0.15f, 0.1f, 0.15f, 0.1f, 0.1f, 0.1f, 0.15f, 0.1f, 0.15f, 0.1f, 0.1f, 0.1f, 0.15f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.13f, 0.13f, 0.13f, 0.13f, 0.13f, 0.13f, 0.13f, 0.13f, 0.13f, 0.13f, 0.13f, 0.13f };
    public static readonly float[] Heights = { 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.15f, 0.15f, 0.1f, 0.15f, 0.1f, 0.15f, 0.15f, 0.15f, 0.1f, 0.15f, 0.1f, 0.15f, 0.15f, 0.15f, 0.1f, 0.15f, 0.15f, 0.15f, 0.15f, 0.15f, 0.15f, 0.15f, 0.15f, 0.15f, 0.195f, 0.195f, 0.195f, 0.195f, 0.195f, 0.195f, 0.195f, 0.195f, 0.195f, 0.195f, 0.195f, 0.195f };

    // Zone a gratter : centre U, centre V, taille U, taille V (0 a 1, origine en bas a gauche)
    public static readonly Vector4[] Areas =
    {
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.71f, 0.5f, 0.48f, 0.8f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.71f, 0.5f, 0.48f, 0.8f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.71f, 0.5f, 0.48f, 0.8f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.71f, 0.5f, 0.48f, 0.8f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.71f, 0.5f, 0.48f, 0.8f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f),
        new Vector4(0.5f, 0.3292f, 0.84f, 0.3784f)
    };

    // Gains possibles = prix x multiplicateur. Poids sur 1000.
    public static readonly int[] Multipliers = { 1, 2, 4, 10, 50, 200 };
    public static readonly int[] Weights = { 550, 250, 120, 60, 17, 3 };
    public const float WinChance = 0.22f;

    public static int Count => Names.Length;

    // Les 6 jeux d'un prix donne (indices dans le catalogue)
    public static int DesignOf(int priceTier, int k)
    {
        return priceTier * 6 + (k % 6);
    }

    public static string PriceText(int dollars)
    {
        return dollars.ToString("0") + ",00 $";
    }
}
