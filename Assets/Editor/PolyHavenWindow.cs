using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

// Menu : BroJustGamble > Bibliotheque Poly Haven
// Telecharge des modeles 3D realistes et gratuits (licence CC0) depuis polyhaven.com, directement dans le projet.
public class PolyHavenWindow : EditorWindow
{
    class Item
    {
        public string id;
        public string label;
        public string group;
        public bool selected = true;
        public Item(string group, string id, string label) { this.group = group; this.id = id; this.label = label; }
    }

    static readonly Item[] Catalog =
    {
        new Item("Superette", "CashRegister_01", "Caisse enregistreuse vintage"),
        new Item("Superette", "mounted_fluorescent_lights", "Neons de plafond"),
        new Item("Superette", "steel_frame_shelves_01", "Etagere metal 1"),
        new Item("Superette", "steel_frame_shelves_02", "Etagere metal 2"),
        new Item("Superette", "worn_metal_rack", "Rack metal use"),
        new Item("Superette", "Television_01", "TV cathodique (tirage du loto)"),
        new Item("Superette", "metal_stool_01", "Tabouret du vendeur"),
        new Item("Superette", "korean_fire_extinguisher_01", "Extincteur"),
        new Item("Superette", "WetFloorSign_01", "Panneau sol glissant"),

        new Item("Produits", "long_life_food", "Conserves, lait, sardines"),
        new Item("Produits", "russian_food_cans_01", "Boites de conserve"),
        new Item("Produits", "wine_bottles_01", "Bouteilles"),
        new Item("Produits", "cigarette_pack", "Paquet de cigarettes"),
        new Item("Produits", "vintage_lighter", "Briquet"),
        new Item("Produits", "bleach_bottle", "Javel"),
        new Item("Produits", "all_purpose_cleaner", "Nettoyant"),

        new Item("Reserve et dechets", "cardboard_box_01", "Carton"),
        new Item("Reserve et dechets", "plastic_crate_01", "Caisse plastique"),
        new Item("Reserve et dechets", "trashbag", "Sac poubelle"),
        new Item("Reserve et dechets", "metal_trash_can", "Poubelle metal"),

        new Item("Exterieur", "street_lamp_01", "Lampadaire"),
        new Item("Exterieur", "utility_box_01", "Boitier electrique"),
        new Item("Exterieur", "fire_hydrant", "Bouche d'incendie"),
        new Item("Exterieur", "concrete_road_barrier", "Bloc beton"),
        new Item("Exterieur", "water_manhole_cover", "Plaque d'egout"),
        new Item("Exterieur", "security_light", "Projecteur mural"),
    };

    const string TargetDir = "Assets/Models/PolyHaven";
    const string GltfPackage = "com.unity.cloud.gltfast";
    static readonly string[] Resolutions = { "1k", "2k" };

    int resIndex;
    Vector2 scroll;
    [NonSerialized] ListRequest listRequest;
    [NonSerialized] AddRequest addRequest;
    [NonSerialized] bool checkedPackages;
    [NonSerialized] bool gltfastInstalled;

    [MenuItem("BroJustGamble/Bibliotheque Poly Haven")]
    static void Open()
    {
        PolyHavenWindow w = GetWindow<PolyHavenWindow>("Poly Haven");
        w.minSize = new Vector2(420f, 500f);
    }

    void OnEnable()
    {
        listRequest = Client.List(true);
        EditorApplication.update += Poll;
    }

    void OnDisable()
    {
        EditorApplication.update -= Poll;
    }

    void Poll()
    {
        if (listRequest != null && listRequest.IsCompleted)
        {
            if (listRequest.Status == StatusCode.Success)
            {
                foreach (UnityEditor.PackageManager.PackageInfo p in listRequest.Result)
                    if (p.name == GltfPackage) gltfastInstalled = true;
            }
            checkedPackages = true;
            listRequest = null;
            Repaint();
        }

        if (addRequest != null && addRequest.IsCompleted)
        {
            AddRequest done = addRequest;
            addRequest = null;
            if (done.Status == StatusCode.Success)
            {
                gltfastInstalled = true;
            }
            else
            {
                string why = done.Error != null ? done.Error.message : "raison inconnue";
                Debug.LogWarning("Installation de glTFast : " + why);
                checkedPackages = false;
                listRequest = Client.List(true);
            }
            Repaint();
        }
    }

    void OnGUI()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Modeles 3D realistes gratuits (CC0) - polyhaven.com", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        if (!checkedPackages)
        {
            EditorGUILayout.HelpBox("Verification des paquets installes...", MessageType.Info);
            return;
        }

        if (!gltfastInstalled)
        {
            EditorGUILayout.HelpBox("Etape 1 : installer glTFast, le lecteur de modeles 3D. Unity va recharger quelques secondes.", MessageType.Warning);
            GUI.enabled = addRequest == null;
            if (GUILayout.Button(addRequest == null ? "Installer glTFast" : "Installation en cours...", GUILayout.Height(32)))
                addRequest = Client.Add(GltfPackage);
            GUI.enabled = true;
            return;
        }

        resIndex = EditorGUILayout.Popup("Qualite des textures", resIndex, new[] { "1K (leger, conseille pour mobile)", "2K (plus net, plus lourd)" });

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Tout cocher")) foreach (Item it in Catalog) it.selected = true;
        if (GUILayout.Button("Tout decocher")) foreach (Item it in Catalog) it.selected = false;
        EditorGUILayout.EndHorizontal();

