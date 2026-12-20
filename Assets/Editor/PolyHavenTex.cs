using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

// Telecharge et prepare les textures realistes (CC0) et les ciels HDRI de polyhaven.com
public static class PolyHavenTex
{
    public const string TexDir = "Assets/Art/PolyHaven";
    public const string HdriDir = TexDir + "/HDRI";

    static HttpClient http;

    static HttpClient Http
    {
        get
        {
            if (http == null)
            {
                http = new HttpClient();
                http.DefaultRequestHeaders.UserAgent.ParseAdd("BroJustGamble-Unity/1.0");
                http.Timeout = TimeSpan.FromMinutes(3);
            }
            return http;
        }
    }

    public static string Diff(string id) { return TexDir + "/" + id + "/" + id + "_diff.jpg"; }
    public static string Nor(string id) { return TexDir + "/" + id + "/" + id + "_nor.jpg"; }
    public static string Arm(string id) { return TexDir + "/" + id + "/" + id + "_arm.jpg"; }
    public static string MetalGloss(string id) { return TexDir + "/" + id + "/" + id + "_metalgloss.png"; }
    public static string Occlusion(string id) { return TexDir + "/" + id + "/" + id + "_ao.png"; }
    public static string Hdri(string id) { return HdriDir + "/" + id + ".hdr"; }

    // Telecharge les cartes d'une texture si elles manquent. Renvoie true si elles sont disponibles.
    public static bool EnsureTexture(string id, string res = "1k")
    {
        if (File.Exists(Diff(id)) && File.Exists(Nor(id)) && File.Exists(Arm(id))) return true;
        try
        {
            Dictionary<string, object> root = GetJson("https://api.polyhaven.com/files/" + id);
            Directory.CreateDirectory(TexDir + "/" + id);
            Save(Url(root, "Diffuse", res, "jpg"), Diff(id));
            Save(Url(root, "nor_gl", res, "jpg"), Nor(id));
            Save(Url(root, "arm", res, "jpg"), Arm(id));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Texture Poly Haven '" + id + "' indisponible : " + Inner(e).Message);
            return false;
        }
    }

    public static bool EnsureHdri(string id, string res = "2k")
    {
        if (File.Exists(Hdri(id))) return true;
        try
        {
            Dictionary<string, object> root = GetJson("https://api.polyhaven.com/files/" + id);
            Directory.CreateDirectory(HdriDir);
            Save(Url(root, "hdri", res, "hdr"), Hdri(id));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Ciel HDRI Poly Haven '" + id + "' indisponible : " + Inner(e).Message);
            return false;
        }
    }

    // Cree les cartes "metal + brillance" et "occlusion" pour URP a partir de la carte ARM de Poly Haven.
    public static void PrepareMaps(string id)
    {
        if (!File.Exists(Arm(id))) return;
        if (File.Exists(MetalGloss(id)) && File.Exists(Occlusion(id))) return;

        Texture2D arm = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        arm.LoadImage(File.ReadAllBytes(Arm(id)));
        Color32[] src = arm.GetPixels32();
        Color32[] mg = new Color32[src.Length];
        Color32[] ao = new Color32[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            byte occl = src[i].r;
            byte rough = src[i].g;
            byte metal = src[i].b;
            mg[i] = new Color32(metal, metal, metal, (byte)(255 - rough));
            ao[i] = new Color32(occl, occl, occl, 255);
        }

        Texture2D t1 = new Texture2D(arm.width, arm.height, TextureFormat.RGBA32, false);
        t1.SetPixels32(mg);
        File.WriteAllBytes(MetalGloss(id), t1.EncodeToPNG());
        Texture2D t2 = new Texture2D(arm.width, arm.height, TextureFormat.RGBA32, false);
        t2.SetPixels32(ao);
        File.WriteAllBytes(Occlusion(id), t2.EncodeToPNG());

        UnityEngine.Object.DestroyImmediate(arm);
        UnityEngine.Object.DestroyImmediate(t1);
        UnityEngine.Object.DestroyImmediate(t2);
    }

    // A appeler apres AssetDatabase.Refresh() : regle les imports (carte normale, cartes lineaires, ciel)
    public static void ConfigureImporters(string id)
    {
        SetImporter(Nor(id), ti => { ti.textureType = TextureImporterType.NormalMap; });
        SetImporter(MetalGloss(id), ti => { ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; });
        SetImporter(Occlusion(id), ti => { ti.sRGBTexture = false; });
    }

    public static void ConfigureHdri(string id)
    {
        SetImporter(Hdri(id), ti =>
        {
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.mipmapEnabled = false;
            ti.wrapModeU = TextureWrapMode.Repeat;
            ti.wrapModeV = TextureWrapMode.Clamp;
        });
    }

    static void SetImporter(string path, Action<TextureImporter> setup)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        string before = EditorJsonUtility.ToJson(ti);
        setup(ti);
        if (EditorJsonUtility.ToJson(ti) != before) ti.SaveAndReimport();
    }

    // Applique une texture Poly Haven a un materiau URP Lit. Renvoie false si elle n'est pas disponible.
    public static bool Apply(Material m, string id, float smoothness = 1f)
    {
        Texture2D diff = AssetDatabase.LoadAssetAtPath<Texture2D>(Diff(id));
        if (diff == null) return false;
        Texture2D nor = AssetDatabase.LoadAssetAtPath<Texture2D>(Nor(id));
        Texture2D mg = AssetDatabase.LoadAssetAtPath<Texture2D>(MetalGloss(id));
        Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(Occlusion(id));

        m.SetTexture("_BaseMap", diff);
        m.SetColor("_BaseColor", Color.white);

        if (nor != null)
        {
            m.SetTexture("_BumpMap", nor);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
        }

        if (mg != null)
        {
            m.SetTexture("_MetallicGlossMap", mg);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        if (ao != null)
        {
            m.SetTexture("_OcclusionMap", ao);
            m.SetFloat("_OcclusionStrength", 1f);
            m.EnableKeyword("_OCCLUSIONMAP");
        }
        EditorUtility.SetDirty(m);
        return true;
    }

    // ---------------- Reseau ----------------

    static Dictionary<string, object> GetJson(string url)
    {
        string json = Task.Run(() => Http.GetStringAsync(url)).Result;
        Dictionary<string, object> d = Json.Parse(json) as Dictionary<string, object>;
        if (d == null) throw new Exception("reponse illisible");
        return d;
    }

    static string Url(Dictionary<string, object> root, string map, string res, string format)
    {
        object cur = root;
        foreach (string k in new[] { map, res, format, "url" })
        {
            if (!(cur is Dictionary<string, object> d) || !d.TryGetValue(k, out cur))
                throw new Exception("carte '" + map + "' " + res + " introuvable");
        }
        return cur as string;
    }

    static void Save(string url, string path)
    {
        byte[] data = Task.Run(() => Http.GetByteArrayAsync(url)).Result;
        File.WriteAllBytes(path, data);
    }

    static Exception Inner(Exception e)
    {
        return e is AggregateException ae && ae.InnerException != null ? ae.InnerException : e;
    }

    // Petit lecteur JSON
    static class Json
    {
        public static object Parse(string s) { int i = 0; return Value(s, ref i); }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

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
            double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double n);
            return n;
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
                i++;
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
            i++;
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
                        case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            i++;
            return sb.ToString();
        }
    }
}
