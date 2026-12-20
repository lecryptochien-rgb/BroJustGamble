using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Menu : BroJustGamble > Installer les personnages Mixamo
// Regle les FBX Mixamo en Humanoid, decoupe/boucle les animations et cree les controleurs.
//
// Fichiers dans Assets/Models/Mixamo/ :
//   Joueur.fbx, Joueur_Idle.fbx, Joueur_Marche.fbx
//   Vendeur.fbx (The Boss)
//   Vendeur_Idle.fbx            attente a la caisse (boucle)
//   Vendeur_Ennui.fbx           il s'ennuie quand personne n'est la
//   Vendeur_Impatient.fbx       il s'impatiente quand tu ne payes pas
//   Vendeur_Marche.fbx          marche (boucle) - sinon le cycle est pris dans Vendeur_DemarrageMarche.fbx
//   Vendeur_Range.fbx           reassort en hauteur (boucle)
//   Vendeur_RangeBas.fbx        reassort en bas (boucle)
//   Vendeur_Prendre.fbx         prend un ticket / un paquet au mur
//   Vendeur_Lancer.fbx          te lance le paquet de cigarettes
//   Vendeur_Bloquer.fbx         te bloque si tu pars sans payer
public static class MixamoSetup
{
    public const string Dir = "Assets/Models/Mixamo";
    public const string OutDir = "Assets/Generated/Mixamo";

    // Cycle de marche stable dans "Start Walking" de Mixamo (en secondes, sur 2.93 s)
    const float StartWalkLength = 2.93f;
    const float StartWalkCycleFrom = 1.2f;
    const float StartWalkCycleTo = 2.7f;

    class Anim
    {
        public string name;
        public bool loop;
        public string[] files;
        public bool bakeY = true;      // le mouvement vertical reste dans la pose (se baisser...)
        public Anim(string n, bool l, params string[] f) { name = n; loop = l; files = f; }
    }

    // Moment (0-1) ou chaque geste rend la main a la marche
    static readonly Dictionary<string, float> ExitTimes = new Dictionary<string, float>
    {
        { "Prendre", 0.85f }, { "Lancer", 0.85f }, { "Bloquer", 0.85f }, { "Ennui", 0.92f }, { "Impatient", 0.9f },
        { "Ramasser", 0.6f }, { "Payer", 0.55f }, { "Saut", 0.8f }, { "Fume", 0.95f }, { "Fermer", 0.9f },
    };
    static readonly string[] Triggers = { "Prendre", "Lancer", "Bloquer", "Ennui", "Impatient", "Ramasser", "Payer", "Saut", "Fume", "Fermer" };

