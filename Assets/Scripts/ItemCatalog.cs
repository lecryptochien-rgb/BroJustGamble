using UnityEngine;

// Articles qu'on peut prendre dans le magasin et utiliser (touches 1 a 4).
public enum ItemKind { Can, Bottle, IceCream, CigarettePack, Snack, Candy, Misc }

public class ItemDef
{
    public string name;
    public float price;
    public ItemKind kind;
    public float bpmPerSecond;   // effet sur le coeur (+ = accelere, - = calme)
    public float duration;       // secondes
    public int atlas;            // 0 canettes, 1 bouteilles, 2 produits divers, 3 cigarettes, 4 chips, 5 barres, 6 boites
    public int cell;             // case dans l'atlas
    public string effectText;
}

public static class ItemCatalog
{
    public static readonly string[] CigBrands =
    {
        "MALBOBRO", "MALBOBRO GOLD", "CAMOL", "LUCKY STRAKE", "WINSTOM", "GOLOISES", "PALL BALL", "CHESTERFOOL",
        "NEWPOUR", "KUUL", "FILIP MORISS", "DAVIDOUF", "ROTHMEN", "PARLEMENT", "L&N", "CAMOL BLUE",
    };

    public const int CigarettesPerPack = 20;
    public const int PuffsPerCigarette = 8;
    public const float BpmPerPuff = -12f;   // chaque bouffee fait vraiment redescendre

    public static readonly ItemDef[] Items =
    {
        new ItemDef { name = "VOLT ENERGY", price = 3f, kind = ItemKind.Can, bpmPerSecond = 4f, duration = 12f, atlas = 0, cell = 0, effectText = "+ COEUR  + CHANCE" },
        new ItemDef { name = "MONSTRE", price = 3f, kind = ItemKind.Can, bpmPerSecond = 5f, duration = 12f, atlas = 0, cell = 1, effectText = "+ COEUR  + CHANCE" },
        new ItemDef { name = "BRO RUSH", price = 4f, kind = ItemKind.Can, bpmPerSecond = 7f, duration = 10f, atlas = 0, cell = 2, effectText = "++ COEUR  ++ CHANCE" },
        new ItemDef { name = "TAURO", price = 3f, kind = ItemKind.Can, bpmPerSecond = 4.5f, duration = 12f, atlas = 0, cell = 3, effectText = "+ COEUR  + CHANCE" },
        new ItemDef { name = "JUS SOLEIL", price = 2f, kind = ItemKind.Bottle, bpmPerSecond = -8f, duration = 6f, atlas = 1, cell = 2, effectText = "-- COEUR (RAPIDE)" },
        new ItemDef { name = "EAU BRO", price = 1f, kind = ItemKind.Bottle, bpmPerSecond = -5f, duration = 6f, atlas = 1, cell = 4, effectText = "- COEUR" },
        new ItemDef { name = "THE GLACE", price = 2f, kind = ItemKind.Bottle, bpmPerSecond = -6f, duration = 6f, atlas = 1, cell = 6, effectText = "- COEUR" },
        new ItemDef { name = "GLACE POLAR", price = 2f, kind = ItemKind.IceCream, bpmPerSecond = -11f, duration = 5f, atlas = 2, cell = 15, effectText = "--- COEUR (TRES RAPIDE)" },
        new ItemDef { name = "PAQUET DE CIGARETTES", price = 12f, kind = ItemKind.CigarettePack, bpmPerSecond = 0f, duration = 0f, atlas = 3, cell = 0, effectText = "CALME LE COEUR (20 CIGARETTES)" },
        // 9+ : articles des rayons
        new ItemDef { name = "CROUSTI BRO", price = 2f, kind = ItemKind.Snack, bpmPerSecond = -3f, duration = 7f, atlas = 4, cell = 0, effectText = "- COEUR (GRIGNOTER CALME)" },
        new ItemDef { name = "MEGA CHIPS", price = 2f, kind = ItemKind.Snack, bpmPerSecond = -3f, duration = 7f, atlas = 4, cell = 1, effectText = "- COEUR (GRIGNOTER CALME)" },
        new ItemDef { name = "SNIKERZ", price = 1.5f, kind = ItemKind.Candy, bpmPerSecond = 3f, duration = 8f, atlas = 5, cell = 0, effectText = "+ COEUR (SUCRE)" },
        new ItemDef { name = "GOMMES COLA", price = 1f, kind = ItemKind.Candy, bpmPerSecond = 4f, duration = 6f, atlas = 6, cell = 9, effectText = "+ COEUR (SUCRE)" },
        new ItemDef { name = "SODA BRO", price = 2f, kind = ItemKind.Can, bpmPerSecond = 2.5f, duration = 8f, atlas = 0, cell = 5, effectText = "+ COEUR" },
        new ItemDef { name = "ICE KAFE", price = 3f, kind = ItemKind.Can, bpmPerSecond = 6f, duration = 8f, atlas = 0, cell = 12, effectText = "++ COEUR (CAFEINE)" },
        new ItemDef { name = "GRIZZLY BIERE", price = 3f, kind = ItemKind.Can, bpmPerSecond = -6f, duration = 8f, atlas = 0, cell = 8, effectText = "-- COEUR (ALCOOL)" },
        new ItemDef { name = "CRUNCH-O", price = 3f, kind = ItemKind.Misc, bpmPerSecond = 0f, duration = 0f, atlas = 6, cell = 0, effectText = "A LANCER" },
        new ItemDef { name = "LESSIV MAX", price = 4f, kind = ItemKind.Misc, bpmPerSecond = 0f, duration = 0f, atlas = 6, cell = 7, effectText = "A LANCER" },
        new ItemDef { name = "SODA BRO 50CL", price = 2f, kind = ItemKind.Bottle, bpmPerSecond = 2.5f, duration = 8f, atlas = 1, cell = 0, effectText = "+ COEUR" },
    };

    // Raccourcis pour le constructeur du magasin
    public const int Crousti = 9, MegaChips = 10, Snikerz = 11, Gommes = 12, SodaCan = 13, IceKafe = 14, Biere = 15, Cereales = 16, Lessive = 17, SodaBottle = 18, Volt = 0;

    public const int CigPackItem = 8;

    // Rectangle UV d'une case d'atlas
    public static Rect CellRect(int atlas, int cell)
    {
        switch (atlas)
        {
            case 0: return Grid(cell, 8, 2);   // canettes 8x2
            case 1: return Grid(cell, 8, 2);   // bouteilles 8x2
            case 2: return Grid(cell, 4, 4);   // produits divers 4x4 (glace)
            case 4: return Grid(cell, 4, 2);   // sachets de chips 4x2
            case 5: return Grid(cell, 2, 8);   // emballages de barres (moitie haute)
            case 6: return Grid(cell, 4, 4);   // boites 4x4
            default: return Grid(cell, 4, 4);  // paquets 4x4
        }
    }

    static Rect Grid(int cell, int cols, int rows)
    {
        int c = cell % cols, r = cell / cols;
        return new Rect((float)c / cols, 1f - (float)(r + 1) / rows, 1f / cols, 1f / rows);
    }
}
