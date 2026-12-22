using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Menu : BroJustGamble > Construire la superette
// Construit le Bro Market dans la scene ouverte. On peut relancer le menu : l'ancienne version est remplacee.
public static partial class StoreBuilder
{
    const string ArtDir = "Assets/Art/Store";
    const string GenDir = "Assets/Generated/Store";
    const string MatDir = GenDir + "/Materials";
    const string MeshDir = GenDir + "/Meshes";
    const string RootName = "BroMarket";

    // Dimensions du magasin (en metres)
    const float StoreHalfWidth = 6f;   // x de -6 a 6
    const float StoreDepth = 10f;      // z de 0 a 10
    const float WallHeight = 3.3f;
    const float CeilingHeight = 2.85f; // faux plafond
    const float WallThick = 0.2f;

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static int meshCounter;
    static Transform root;
    static int modelsPlaced;
    static readonly HashSet<string> missingModels = new HashSet<string>();

    [MenuItem("BroJustGamble/Construire la superette")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Bro Market", "Arrete d'abord le mode Play (bouton Play en haut), puis relance ce menu.", "OK");
            return;
        }

        mats.Clear();
        meshCounter = 0;
        modelsPlaced = 0;
        missingModels.Clear();
        PrepareFolders();
        PrepareNormalMaps();
        PrepareRealTextures();
        SharpenTextures();

        GameObject old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        DisableTestObjects();

        root = new GameObject(RootName).transform;

        BuildShell();
        BuildStorefront();
        BuildExterior();
        BuildLights();
        BuildInterior();
        BuildPolyHavenDressing();
        BuildDetails();
        BuildLightProbes();
        BuildPostProcess();
        BuildSky();
        PlacePlayer();
        EnsureGameSystems();