    [MenuItem("BroJustGamble/Installer les personnages Mixamo")]
    public static void Install()
    {
        EnsureFolder("Assets", "Models");
        EnsureFolder("Assets/Models", "Mixamo");
        EnsureFolder("Assets", "Generated");
        EnsureFolder("Assets/Generated", "Mixamo");

        string report = "";
        report += SetupCharacter("Joueur", new[] {
            new Anim("Idle", true, "Joueur_Idle"),
            new Anim("Marche", true, "Joueur_Marche", "Joueur_DemarrageMarche"),
            new Anim("Prendre", false, "Joueur_Prendre"),
            new Anim("Payer", false, "Joueur_Prendre"),
            new Anim("Ramasser", false, "Joueur_Ramasser"),
            new Anim("Lancer", false, "Joueur_Lancer"),
            new Anim("Saut", false, "Joueur_Saut") { bakeY = false },
        }, 1.4f);
        report += SetupCharacter("Vendeur", new[] {
            new Anim("Idle", true, "Vendeur_Idle"),
            new Anim("Marche", true, "Vendeur_Marche", "Vendeur_DemarrageMarche"),
            new Anim("Ennui", false, "Vendeur_Ennui"),
            new Anim("Impatient", false, "Vendeur_Impatient"),
            new Anim("Range", true, "Vendeur_Range"),
            new Anim("RangeBas", true, "Vendeur_RangeBas"),
            new Anim("Prendre", false, "Vendeur_Prendre"),
            new Anim("Lancer", false, "Vendeur_Lancer"),
            new Anim("Bloquer", false, "Vendeur_Bloquer"),
            new Anim("Fume", false, "Vendeur_Fume"),
            new Anim("Fermer", false, "Vendeur_Fermer"),
        }, 1f);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Personnages Mixamo", report + "\nRelance ensuite BroJustGamble > Construire la superette.", "OK");
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static string SetupCharacter(string who, Anim[] anims, float walkThreshold)
    {
        string charPath = Dir + "/" + who + ".fbx";
        if (!File.Exists(charPath)) return "- " + who + ".fbx introuvable (personnage provisoire utilise)\n";

        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(charPath);
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.importAnimation = false;
        mi.SaveAndReimport();
        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(charPath).OfType<Avatar>().FirstOrDefault();
        ExtractTextures(charPath, who);

        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        Dictionary<string, AnimationClip> imported = new Dictionary<string, AnimationClip>();
        string missing = "";
        foreach (Anim a in anims)
        {
            string file = null;
            foreach (string f in a.files)
                if (File.Exists(Dir + "/" + f + ".fbx")) { file = f; break; }
            if (file == null) { missing += " " + a.name; continue; }
            AnimationClip clip;
            if (!imported.TryGetValue(file, out clip))
            {
                clip = ImportClip(Dir + "/" + file + ".fbx", who + "_" + a.name, a.loop, avatar, file.EndsWith("DemarrageMarche"), a.bakeY);
                imported[file] = clip;
            }
            if (clip != null) clips[a.name] = clip;
        }

        BuildController(who, clips, walkThreshold);
        return "- " + who + " : OK, " + clips.Count + " animations" + (missing.Length > 0 ? " (manquantes :" + missing + ")" : "") + "\n";
    }

    static AnimationClip ImportClip(string path, string clipName, bool loop, Avatar avatar, bool cutWalkCycle, bool bakeY)
    {
        ModelImporter ai = (ModelImporter)AssetImporter.GetAtPath(path);
        ai.animationType = ModelImporterAnimationType.Human;
        // chaque animation garde son propre squelette (les noms d'os varient : mixamorig:, mixamorig7:...),
        // l'Humanoid d'Unity transfere ensuite le mouvement sur n'importe quel personnage
        ai.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        ai.sourceAvatar = null;
        ai.materialImportMode = ModelImporterMaterialImportMode.None;
        ai.importAnimation = true;
        ModelImporterClipAnimation[] defs = ai.defaultClipAnimations;
        foreach (ModelImporterClipAnimation c in defs)
        {
            if (cutWalkCycle)
            {
                // le debut est la mise en marche : on ne garde qu'un cycle de pas
                float start = c.firstFrame;
                float total = c.lastFrame - c.firstFrame;
                c.firstFrame = start + total * (StartWalkCycleFrom / StartWalkLength);
                c.lastFrame = start + total * (StartWalkCycleTo / StartWalkLength);
            }
            c.loopTime = loop;
            c.loopPose = loop;
            c.lockRootRotation = true;
            c.lockRootHeightY = bakeY;
            c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
            c.keepOriginalPositionXZ = true;
            c.name = clipName;
        }
        ai.clipAnimations = defs;
        ai.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
    }

    static void ExtractTextures(string path, string who)
    {
        string texDir = OutDir + "/" + who + "_Textures";
        EnsureFolder(OutDir, who + "_Textures");
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(path);
        if (mi.ExtractTextures(texDir)) AssetDatabase.Refresh();
        mi.SaveAndReimport();
    }

    static void BuildController(string who, Dictionary<string, AnimationClip> clips, float walkThreshold)
    {
        string path = OutDir + "/" + who + ".controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Range", AnimatorControllerParameterType.Bool);
        ac.AddParameter("RangeBas", AnimatorControllerParameterType.Bool);
        foreach (string t in Triggers)
            ac.AddParameter(t, AnimatorControllerParameterType.Trigger);

        AnimatorControllerLayer[] layers = ac.layers;
        layers[0].iKPass = true;
        ac.layers = layers;
        AnimatorStateMachine sm = ac.layers[0].stateMachine;

        BlendTree tree;
        AnimatorState move = ac.CreateBlendTreeInController("Deplacement", out tree, 0);
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        if (clips.TryGetValue("Idle", out AnimationClip idle)) tree.AddChild(idle, 0f);
        if (clips.TryGetValue("Marche", out AnimationClip walk)) tree.AddChild(walk, walkThreshold);
        sm.defaultState = move;

        LoopState(sm, move, clips, "Range", "Reassort");
        LoopState(sm, move, clips, "RangeBas", "ReassortBas");
        foreach (string t in Triggers)
            OneShot(sm, move, clips, t, 0.15f, ExitTimes[t]);
        EditorUtility.SetDirty(ac);
    }

