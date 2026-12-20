using System.Collections.Generic;
using UnityEngine;

// Canette 33 cl modelisee par code : fond bombe, corps avec l'etiquette, epaule, rebord,
// couvercle en alu, ouverture (cachee au debut) et languette articulee sur son rivet.
// Le cote "bouche" (l'ouverture) est vers -Z local, la languette part vers +Z.
public class CanModel : MonoBehaviour
{
    public Transform tab;       // pivote autour de X pour s'ouvrir
    public Transform hole;      // ouverture noire, mise a l'echelle 0 -> 1
    public Transform mouth;     // point d'ou sort la giclee

    public const float Radius = 0.033f;
    public const float Height = 0.118f;
    const int Seg = 36;

    static Mesh cachedLid;

    public static CanModel Build(Material label, Material metal, Material dark, Rect uv)
    {
        GameObject root = new GameObject("Canette");
        CanModel cm = root.AddComponent<CanModel>();

        // corps (2 sous-maillages : etiquette + alu)
        GameObject body = new GameObject("Corps");
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, -Height / 2f, 0f);
        body.AddComponent<MeshFilter>().sharedMesh = BodyMesh(uv);
        MeshRenderer br = body.AddComponent<MeshRenderer>();
        br.sharedMaterials = new[] { label, metal };
        br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        float lidY = Height / 2f - 0.0045f;
        GameObject lid = new GameObject("Couvercle");
        lid.transform.SetParent(root.transform, false);
        lid.transform.localPosition = new Vector3(0f, lidY, 0f);
        lid.AddComponent<MeshFilter>().sharedMesh = LidMesh();
        MeshRenderer lr = lid.AddComponent<MeshRenderer>();
        lr.sharedMaterial = metal;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // ouverture (ovale sombre), vers -Z
        GameObject h = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(h.GetComponent<Collider>());
        h.name = "Ouverture";
        h.transform.SetParent(root.transform, false);
        h.transform.localPosition = new Vector3(0f, lidY + 0.0006f, -0.0125f);
        h.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        h.transform.localScale = Vector3.zero;
        Renderer hr = h.GetComponent<Renderer>();
        hr.sharedMaterial = dark;
        hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        cm.hole = h.transform;

        // rivet + languette (pivot au rivet, au centre du couvercle)
        GameObject pivot = new GameObject("Languette");
        pivot.transform.SetParent(root.transform, false);
        pivot.transform.localPosition = new Vector3(0f, lidY + 0.0012f, -0.001f);
        cm.tab = pivot.transform;
        Box(pivot.transform, new Vector3(0f, 0f, 0.0085f), new Vector3(0.0125f, 0.0012f, 0.02f), metal);     // anneau
        Box(pivot.transform, new Vector3(0f, 0f, -0.006f), new Vector3(0.008f, 0.0012f, 0.009f), metal);     // nez (appuie sur l'ouverture)
        Box(pivot.transform, new Vector3(0f, 0.0004f, 0.011f), new Vector3(0.0075f, 0.0013f, 0.009f), dark); // trou de l'anneau