        scroll = EditorGUILayout.BeginScrollView(scroll);
        string group = null;
        foreach (Item it in Catalog)
        {
            if (it.group != group)
            {
                group = it.group;
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(group, EditorStyles.boldLabel);
            }
            bool done = IsDownloaded(it);
            EditorGUILayout.BeginHorizontal();
            it.selected = EditorGUILayout.ToggleLeft(it.label, it.selected);
            GUILayout.FlexibleSpace();
            GUILayout.Label(done ? "deja telecharge" : "", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        if (GUILayout.Button("Telecharger la selection", GUILayout.Height(36))) Download();
        EditorGUILayout.HelpBox("Les modeles arrivent dans Assets/Models/PolyHaven. Licence CC0 : utilisables gratuitement, meme dans un jeu vendu.", MessageType.None);
    }

    static bool IsDownloaded(Item it)
    {
        return File.Exists(Path.Combine(TargetDir, it.id, it.id + ".gltf"));
    }

    void Download()
    {
        List<Item> todo = new List<Item>();
        foreach (Item it in Catalog) if (it.selected && !IsDownloaded(it)) todo.Add(it);
        if (todo.Count == 0)
        {
            EditorUtility.DisplayDialog("Poly Haven", "Rien a telecharger : tout ce qui est coche est deja la.", "OK");
            return;
        }

        string res = Resolutions[resIndex];
        int ok = 0;
        List<string> errors = new List<string>();

        using (HttpClient http = new HttpClient())
        {
            http.DefaultRequestHeaders.UserAgent.ParseAdd("BroJustGamble-Unity/1.0");
            http.Timeout = TimeSpan.FromMinutes(3);

            try
            {
                for (int i = 0; i < todo.Count; i++)
                {
                    Item it = todo[i];
                    if (EditorUtility.DisplayCancelableProgressBar("Poly Haven", "Telechargement : " + it.label + " (" + (i + 1) + "/" + todo.Count + ")", (float)i / todo.Count))
                        break;

                    try
                    {
                        string json = Task.Run(() => http.GetStringAsync("https://api.polyhaven.com/files/" + it.id)).Result;
                        Dictionary<string, object> root = MiniJson.Parse(json) as Dictionary<string, object>;
                        Dictionary<string, object> node = Find(root, "gltf", res, "gltf") ?? Find(root, "gltf", "1k", "gltf");
                        if (node == null) throw new Exception("pas de version glTF");

                        string dir = Path.Combine(TargetDir, it.id);
                        Directory.CreateDirectory(dir);

                        Save(http, node["url"] as string, Path.Combine(dir, it.id + ".gltf"));
                        if (node.TryGetValue("include", out object incObj) && incObj is Dictionary<string, object> include)
                        {
                            foreach (KeyValuePair<string, object> kv in include)
                            {
                                Dictionary<string, object> f = kv.Value as Dictionary<string, object>;
                                if (f == null) continue;
                                Save(http, f["url"] as string, Path.Combine(dir, kv.Key.Replace('/', Path.DirectorySeparatorChar)));
                            }
                        }
                        ok++;
                    }
                    catch (Exception e)
                    {
                        Exception inner = e is AggregateException ae && ae.InnerException != null ? ae.InnerException : e;
                        errors.Add(it.label + " (" + it.id + ") : " + inner.Message);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.Refresh();
            }
        }

        string msg = ok + " modele(s) telecharge(s).";
        if (errors.Count > 0)
        {
            msg += "\n\nProblemes :\n" + string.Join("\n", errors);
            Debug.LogWarning("Poly Haven :\n" + string.Join("\n", errors));
        }
        EditorUtility.DisplayDialog("Poly Haven", msg, "OK");
    }

    static void Save(HttpClient http, string url, string path)
    {
        if (string.IsNullOrEmpty(url)) return;
        string folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
        byte[] data = Task.Run(() => http.GetByteArrayAsync(url)).Result;
        File.WriteAllBytes(path, data);
    }

    static Dictionary<string, object> Find(Dictionary<string, object> node, params string[] keys)
    {
        object cur = node;
        foreach (string k in keys)
        {
            if (!(cur is Dictionary<string, object> d) || !d.TryGetValue(k, out cur)) return null;
        }
        return cur as Dictionary<string, object>;
    }

    // Petit lecteur JSON (objets, tableaux, textes, nombres, true/false/null)
    static class MiniJson
    {
        public static object Parse(string s)
        {
            int i = 0;
            return Value(s, ref i);
        }

        static void Ws(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return Obj(s, ref i);
            if (c == '[') return Arr(s, ref i);
            if (c == '"') return Str(s, ref i);
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double num);
            return num;
        }

        static Dictionary<string, object> Obj(string s, ref int i)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            i++;
            Ws(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return d; }
            while (i < s.Length)
            {
                Ws(s, ref i);
                string key = Str(s, ref i);
                Ws(s, ref i);
                i++; // ':'
                d[key] = Value(s, ref i);
                Ws(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == '}') { i++; break; }
            }
            return d;
        }

        static List<object> Arr(string s, ref int i)
        {
            List<object> l = new List<object>();
            i++;
            Ws(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return l; }
            while (i < s.Length)
            {
                l.Add(Value(s, ref i));
                Ws(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == ']') { i++; break; }
            }
            return l;
        }

        static string Str(string s, ref int i)
        {
            StringBuilder sb = new StringBuilder();
            i++; // '"'
            while (i < s.Length && s[i] != '"')
            {
                char c = s[i++];
                if (c == '\\' && i < s.Length)
                {
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
                            i += 4;
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            i++; // '"'
            return sb.ToString();
        }
    }
}
