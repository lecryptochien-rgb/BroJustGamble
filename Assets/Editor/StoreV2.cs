using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Nouveau magasin BRO JUST GAMBLE : 30 x 20 m, 4,5 m sous plafond (x de -15 a 15, z de 0 facade a 20 fond).
// Construit a cote de l'ancien (decale de 40 m en x) pour ne rien casser pendant la refonte.
// Etape 1 : la structure (murs, sols, plafonds, vitrines, eclairage, exterieur). Les meubles viendront en modeles 3D.
public static partial class StoreBuilder
{
    const string V2Root = "BroMart_v2";
    static readonly Vector3 V2Origin = new Vector3(40f, 0f, 0f);
    const float V2H = 4.5f;       // hauteur sous plafond
    const float V2T = 0.2f;       // epaisseur des murs
    const float V2Door = 2.6f;    // hauteur des portes
    static Transform v2;

    static Vector3 P(float x, float y, float z) { return V2Origin + new Vector3(x, y, z); }

    static Material mFloor, mWallOut, mWallIn, mCeil, mSteel, mCarpet, mBackFloor, mTile, mAsphalt, mWalk, mSand, mLine, mLedP, mLedC, mCool, mGlassV2, mWood;

    [MenuItem("BroJustGamble/Construire le nouveau magasin (v2)")]
    public static void BuildV2()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Bro Market", "Arrete d'abord le mode Play, puis relance ce menu.", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/Generated", "Store");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(GenDir, "Materials");
        mats.Clear();
        V2ResetMeshes();

        GameObject old = GameObject.Find(V2Root);
        if (old != null) Object.DestroyImmediate(old);
        v2 = new GameObject(V2Root).transform;