    static void LoopState(AnimatorStateMachine sm, AnimatorState move, Dictionary<string, AnimationClip> clips, string param, string stateName)
    {
        if (!clips.TryGetValue(param, out AnimationClip clip)) return;
        AnimatorState s = sm.AddState(stateName);
        s.motion = clip;
        AnimatorStateTransition to = move.AddTransition(s);
        to.AddCondition(AnimatorConditionMode.If, 0f, param);
        to.hasExitTime = false;
        to.duration = 0.3f;
        AnimatorStateTransition back = s.AddTransition(move);
        back.AddCondition(AnimatorConditionMode.IfNot, 0f, param);
        back.hasExitTime = false;
        back.duration = 0.3f;
    }

    static void OneShot(AnimatorStateMachine sm, AnimatorState move, Dictionary<string, AnimationClip> clips, string trigger, float blendIn, float exitAt)
    {
        if (!clips.TryGetValue(trigger, out AnimationClip clip)) return;
        foreach (ChildAnimatorState cs in sm.states) if (cs.state.name == trigger) return;
        AnimatorState s = sm.AddState(trigger);
        s.motion = clip;
        AnimatorStateTransition anyTo = sm.AddAnyStateTransition(s);
        anyTo.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        anyTo.hasExitTime = false;
        anyTo.canTransitionToSelf = false;
        anyTo.duration = blendIn;
        AnimatorStateTransition back = s.AddTransition(move);
        back.hasExitTime = true;
        back.exitTime = exitAt;
        back.duration = 0.25f;
    }

    // Utilise par le constructeur de la superette
    public static GameObject Instantiate(string who, Transform parent)
    {
        string charPath = Dir + "/" + who + ".fbx";
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(charPath);
        if (asset == null) return null;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = who + "_Mixamo";
        go.transform.SetParent(parent, false);
        Animator a = go.GetComponent<Animator>();
        if (a == null) a = go.AddComponent<Animator>();
        a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(OutDir + "/" + who + ".controller");
        a.applyRootMotion = false;
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        ApplyMaterial(go, who);
        return go;
    }

    // Textures du personnage : Assets/Models/Mixamo/Textures/<who>_diffuse.png (+ _normal)
    // On cree nous-memes un materiau URP, ca evite les personnages gris ou roses.
    static void ApplyMaterial(GameObject go, string who)
    {
        string texDir = Dir + "/Textures/";
        Texture2D diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + who + "_diffuse.png");
        if (diffuse == null) return;
        string normalPath = texDir + who + "_normal.png";
        TextureImporter ni = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (ni != null && ni.textureType != TextureImporterType.NormalMap)
        {
            ni.textureType = TextureImporterType.NormalMap;
            ni.SaveAndReimport();
        }
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

        string matPath = OutDir + "/" + who + "_Materiau.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, matPath);
        }
        m.SetTexture("_BaseMap", diffuse);
        m.SetTexture("_MainTex", diffuse);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.25f);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(m);

        // cheveux / cils : texture a part, avec transparence decoupee
        Material hair = null;
        Texture2D hairTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + who + "_hair_diffuse.png");
        if (hairTex != null)
        {
            string hp = OutDir + "/" + who + "_Cheveux.mat";
            hair = AssetDatabase.LoadAssetAtPath<Material>(hp);
            if (hair == null)
            {
                hair = new Material(m.shader);
                AssetDatabase.CreateAsset(hair, hp);
            }
            hair.SetTexture("_BaseMap", hairTex);
            hair.SetTexture("_MainTex", hairTex);
            hair.SetColor("_BaseColor", Color.white);
            hair.SetFloat("_Smoothness", 0.2f);
            hair.SetFloat("_AlphaClip", 1f);
            hair.SetFloat("_Cutoff", 0.4f);
            hair.SetFloat("_Cull", 0f);
            hair.EnableKeyword("_ALPHATEST_ON");
            hair.renderQueue = 2450;
            EditorUtility.SetDirty(hair);
        }

        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            string rn = r.name.ToLowerInvariant();
            Material use = hair != null && (rn.Contains("hair") || rn.Contains("eyelash")) ? hair : m;
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = use;
            r.sharedMaterials = mats;
        }
    }
}
