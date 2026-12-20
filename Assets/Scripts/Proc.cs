using System.Collections.Generic;
using UnityEngine;

// Petits outils pour fabriquer des objets en jeu (boites, textes, materiaux) sans asset externe.
public static class Proc
{
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    public static Material Mat(Color c, float smooth = 0.4f, float metal = 0f, float emission = 0f)
    {
        string key = c.ToString() + smooth + metal + emission;
        if (cache.TryGetValue(key, out Material m) && m != null) return m;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        m = new Material(sh);
        m.SetColor("_BaseColor", c);
        m.SetColor("_Color", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        cache[key] = m;
        return m;
    }

    public static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material m, bool collider = false)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        if (!collider) Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    public static GameObject Cyl(Transform parent, string name, Vector3 localPos, Vector3 size, Material m, Quaternion rot)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localRotation = rot;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    // Texte 3D (police du jeu), face vers +Z local du parent par defaut -> on le tourne pour qu'il se lise depuis l'avant
    public static TextMesh Text(Transform parent, string name, Vector3 localPos, string text, float size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh tm = go.AddComponent<TextMesh>();
        Font f = HudText.GameFont;
        tm.font = f;
        go.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        tm.anchor = anchor;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = size;
        tm.fontSize = 64;
        tm.color = color;
        tm.text = text;
        return tm;
    }

    public static AudioClip Beep(float freq, float dur, float vol = 0.5f)
    {
        int rate = 44100, n = Mathf.CeilToInt(rate * dur);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * vol * Mathf.Clamp01((dur - t) * 40f) * Mathf.Clamp01(t * 400f);
        }
        AudioClip c = AudioClip.Create("Bip", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }
}
