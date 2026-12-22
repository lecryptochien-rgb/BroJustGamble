using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Finitions du nouveau magasin : etalonnage neutre, sols textures, plafond technique et suspensions,
// frigos remplis, Lucky Lounge habillee comme l'image de reference.
public static partial class StoreBuilder
{
    const string V2Tex = "Assets/Art/Brand/v2/";
    const string V2MeshDir = "Assets/Generated/StoreV2";
    static int v2MeshCount;

    // Boite dont la texture se repete tous les 'tile' metres (maillage sauve dans son propre dossier)
    static GameObject TiledBoxV2(string n, Transform parent, Vector3 center, Vector3 size, Material m, float tile)
    {
        if (!AssetDatabase.IsValidFolder(V2MeshDir)) AssetDatabase.CreateFolder("Assets/Generated", "StoreV2");
        GameObject go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        Mesh mesh = BuildBoxMesh(size, tile, center);
        v2MeshCount++;
        mesh.name = n + "_" + v2MeshCount;
        AssetDatabase.CreateAsset(mesh, V2MeshDir + "/" + mesh.name + ".asset");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        go.AddComponent<BoxCollider>().size = size;
        return go;
    }

    static void V2ResetMeshes()
    {
        if (AssetDatabase.IsValidFolder(V2MeshDir)) AssetDatabase.DeleteAsset(V2MeshDir);
        AssetDatabase.CreateFolder("Assets/Generated", "StoreV2");
        v2MeshCount = 0;
    }

    // Etalonnage neutre et froid (l'ancien magasin a un filtre chaud qui jaunit l'inox et les blancs)
    static void V2PostProcess()
    {
        string path = GenDir + "/PostProcess_V2.asset";
        AssetDatabase.DeleteAsset(path);
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        Tonemapping tone = AddComp<Tonemapping>(profile);
        tone.mode.Override(TonemappingMode.ACES);
        Bloom bloom = AddComp<Bloom>(profile);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(1.3f);
        bloom.scatter.Override(0.65f);
        ColorAdjustments ca = AddComp<ColorAdjustments>(profile);
        ca.postExposure.Override(0.45f);
        ca.contrast.Override(18f);
        ca.saturation.Override(14f);
        ca.colorFilter.Override(Color.white);
        WhiteBalance wb = AddComp<WhiteBalance>(profile);
        wb.temperature.Override(-6f);
        wb.tint.Override(4f);
        Vignette vig = AddComp<Vignette>(profile);
        vig.intensity.Override(0.22f);
        EditorUtility.SetDirty(profile);
        GameObject vgo = new GameObject("PostProcess_V2");
        vgo.transform.SetParent(v2, false);
        Volume v = vgo.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 20f;
        v.sharedProfile = profile;
    }

    static Material Tex2D(string name, string file, Color tint, float smooth, float metal, float glow = 0f)
    {
        return Mat(name, null, null, tint, smooth, metal, glow, V2Tex + file);
    }

    static void V2Dressing()
    {
        V2CeilingDetails();
        V2Coolers();
        V2WallDecor();
        V2LoungeDressing();
        V2Rework();
    }

    // ---------------- Plafond technique + suspensions ----------------