        GameObject m = new GameObject("Bec");
        m.transform.SetParent(root.transform, false);
        m.transform.localPosition = new Vector3(0f, lidY + 0.003f, -0.0125f);
        cm.mouth = m.transform;
        return cm;
    }

    static void Box(Transform parent, Vector3 pos, Vector3 size, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        Renderer r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Profil (rayon, hauteur) du bas vers le haut. Le corps etiquete va de i=LabelFrom a LabelTo.
    static readonly Vector2[] Profile =
    {
        new Vector2(0.000f, 0.0060f), new Vector2(0.018f, 0.0040f), new Vector2(0.024f, 0.0005f),
        new Vector2(0.0275f, 0.0000f), new Vector2(0.0315f, 0.0045f), new Vector2(0.0330f, 0.0110f),
        new Vector2(0.0330f, 0.0960f), new Vector2(0.0318f, 0.1040f), new Vector2(0.0290f, 0.1110f),
        new Vector2(0.0272f, 0.1150f), new Vector2(0.0280f, 0.1165f), new Vector2(0.0284f, 0.1180f),
        new Vector2(0.0262f, 0.1180f),
    };
    const int LabelFrom = 5, LabelTo = 6;

    static Mesh BodyMesh(Rect uv)
    {
        List<Vector3> v = new List<Vector3>();
        List<Vector3> n = new List<Vector3>();
        List<Vector2> u = new List<Vector2>();
        List<int> label = new List<int>();
        List<int> metal = new List<int>();

        for (int p = 0; p < Profile.Length - 1; p++)
        {
            Vector2 a = Profile[p], b = Profile[p + 1];
            bool isLabel = p >= LabelFrom && p < LabelTo;
            Vector2 dir = (b - a).normalized;
            Vector2 nrm = new Vector2(dir.y, -dir.x);   // vers l'exterieur
            int baseIdx = v.Count;
            for (int s = 0; s <= Seg; s++)
            {
                float f = (float)s / Seg;
                // couture a l'arriere (+Z), etiquette centree face a -Z
                float ang = f * Mathf.PI * 2f;
                float sx = Mathf.Sin(ang), sz = Mathf.Cos(ang);
                v.Add(new Vector3(a.x * sx, a.y, a.x * sz));
                v.Add(new Vector3(b.x * sx, b.y, b.x * sz));
                n.Add(new Vector3(nrm.x * sx, nrm.y, nrm.x * sz).normalized);
                n.Add(new Vector3(nrm.x * sx, nrm.y, nrm.x * sz).normalized);
                if (isLabel)
                {
                    float lu = uv.x + uv.width * f;
                    u.Add(new Vector2(lu, uv.y + uv.height * 0.02f));
                    u.Add(new Vector2(lu, uv.y + uv.height * 0.98f));
                }
                else { u.Add(new Vector2(f, 0f)); u.Add(new Vector2(f, 1f)); }
            }
            List<int> tri = isLabel ? label : metal;
            for (int s = 0; s < Seg; s++)
            {
                int i0 = baseIdx + s * 2;
                tri.Add(i0); tri.Add(i0 + 1); tri.Add(i0 + 3);
                tri.Add(i0); tri.Add(i0 + 3); tri.Add(i0 + 2);
            }
        }
        Mesh m = new Mesh { name = "CorpsCanette" };
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetUVs(0, u);
        m.subMeshCount = 2;
        m.SetTriangles(label, 0);
        m.SetTriangles(metal, 1);
        m.RecalculateBounds();
        return m;
    }

    static Mesh LidMesh()
    {
        if (cachedLid != null) return cachedLid;
        List<Vector3> v = new List<Vector3> { Vector3.zero };
        List<Vector3> n = new List<Vector3> { Vector3.up };
        List<Vector2> u = new List<Vector2> { new Vector2(0.5f, 0.5f) };
        List<int> t = new List<int>();
        float r = 0.0264f;
        for (int s = 0; s <= Seg; s++)
        {
            float ang = (float)s / Seg * Mathf.PI * 2f;
            v.Add(new Vector3(Mathf.Sin(ang) * r, -0.0008f, Mathf.Cos(ang) * r));
            n.Add(Vector3.up);
            u.Add(new Vector2(0.5f + Mathf.Sin(ang) * 0.5f, 0.5f + Mathf.Cos(ang) * 0.5f));
        }
        for (int s = 1; s <= Seg; s++) { t.Add(0); t.Add(s); t.Add(s + 1); }
        cachedLid = new Mesh { name = "CouvercleCanette" };
        cachedLid.SetVertices(v);
        cachedLid.SetNormals(n);
        cachedLid.SetUVs(0, u);
        cachedLid.SetTriangles(t, 0);
        cachedLid.RecalculateBounds();
        return cachedLid;
    }
}