        SetStaticRecursive(root);
        SetupLighting();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root.gameObject;
        string report = "Bro Market construit !\n\nModeles Poly Haven places : " + modelsPlaced;
        if (missingModels.Count > 0)
            report += "\n\nIntrouvables (remplaces par des boites) :\n" + string.Join("\n", missingModels);
        report += "\n\nFais Ctrl+S, puis BroJustGamble > Precalculer l'eclairage.";
        Debug.Log(report);
        EditorUtility.DisplayDialog("Bro Market", report, "OK");
    }

    // ---------------- Preparation ----------------

    static void PrepareFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/Generated", "Store");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(GenDir, "Materials");
        if (AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.DeleteAsset(MeshDir);
        AssetDatabase.CreateFolder(GenDir, "Meshes");
        if (AssetDatabase.IsValidFolder(ProdDir)) AssetDatabase.DeleteAsset(ProdDir);
        AssetDatabase.CreateFolder(GenDir, "Produits");
    }

    static void PrepareNormalMaps()
    {
        string[] normals = { "floor_normal", "wall_normal", "ceiling_normal", "pegboard_normal", "asphalt_normal", "floor_tan_normal", "ceiling_tile_normal" };
        foreach (string n in normals)
        {
            string path = ArtDir + "/" + n + ".png";
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
        }
    }

    // Textures nettes : filtrage anisotrope, compression haute qualite, mipmaps plus fins
    static void SharpenTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir, "Assets/Art/Products" });
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool changed = ti.anisoLevel != 16 || ti.textureCompression != TextureImporterCompression.CompressedHQ || ti.filterMode != FilterMode.Trilinear || ti.mipMapBias > -0.29f;
            if (!changed) continue;
            ti.anisoLevel = 16;
            ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.mipMapBias = -0.3f;
            ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            ti.SaveAndReimport();
        }

        foreach (RenderPipelineAsset rp in new[] { GraphicsSettings.defaultRenderPipeline, QualitySettings.renderPipeline })
        {
            UniversalRenderPipelineAsset urp = rp as UniversalRenderPipelineAsset;
            if (urp == null) continue;
            urp.renderScale = 1f;
            urp.msaaSampleCount = 4;
            EditorUtility.SetDirty(urp);
        }
    }

    static void DisableTestObjects()
    {
        foreach (GameObject go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name.StartsWith("Plane") || go.name.StartsWith("Cube")) go.SetActive(false);
        }
    }

    // ---------------- Textures realistes et ciel (Poly Haven) ----------------

    static readonly string[] RealTextures = { "floor_tiles_06", "beige_wall_001", "concrete_wall_004", "asphalt_02", "brushed_concrete", "brown_planks_05" };
    const string SkyHdri = "abandoned_parking";

    static void PrepareRealTextures()
    {
        try
        {
            for (int i = 0; i < RealTextures.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Bro Market", "Textures realistes : " + RealTextures[i], (float)i / (RealTextures.Length + 1));
                if (PolyHavenTex.EnsureTexture(RealTextures[i])) PolyHavenTex.PrepareMaps(RealTextures[i]);
            }
            EditorUtility.DisplayProgressBar("Bro Market", "Ciel : " + SkyHdri, 0.95f);
            PolyHavenTex.EnsureHdri(SkyHdri);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        AssetDatabase.Refresh();
        foreach (string id in RealTextures) PolyHavenTex.ConfigureImporters(id);
        PolyHavenTex.ConfigureHdri(SkyHdri);
    }

    static Material RealMat(string name, string texId, float smoothness, Material fallback)
    {
        if (mats.TryGetValue(name, out Material cached)) return cached;
        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        if (!PolyHavenTex.Apply(m, texId, smoothness)) return fallback;
        mats[name] = m;
        return m;
    }

    static void BuildSky()
    {
        Texture hdr = AssetDatabase.LoadAssetAtPath<Texture>(PolyHavenTex.Hdri(SkyHdri));
        if (hdr == null) return;
        string path = GenDir + "/Ciel.mat";
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Panoramic"));
            AssetDatabase.CreateAsset(sky, path);
        }
        sky.SetTexture("_MainTex", hdr);
        sky.SetFloat("_Exposure", 1f);
        sky.SetFloat("_Mapping", 1f);
        sky.SetFloat("_ImageType", 0f);
        sky.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
        EditorUtility.SetDirty(sky);

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        DynamicGI.UpdateEnvironment();
    }

    // ---------------- Coque du magasin ----------------

    static void BuildShell()
    {
        Transform t = Group("Coque");
        Material floor = Mat("SolCarrelage", "floor_tan_albedo", "floor_tan_normal", Color.white, 0.72f, 0f);
        Material wall = RealMat("MurReel", "beige_wall_001", 0.6f, Mat("Mur", "wall_albedo", "wall_normal", Color.white, 0.15f, 0f));
        Material ceiling = Mat("DallePlafond", "ceiling_tile_albedo", "ceiling_tile_normal", Color.white, 0.1f, 0f);

        float w = StoreHalfWidth * 2f;
        TiledBox("Sol", t, new Vector3(0f, -0.05f, StoreDepth / 2f), new Vector3(w, 0.1f, StoreDepth), floor, 1.2f);
        TiledBox("Plafond", t, new Vector3(0f, CeilingHeight + 0.05f, StoreDepth / 2f), new Vector3(w, 0.1f, StoreDepth), ceiling, 0.6f);

        TiledBox("MurFond", t, new Vector3(0f, WallHeight / 2f, StoreDepth + WallThick / 2f), new Vector3(w + WallThick * 2f, WallHeight, WallThick), wall, 2f);
        TiledBox("MurGauche", t, new Vector3(-StoreHalfWidth - WallThick / 2f, WallHeight / 2f, StoreDepth / 2f), new Vector3(WallThick, WallHeight, StoreDepth), wall, 2f);
        TiledBox("MurDroit", t, new Vector3(StoreHalfWidth + WallThick / 2f, WallHeight / 2f, StoreDepth / 2f), new Vector3(WallThick, WallHeight, StoreDepth), wall, 2f);

    }

    static void BuildStorefront()
    {
        Transform t = Group("Facade");
        Material wall = RealMat("FacadeReel", "concrete_wall_004", 0.5f, Mat("Mur", "wall_albedo", "wall_normal", Color.white, 0.15f, 0f));
        Material frame = Mat("Montant", null, null, new Color(0.12f, 0.12f, 0.14f), 0.6f, 0.8f);
        Material glass = GlassMat();
        Material signMat = Mat("Enseigne", "sign_market", null, Color.white, 0.5f, 0f, 0.6f);
        float facadeTop = 3.9f;

        foreach (float side in new[] { -1f, 1f })
        {
            float x0 = side < 0 ? -StoreHalfWidth - WallThick : 1f;
            float x1 = side < 0 ? -1f : StoreHalfWidth + WallThick;
            float cx = (x0 + x1) / 2f;
            float len = x1 - x0;
            string s = side < 0 ? "G" : "D";

            TiledBox("Muret" + s, t, new Vector3(cx, 0.45f, 0f), new Vector3(len, 0.9f, WallThick), wall, 2f);
            TiledBox("Linteau" + s, t, new Vector3(cx, (2.6f + facadeTop) / 2f, 0f), new Vector3(len, facadeTop - 2.6f, WallThick), wall, 2f);
            GameObject g = PlainBox("Vitre" + s, t, new Vector3(cx, 1.75f, 0f), new Vector3(len, 1.7f, 0.02f), glass, true);
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            int panels = 4;
            for (int i = 0; i <= panels; i++)
            {
                float x = Mathf.Lerp(x0 + 0.05f, x1 - 0.05f, (float)i / panels);
                PlainBox("MontantVitre" + s + i, t, new Vector3(x, 1.75f, 0f), new Vector3(0.06f, 1.7f, 0.08f), frame, false);
            }
        }

        TiledBox("LinteauPorte", t, new Vector3(0f, (2.4f + facadeTop) / 2f, 0f), new Vector3(2f, facadeTop - 2.4f, WallThick), wall, 2f);
        PlainBox("CadrePorteG", t, new Vector3(-1f, 1.2f, 0f), new Vector3(0.08f, 2.4f, 0.22f), frame, true);
        PlainBox("CadrePorteD", t, new Vector3(1f, 1.2f, 0f), new Vector3(0.08f, 2.4f, 0.22f), frame, true);

        Quad("Enseigne", t, new Vector3(0f, 3.2f, -WallThick / 2f - 0.02f), new Vector2(7.6f, 1.2f), Quaternion.identity, signMat);
    }

    static void BuildExterior()
    {
        Transform t = Group("Exterieur");
        Material asphalt = RealMat("BitumeReel", "asphalt_02", 0.7f, Mat("Bitume", "asphalt_albedo", "asphalt_normal", Color.white, 0.25f, 0f));
        Material concrete = RealMat("TrottoirReel", "brushed_concrete", 0.6f, Mat("Trottoir", "wall_albedo", "wall_normal", new Color(0.72f, 0.72f, 0.7f), 0.2f, 0f));
        Material white = Mat("LigneBlanche", null, null, new Color(0.9f, 0.9f, 0.85f), 0.3f, 0f);
        Material atmBody = Mat("ATM", null, null, new Color(0.18f, 0.2f, 0.24f), 0.5f, 0.6f);
        Material atmScreen = Emissive("EcranATM", new Color(0.1f, 0.45f, 1f), 2f);

        TiledBox("Parking", t, new Vector3(0f, -0.17f, -6f), new Vector3(50f, 0.1f, 50f), asphalt, 4f);
        TiledBox("Trottoir", t, new Vector3(0f, -0.06f, -1.55f), new Vector3(20f, 0.12f, 2.9f), concrete, 2f);

        for (int i = 0; i < 7; i++)
        {
            float x = -7.8f + i * 2.6f;
            PlainBox("LigneParking" + i, t, new Vector3(x, -0.115f, -6.5f), new Vector3(0.12f, 0.01f, 4.5f), white, false);
        }

        PlainBox("ATM", t, new Vector3(-4.5f, 0.85f, -0.45f), new Vector3(0.8f, 1.7f, 0.6f), atmBody, true);
        Quad("EcranATM", t, new Vector3(-4.5f, 1.25f, -0.76f), new Vector2(0.45f, 0.32f), Quaternion.identity, atmScreen);
    }

    static void BuildLights()
    {
        Transform t = Group("Eclairage");

        // Sonde de reflets : sans elle, le metal et les vitres paraissent noirs
        GameObject pgo = new GameObject("SondeReflets");
        pgo.transform.SetParent(t, false);
        pgo.transform.position = new Vector3(0f, 1.6f, StoreDepth / 2f);
        ReflectionProbe probe = pgo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.boxProjection = true;
        probe.size = new Vector3(StoreHalfWidth * 2f, WallHeight, StoreDepth);
        probe.center = new Vector3(0f, WallHeight / 2f - 1.6f, 0f);
        probe.resolution = 128;
        probe.intensity = 1f;
        // Dalles lumineuses encastrees + lumieres chaudes
        Material troffer = Mat("DalleLumineuse", "troffer", null, Color.white, 0.6f, 0f, 2.2f);
        float[] tx = { -4.6f, -2.45f, -0.3f, 1.85f, 4.0f };
        float[] tz = { 1.6f, 4.0f, 6.4f, 8.6f };
        foreach (float x in tx)
            foreach (float z in tz)
            {
                GameObject q = Quad("DalleLumineuse", t, new Vector3(x, CeilingHeight - 0.004f, z), new Vector2(0.6f, 1.2f), Quaternion.Euler(-90f, 0f, 0f), troffer);
                q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        float[] xs = { -4.6f, -1.4f, 1.85f, 4.6f };
        float[] zs = { 1.8f, 5.0f, 8.2f };
        int i = 0;
        foreach (float x in xs)
        {
            foreach (float z in zs)
            {
                GameObject lgo = new GameObject("Lumiere" + i);
                lgo.transform.SetParent(t, false);
                lgo.transform.position = new Vector3(x, CeilingHeight - 0.25f, z);
                Light l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 6f;
                l.intensity = 1.9f;
                l.color = new Color(1f, 0.86f, 0.68f);
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.shadows = LightShadows.Soft;
                l.shapeRadius = 0.3f;
                i++;
            }
        }
    }

    // ---------------- Post-traitement (le look KEEP GAMBLING) ----------------

    static void BuildPostProcess()
    {
        string path = GenDir + "/PostProcess_Superette.asset";
        AssetDatabase.DeleteAsset(path);
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        Tonemapping tone = AddComp<Tonemapping>(profile);
        tone.mode.Override(TonemappingMode.ACES);

        Bloom bloom = AddComp<Bloom>(profile);
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.6f);

        Vignette vig = AddComp<Vignette>(profile);
        vig.intensity.Override(0.3f);
        vig.smoothness.Override(0.45f);

        FilmGrain grain = AddComp<FilmGrain>(profile);
        grain.type.Override(FilmGrainLookup.Medium1);
        grain.intensity.Override(0.12f);

        ColorAdjustments ca = AddComp<ColorAdjustments>(profile);
        ca.postExposure.Override(0.3f);
        ca.contrast.Override(16f);
        ca.saturation.Override(12f);
        ca.colorFilter.Override(new Color(1f, 0.96f, 0.9f));

        WhiteBalance wb = AddComp<WhiteBalance>(profile);
        wb.temperature.Override(14f);
        wb.tint.Override(3f);

        EditorUtility.SetDirty(profile);

        GameObject vgo = new GameObject("PostProcess_Superette");
        vgo.transform.SetParent(root, false);
        Volume v = vgo.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 10f;
        v.sharedProfile = profile;

        Camera cam = Camera.main;
        if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            UniversalAdditionalCameraData data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            EditorUtility.SetDirty(data);
        }
    }

    static T AddComp<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T c = profile.Add<T>(true);
        c.name = typeof(T).Name;
        c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }

    // Argent, interactions (touche F) et ticket en main
    static void EnsureGameSystems()
    {
        FirstPersonController p = Object.FindAnyObjectByType<FirstPersonController>();
        if (p != null && p.GetComponent<PlayerInteractor>() == null) Undo.AddComponent<PlayerInteractor>(p.gameObject);

        GameObject sys = GameObject.Find("Systemes");
        if (sys == null) sys = new GameObject("Systemes");
        if (Object.FindAnyObjectByType<GameInput>() == null) sys.AddComponent<GameInput>();
        if (Object.FindAnyObjectByType<TouchControls>() == null) sys.AddComponent<TouchControls>();
        if (Object.FindAnyObjectByType<Wallet>() == null) sys.AddComponent<Wallet>();
        if (Object.FindAnyObjectByType<ScratchTicket>() == null) sys.AddComponent<ScratchTicket>();
        if (Object.FindAnyObjectByType<HeartRate>() == null) sys.AddComponent<HeartRate>();
        if (Object.FindAnyObjectByType<PlayerHands>() == null) sys.AddComponent<PlayerHands>();
        if (Object.FindAnyObjectByType<JobManager>() == null) sys.AddComponent<JobManager>();
        CustomerManager cm = Object.FindAnyObjectByType<CustomerManager>();
        if (cm == null) cm = sys.AddComponent<CustomerManager>();
        if (Object.FindAnyObjectByType<Objectives>() == null) sys.AddComponent<Objectives>();
        if (Object.FindAnyObjectByType<RentManager>() == null) sys.AddComponent<RentManager>();
        // modele des clients (le personnage Mixamo du joueur, tete visible, sans HandIK), cache
        Transform models = sys.transform.Find("ModelesClients");
        if (models != null) Object.DestroyImmediate(models.gameObject);
        GameObject mg = new GameObject("ModelesClients");
        mg.transform.SetParent(sys.transform, false);
        GameObject tpl = MixamoSetup.Instantiate("Joueur", mg.transform);
        if (tpl != null) tpl.SetActive(false);
        cm.template = tpl;
        EditorUtility.SetDirty(cm);
        Inventory inv = Object.FindAnyObjectByType<Inventory>();
        if (inv == null) inv = sys.AddComponent<Inventory>();
        inv.cansTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Products/prod_cans.png");
        inv.bottlesTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Products/prod_bottles.png");
        inv.productsTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "/products_atlas.png");
        inv.cigsTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Products/prod_cigs.png");
        inv.bagsTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Products/prod_bags.png");
        inv.candyTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Products/prod_candy.png");
        inv.boxesTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Products/prod_boxes.png");
        EditorUtility.SetDirty(inv);

        // personnage Mixamo du joueur (si installe) : corps + main qui tient les objets
        if (p != null && p.transform.Find("Joueur_Mixamo") == null)
        {
            GameObject body = MixamoSetup.Instantiate("Joueur", p.transform);
            if (body != null)
            {
                body.transform.localPosition = new Vector3(0f, 0f, -0.12f);
                body.transform.localRotation = Quaternion.identity;
                body.AddComponent<HandIK>();
            }
        }
        if (p != null && p.GetComponent<PlayerBody>() == null) p.gameObject.AddComponent<PlayerBody>();
        // bras a la premiere personne accroches a la camera + changement de vue (V)
        if (p != null && p.GetComponent<FirstPersonArms>() == null) p.gameObject.AddComponent<FirstPersonArms>();
    }

    static void PlacePlayer()
    {
        FirstPersonController p = Object.FindAnyObjectByType<FirstPersonController>();
        if (p == null) return;
        Undo.RecordObject(p.transform, "Placer le joueur");
        p.transform.position = new Vector3(0f, 0.05f, -2.2f);
        p.transform.rotation = Quaternion.identity;
    }

    // ---------------- Modeles Poly Haven ----------------

    const string PolyDir = "Assets/Models/PolyHaven";

    // Pose un modele Poly Haven : le bas du modele sur floorPos.y, centre sur floorPos.x/z. Renvoie null s'il n'est pas telecharge.
    static GameObject Model(string id, Transform parent, Vector3 floorPos, float yRot, bool collider = false)
    {
        string path = PolyDir + "/" + id + "/" + id + ".gltf";
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            Object main = AssetDatabase.LoadMainAssetAtPath(path);
            missingModels.Add(id + (main == null ? " (fichier non importe)" : " (type " + main.GetType().Name + ")"));
            return null;
        }
        modelsPlaced++;
        GameObject go = PrefabUtility.InstantiatePrefab(asset) as GameObject;
        if (go == null) go = Object.Instantiate(asset);
        go.name = id;
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        go.transform.position = Vector3.zero;
        if (GetBounds(go, out Bounds b))
            go.transform.position = floorPos - new Vector3(b.center.x, b.min.y, b.center.z);
        else
            go.transform.position = floorPos;
        if (collider) AddBoundsCollider(go, parent);
        return go;
    }

    static bool GetBounds(GameObject go, out Bounds b)
    {
        b = new Bounds();
        bool has = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        return has;
    }

    static void AddBoundsCollider(GameObject go, Transform parent)
    {
        if (!GetBounds(go, out Bounds b)) return;
        GameObject col = new GameObject(go.name + "_Collision");
        col.transform.SetParent(parent, false);
        col.transform.position = b.center;
        col.AddComponent<BoxCollider>().size = b.size;
    }

    // Colle un cote du modele contre une valeur (axis : 0 = x, 1 = y, 2 = z ; useMax = cote max sinon cote min)
    static void Snap(GameObject go, int axis, float value, bool useMax)
    {
        if (go == null || !GetBounds(go, out Bounds b)) return;
        float cur = useMax ? b.max[axis] : b.min[axis];
        Vector3 d = Vector3.zero;
        d[axis] = value - cur;
        go.transform.position += d;
    }

    // Remplit une etagere le long de z avec des modeles. Renvoie false si aucun modele n'est disponible.
    static bool FillShelfWithModels(Transform parent, string[] ids, float x, float y, float z0, float z1, float yRot, float gap = 0.03f)
    {
        float z = z0;
        int k = 0;
        bool any = false;
        int guard = 0;
        while (z < z1 && guard++ < 200)
        {
            string id = ids[k % ids.Length];
            k++;
            GameObject go = Model(id, parent, new Vector3(x, y, 0f), yRot);
            if (go == null) { if (k >= ids.Length && !any) return false; continue; }
            GetBounds(go, out Bounds b);
            float w = b.size.z;
            if (z + w > z1) { Object.DestroyImmediate(go); break; }
            go.transform.position += new Vector3(0f, 0f, (z + w / 2f) - b.center.z);
            z += w + gap;
            any = true;
        }
        return any;
    }

    static void BuildPolyHavenDressing()
    {
        Transform t = Group("Decor");

        // Interieur
        GameObject ext = Model("korean_fire_extinguisher_01", t, new Vector3(-5.7f, 0f, 0.7f), 90f);
        Snap(ext, 0, -StoreHalfWidth + 0.02f, false);
        Model("WetFloorSign_01", t, new Vector3(-2.2f, 0f, 2.6f), 30f);
        Model("cardboard_box_01", t, new Vector3(5.2f, 0f, 8.5f), 12f, true);
        Model("cardboard_box_01", t, new Vector3(4.5f, 0f, 8.7f), -20f, true);
        Model("plastic_crate_01", t, new Vector3(3.8f, 0f, 8.7f), 5f, true);

        // Exterieur
        Model("metal_trash_can", t, new Vector3(1.8f, 0f, -0.8f), 0f, true);
        Model("trashbag", t, new Vector3(2.6f, 0f, -0.6f), 40f);
        Model("trashbag", t, new Vector3(2.4f, 0f, -1.2f), -70f);
        Model("street_lamp_01", t, new Vector3(-9f, -0.12f, -10f), 0f, true);
        Model("street_lamp_01", t, new Vector3(9f, -0.12f, -10f), 180f, true);
        GameObject box = Model("utility_box_01", t, new Vector3(6.6f, 0f, 3f), 90f, false);
        Snap(box, 0, StoreHalfWidth + WallThick, false);
        if (box != null) AddBoundsCollider(box, t);
        Model("fire_hydrant", t, new Vector3(7.5f, 0f, -2.4f), 0f, true);
        for (int i = 0; i < 4; i++) Model("concrete_road_barrier", t, new Vector3(-6f + i * 4f, -0.12f, -17f), 0f, true);
        Model("water_manhole_cover", t, new Vector3(2.5f, -0.12f, -8f), 0f);
        GameObject sec = Model("security_light", t, new Vector3(-4.5f, 2.75f, -0.3f), 180f);
        Snap(sec, 2, -WallThick / 2f, true);
    }

    // ---------------- Details d'architecture ----------------

    static void PriceStrip(Transform parent, float x, float y, float zc, float len, float side)
    {
        string name = "Prix_" + Mathf.RoundToInt(len * 10f);
        Material m;
        if (!mats.TryGetValue(name, out m))
        {
            m = Mat(name, "price_strip", null, Color.white, 0.5f, 0f, 0.15f);
            m.SetTextureScale("_BaseMap", new Vector2(len / 1.1f, 1f));
            m.SetTextureScale("_EmissionMap", new Vector2(len / 1.1f, 1f));
            EditorUtility.SetDirty(m);
        }
        Quaternion rot = Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f);
        Quad("EtiquettesPrix", parent, new Vector3(x, y, zc), new Vector2(len, 0.035f), rot, m)
            .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static Material DecalMat(string name, string file, float smoothness, float opacity)
    {
        Material m = Mat(name, file, null, new Color(1f, 1f, 1f, opacity), smoothness, 0f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent - 10;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Decal(Transform parent, string name, Material m, Vector3 pos, float size, float yRot, bool ceiling = false)
    {
        Quaternion rot = Quaternion.Euler(0f, yRot, 0f) * Quaternion.Euler(ceiling ? -90f : 90f, 0f, 0f);
        GameObject q = Quad(name, parent, pos, new Vector2(size, size), rot, m);
        q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static void BuildDetails()
    {
        Transform t = Group("Details");
        Material tbar = Mat("FauxPlafondRail", null, null, new Color(0.88f, 0.88f, 0.86f), 0.4f, 0.3f);
        Material plinthe = Mat("Plinthe", null, null, new Color(0.16f, 0.16f, 0.17f), 0.35f, 0f);
        Material vent = Mat("Grille", "vent", null, Color.white, 0.4f, 0.5f);
        Material exitMat = Mat("Sortie", "exit_sign", null, Color.white, 0.5f, 0f, 2.5f);
        Material staffSign = Mat("PanneauPrive", "staff_sign", null, Color.white, 0.4f, 0f, 0.1f);
        Material door = Mat("PorteReserve", null, null, new Color(0.32f, 0.34f, 0.36f), 0.45f, 0.5f);
        Material frame = Mat("Montant", null, null, new Color(0.12f, 0.12f, 0.14f), 0.6f, 0.8f);
        Material white = Mat("PlastiqueBlanc", null, null, new Color(0.92f, 0.92f, 0.9f), 0.4f, 0f);
        Material dome = Mat("DomeCamera", null, null, new Color(0.05f, 0.05f, 0.06f), 0.95f, 0.2f);

        // Rails du faux plafond
        float yRail = CeilingHeight - 0.006f;
        for (float x = -StoreHalfWidth + 0.6f; x < StoreHalfWidth - 0.01f; x += 0.6f)
            PlainBox("Rail", t, new Vector3(x, yRail, StoreDepth / 2f), new Vector3(0.024f, 0.012f, StoreDepth), tbar, false);
        for (float z = 0.6f; z < StoreDepth - 0.01f; z += 0.6f)
            PlainBox("Rail", t, new Vector3(0f, yRail, z), new Vector3(StoreHalfWidth * 2f, 0.012f, 0.024f), tbar, false);

        // Plinthes
        PlainBox("PlintheGauche", t, new Vector3(-StoreHalfWidth + 0.008f, 0.05f, StoreDepth / 2f), new Vector3(0.016f, 0.1f, StoreDepth), plinthe, false);
        PlainBox("PlintheDroite", t, new Vector3(StoreHalfWidth - 0.008f, 0.05f, StoreDepth / 2f), new Vector3(0.016f, 0.1f, StoreDepth), plinthe, false);
        PlainBox("PlintheFond", t, new Vector3(0f, 0.05f, StoreDepth - 0.008f), new Vector3(StoreHalfWidth * 2f, 0.1f, 0.016f), plinthe, false);
        PlainBox("PlintheFacadeG", t, new Vector3(-3.5f, 0.05f, WallThick / 2f + 0.008f), new Vector3(5f, 0.1f, 0.016f), plinthe, false);
        PlainBox("PlintheFacadeD", t, new Vector3(3.5f, 0.05f, WallThick / 2f + 0.008f), new Vector3(5f, 0.1f, 0.016f), plinthe, false);

        // Bouches d'aeration
        Vector3[] vents = { new Vector3(-1.75f, 0f, 3.5f), new Vector3(1.75f, 0f, 6.5f), new Vector3(-1.75f, 0f, 8.6f), new Vector3(1.75f, 0f, 1.1f) };
        foreach (Vector3 v in vents)
            Quad("Aeration", t, new Vector3(v.x, CeilingHeight - 0.002f, v.z), new Vector2(0.55f, 0.55f), Quaternion.Euler(-90f, 0f, 0f), vent);

        // Panneau SORTIE au-dessus de la porte
        PlainBox("BoitierSortie", t, new Vector3(0f, 2.62f, WallThick / 2f + 0.04f), new Vector3(0.52f, 0.2f, 0.07f), frame, false);
        Quad("Sortie", t, new Vector3(0f, 2.62f, WallThick / 2f + 0.076f), new Vector2(0.5f, 0.19f), Quaternion.Euler(0f, 180f, 0f), exitMat);

        // Porte de la reserve (mur du fond, a droite)
        float dx = 4.6f, dzw = StoreDepth;
        PlainBox("PorteReserve", t, new Vector3(dx, 1.05f, dzw - 0.025f), new Vector3(0.9f, 2.1f, 0.05f), door, true);
        PlainBox("CadreHaut", t, new Vector3(dx, 2.13f, dzw - 0.03f), new Vector3(1.02f, 0.06f, 0.06f), frame, false);
        PlainBox("CadreG", t, new Vector3(dx - 0.48f, 1.08f, dzw - 0.03f), new Vector3(0.06f, 2.16f, 0.06f), frame, false);
        PlainBox("CadreD", t, new Vector3(dx + 0.48f, 1.08f, dzw - 0.03f), new Vector3(0.06f, 2.16f, 0.06f), frame, false);
        PlainBox("Poignee", t, new Vector3(dx + 0.32f, 1.0f, dzw - 0.07f), new Vector3(0.14f, 0.03f, 0.04f), frame, false);
        Quad("PanneauPrive", t, new Vector3(dx, 1.6f, dzw - 0.052f), new Vector2(0.4f, 0.2f), Quaternion.identity, staffSign);

        // Prises electriques
        PlainBox("Prise", t, new Vector3(-StoreHalfWidth + 0.01f, 0.3f, 1.2f), new Vector3(0.02f, 0.12f, 0.08f), white, false);
        PlainBox("Prise", t, new Vector3(5.5f, 0.3f, StoreDepth - 0.01f), new Vector3(0.08f, 0.12f, 0.02f), white, false);
        PlainBox("Interrupteur", t, new Vector3(3.9f, 1.2f, StoreDepth - 0.01f), new Vector3(0.02f, 0.12f, 0.08f), white, false);

        // Cameras de surveillance
        foreach (Vector3 p in new[] { new Vector3(5.5f, CeilingHeight - 0.08f, 0.6f), new Vector3(-5.2f, CeilingHeight - 0.08f, 9.2f) })
        {
            GameObject d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(d.GetComponent<Collider>());
            d.name = "CameraSurveillance";
            d.transform.SetParent(t, false);
            d.transform.position = p;
            d.transform.localScale = new Vector3(0.16f, 0.1f, 0.16f);
            d.GetComponent<Renderer>().sharedMaterial = dome;
        }

        // Salete, traces et flaque
        Material stain = DecalMat("TacheSol", "decal_stain", 0.2f, 0.7f);
        Material scuffs = DecalMat("TracesSol", "decal_scuffs", 0.3f, 0.6f);
        Material puddle = DecalMat("Flaque", "decal_puddle", 0.97f, 0.35f);
        Material tire = DecalMat("TracesPneus", "decal_tire", 0.2f, 0.6f);
        Material ceilingStain = DecalMat("TachePlafond", "decal_ceiling_stain", 0.1f, 0.8f);

        Decal(t, "Traces", scuffs, new Vector3(0f, 0.003f, 1.2f), 2.2f, 10f);
        Decal(t, "Traces", scuffs, new Vector3(2.4f, 0.003f, 2.8f), 2f, 75f);
        Decal(t, "Traces", scuffs, new Vector3(-1.9f, 0.003f, 6f), 2f, 140f);
        Decal(t, "Tache", stain, new Vector3(-4.6f, 0.004f, 4.2f), 1.1f, 30f);
        Decal(t, "Tache", stain, new Vector3(1f, 0.004f, 8.6f), 0.9f, 200f);
        Decal(t, "Tache", stain, new Vector3(2.6f, 0.004f, 1.6f), 0.7f, 95f);
        Decal(t, "Flaque", puddle, new Vector3(-2.5f, 0.005f, 3.1f), 1.2f, 0f);
        Decal(t, "TachePlafond", ceilingStain, new Vector3(-3.3f, CeilingHeight - 0.001f, 6.9f), 0.9f, 0f, true);
        Decal(t, "TachePlafond", ceilingStain, new Vector3(2.7f, CeilingHeight - 0.001f, 3.9f), 0.6f, 50f, true);

        Decal(t, "TracesPneus", tire, new Vector3(-3.5f, -0.115f, -7f), 4f, 15f);
        Decal(t, "TracesPneus", tire, new Vector3(4.2f, -0.115f, -8f), 4f, -10f);
        Decal(t, "TacheTrottoir", stain, new Vector3(3.5f, 0.003f, -1.5f), 1.3f, 60f);
        Decal(t, "TacheTrottoir", stain, new Vector3(-6f, 0.003f, -2f), 1f, 10f);
    }

    // ---------------- Eclairage precalcule ----------------

    static void BuildLightProbes()
    {
        GameObject go = new GameObject("SondesLumiere");
        go.transform.SetParent(root, false);
        LightProbeGroup g = go.AddComponent<LightProbeGroup>();
        List<Vector3> pts = new List<Vector3>();
        float[] ys = { 0.4f, 1.4f, 2.4f };
        for (float x = -5.5f; x <= 5.51f; x += 1.1f)
            for (float z = 0.5f; z <= 9.51f; z += 1f)
                foreach (float y in ys) pts.Add(new Vector3(x, y, z));
        for (float x = -10f; x <= 10.01f; x += 4f)
            for (float z = -12f; z <= -0.9f; z += 3f)
            {
                pts.Add(new Vector3(x, 0.5f, z));
                pts.Add(new Vector3(x, 2.2f, z));
            }
        g.probePositions = pts.ToArray();
    }

    static void SetupLighting()
    {
        string path = GenDir + "/Eclairage.lighting";
        LightingSettings ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (ls == null)
        {
            ls = new LightingSettings();
            AssetDatabase.CreateAsset(ls, path);
        }
        ls.bakedGI = true;
        ls.realtimeGI = false;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.lightmapResolution = 12f;
        ls.lightmapPadding = 2;
        ls.lightmapMaxSize = 1024;
        ls.directSampleCount = 32;
        ls.indirectSampleCount = 256;
        ls.environmentSampleCount = 128;
        ls.maxBounces = 2;
        ls.ao = true;
        ls.aoMaxDistance = 0.8f;
        ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        EditorUtility.SetDirty(ls);
        Lightmapping.lightingSettings = ls;

        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) l.lightmapBakeType = LightmapBakeType.Mixed;
    }

    [MenuItem("BroJustGamble/Precalculer l'eclairage")]
    public static void Bake()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Bro Market", "Arrete d'abord le mode Play, puis relance ce menu.", "OK");
            return;
        }
        SetupLighting();
        EditorSceneManager.SaveOpenScenes();
        if (Lightmapping.BakeAsync())
            EditorUtility.DisplayDialog("Bro Market", "Le precalcul de l'eclairage a demarre.\n\nSuis la barre de progression en bas a droite de Unity. Ca peut prendre quelques minutes.\n\nQuand c'est fini : Ctrl+S, puis Play.", "OK");
        else
            EditorUtility.DisplayDialog("Bro Market", "Le precalcul n'a pas pu demarrer. Regarde la Console.", "OK");
    }

    // ---------------- Outils ----------------

    static Transform Group(string name)
    {
        Transform g = new GameObject(name).transform;
        g.SetParent(root, false);
        return g;
    }

    static GameObject PlainBox(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    // Boite dont la texture se repete selon sa taille reelle (tile = taille d'une repetition en metres)
    static GameObject TiledBox(string name, Transform parent, Vector3 center, Vector3 size, Material mat, float tile)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(BuildBoxMesh(size, tile, center), name);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<BoxCollider>().size = size;
        return go;
    }

    static GameObject Quad(string name, Transform parent, Vector3 pos, Vector2 size, Quaternion rot, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Mesh BuildBoxMesh(Vector3 size, float tile, Vector3 worldCenter)
    {
        GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh m = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
        Object.DestroyImmediate(tmp);

        Vector3[] v = m.vertices;
        Vector3[] n = m.normals;
        Vector2[] uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            v[i] = Vector3.Scale(v[i], size);
            Vector3 w = v[i] + worldCenter;
            Vector3 a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            if (a.x > 0.5f) uv[i] = new Vector2(w.z, w.y) / tile;
            else if (a.y > 0.5f) uv[i] = new Vector2(w.x, w.z) / tile;
            else uv[i] = new Vector2(w.x, w.y) / tile;
        }
        m.vertices = v;
        m.uv = uv;
        m.RecalculateBounds();
        m.RecalculateTangents();
        Unwrapping.GenerateSecondaryUVSet(m);
        return m;
    }

    static Mesh SaveMesh(Mesh m, string name)
    {
        meshCounter++;
        m.name = name + "_" + meshCounter;
        AssetDatabase.CreateAsset(m, MeshDir + "/" + m.name + ".asset");
        return m;
    }

    static Texture2D Tex(string file)
    {
        if (string.IsNullOrEmpty(file)) return null;
        string path = file.StartsWith("Assets/") ? file : ArtDir + "/" + file + ".png";
        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t == null) Debug.LogWarning("Texture introuvable : " + path);
        return t;
    }

    static Material Mat(string name, string albedo, string normal, Color color, float smoothness, float metallic, float emission = 0f, string albedoPath = null)
    {
        if (mats.TryGetValue(name, out Material cached)) return cached;

        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }

        Texture2D a = Tex(albedoPath ?? albedo);
        m.SetTexture("_BaseMap", a);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);

        Texture2D nm = Tex(normal);
        if (nm != null)
        {
            m.SetTexture("_BumpMap", nm);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
        }
        else
        {
            m.SetTexture("_BumpMap", null);
            m.DisableKeyword("_NORMALMAP");
        }

        if (emission > 0f && a != null)
        {
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", a);
            m.SetColor("_EmissionColor", Color.white * emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static Material Emissive(string name, Color color, float intensity)
    {
        Material m = Mat(name, null, null, color * 0.3f, 0.5f, 0f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GlassMat()
    {
        Material m = Mat("Vitre", null, null, new Color(0.65f, 0.78f, 0.82f, 0.18f), 0.95f, 0.1f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void SetStaticRecursive(Transform t)
    {
        StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI |
                                  StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                                  StaticEditorFlags.ReflectionProbeStatic;

        MeshRenderer mr = t.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            bool transparent = mr.sharedMaterial != null && mr.sharedMaterial.renderQueue >= 2500;
            if (transparent) flags &= ~(StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic);

            MeshFilter mf = t.GetComponent<MeshFilter>();
            string meshPath = mf != null && mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "";
            bool bigSurface = meshPath.StartsWith(MeshDir);
            mr.receiveGI = bigSurface ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
        }

        if (t.GetComponent<Light>() == null && t.GetComponent<Volume>() == null && t.GetComponent<LightProbeGroup>() == null)
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        foreach (Transform c in t) SetStaticRecursive(c);
    }
}