    static void V2CeilingDetails()
    {
        Transform t = G("PlafondTechnique");
        Material duct = Mat("V2_Gaine", null, null, new Color(0.05f, 0.05f, 0.055f), 0.35f, 0.6f);
        foreach (float x in new[] { -1f, 5f })
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = "Gaine";
            g.transform.SetParent(t, false);
            g.transform.position = P(x, V2H - 0.3f, 7f);
            g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            g.transform.localScale = new Vector3(0.42f, 6.8f, 0.42f);
            g.GetComponent<Renderer>().sharedMaterial = duct;
        }
        // suspensions : abat-jour noir, disque lumineux, vraie lumiere
        Material shade = Mat("V2_AbatJour", null, null, new Color(0.03f, 0.03f, 0.03f), 0.5f, 0.7f);
        Material bulb = Emissive("V2_Ampoule", new Color(1f, 0.9f, 0.75f), 6f);
        Vector3[] pend = {
            new Vector3(-1f, 0f, 5f), new Vector3(-1f, 0f, 8.5f), new Vector3(2.2f, 0f, 5f), new Vector3(2.2f, 0f, 8.5f), new Vector3(5.3f, 0f, 3f), new Vector3(5.3f, 0f, 9.5f),  // allees
            new Vector3(7.8f, 0f, 2.5f), new Vector3(7.8f, 0f, 4.5f), new Vector3(7.8f, 0f, 6.5f),                                  // comptoir
            new Vector3(-12.9f, 0f, 5f), new Vector3(-12.9f, 0f, 7.5f), new Vector3(-12.9f, 0f, 10f)                                // bar
        };
        foreach (Vector3 p in pend)
        {
            float y = V2H - 0.75f;
            PlainBox("Cable", t, P(p.x, (y + V2H) / 2f, p.z), new Vector3(0.008f, V2H - y, 0.008f), shade, false);
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.name = "AbatJour";
            c.transform.SetParent(t, false);
            c.transform.position = P(p.x, y, p.z);
            c.transform.localScale = new Vector3(0.28f, 0.09f, 0.28f);
            c.GetComponent<Renderer>().sharedMaterial = shade;
            GameObject d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(d.GetComponent<Collider>());
            d.name = "Ampoule";
            d.transform.SetParent(t, false);
            d.transform.position = P(p.x, y - 0.095f, p.z);
            d.transform.localScale = new Vector3(0.22f, 0.006f, 0.22f);
            d.GetComponent<Renderer>().sharedMaterial = bulb;
            GameObject lg = new GameObject("LumiereSuspension");
            lg.transform.SetParent(t, false);
            lg.transform.position = P(p.x, y - 0.12f, p.z);
            lg.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 95f;
            l.range = 4.5f;
            l.intensity = 3.2f;
            l.color = new Color(1f, 0.9f, 0.78f);
            l.shadows = LightShadows.Soft;
        }
    }

    // ---------------- Frigos : portes vitrees, fond lumineux, etageres de bouteilles ----------------

    static void V2Coolers()
    {
        Transform t = G("Frigos");
        Material back = Emissive("V2_FondFrigo", new Color(0.85f, 0.95f, 1f), 1.8f);
        Material frame = Mat("V2_CadreFrigo", null, null, new Color(0.06f, 0.06f, 0.07f), 0.5f, 0.6f);
        Material shelf = Mat("V2_EtagereFrigo", null, null, new Color(0.8f, 0.82f, 0.85f), 0.6f, 0.4f);
        Color[] cols = { new Color(0.9f, 0.1f, 0.15f), new Color(0.1f, 0.5f, 1f), new Color(0.2f, 0.85f, 0.2f), new Color(1f, 0.6f, 0.05f),
                         new Color(0.6f, 0.2f, 0.95f), new Color(0.95f, 0.9f, 0.2f), new Color(0.1f, 0.85f, 0.85f), new Color(0.95f, 0.95f, 0.95f) };
        Material[] bottle = new Material[cols.Length];
        for (int i = 0; i < cols.Length; i++) bottle[i] = Mat("V2_Bouteille" + i, null, null, cols[i], 0.85f, 0f, 0.15f);
        System.Random rnd = new System.Random(5);
        float z = 14f - V2T / 2f, depth = 0.55f;
        for (int i = 0; i < 16; i++)
        {
            float x = -6f + 0.375f + i * 0.75f;
            PlainBox("FondFrigo", t, P(x, 1.15f, z - 0.01f), new Vector3(0.71f, 1.9f, 0.02f), back, false);
            PlainBox("MontantFrigo", t, P(x - 0.37f, 1.15f, z - depth / 2f), new Vector3(0.03f, 2.0f, depth), frame, true);
            for (int s = 0; s < 5; s++)
            {
                float y = 0.3f + s * 0.38f;
                PlainBox("EtagereFrigo", t, P(x, y, z - depth / 2f), new Vector3(0.69f, 0.015f, depth - 0.05f), shelf, false);
                Material bm = bottle[rnd.Next(bottle.Length)];
                for (int k = 0; k < 6; k++)
                {
                    GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(b.GetComponent<Collider>());
                    b.name = "Bouteille";
                    b.transform.SetParent(t, false);
                    b.transform.position = P(x - 0.26f + k * 0.104f, y + 0.13f, z - 0.2f);
                    b.transform.localScale = new Vector3(0.07f, 0.12f, 0.07f);
                    b.GetComponent<Renderer>().sharedMaterial = bm;
                }
            }
            PlainBox("PorteVitree", t, P(x, 1.15f, z - depth - 0.01f), new Vector3(0.71f, 1.95f, 0.012f), mGlassV2, true);
            PlainBox("Poignee", t, P(x + 0.3f, 1.15f, z - depth - 0.04f), new Vector3(0.025f, 0.7f, 0.025f), mSteel, false);
        }
        PlainBox("CadreHautFrigos", t, P(0f, 2.2f, z - depth / 2f), new Vector3(12.05f, 0.12f, depth + 0.02f), frame, false);
        PlainBox("CadreBasFrigos", t, P(0f, 0.1f, z - depth / 2f), new Vector3(12.05f, 0.2f, depth + 0.02f), frame, true);
        Material sign = Cutout("V2_NeonColdDrinks", V2Tex + "Neon_ColdDrinks.png", 3f);
        Quad("NeonColdDrinks", t, P(0f, 2.85f, z - 0.02f), new Vector2(4.8f, 0.6f), Quaternion.identity, sign);
    }

    // ---------------- Deco murale : cristaux de glace et eclairs ----------------

    static void V2WallDecor()
    {
        Transform t = G("DecoMurale");
        Material deco = Cutout("V2_DecoCristaux", V2Tex + "Deco_Cristaux.png", 2.2f);
        // mur gauche de la vente (cote Lounge), de part et d'autre de l'arche, et mur du comptoir/bureau
        Quad("Cristaux", t, P(-5.89f, 2.4f, 4.1f), new Vector2(1.2f, 1.8f), Quaternion.Euler(0f, -90f, 0f), deco);
        Quad("Cristaux", t, P(9.89f, 2.4f, 11.2f), new Vector2(1.2f, 1.8f), Quaternion.Euler(0f, 90f, 0f), deco);
        // LED violette en pied de mur dans la vente
        PlainBox("LedPiedMurG", t, P(-5.88f, 0.04f, 7f), new Vector3(0.015f, 0.015f, 13.8f), mLedP, false);
        PlainBox("LedPiedMurD", t, P(9.88f, 0.04f, 11.2f), new Vector3(0.015f, 0.015f, 5.5f), mLedP, false);
    }

    // ---------------- Lucky Lounge ----------------

    static void V2LoungeDressing()
    {
        Transform t = G("HabillageLounge");
        // arriere-bar : etageres eclairees + bouteilles, mini frigo, mur de 4 ecrans
        Material backBar = Mat("V2_ArriereBar", null, null, new Color(0.04f, 0.035f, 0.045f), 0.4f, 0.2f);
        Material glassShelf = mGlassV2;
        Material amber = Emissive("V2_LedAmbre", new Color(1f, 0.62f, 0.25f), 3.5f);
        float wx = -15f + V2T / 2f;    // face interieure du mur gauche
        float z0 = 4f, z1 = 11f, zc = (z0 + z1) / 2f;
        PlainBox("FondArriereBar", t, P(wx + 0.02f, 1.4f, zc), new Vector3(0.04f, 1.3f, z1 - z0), backBar, false);
        Color[] bc = { new Color(0.75f, 0.42f, 0.1f), new Color(0.2f, 0.45f, 0.2f), new Color(0.85f, 0.85f, 0.8f), new Color(0.5f, 0.15f, 0.1f), new Color(0.9f, 0.7f, 0.3f) };
        Material[] bm = new Material[bc.Length];
        for (int i = 0; i < bc.Length; i++) bm[i] = Mat("V2_Alcool" + i, null, null, bc[i], 0.9f, 0f, 0.25f);
        System.Random rnd = new System.Random(11);
        for (int s = 0; s < 3; s++)
        {
            float y = 0.95f + s * 0.42f;
            PlainBox("EtagereBar", t, P(wx + 0.17f, y, zc), new Vector3(0.3f, 0.02f, z1 - z0 - 1.2f), glassShelf, false);
            PlainBox("LedEtagere", t, P(wx + 0.05f, y + 0.015f, zc), new Vector3(0.01f, 0.01f, z1 - z0 - 1.2f), amber, false);
            for (float z = z0 + 0.7f; z < z1 - 0.65f; z += 0.13f)
            {
                Material m = bm[rnd.Next(bm.Length)];
                float h = 0.22f + (float)rnd.NextDouble() * 0.1f;
                GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.name = "Bouteille";
                b.transform.SetParent(t, false);
                b.transform.position = P(wx + 0.17f, y + 0.01f + h / 2f, z);
                b.transform.localScale = new Vector3(0.075f, h / 2f, 0.075f);
                b.GetComponent<Renderer>().sharedMaterial = m;
                GameObject neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(neck.GetComponent<Collider>());
                neck.name = "Goulot";
                neck.transform.SetParent(t, false);
                neck.transform.position = P(wx + 0.17f, y + 0.01f + h + 0.04f, z);
                neck.transform.localScale = new Vector3(0.025f, 0.04f, 0.025f);
                neck.GetComponent<Renderer>().sharedMaterial = m;
            }
        }
        V2Light(t, "LumiereArriereBar", P(-14.3f, 1.8f, zc), new Color(1f, 0.65f, 0.35f), 1.2f, 3.5f);
        // mini frigo vitre au bout du bar
        PlainBox("MiniFrigo", t, P(wx + 0.3f, 0.45f, z1 - 0.35f), new Vector3(0.55f, 0.9f, 0.6f), backBar, true);
        PlainBox("MiniFrigoLumiere", t, P(wx + 0.58f, 0.47f, z1 - 0.35f), new Vector3(0.01f, 0.75f, 0.5f), Emissive("V2_FondFrigo", new Color(0.85f, 0.95f, 1f), 1.8f), false);
        // mur d'ecrans au-dessus de l'arriere-bar
        string[] screens = { "Ecran_Logo", "Ecran_Jackpot", "Ecran_Compte", "Ecran_Numeros" };
        for (int i = 0; i < 4; i++)
        {
            float z = z0 + 0.9f + i * 1.75f;
            PlainBox("CadreEcran", t, P(wx + 0.04f, 2.9f, z), new Vector3(0.05f, 0.9f, 1.58f), backBar, false);
            Material sm = Tex2D("V2_" + screens[i], screens[i] + ".png", Color.white, 0.7f, 0f, 1.4f);
            Quad(screens[i], t, P(wx + 0.07f, 2.9f, z), new Vector2(1.5f, 0.84f), Quaternion.Euler(0f, -90f, 0f), sm);
        }
        // affiches du Bro sur le mur de l'arche (cote Lounge)
        Material poster = Tex2D("V2_AfficheBro", "Affiche_Bro.png", Color.white, 0.5f, 0f, 0.35f);
        foreach (float z in new[] { 3.0f, 10.0f })
        {
            PlainBox("CadreAffiche", t, P(-6.13f, 1.75f, z), new Vector3(0.03f, 1.18f, 0.88f), mSteel, false);
            Quad("AfficheBro", t, P(-6.15f, 1.75f, z), new Vector2(0.8f, 1.1f), Quaternion.Euler(0f, 90f, 0f), poster);
        }
        // arche : neon LUCKY LOUNGE cote Lounge + tubes LED plus epais des deux cotes
        Material nll = Cutout("V2_NeonLuckyLounge", "Assets/Art/Brand/Neon_LuckyLounge.png", 3f);
        Quad("NeonLuckyLoungeInt", t, P(-6.12f, 4.1f, 6.25f), new Vector2(2.6f, 0.39f), Quaternion.Euler(0f, 90f, 0f), nll);
        // table basse devant la banquette (code)
        Material bronze = Mat("V2_BronzeSombre", null, null, new Color(0.27f, 0.2f, 0.14f), 0.62f, 1f);
        GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        top.name = "TableBasse";
        top.transform.SetParent(t, false);
        top.transform.position = P(-10.5f, 0.42f, 2.45f);
        top.transform.localScale = new Vector3(0.75f, 0.02f, 0.75f);
        top.GetComponent<Renderer>().sharedMaterial = bronze;
        GameObject foot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(foot.GetComponent<Collider>());
        foot.name = "PiedTableBasse";
        foot.transform.SetParent(t, false);
        foot.transform.position = P(-10.5f, 0.2f, 2.45f);
        foot.transform.localScale = new Vector3(0.12f, 0.2f, 0.12f);
        foot.GetComponent<Renderer>().sharedMaterial = bronze;
        // banquette velours (modele), dos a la vitrine, face a la Lounge
        PlaceModel(t, "Banquette.glb", P(-10.5f, 0f, 0.95f), 0f, 0.92f);
        // borne CHECK YOUR TICKET (modele) a droite de l'arche, face a la Lounge, avec son ecran
        GameObject borne = PlaceModel(t, "Borne_Check.glb", P(-6.45f, 0f, 8.4f), -90f, 1.65f);
        if (borne != null)
        {
            Renderer br = borne.GetComponentInChildren<Renderer>();
            if (br != null)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "EcranCheck";
                q.transform.SetParent(br.transform, false);
                q.transform.localPosition = new Vector3(0f, 0.265f, 0.0355f);
                q.transform.localRotation = Quaternion.Euler(12.6f, 180f, 0f);
                q.transform.localScale = new Vector3(0.22f, 0.40f, 1f);
                q.GetComponent<Renderer>().sharedMaterial = Tex2D("V2_EcranCheck", "Ecran_Check.png", Color.white, 0.8f, 0f, 1.3f);
            }
        }
        // plantes dans les coins du fond de la Lounge et pres de l'entree du magasin
        PlaceModel(t, "Plante.glb", P(-14.4f, 0f, 13.4f), 0f, 1.6f);
        PlaceModel(t, "Plante.glb", P(-14.4f, 0f, 0.8f), 200f, 1.5f);
        PlaceModel(t, "Plante.glb", P(-6.6f, 0f, 13.3f), 140f, 1.5f);
        PlaceModel(t, "Plante.glb", P(5.6f, 0f, 0.7f), 60f, 1.4f);
        // lambris a lattes sur le mur du fond de la Lounge (z = 9), autour de la porte des toilettes
        Material slat = Mat("V2_Lattes", null, null, new Color(0.08f, 0.06f, 0.06f), 0.45f, 0f);
        for (float x = -14.85f; x < -6.15f; x += 0.11f)
        {
            if (x > -11.05f && x < -10.0f) continue;
            PlainBox("Latte", t, P(x, V2H / 2f, 14f - V2T / 2f - 0.02f), new Vector3(0.045f, V2H, 0.03f), slat, false);
        }
    }
}