        V2Materials();
        V2Floors();
        V2OuterWalls();
        V2Facade();
        V2Partitions();
        V2Ceiling();
        V2Lights();
        V2Signs();
        V2Exterior();
        V2Furniture();
        V2Dressing();
        V2PostProcess();
        V2PlacePlayer();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = v2.gameObject;
        EditorUtility.DisplayDialog("Bro Market v2", "Structure du nouveau magasin construite.\nLance Play : tu apparais devant l'entree.", "OK");
    }

    static Transform G(string name)
    {
        Transform g = new GameObject(name).transform;
        g.SetParent(v2, false);
        return g;
    }

    static void V2Materials()
    {
        mFloor = Tex2D("V2_SolBetonCire", "Beton_cire.png", Color.white, 0.86f, 0f);
        mWallOut = Mat("V2_FacadeNoire", null, null, new Color(0.06f, 0.06f, 0.07f), 0.45f, 0.3f);
        mWallIn = Mat("V2_MurInterieur", null, null, new Color(0.11f, 0.11f, 0.13f), 0.3f, 0f);
        mCeil = Mat("V2_Plafond", null, null, new Color(0.035f, 0.035f, 0.04f), 0.2f, 0f);
        mSteel = Mat("V2_Inox", null, null, new Color(0.8f, 0.81f, 0.84f), 0.72f, 0.85f);
        mCarpet = Tex2D("V2_MoquetteLounge", "Moquette_lounge.png", Color.white, 0.08f, 0f);
        mBackFloor = Mat("V2_BetonGris", null, null, new Color(0.42f, 0.42f, 0.43f), 0.3f, 0f);
        mTile = Mat("V2_Carrelage", null, null, new Color(0.84f, 0.85f, 0.87f), 0.75f, 0f);
        mAsphalt = Mat("V2_BitumeMouille", null, null, new Color(0.07f, 0.07f, 0.08f), 0.78f, 0f);
        mWalk = Mat("V2_Trottoir", null, null, new Color(0.48f, 0.48f, 0.49f), 0.35f, 0f);
        mSand = Mat("V2_Sable", null, null, new Color(0.6f, 0.48f, 0.34f), 0.1f, 0f);
        mLine = Mat("V2_LigneBlanche", null, null, new Color(0.9f, 0.9f, 0.9f), 0.4f, 0f);
        mWood = Mat("V2_Porte", null, null, new Color(0.22f, 0.23f, 0.25f), 0.4f, 0.4f);
        mLedP = Emissive("V2_LedViolet", new Color(0.62f, 0.2f, 1f), 5f);
        mLedC = Emissive("V2_LedCyan", new Color(0.2f, 0.8f, 1f), 5f);
        mCool = Emissive("V2_FrigoLumiere", new Color(0.85f, 0.93f, 1f), 1.6f);
        mGlassV2 = GlassMat();
    }

    // ---------------- Sols ----------------

    static void V2Floors()
    {
        Transform t = G("Sols");
        Slab(t, "SolGrandeSalle", -6f, 10f, 0f, 14f, mFloor, 2.5f);
        Slab(t, "SolLounge", -15f, -6f, 0f, 14f, mCarpet, 1.6f);
        Slab(t, "SolToilettes", -15f, -6f, 14f, 20f, mTile);
        Slab(t, "SolChambreFroide", -6f, 6f, 14f, 16.5f, mBackFloor);
        Slab(t, "SolCouloir", -6f, 10f, 16.5f, 20f, mBackFloor);
        Slab(t, "SolCouloirDroit", 6f, 10f, 14f, 16.5f, mBackFloor);
        Slab(t, "SolBureau", 10f, 15f, 0f, 6f, mBackFloor);
        Slab(t, "SolReserve", 10f, 15f, 6f, 20f, mBackFloor);
    }

    static void Slab(Transform t, string n, float x0, float x1, float z0, float z1, Material m, float tile = 0f)
    {
        Vector3 c = P((x0 + x1) / 2f, -0.05f, (z0 + z1) / 2f), size = new Vector3(x1 - x0, 0.1f, z1 - z0);
        if (tile > 0f) TiledBoxV2(n, t, c, size, m, tile);
        else PlainBox(n, t, c, size, m, true);
    }

    // ---------------- Murs ----------------

    // Mur le long de x (a z fixe), avec des ouvertures [a, b] en x
    static void WallZ(Transform t, string n, float z, float x0, float x1, Material m, params float[] gaps)
    {
        float cur = x0;
        for (int i = 0; i <= gaps.Length; i += 2)
        {
            float end = i < gaps.Length ? gaps[i] : x1;
            if (end - cur > 0.01f)
                PlainBox(n, t, P((cur + end) / 2f, V2H / 2f, z), new Vector3(end - cur, V2H, V2T), m, true);
            if (i < gaps.Length)
            {
                float a = gaps[i], b = gaps[i + 1];
                PlainBox(n + "_Linteau", t, P((a + b) / 2f, (V2Door + V2H) / 2f, z), new Vector3(b - a, V2H - V2Door, V2T), m, true);
                cur = b;
            }
        }
    }

    // Mur le long de z (a x fixe), avec des ouvertures [a, b] en z
    static void WallX(Transform t, string n, float x, float z0, float z1, Material m, params float[] gaps)
    {
        float cur = z0;
        for (int i = 0; i <= gaps.Length; i += 2)
        {
            float end = i < gaps.Length ? gaps[i] : z1;
            if (end - cur > 0.01f)
                PlainBox(n, t, P(x, V2H / 2f, (cur + end) / 2f), new Vector3(V2T, V2H, end - cur), m, true);
            if (i < gaps.Length)
            {
                float a = gaps[i], b = gaps[i + 1];
                PlainBox(n + "_Linteau", t, P(x, (V2Door + V2H) / 2f, (a + b) / 2f), new Vector3(V2T, V2H - V2Door, b - a), m, true);
                cur = b;
            }
        }
    }

    static void V2OuterWalls()
    {
        Transform t = G("MursExterieurs");
        WallZ(t, "MurFond", 20f, -15.1f, 15.1f, mWallOut, 13f, 14f);     // porte arriere de la reserve
        WallX(t, "MurGauche", -15f, 0f, 20f, mWallOut);
        WallX(t, "MurDroit", 15f, 0f, 20f, mWallOut);
        PlainBox("PorteArriere", t, P(13.5f, V2Door / 2f, 20.06f), new Vector3(0.95f, V2Door, 0.06f), mWood, true);
        PlainBox("BarreAntiPanique", t, P(13.5f, 1.05f, 19.98f), new Vector3(0.8f, 0.05f, 0.05f), mSteel, false);
    }

    // Facade : vitrine de x -8 a 3.5 (Lounge + vente), porte double au centre, mur plein devant le comptoir
    // Facade : vitrine de x -15 a 10 (Lounge + grande salle), porte double de 3 m au centre (x 0.5 a 3.5),
    // mur plein devant le bureau (x 10 a 15) avec l'ATM cote parking
    static void V2Facade()
    {
        Transform t = G("Facade");
        float kick = 0.4f, top = 3.4f;
        foreach (Vector2 run in new[] { new Vector2(-15f, 0.5f), new Vector2(3.5f, 10f) })
        {
            float a = run.x, b = run.y;
            PlainBox("Soubassement", t, P((a + b) / 2f, kick / 2f, 0f), new Vector3(b - a, kick, V2T), mWallOut, true);
            PlainBox("Vitrine", t, P((a + b) / 2f, (kick + top) / 2f, 0f), new Vector3(b - a, top - kick, 0.03f), mGlassV2, true);
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.8f));
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(a, b, i / (float)n);
                PlainBox("Montant", t, P(x, (kick + top) / 2f, 0f), new Vector3(0.08f, top - kick, 0.14f), mSteel, true);
            }
        }
        PlainBox("Bandeau", t, P(-2.5f, (top + V2H) / 2f, 0f), new Vector3(25f, V2H - top, V2T), mWallOut, true);
        PlainBox("LedBandeau", t, P(-2.5f, top + 0.02f, -0.12f), new Vector3(25f, 0.035f, 0.035f), mLedC, false);
        PlainBox("CadrePorteG", t, P(0.47f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 0.22f), mSteel, true);
        PlainBox("CadrePorteD", t, P(3.53f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 0.22f), mSteel, true);
        PlainBox("Imposte", t, P(2f, (2.8f + top) / 2f, 0f), new Vector3(3.1f, top - 2.8f, 0.14f), mSteel, false);
        PlainBox("PorteCoulissanteG", t, P(-0.25f, 1.4f, 0.13f), new Vector3(1.5f, 2.75f, 0.03f), mGlassV2, false);
        PlainBox("PorteCoulissanteD", t, P(4.25f, 1.4f, 0.13f), new Vector3(1.5f, 2.75f, 0.03f), mGlassV2, false);
        PlainBox("MurBureau", t, P(12.5f, V2H / 2f, 0f), new Vector3(5f, V2H, V2T), mWallOut, true);
    }

    static void V2Partitions()
    {
        Transform t = G("Cloisons");
        // Lounge | grande salle (l'arche arrondie z 5 a 7.5 est construite dans V2Arch)
        WallX(t, "CloisonLounge", -6f, 0.1f, 5f, mWallIn);
        WallX(t, "CloisonLounge", -6f, 7.5f, 14f, mWallIn);
        WallX(t, "CloisonToilettesCouloir", -6f, 14f, 20f, mWallIn);
        // Lounge | toilettes, porte depuis la Lounge
        WallZ(t, "CloisonToilettes", 14f, -15f, -6f, mWallIn, -11f, -10.1f);
        // mur des frigos (x -6 a 6) puis porte STAFF ONLY (x 7.5 a 8.5)
        WallZ(t, "MurFrigos", 14f, -6f, 6f, mWallIn);
        WallZ(t, "MurStaff", 14f, 6f, 10f, mWallIn, 7.5f, 8.4f);
        // chambre froide | couloir
        WallZ(t, "CloisonChambreFroide", 16.5f, -6f, 6f, mWallIn, 0f, 1f);
        WallX(t, "CloisonChambreFroideD", 6f, 14f, 16.5f, mWallIn);
        // grande salle / couloir | bureau / reserve
        WallX(t, "CloisonDroite", 10f, 0.1f, 20f, mWallIn, 0.6f, 1.5f, 18f, 18.9f);
        // bureau | reserve
        WallZ(t, "CloisonBureau", 6f, 10f, 15f, mWallIn, 12f, 12.9f);

        DoorLeaf(t, "PorteToilettes", new Vector3(-10.1f, 0f, 14f), 0.9f, 110f);
        DoorLeaf(t, "PorteStaff", new Vector3(8.4f, 0f, 14f), 0.9f, -75f);
        DoorLeaf(t, "PorteChambreFroide", new Vector3(1f, 0f, 16.5f), 1f, 110f);
        DoorLeaf(t, "PorteBureau", new Vector3(10f, 0f, 1.5f), 0.9f, 160f);
        DoorLeaf(t, "PorteReserveCouloir", new Vector3(10f, 0f, 18.9f), 0.9f, 160f);
        DoorLeaf(t, "PorteBureauReserve", new Vector3(12.9f, 0f, 6f), 0.9f, -70f);
        Material staff = Cutout("V2_NeonStaff", "Assets/Art/Brand/v2/Panneau_Staff.png", 0.6f);
        Quad("PanneauStaff", t, P(7.95f, 2.85f, 13.88f), new Vector2(0.8f, 0.3f), Quaternion.identity, staff);
    }

    // Battant de porte : charniere en hinge, largeur w, ouvert de 'angle' degres
    static void DoorLeaf(Transform t, string n, Vector3 hinge, float w, float angle)
    {
        GameObject pivot = new GameObject(n);
        pivot.transform.SetParent(t, false);
        pivot.transform.position = P(hinge.x, 0f, hinge.z);
        pivot.transform.rotation = Quaternion.Euler(0f, angle, 0f);
        GameObject leaf = PlainBox(n + "_Battant", pivot.transform, Vector3.zero, new Vector3(w, V2Door - 0.02f, 0.045f), mWood, true);
        leaf.transform.localPosition = new Vector3(-w / 2f, (V2Door - 0.02f) / 2f, 0f);
        GameObject handle = PlainBox(n + "_Poignee", pivot.transform, Vector3.zero, new Vector3(0.14f, 0.03f, 0.1f), mSteel, false);
        handle.transform.localPosition = new Vector3(-w + 0.1f, 1.05f, 0f);
    }

    // ---------------- Plafond et toit ----------------

    static void V2Ceiling()
    {
        Transform t = G("Plafond");
        PlainBox("Plafond", t, P(0f, V2H + 0.05f, 10f), new Vector3(30.2f, 0.1f, 20.2f), mCeil, false);
        PlainBox("Toit", t, P(0f, V2H + 0.3f, 10f), new Vector3(30.4f, 0.4f, 20.4f), mWallOut, true);
        // grande salle : bandes LED en diagonale + grand cadre cyan (comme l'image de l'entree)
        float y = V2H - 0.42f;
        GameObject d1 = PlainBox("LedDiagonale1", t, P(-1.2f, y, 6.5f), new Vector3(0.05f, 0.04f, 12f), mLedP, false);
        d1.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
        GameObject d2 = PlainBox("LedDiagonale2", t, P(5.2f, y, 6.5f), new Vector3(0.05f, 0.04f, 12f), mLedP, false);
        d2.transform.rotation = Quaternion.Euler(0f, -18f, 0f);
        GameObject d3 = PlainBox("LedDiagonale3", t, P(-3.8f, y, 6.5f), new Vector3(0.05f, 0.04f, 11f), mLedC, false);
        d3.transform.rotation = Quaternion.Euler(0f, 10f, 0f);
        GameObject d4 = PlainBox("LedDiagonale4", t, P(7.6f, y, 7f), new Vector3(0.05f, 0.04f, 10f), mLedC, false);
        d4.transform.rotation = Quaternion.Euler(0f, -10f, 0f);
        float cx = 2f, cz = 7.5f, w = 4.5f, d = 3f;
        PlainBox("CadreLed1", t, P(cx, y - 0.1f, cz - d / 2f), new Vector3(w, 0.04f, 0.05f), mLedC, false);
        PlainBox("CadreLed2", t, P(cx, y - 0.1f, cz + d / 2f), new Vector3(w, 0.04f, 0.05f), mLedC, false);
        PlainBox("CadreLed3", t, P(cx - w / 2f, y - 0.1f, cz), new Vector3(0.05f, 0.04f, d), mLedC, false);
        PlainBox("CadreLed4", t, P(cx + w / 2f, y - 0.1f, cz), new Vector3(0.05f, 0.04f, d), mLedC, false);
        // Lounge : LED violettes le long des murs
        PlainBox("LedLoungeG", t, P(-14.85f, V2H - 0.06f, 7f), new Vector3(0.04f, 0.04f, 13.6f), mLedP, false);
        PlainBox("LedLoungeD", t, P(-6.15f, V2H - 0.06f, 7f), new Vector3(0.04f, 0.04f, 13.6f), mLedP, false);
        PlainBox("LedLoungeFond", t, P(-10.5f, V2H - 0.06f, 13.85f), new Vector3(8.6f, 0.04f, 0.04f), mLedP, false);
    }

    // ---------------- Eclairage ----------------

    static void V2Lights()
    {
        Transform t = G("Eclairage");
        Color cold = new Color(0.92f, 0.96f, 1f), warm = new Color(1f, 0.86f, 0.7f), purple = new Color(0.75f, 0.45f, 1f);
        for (float x = -3.5f; x <= 8.6f; x += 4f)
            for (float z = 2.5f; z <= 12f; z += 4.5f)
                V2Light(t, "LumiereSalle", P(x, V2H - 0.6f, z), cold, 3.2f, 9f);
        V2Light(t, "LumiereFrigos", P(0f, 2.8f, 12.6f), new Color(0.8f, 0.9f, 1f), 2.4f, 7f);
        V2Light(t, "LumiereLounge1", P(-10.5f, V2H - 0.7f, 3f), purple, 2.4f, 8f);
        V2Light(t, "LumiereLounge2", P(-10.5f, V2H - 0.7f, 8.5f), warm, 2f, 8f);
        V2Light(t, "LumiereLounge3", P(-10.5f, V2H - 0.7f, 12.5f), purple, 1.6f, 7f);
        V2Light(t, "LumiereToilettes", P(-10.5f, V2H - 0.4f, 17f), cold, 1.6f, 7f);
        V2Light(t, "LumiereBureau", P(12.5f, V2H - 0.4f, 3f), warm, 1.5f, 6f);
        V2Light(t, "LumiereReserve1", P(12.5f, V2H - 0.4f, 10f), cold, 1.5f, 7f);
        V2Light(t, "LumiereReserve2", P(12.5f, V2H - 0.4f, 16f), cold, 1.5f, 7f);
        V2Light(t, "LumiereCouloir", P(2f, V2H - 0.4f, 18.2f), cold, 1.2f, 8f);
        V2Light(t, "LumiereChambreFroide", P(0f, V2H - 0.4f, 15.2f), new Color(0.75f, 0.9f, 1f), 1.2f, 7f);
        for (float x = -14f; x <= 14.1f; x += 2.5f)
            V2Light(t, "SpotAuvent", P(x, V2H - 0.05f, -1.4f), warm, 1.6f, 6f);
        foreach (Vector3 c in new[] { new Vector3(2f, 2f, 7f), new Vector3(-10.5f, 2f, 7f) })
        {
            GameObject rp = new GameObject("Reflets");
            rp.transform.SetParent(t, false);
            rp.transform.position = P(c.x, c.y, c.z);
            ReflectionProbe probe = rp.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = c.x > 0 ? new Vector3(16f, 4.5f, 14f) : new Vector3(9f, 4.5f, 14f);
            probe.boxProjection = true;
        }
    }

    static void V2Light(Transform t, string n, Vector3 pos, Color c, float intensity, float range)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(t, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.Soft;
    }

    // ---------------- Enseignes ----------------

    static Material Cutout(string name, string texPath, float glow)
    {
        Material m = Mat(name, null, null, Color.white, 0.4f, 0f, glow, texPath);
        m.SetFloat("_AlphaClip", 1f);
        m.SetFloat("_Cutoff", 0.35f);
        m.EnableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "TransparentCutout");
        m.renderQueue = (int)RenderQueue.AlphaTest;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void V2Signs()
    {
        Transform t = G("Enseignes");
        Material logo = Cutout("V2_EnseigneToit", "Assets/Art/Brand/BroJustGamble_logo_alpha.png", 1.2f);
        float h = 6f, w = h * 1215f / 1254f;
        Quad("EnseigneToit", t, P(2f, V2H + 0.6f + h / 2f, 1.6f), new Vector2(w, h), Quaternion.identity, logo);
        PlainBox("PiedEnseigneG", t, P(0.3f, V2H + 1.1f, 1.8f), new Vector3(0.15f, 1.4f, 0.15f), mSteel, false);
        PlainBox("PiedEnseigneD", t, P(3.7f, V2H + 1.1f, 1.8f), new Vector3(0.15f, 1.4f, 0.15f), mSteel, false);
        Material n247 = Cutout("V2_Neon247", "Assets/Art/Brand/Neon_247.png", 3f);
        Quad("Neon247", t, P(12.5f, 3.4f, -0.12f), new Vector2(2.2f, 1.07f), Quaternion.identity, n247);
        Material nll = Cutout("V2_NeonLuckyLounge", "Assets/Art/Brand/Neon_LuckyLounge.png", 3f);
        Quad("NeonLuckyLounge", t, P(-5.88f, 4.1f, 6.25f), new Vector2(2.6f, 0.39f), Quaternion.Euler(0f, -90f, 0f), nll);
        Quad("NeonLuckyLoungeFacade", t, P(-10.5f, 3.95f, -0.13f), new Vector2(4.2f, 0.63f), Quaternion.identity, nll);
        PlainBox("LedAuventCyan", t, P(0f, V2H + 0.02f, -2.48f), new Vector3(30.4f, 0.05f, 0.05f), mLedC, false);
        PlainBox("LedAuventViolet", t, P(0f, V2H + 0.48f, -2.48f), new Vector3(30.4f, 0.05f, 0.05f), mLedP, false);
    }

    // ---------------- Exterieur ----------------

    static void V2Exterior()
    {
        Transform t = G("Exterieur");
        PlainBox("Auvent", t, P(0f, V2H + 0.25f, -1.25f), new Vector3(30.4f, 0.5f, 2.5f), mWallOut, false);
        PlainBox("Trottoir", t, P(0f, 0.06f, -1.4f), new Vector3(30.4f, 0.12f, 2.8f), mWalk, true);
        foreach (float x in new[] { -14f, -11.5f, -9f, -6.5f, -4f, -1.5f, 5.5f, 8f })
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            b.name = "Borne";
            b.transform.SetParent(t, false);
            b.transform.position = P(x, 0.57f, -2.4f);
            b.transform.localScale = new Vector3(0.18f, 0.45f, 0.18f);
            b.GetComponent<Renderer>().sharedMaterial = mSteel;
            PlainBox("BorneLed", t, P(x, 1.0f, -2.4f), new Vector3(0.19f, 0.04f, 0.19f), mLedP, false);
        }
        PlainBox("Parking", t, P(-3f, -0.02f, -10f), new Vector3(52f, 0.04f, 15f), mAsphalt, true);
        for (float x = -13f; x <= 13.1f; x += 2.8f)
            PlainBox("LigneParking", t, P(x, 0.005f, -5.6f), new Vector3(0.1f, 0.01f, 5f), mLine, false);
        PlainBox("Route", t, P(0f, -0.03f, -21f), new Vector3(200f, 0.04f, 7f), mAsphalt, true);
        for (float x = -96f; x <= 96f; x += 6f)
            PlainBox("LigneRoute", t, P(x, -0.005f, -21f), new Vector3(3f, 0.01f, 0.12f), mLine, false);
        PlainBox("Desert", t, P(0f, -0.08f, 0f), new Vector3(300f, 0.1f, 300f), mSand, true);
        PlainBox("AuventStation", t, P(-23f, 5.2f, -10f), new Vector3(10f, 0.35f, 7f), mWallOut, false);
        PlainBox("LedStation", t, P(-23f, 5.0f, -13.5f), new Vector3(10f, 0.05f, 0.05f), mLedC, false);
        PlainBox("LedStation2", t, P(-23f, 5.0f, -6.5f), new Vector3(10f, 0.05f, 0.05f), mLedP, false);
        foreach (float x in new[] { -25.2f, -20.8f })
        {
            PlainBox("PilierStation", t, P(x, 2.55f, -10f), new Vector3(0.4f, 5.1f, 0.4f), mSteel, true);
            PlainBox("Ilot", t, P(x, 0.1f, -10f), new Vector3(1.3f, 0.2f, 3.4f), mWalk, true);
            PlainBox("Pompe", t, P(x, 0.95f, -9f), new Vector3(0.6f, 1.6f, 0.85f), mWallOut, true);
            PlainBox("EcranPompe", t, P(x, 1.35f, -8.56f), new Vector3(0.32f, 0.24f, 0.02f), mLedC, false);
            V2Light(t, "LumiereStation", P(x, 4.9f, -10f), new Color(1f, 0.95f, 0.9f), 3f, 9f);
        }
        foreach (Vector3 p in new[] { new Vector3(-16f, 0f, -14f), new Vector3(0f, 0f, -14f), new Vector3(14f, 0f, -14f) })
        {
            PlainBox("Lampadaire", t, P(p.x, 3.5f, p.z), new Vector3(0.16f, 7f, 0.16f), mSteel, true);
            V2Light(t, "LumiereLampadaire", P(p.x, 6.8f, p.z), new Color(1f, 0.7f, 0.4f), 3.5f, 16f);
        }
    }

    // ---------------- Premiers meubles (les autres arriveront en modeles 3D) ----------------

    static void V2Furniture()
    {
        Transform t = G("Meubles");
        // borne a granite contre le mur gauche, juste apres l'entree, face a la salle
        PlaceSlushKiosk(t, P(-5.45f, 0f, 1.7f), 90f);
        // comptoir tabac-loto de 6 m : face client vers la salle (-x), passage du personnel au bout (z 7.5 a 9)
        BuildCounterV2(t, P(7.1f, 0f, 4.5f), 90f, 6f);
        BuildCoffeeCorner(t);
        BuildLoungeFurniture(t);
    }

    // ---------------- Modeles 3D generes (Hi3D, alleges) ----------------
    const string GenModels = "Assets/Models/Generated/";

    // Pose un modele : bas sur le sol, centre sur pos, mis a la hauteur voulue. Face avant du modele = +z, tournee de yaw.
    static GameObject PlaceModel(Transform parent, string file, Vector3 pos, float yaw, float height)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(GenModels + file);
        if (asset == null) { Debug.LogWarning("Modele introuvable : " + GenModels + file); return null; }
        GameObject go = PrefabUtility.InstantiatePrefab(asset) as GameObject;
        if (go == null) go = Object.Instantiate(asset);
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.position = Vector3.zero;
        go.transform.localScale = Vector3.one;
        if (GetBounds(go, out Bounds b0) && b0.size.y > 0.001f) go.transform.localScale = Vector3.one * (height / b0.size.y);
        if (GetBounds(go, out Bounds b)) go.transform.position = pos - new Vector3(b.center.x, b.min.y, b.center.z);
        return go;
    }

    // Coin cafe : meuble inox (code) + machine a cafe (modele), a cote de la borne a granite
    static void BuildCoffeeCorner(Transform t)
    {
        Transform c = new GameObject("CoinCafe").transform;
        c.SetParent(t, false);
        Material black = Mat("V2_ComptoirNoir", null, null, new Color(0.035f, 0.035f, 0.04f), 0.55f, 0.15f);
        float x = -5.6f, z = 3.2f, w = 1.1f, d = 0.65f, h = 0.92f;
        PlainBox("MeubleCafe", c, P(x, h / 2f, z), new Vector3(d, h - 0.03f, w), black, true);
        PlainBox("PortesInox", c, P(x + d / 2f + 0.006f, 0.48f, z), new Vector3(0.012f, 0.76f, w - 0.06f), mSteel, false);
        PlainBox("PlanInoxCafe", c, P(x + 0.02f, h, z), new Vector3(d + 0.06f, 0.035f, w + 0.04f), mSteel, false);
        PlainBox("LedCafe", c, P(x + d / 2f + 0.02f, 0.05f, z), new Vector3(0.012f, 0.012f, w - 0.04f), mLedP, false);
        PlaceModel(c, "Machine_cafe.glb", P(x + 0.05f, h + 0.018f, z), 90f, 0.62f);
    }

    // Lucky Lounge : bar le long du mur gauche (code), tabourets et tables hautes (modeles)
    static void BuildLoungeFurniture(Transform t)
    {
        Transform l = new GameObject("MeublesLounge").transform;
        l.SetParent(t, false);
        Material black = Mat("V2_ComptoirNoir", null, null, new Color(0.035f, 0.035f, 0.04f), 0.55f, 0.15f);
        // bar le long du mur gauche, barman entre le bar et l'arriere-bar
        float bx = -13.3f, bz0 = 4f, bz1 = 11f, bh = 1.1f;
        PlainBox("Bar", l, P(bx, bh / 2f, (bz0 + bz1) / 2f), new Vector3(0.6f, bh - 0.03f, bz1 - bz0), black, true);
        PlainBox("PlanBar", l, P(bx + 0.05f, bh, (bz0 + bz1) / 2f), new Vector3(0.78f, 0.045f, bz1 - bz0 + 0.06f), mSteel, false);
        PlainBox("LedBar", l, P(bx + 0.32f, bh - 0.07f, (bz0 + bz1) / 2f), new Vector3(0.015f, 0.015f, bz1 - bz0), mLedP, false);
        PlainBox("LedBarSol", l, P(bx + 0.32f, 0.05f, (bz0 + bz1) / 2f), new Vector3(0.015f, 0.015f, bz1 - bz0), mLedP, false);
        for (float z = 4.6f; z <= 10.5f; z += 1.15f)
            PlaceModel(l, "Tabouret_bar.glb", P(-12.55f, 0f, z), -90f, 1.02f);
        // 4 tables hautes avec 3 tabourets chacune, tournes vers la table
        Vector3[] tables = { new Vector3(-9.8f, 0f, 4.6f), new Vector3(-7.7f, 0f, 7.4f), new Vector3(-9.8f, 0f, 10.2f), new Vector3(-7.7f, 0f, 12.6f) };
        foreach (Vector3 tp in tables)
        {
            PlaceModel(l, "Table_haute.glb", P(tp.x, 0f, tp.z), 0f, 1.12f);
            V2Light(l, "LampeTable", P(tp.x, 1.2f, tp.z), new Color(1f, 0.65f, 0.3f), 0.6f, 2.4f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                Vector3 sp = tp + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.64f;
                float yawToTable = Mathf.Atan2(tp.x - sp.x, tp.z - sp.z) * Mathf.Rad2Deg;
                PlaceModel(l, "Tabouret_bar.glb", P(sp.x, 0f, sp.z), yawToTable, 1.02f);
            }
        }
    }

    // ---------------- Comptoir tabac-loto ----------------
    // Construit a partir de la planche multivue validee : les 4 faces sont les images de la planche,
    // la vitrine est en vraie 3D (verre incline, 9 colonnes x 3 etages) pour que les piles de tickets se vident.
    const string CounterDir = "Assets/Art/Brand/Comptoir/";

    static GameObject LBox(Transform parent, string n, Vector3 c, Vector3 size, Material m, Quaternion? rot = null)
    {
        GameObject go = PlainBox(n, parent, Vector3.zero, size, m, false);
        go.transform.localPosition = c;
        go.transform.localRotation = rot ?? Quaternion.identity;
        return go;
    }

    static void LQuad(Transform parent, string n, Vector3 c, Vector2 size, Quaternion rot, string tex)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = n;
        q.transform.SetParent(parent, false);
        q.transform.localPosition = c;
        q.transform.localRotation = rot;
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        q.GetComponent<Renderer>().sharedMaterial = Mat("V2_" + n, null, null, Color.white, 0.55f, 0.2f, 0.25f, CounterDir + n + ".png");
    }

    static void BuildCounterV2(Transform parent, Vector3 floorCenter, float yaw, float L = 3.6f)
    {
        // Comptoir en vraies matieres : corps noir, inox, LED violettes, vitrine 3D.
        // Seuls les dessins (panneau TOBACCO, panneau mascotte) sont des images 4K posees comme un adhesif imprime.
        float H = 1.05f, D = 0.8f, zf = -D / 2f;
        float wT = 0.9f, wV = L * 0.42f;                  // largeurs : panneau tabac | vitrine | panneau mascotte
        float xT0 = -L / 2f, xV0 = xT0 + wT, xM0 = xV0 + wV, xM1 = L / 2f;
        GameObject rootGo = new GameObject("ComptoirTabacLoto");
        Transform r = rootGo.transform;
        r.SetParent(parent, false);
        r.position = floorCenter;
        r.rotation = Quaternion.Euler(0f, yaw, 0f);
        BoxCollider col = rootGo.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, H / 2f, 0f);
        col.size = new Vector3(L, H, D);

        Material black = Mat("V2_ComptoirNoir", null, null, new Color(0.035f, 0.035f, 0.04f), 0.55f, 0.15f);
        // socle en retrait + LED violette au sol
        LBox(r, "Socle", new Vector3(0f, 0.04f, 0.02f), new Vector3(L - 0.06f, 0.08f, D - 0.08f), black);
        LBox(r, "LedSocleAvant", new Vector3(0f, 0.075f, zf + 0.035f), new Vector3(L - 0.04f, 0.012f, 0.012f), mLedP);
        LBox(r, "LedSocleG", new Vector3(-L / 2f + 0.035f, 0.075f, 0.02f), new Vector3(0.012f, 0.012f, D - 0.06f), mLedP);
        LBox(r, "LedSocleD", new Vector3(L / 2f - 0.035f, 0.075f, 0.02f), new Vector3(0.012f, 0.012f, D - 0.06f), mLedP);
        // corps
        LBox(r, "Corps", new Vector3(0f, 0.08f + (H - 0.11f) / 2f, 0f), new Vector3(L, H - 0.11f, D), black);
        // bandeau inox en bas de la face client
        LBox(r, "BandeauInox", new Vector3(0f, 0.15f, zf - 0.006f), new Vector3(L, 0.13f, 0.012f), mSteel);
        // plan de travail inox qui deborde + LED sous le rebord
        LBox(r, "PlanInox", new Vector3(0f, H - 0.017f, -0.01f), new Vector3(L + 0.05f, 0.035f, D + 0.07f), mSteel);
        LBox(r, "LedRebord", new Vector3(0f, H - 0.045f, zf - 0.025f), new Vector3(L, 0.01f, 0.01f), mLedP);
        // montants inox entre les sections
        foreach (float x in new[] { xT0, xV0, xM0, xM1 })
            LBox(r, "MontantInox", new Vector3(x, 0.08f + (H - 0.11f) / 2f, zf - 0.008f), new Vector3(0.035f, H - 0.11f, 0.02f), mSteel);

        // adhesifs imprimes (images 4K)
        float yP0 = 0.24f, yP1 = H - 0.065f;
        PrintPanel(r, "Panneau_Tobacco", new Vector3((xT0 + xV0) / 2f, (yP0 + yP1) / 2f, zf - 0.002f), new Vector2(wT - 0.04f, yP1 - yP0));
        float wM = xM1 - xM0 - 0.04f, hM = Mathf.Min(wM / 2.3f, yP1 - yP0); wM = hM * 2.3f;
        PrintPanel(r, "Panneau_Mascotte", new Vector3((xM0 + xM1) / 2f, (yP0 + yP1) / 2f, zf - 0.002f), new Vector2(wM, hM));

        // cote vendeur : tiroirs, placard, etagere a sacs
        float zb = D / 2f;
        for (int i = 0; i < 5; i++)
        {
            float y = 0.17f + i * 0.165f;
            LBox(r, "Tiroir", new Vector3(-L * 0.333f, y, zb + 0.008f), new Vector3(1.0f, 0.15f, 0.016f), black);
            LBox(r, "PoigneeTiroir", new Vector3(-L * 0.333f, y + 0.04f, zb + 0.025f), new Vector3(0.22f, 0.015f, 0.02f), mSteel);
        }
        LBox(r, "PortePlacardG", new Vector3(-L * 0.075f, 0.55f, zb + 0.008f), new Vector3(0.62f, 0.86f, 0.016f), black);
        LBox(r, "PortePlacardD", new Vector3(L * 0.103f, 0.55f, zb + 0.008f), new Vector3(0.62f, 0.86f, 0.016f), black);
        LBox(r, "PoigneePlacardG", new Vector3(L * 0.005f, 0.7f, zb + 0.025f), new Vector3(0.015f, 0.2f, 0.02f), mSteel);
        LBox(r, "PoigneePlacardD", new Vector3(L * 0.033f, 0.7f, zb + 0.025f), new Vector3(0.015f, 0.2f, 0.02f), mSteel);
        LBox(r, "EtagereSacs", new Vector3(L * 0.347f, 0.52f, zb - 0.15f), new Vector3(0.95f, 0.02f, 0.3f), mSteel);
        LBox(r, "FondEtagere", new Vector3(L * 0.347f, 0.55f, zb - 0.3f), new Vector3(0.95f, 0.85f, 0.02f), mWallOut);

        // ---- vitrine 3D (verre incline, 9 colonnes x 3 etages) ----
        Material fond = Mat("V2_VitrineFondClair", null, null, new Color(0.82f, 0.83f, 0.86f), 0.8f, 0.2f);
        Material acry = Mat("V2_Acrylique", null, null, new Color(0.85f, 0.8f, 1f, 0.35f), 0.95f, 0f);
        acry.SetFloat("_Surface", 1f);
        acry.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        acry.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        acry.SetFloat("_ZWrite", 0f);
        acry.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        acry.SetOverrideTag("RenderType", "Transparent");
        acry.renderQueue = (int)RenderQueue.Transparent;
        Material ledW = Emissive("V2_LedBlanc", new Color(1f, 0.97f, 0.92f), 2.5f);
        Material tag = Emissive("V2_EtiquettePrix", Color.white, 0.8f);
        float x0 = xV0 + 0.03f, x1 = xM0 - 0.03f, y0 = 0.23f, y1 = H - 0.06f, w = x1 - x0;
        float depth = 0.36f, setback = 0.18f, zbk = zf + depth;
        Transform v = new GameObject("Vitrine").transform;
        v.SetParent(r, false);
        LBox(v, "Fond", new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, zbk), new Vector3(w, y1 - y0, 0.02f), fond);
        LBox(v, "Sol", new Vector3((x0 + x1) / 2f, y0, zf + depth / 2f), new Vector3(w, 0.02f, depth), fond);
        LBox(v, "Ciel", new Vector3((x0 + x1) / 2f, y1, zf + setback + (depth - setback) / 2f), new Vector3(w, 0.02f, depth - setback), fond);
        LBox(v, "Led", new Vector3((x0 + x1) / 2f, y1 - 0.015f, zf + setback + 0.03f), new Vector3(w - 0.04f, 0.01f, 0.02f), ledW);
        LBox(v, "JoueG", new Vector3(x0, (y0 + y1) / 2f, zf + depth / 2f), new Vector3(0.02f, y1 - y0, depth), fond);
        LBox(v, "JoueD", new Vector3(x1, (y0 + y1) / 2f, zf + depth / 2f), new Vector3(0.02f, y1 - y0, depth), fond);
        float hGlass = Mathf.Sqrt((y1 - y0) * (y1 - y0) + setback * setback);
        float tilt = Mathf.Atan2(setback, y1 - y0) * Mathf.Rad2Deg;
        LBox(v, "VerreIncline", new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, zf + setback / 2f), new Vector3(w, hGlass, 0.008f), mGlassV2, Quaternion.Euler(-tilt, 0f, 0f));
        LBox(v, "CadreVitrineHaut", new Vector3((x0 + x1) / 2f, y1 + 0.01f, zf + setback / 2f), new Vector3(w + 0.04f, 0.02f, setback + 0.03f), mSteel);
        LBox(v, "CadreVitrineBas", new Vector3((x0 + x1) / 2f, y0 - 0.01f, zf - 0.005f), new Vector3(w + 0.04f, 0.03f, 0.03f), mSteel);

        int cols = 9, rows = 3;
        float cw = w / cols, rh = (y1 - y0) / rows;
        GameObject vl = new GameObject("LumiereVitrine");
        vl.transform.SetParent(v, false);
        vl.transform.localPosition = new Vector3((x0 + x1) / 2f, y1 - 0.08f, zf + 0.22f);
        Light vlt = vl.AddComponent<Light>();
        vlt.type = LightType.Point;
        vlt.range = 1.3f;
        vlt.intensity = 1.2f;
        vlt.color = new Color(1f, 0.97f, 0.92f);
        for (int row = 0; row < rows; row++)
        {
            float yb = y0 + row * rh + 0.012f;
            float zFront = zf + setback * (row * rh / (y1 - y0)) + 0.03f;
            float shelfD = zbk - zFront - 0.01f;
            LBox(v, "Etagere", new Vector3((x0 + x1) / 2f, yb, zFront + shelfD / 2f), new Vector3(w - 0.03f, 0.008f, shelfD), mSteel, Quaternion.Euler(-12f, 0f, 0f));
            for (int c = 0; c < cols; c++)
            {
                float xc = x0 + (c + 0.5f) * cw;
                if (c > 0) LBox(v, "Separation", new Vector3(x0 + c * cw, yb + rh * 0.3f, zFront + shelfD / 2f), new Vector3(0.006f, rh * 0.6f, shelfD), acry);
                LBox(v, "Etiquette", new Vector3(xc, yb + 0.02f, zFront + 0.005f), new Vector3(cw * 0.45f, 0.025f, 0.004f), tag);
                GameObject slot = new GameObject("Emplacement_" + c + "_" + row);    // ici se poseront les piles de tickets
                slot.transform.SetParent(v, false);
                slot.transform.localPosition = new Vector3(xc, yb + 0.01f, zFront + shelfD * 0.45f);
                slot.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            }
        }
    }

    static void PrintPanel(Transform parent, string n, Vector3 c, Vector2 size)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = n;
        q.transform.SetParent(parent, false);
        q.transform.localPosition = c;
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        q.GetComponent<Renderer>().sharedMaterial = Mat("V2_" + n, null, null, Color.white, 0.45f, 0f, 0.18f, CounterDir + n + ".png");
    }

    static void V2PlacePlayer()
    {
        FirstPersonController p = Object.FindAnyObjectByType<FirstPersonController>();
        if (p == null) return;
        p.transform.position = P(2f, 0.15f, -5f);
        p.transform.rotation = Quaternion.identity;
        EditorUtility.SetDirty(p.transform);
    }
}
