using UnityEditor;
using UnityEngine;

// Refonte d'apres les 3 images de reference (entree, comptoir, Lounge) :
// plafond haut et technique (poutres), arche arrondie de la Lounge, 2 gondoles doubles + etagere murale,
// mur tabac derriere le comptoir, ecrans de tirage au-dessus du comptoir, enseigne suspendue au centre.
public static partial class StoreBuilder
{
    static void V2Rework()
    {
        V2Beams();
        V2Arch();
        V2Gondolas();
        V2WallShelf();
        V2TobaccoWall();
        V2CounterScreens();
        V2HangingSign();
    }

    static GameObject Cyl(Transform t, string n, Vector3 pos, Vector3 scale, Material m, Quaternion? rot = null)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(c.GetComponent<Collider>());
        c.name = n;
        c.transform.SetParent(t, false);
        c.transform.position = pos;
        c.transform.rotation = rot ?? Quaternion.identity;
        c.transform.localScale = scale;
        c.GetComponent<Renderer>().sharedMaterial = m;
        return c;
    }

    // Plafond technique : poutres en I noires tous les 2 m (comme sur l'image de l'entree)
    static void V2Beams()
    {
        Transform t = G("Poutres");
        Material beam = Mat("V2_Poutre", null, null, new Color(0.04f, 0.04f, 0.045f), 0.35f, 0.5f);
        for (float z = 1.25f; z < 20f; z += 2.5f)
        {
            PlainBox("PoutreAme", t, P(0f, V2H - 0.2f, z), new Vector3(30f, 0.3f, 0.05f), beam, false);
            PlainBox("PoutreAile", t, P(0f, V2H - 0.35f, z), new Vector3(30f, 0.02f, 0.16f), beam, false);
        }
    }

    // Arche arrondie de la Lounge (mur x = -3, ouverture z 3.5 a 5) avec tube neon qui suit la courbe, des deux cotes
    static void V2Arch()
    {
        Transform t = G("ArcheLounge");
        float zc = 6.25f, r = 1.25f, spring = 2.6f, xw = -6f, za = 5f, zb2 = 7.5f;
        int slices = 14;
        for (int i = 0; i < slices; i++)
        {
            float ya = spring + i * (r / slices), yb = ya + r / slices, ym = (ya + yb) / 2f;
            float hw = Mathf.Sqrt(Mathf.Max(0f, r * r - (ym - spring) * (ym - spring)));
            float wl = (zc - hw) - za;
            if (wl > 0.005f) PlainBox("ArcheRemplissage", t, P(xw, ym, za + wl / 2f), new Vector3(V2T, yb - ya + 0.002f, wl), mWallIn, true);
            if (wl > 0.005f) PlainBox("ArcheRemplissage", t, P(xw, ym, zb2 - wl / 2f), new Vector3(V2T, yb - ya + 0.002f, wl), mWallIn, true);
        }
        PlainBox("ArcheHaut", t, P(xw, (spring + r + V2H) / 2f, zc), new Vector3(V2T, V2H - spring - r, zb2 - za), mWallIn, true);
        // tube neon : montants droits + demi-cercle en segments, cote magasin et cote Lounge
        foreach (float x in new[] { -5.88f, -6.12f })
        {
            PlainBox("TubeArcheG", t, P(x, spring / 2f, za - 0.03f), new Vector3(0.045f, spring, 0.045f), mLedP, false);
            PlainBox("TubeArcheD", t, P(x, spring / 2f, zb2 + 0.03f), new Vector3(0.045f, spring, 0.045f), mLedP, false);
            int seg = 16;
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg, am = (a0 + a1) / 2f;
                float rr = r - 0.03f;
                Vector3 pm = new Vector3(x, spring + Mathf.Sin(am) * rr, zc - Mathf.Cos(am) * rr);
                float len = 2f * rr * Mathf.Sin((a1 - a0) / 2f) + 0.01f;
                GameObject s = PlainBox("TubeArcheCourbe", t, P(pm.x, pm.y, pm.z), new Vector3(0.045f, 0.045f, len), mLedP, false);
                s.transform.rotation = Quaternion.Euler(-(90f - am * Mathf.Rad2Deg), 0f, 0f);
            }
        }
    }

    // ---------------- Gondoles doubles (rayons centraux) ----------------

    static Material[] productMats;
    static Material ProductMat(System.Random rnd)
    {
        if (productMats == null)
        {
            Color[] c = { new Color(0.95f, 0.15f, 0.1f), new Color(1f, 0.6f, 0f), new Color(0.15f, 0.45f, 1f), new Color(0.2f, 0.75f, 0.2f),
                          new Color(0.75f, 0.2f, 0.95f), new Color(1f, 0.85f, 0.1f), new Color(0.1f, 0.8f, 0.85f), new Color(0.9f, 0.3f, 0.6f) };
            productMats = new Material[c.Length];
            for (int i = 0; i < c.Length; i++) productMats[i] = Mat("V2_Produit" + i, null, null, c[i], 0.65f, 0f, 0.05f);
        }
        return productMats[rnd.Next(productMats.Length)];
    }

    static void V2Gondolas()
    {
        Transform t = G("Gondoles");
        BuildGondolaV2(t, "Gondole1", -2.6f, 4f, 10f, 11);
        BuildGondolaV2(t, "Gondole2", 0.6f, 4f, 10f, 23);
        BuildGondolaV2(t, "Gondole3", 3.8f, 4f, 10f, 37);
    }

    static void BuildGondolaV2(Transform parent, string n, float x, float z0, float z1, int seed)
    {
        Transform t = new GameObject(n).transform;
        t.SetParent(parent, false);
        Material body = Mat("V2_GondoleNoire", null, null, new Color(0.035f, 0.035f, 0.04f), 0.45f, 0.3f);
        Material strip = Emissive("V2_BandePrix", new Color(0.9f, 0.92f, 1f), 0.6f);
        System.Random rnd = new System.Random(seed);
        float H = 1.6f, D = 1.2f, zc = (z0 + z1) / 2f, len = z1 - z0;
        PlainBox("Socle", t, P(x, 0.06f, zc), new Vector3(D - 0.06f, 0.12f, len), body, true);
        PlainBox("PanneauCentral", t, P(x, H / 2f, zc), new Vector3(0.05f, H, len), body, true);
        PlainBox("Chapeau", t, P(x, H + 0.02f, zc), new Vector3(0.12f, 0.04f, len), mSteel, false);
        foreach (float side in new[] { -1f, 1f })
        {
            PlainBox("LedSocle", t, P(x + side * (D / 2f - 0.02f), 0.1f, zc), new Vector3(0.012f, 0.012f, len), mLedP, false);
            for (int s = 0; s < 4; s++)
            {
                float y = 0.22f + s * 0.38f;
                float sx = x + side * (0.03f + 0.22f);
                PlainBox("Etagere", t, P(sx, y, zc), new Vector3(0.44f, 0.02f, len - 0.02f), body, false);
                PlainBox("BandePrix", t, P(x + side * 0.475f, y - 0.005f, zc), new Vector3(0.01f, 0.04f, len - 0.02f), strip, false);
                PlainBox("LedEtagere", t, P(x + side * 0.46f, y - 0.018f, zc), new Vector3(0.012f, 0.006f, len - 0.02f), mLedP, false);
                // produits : paquets serres en facade
                for (float z = z0 + 0.12f; z < z1 - 0.1f; z += 0.2f)
                {
                    Material pm = ProductMat(rnd);
                    float h = 0.18f + (float)rnd.NextDouble() * 0.12f;
                    PlainBox("Produit", t, P(x + side * 0.33f, y + 0.01f + h / 2f, z), new Vector3(0.12f, h, 0.17f), pm, false);
                }
            }
        }
        // tetes de gondole aux deux bouts
        foreach (float end in new[] { -1f, 1f })
        {
            float ze = end < 0 ? z0 - 0.22f : z1 + 0.22f;
            PlainBox("TeteGondole", t, P(x, H / 2f, ze + end * -0.2f), new Vector3(D, H, 0.05f), body, true);
            for (int s = 0; s < 4; s++)
            {
                float y = 0.22f + s * 0.38f;
                PlainBox("EtagereTete", t, P(x, y, ze), new Vector3(D - 0.06f, 0.02f, 0.4f), body, false);
                PlainBox("BandePrixTete", t, P(x, y - 0.005f, ze + end * 0.2f), new Vector3(D - 0.06f, 0.04f, 0.01f), strip, false);
                for (float xx = x - D / 2f + 0.12f; xx < x + D / 2f - 0.08f; xx += 0.19f)
                {
                    float h = 0.18f + (float)rnd.NextDouble() * 0.12f;
                    PlainBox("Produit", t, P(xx, y + 0.01f + h / 2f, ze + end * 0.05f), new Vector3(0.16f, h, 0.12f), ProductMat(rnd), false);
                }
            }
            PlainBox("LedTete", t, P(x, 0.1f, ze + end * 0.2f), new Vector3(D - 0.06f, 0.012f, 0.012f), mLedP, false);
        }
    }

    // Etagere murale entre l'arche et les frigos (mur gauche de la vente, comme sur l'image)
    static void V2WallShelf()
    {
        Transform t = G("EtagereMurale");
        Material body = Mat("V2_GondoleNoire", null, null, new Color(0.035f, 0.035f, 0.04f), 0.45f, 0.3f);
        Material strip = Emissive("V2_BandePrix", new Color(0.9f, 0.92f, 1f), 0.6f);
        System.Random rnd = new System.Random(41);
        float x = -5.9f, z0 = 8.4f, z1 = 13.3f, zc = (z0 + z1) / 2f;
        PlainBox("Fond", t, P(x + 0.02f, 1.0f, zc), new Vector3(0.04f, 2.0f, z1 - z0), body, true);
        for (int s = 0; s < 5; s++)
        {
            float y = 0.2f + s * 0.38f;
            PlainBox("Etagere", t, P(x + 0.22f, y, zc), new Vector3(0.4f, 0.02f, z1 - z0), body, false);
            PlainBox("BandePrix", t, P(x + 0.42f, y - 0.005f, zc), new Vector3(0.01f, 0.04f, z1 - z0), strip, false);
            for (float z = z0 + 0.12f; z < z1 - 0.1f; z += 0.2f)
            {
                float h = 0.18f + (float)rnd.NextDouble() * 0.12f;
                PlainBox("Produit", t, P(x + 0.25f, y + 0.01f + h / 2f, z), new Vector3(0.12f, h, 0.17f), ProductMat(rnd), false);
            }
        }
        PlainBox("Led", t, P(x + 0.4f, 0.06f, zc), new Vector3(0.012f, 0.012f, z1 - z0), mLedP, false);
    }

    // Mur tabac derriere le comptoir (mur x = 8), etageres eclairees + paquets, enseigne au-dessus
    static void V2TobaccoWall()
    {
        Transform t = G("MurTabac");
        Material body = Mat("V2_ComptoirNoir", null, null, new Color(0.035f, 0.035f, 0.04f), 0.55f, 0.15f);
        Material packs = Tex2D("V2_PaquetsTabac", "Paquets_Tabac.png", Color.white, 0.55f, 0f, 0.15f);
        Material ledW = Emissive("V2_LedBlanc", new Color(1f, 0.97f, 0.92f), 2.5f);
        float xw = 10f - V2T / 2f, z0 = 2f, z1 = 8.4f, zc = (z0 + z1) / 2f, len = z1 - z0;
        PlainBox("MeubleBas", t, P(xw - 0.25f, 0.45f, zc), new Vector3(0.5f, 0.9f, len), body, true);
        PlainBox("PlanMeubleBas", t, P(xw - 0.26f, 0.92f, zc), new Vector3(0.54f, 0.03f, len + 0.02f), mSteel, false);
        PlainBox("FondVitrine", t, P(xw - 0.02f, 1.7f, zc), new Vector3(0.04f, 1.5f, len), body, false);
        for (int s = 0; s < 5; s++)
        {
            float y = 1.05f + s * 0.29f;
            PlainBox("EtagereTabac", t, P(xw - 0.14f, y, zc), new Vector3(0.26f, 0.015f, len), body, false);
            packs.SetTextureScale("_BaseMap", new Vector2(len / 1.0f, 1f));
            Quad("RangeePaquets", t, P(xw - 0.2f, y + 0.1f, zc), new Vector2(len, 0.19f), Quaternion.Euler(0f, 90f, 0f), packs);
            PlainBox("LedTabac", t, P(xw - 0.27f, y + 0.27f, zc), new Vector3(0.01f, 0.01f, len), ledW, false);
        }
        PlainBox("ChapeauTabac", t, P(xw - 0.15f, 2.5f, zc), new Vector3(0.32f, 0.12f, len + 0.04f), body, false);
        Material sign = Cutout("V2_NeonTobacco", V2Tex + "Neon_Tobacco.png", 3f);
        Quad("NeonTobacco", t, P(xw - 0.32f, 2.6f, zc), new Vector2(3.2f, 0.4f), Quaternion.Euler(0f, 90f, 0f), sign);
    }

    // 3 ecrans de tirage suspendus au-dessus du comptoir, tournes vers les clients
    static void V2CounterScreens()
    {
        Transform t = G("EcransComptoir");
        Material frame = Mat("V2_CadreEcran", null, null, new Color(0.03f, 0.03f, 0.035f), 0.5f, 0.4f);
        string[] screens = { "Ecran_Numeros", "Ecran_Jackpot", "Ecran_Compte" };
        for (int i = 0; i < 3; i++)
        {
            float z = 2.5f + i * 2.0f, y = 3.1f;
            PlainBox("TigeEcran", t, P(7.1f, (y + V2H) / 2f, z), new Vector3(0.03f, V2H - y, 0.03f), frame, false);
            PlainBox("CadreEcran", t, P(7.1f, y, z), new Vector3(0.05f, 0.8f, 1.38f), frame, false);
            Quad(screens[i], t, P(7.07f, y, z), new Vector2(1.3f, 0.73f), Quaternion.Euler(0f, 90f, 0f),
                 Tex2D("V2_" + screens[i], screens[i] + ".png", Color.white, 0.7f, 0f, 1.4f));
        }
    }

    // Grande enseigne suspendue BRO JUST GAMBLE au centre de la vente (deux faces)
    static void V2HangingSign()
    {
        Transform t = G("EnseigneSuspendue");
        Material frame = Mat("V2_CadreEnseigne", null, null, new Color(0.05f, 0.05f, 0.06f), 0.6f, 0.7f);
        Material logo = Cutout("V2_EnseigneToit", "Assets/Art/Brand/BroJustGamble_logo_alpha.png", 1.2f);
        float y = 3.5f, z = 3.3f, x = 2f, w = 3.2f, h = 1.3f;
        foreach (float dx in new[] { -0.9f, 0.9f })
            PlainBox("Cable", t, P(x + dx, (y + h / 2f + V2H) / 2f, z), new Vector3(0.01f, V2H - y - h / 2f, 0.01f), frame, false);
        PlainBox("Caisson", t, P(x, y, z), new Vector3(w, h, 0.12f), frame, false);
        PlainBox("LedCaissonHaut", t, P(x, y + h / 2f, z), new Vector3(w, 0.02f, 0.14f), mLedC, false);
        PlainBox("LedCaissonBas", t, P(x, y - h / 2f, z), new Vector3(w, 0.02f, 0.14f), mLedC, false);
        float lw = h * 0.95f * 1215f / 1254f;
        Quad("LogoAvant", t, P(x, y, z - 0.065f), new Vector2(lw, h * 0.95f), Quaternion.identity, logo);
        Quad("LogoArriere", t, P(x, y, z + 0.065f), new Vector2(lw, h * 0.95f), Quaternion.Euler(0f, 180f, 0f), logo);
    }
}
