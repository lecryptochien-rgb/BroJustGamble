using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Interieur complet du Bro Market : rayons blancs pleins, frigos vitres, mur tabac, comptoir, presentoirs.
// Tous les produits sont fusionnes par materiau (peu d'objets = rapide sur telephone).
public static partial class StoreBuilder
{
    const string ProdDir = GenDir + "/Produits";
    const string ProdArt = "Assets/Art/Products/";

    static System.Random rng;
    static Mesh cubeMesh;
    static int batchCounter;

    static float Rnd() { return (float)rng.NextDouble(); }

    // ======================= Fusion des meshes =======================

    class Batch
    {
        readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();

        public void Add(Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            if (mesh == null || mat == null) return;
            if (!parts.TryGetValue(mat, out List<CombineInstance> list))
            {
                list = new List<CombineInstance>();
                parts[mat] = list;
            }
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, rot, scale) });
        }

        public void Add(Mesh mesh, Material mat, Vector3 pos, Quaternion rot)
        {
            Add(mesh, mat, pos, rot, Vector3.one);
        }

        public void Cube(Material mat, Vector3 center, Vector3 size)
        {
            Add(cubeMesh, mat, center, Quaternion.identity, size);
        }

        public void Cube(Material mat, Vector3 center, Vector3 size, Quaternion rot)
        {
            Add(cubeMesh, mat, center, rot, size);
        }

        public void Flush(Transform parent, string name)
        {
            foreach (KeyValuePair<Material, List<CombineInstance>> kv in parts)
            {
                List<CombineInstance> all = kv.Value;
                int start = 0;
                while (start < all.Count)
                {
                    int verts = 0;
                    int end = start;
                    while (end < all.Count && verts < 250000)
                    {
                        verts += all[end].mesh.vertexCount;
                        end++;
                    }
                    Mesh m = new Mesh();
                    m.indexFormat = IndexFormat.UInt32;
                    m.CombineMeshes(all.GetRange(start, end - start).ToArray(), true, true);
                    m.RecalculateBounds();
                    batchCounter++;
                    m.name = name + "_" + kv.Key.name + "_" + batchCounter;
                    AssetDatabase.CreateAsset(m, ProdDir + "/" + m.name + ".asset");

                    GameObject go = new GameObject(name + "_" + kv.Key.name);
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
                    start = end;
                }
            }
            parts.Clear();
        }
    }

    // ======================= Meshes de produits =======================

    class Prod
    {
        public Mesh mesh;
        public Material mat;
        public Vector3 size; // largeur (le long du rayon), hauteur, profondeur
    }

    static Prod[] pBags, pBoxes, pBottles, pCans, pCigs, pBars, pCases, pLighters;
    static Prod pCaddy, pCaddyLid;
    static Prod[] pBags2, pBoxes2, pTubes, pJars, pHyg, pCups, pMags;
    static Mesh mCoffeeCup, mSausage, mRoller;

    static Rect Cell(int col, int row, int cols, int rows)
    {
        return new Rect((float)col / cols, 1f - (float)(row + 1) / rows, 1f / cols, 1f / rows);
    }

    static Vector2 UV(Rect r, float u, float v)
    {
        return new Vector2(r.x + u * r.width, r.y + v * r.height);
    }

    static void AddTri(List<int> tri, List<Vector3> v, int a, int b, int c, Vector3 n)
    {
        Vector3 cr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        if (Vector3.Dot(cr, n) >= 0f) { tri.Add(a); tri.Add(b); tri.Add(c); }
        else { tri.Add(a); tri.Add(c); tri.Add(b); }
    }

    static void Face(List<Vector3> v, List<Vector2> uv, List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                     Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 n)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
        AddTri(tri, v, i, i + 1, i + 2, n);
        AddTri(tri, v, i, i + 2, i + 3, n);
    }

    static Mesh Finish(List<Vector3> v, List<Vector2> uv, List<int> tri, string name)
    {
        Mesh m = new Mesh { name = name };
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }

    // Boite : pivot en bas au centre, face avant vers +Z. frontUp = l'image va sur le dessus (barres couchees).
    static Mesh BoxMesh(Vector3 s, Rect r, bool frontUp = false)
    {
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        float w = s.x / 2f, d = s.z / 2f, h = s.y;
        const float e = 0.06f;
        Vector3 p000 = new Vector3(-w, 0, -d), p100 = new Vector3(w, 0, -d), p010 = new Vector3(-w, h, -d), p110 = new Vector3(w, h, -d);
        Vector3 p001 = new Vector3(-w, 0, d), p101 = new Vector3(w, 0, d), p011 = new Vector3(-w, h, d), p111 = new Vector3(w, h, d);

        if (!frontUp)
        {
            Face(v, uv, tri, p101, p001, p011, p111, UV(r, 0, 0), UV(r, 1, 0), UV(r, 1, 1), UV(r, 0, 1), Vector3.forward);
            Face(v, uv, tri, p000, p100, p110, p010, UV(r, 0, 0), UV(r, 1, 0), UV(r, 1, 1), UV(r, 0, 1), Vector3.back);
            Face(v, uv, tri, p010, p110, p111, p011, UV(r, 0, 1 - e), UV(r, 1, 1 - e), UV(r, 1, 1), UV(r, 0, 1), Vector3.up);
        }
        else
        {
            Face(v, uv, tri, p011, p111, p110, p010, UV(r, 0, 0), UV(r, 1, 0), UV(r, 1, 1), UV(r, 0, 1), Vector3.up);
            Face(v, uv, tri, p101, p001, p011, p111, UV(r, 0, 0), UV(r, e, 0), UV(r, e, e), UV(r, 0, e), Vector3.forward);
            Face(v, uv, tri, p000, p100, p110, p010, UV(r, 0, 0), UV(r, e, 0), UV(r, e, e), UV(r, 0, e), Vector3.back);
        }
        Face(v, uv, tri, p100, p101, p111, p110, UV(r, 0, 0), UV(r, e, 0), UV(r, e, 1), UV(r, 0, 1), Vector3.right);
        Face(v, uv, tri, p001, p000, p010, p011, UV(r, 0, 0), UV(r, e, 0), UV(r, e, 1), UV(r, 0, 1), Vector3.left);
        Face(v, uv, tri, p000, p001, p101, p100, UV(r, 0, 0), UV(r, 1, 0), UV(r, 1, e), UV(r, 0, e), Vector3.down);
        return Finish(v, uv, tri, "Boite");
    }

    // Sachet de chips gonfle et froisse
    static Mesh BagMesh(Vector3 s, Rect r, int seed)
    {
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        System.Random lr = new System.Random(seed);
        int nx = 12, ny = 16;
        for (int face = 0; face < 2; face++)
        {
            float sign = face == 0 ? 1f : -1f;
            int start = v.Count;
            for (int j = 0; j <= ny; j++)
            {
                for (int i = 0; i <= nx; i++)
                {
                    float u = (float)i / nx;
                    float t = (float)j / ny;
                    float px = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * u)), 0.55f);
                    float ty = Mathf.Clamp01((t - 0.07f) / 0.86f);
                    float py = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * ty)), 0.45f);
                    float puff = px * py;
                    float crinkle = ((float)lr.NextDouble() - 0.5f) * 0.08f * puff;
                    float x = (u - 0.5f) * (1f - 0.06f * (1f - py)) * s.x;
                    float z = sign * (0.5f * puff + crinkle + 0.01f) * s.z;
                    v.Add(new Vector3(x, t * s.y, z));
                    uv.Add(UV(r, face == 0 ? 1f - u : u, t));
                }
            }
            for (int j = 0; j < ny; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int a = start + j * (nx + 1) + i;
                    int b = a + 1, c = a + nx + 1, d = c + 1;
                    Vector3 n = new Vector3(0f, 0f, sign);
                    AddTri(tri, v, a, b, d, n);
                    AddTri(tri, v, a, d, c, n);
                }
            }
        }
        return Finish(v, uv, tri, "Sachet");
    }

    // Objet de revolution (bouteilles, canettes). profile = (rayon, hauteur), du bas vers le haut.
    static Mesh LatheMesh(Vector2[] profile, Rect r, int segs = 14, float zScale = 1f)
    {
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        float h = profile[profile.Length - 1].y;
        int rings = profile.Length;
        for (int k = 0; k < rings; k++)
        {
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float th = (u - 0.5f) * Mathf.PI * 2f;
                float rad = profile[k].x;
                v.Add(new Vector3(-rad * Mathf.Sin(th), profile[k].y, rad * Mathf.Cos(th) * zScale));
                uv.Add(UV(r, u, Mathf.Min(profile[k].y / h, 0.985f)));
            }
        }
        for (int k = 0; k < rings - 1; k++)
        {
            for (int i = 0; i < segs; i++)
            {
                int a = k * (segs + 1) + i;
                int b = a + 1, c = a + segs + 1, d = c + 1;
                Vector3 mid = (v[a] + v[d]) * 0.5f;
                Vector3 n = new Vector3(mid.x, 0f, mid.z);
                AddTri(tri, v, a, b, d, n);
                AddTri(tri, v, a, d, c, n);
            }
        }
        // couvercle
        int center = v.Count;
        v.Add(new Vector3(0f, h, 0f));
        uv.Add(UV(r, 0.5f, 0.995f));
        int top = (rings - 1) * (segs + 1);
        for (int i = 0; i < segs; i++) AddTri(tri, v, center, top + i, top + i + 1, Vector3.up);
        return Finish(v, uv, tri, "Revolution");
    }

    static Vector2[] Profile(int cls)
    {
        switch (cls)
        {
            case 0: return new[] { new Vector2(0.029f, 0f), new Vector2(0.033f, 0.012f), new Vector2(0.033f, 0.13f), new Vector2(0.03f, 0.15f), new Vector2(0.032f, 0.16f), new Vector2(0.024f, 0.185f), new Vector2(0.013f, 0.2f), new Vector2(0.013f, 0.208f), new Vector2(0.015f, 0.209f), new Vector2(0.015f, 0.23f) };
            case 1: return new[] { new Vector2(0.03f, 0f), new Vector2(0.034f, 0.01f), new Vector2(0.034f, 0.16f), new Vector2(0.026f, 0.2f), new Vector2(0.013f, 0.218f), new Vector2(0.015f, 0.22f), new Vector2(0.015f, 0.24f) };
            case 2: return new[] { new Vector2(0.029f, 0f), new Vector2(0.031f, 0.008f), new Vector2(0.031f, 0.14f), new Vector2(0.027f, 0.162f), new Vector2(0.013f, 0.19f), new Vector2(0.012f, 0.226f), new Vector2(0.014f, 0.228f), new Vector2(0.014f, 0.24f) };
            case 3: return new[] { new Vector2(0.044f, 0f), new Vector2(0.046f, 0.01f), new Vector2(0.046f, 0.19f), new Vector2(0.04f, 0.214f), new Vector2(0.016f, 0.236f), new Vector2(0.015f, 0.27f), new Vector2(0.018f, 0.272f), new Vector2(0.018f, 0.3f) };
            case 4: return new[] { new Vector2(0.05f, 0f), new Vector2(0.055f, 0.015f), new Vector2(0.055f, 0.21f), new Vector2(0.05f, 0.23f), new Vector2(0.054f, 0.24f), new Vector2(0.036f, 0.285f), new Vector2(0.016f, 0.31f), new Vector2(0.018f, 0.312f), new Vector2(0.018f, 0.33f) };
            case 5: return new[] { new Vector2(0.029f, 0f), new Vector2(0.033f, 0.008f), new Vector2(0.033f, 0.112f), new Vector2(0.029f, 0.122f) };
            case 6: return new[] { new Vector2(0.029f, 0f), new Vector2(0.033f, 0.008f), new Vector2(0.033f, 0.158f), new Vector2(0.029f, 0.168f) };
            case 7: return new[] { new Vector2(0.036f, 0f), new Vector2(0.04f, 0.01f), new Vector2(0.04f, 0.09f), new Vector2(0.036f, 0.0975f), new Vector2(0.039f, 0.098f), new Vector2(0.039f, 0.13f) };
            case 8: return new[] { new Vector2(0.03f, 0f), new Vector2(0.036f, 0.012f), new Vector2(0.036f, 0.15f), new Vector2(0.03f, 0.165f), new Vector2(0.012f, 0.172f), new Vector2(0.015f, 0.2f), new Vector2(0.015f, 0.22f) };
            case 9: return new[] { new Vector2(0.04f, 0f), new Vector2(0.052f, 0.092f), new Vector2(0.055f, 0.093f), new Vector2(0.055f, 0.1f) };
            case 10: return new[] { new Vector2(0.037f, 0f), new Vector2(0.037f, 0.216f), new Vector2(0.039f, 0.218f), new Vector2(0.039f, 0.24f) };
            case 11: return new[] { new Vector2(0.03f, 0f), new Vector2(0.042f, 0.15f), new Vector2(0.044f, 0.152f), new Vector2(0.044f, 0.16f) };
            default: return new[] { new Vector2(0.004f, 0f), new Vector2(0.011f, 0.006f), new Vector2(0.012f, 0.02f), new Vector2(0.012f, 0.14f), new Vector2(0.011f, 0.154f), new Vector2(0.004f, 0.16f) };
        }
    }

    static Material ProdMat(string name, string file, float smooth, float metal)
    {
        return Mat(name, null, null, Color.white, smooth, metal, 0f, ProdArt + file + ".png");
    }

    static void PrepareProducts()
    {
        cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        Material mBags = ProdMat("ProdSachets", "prod_bags", 0.72f, 0.3f);
        Material mBoxes = ProdMat("ProdBoites", "prod_boxes", 0.35f, 0f);
        Material mBottles = ProdMat("ProdBouteilles", "prod_bottles", 0.85f, 0f);
        Material mCans = ProdMat("ProdCanettes", "prod_cans", 0.72f, 0.55f);
        Material mCigs = ProdMat("ProdTabac", "prod_cigs", 0.45f, 0f);
        Material mCandy = ProdMat("ProdBonbons", "prod_candy", 0.6f, 0.2f);
        Material mCases = ProdMat("ProdPacks", "prod_cases", 0.3f, 0f);
        Material mLight = ProdMat("ProdBriquets", "prod_lighters", 0.75f, 0.1f);

        pBags = new Prod[8];
        Vector3 bagSize = new Vector3(0.18f, 0.26f, 0.08f);
        for (int i = 0; i < 8; i++)
            pBags[i] = new Prod { mesh = BagMesh(bagSize, Cell(i % 4, i / 4, 4, 2), i * 13 + 1), mat = mBags, size = bagSize };

        Vector3[] boxSizes =
        {
            new Vector3(0.19f, 0.28f, 0.07f), new Vector3(0.19f, 0.28f, 0.07f), new Vector3(0.22f, 0.14f, 0.07f), new Vector3(0.2f, 0.14f, 0.06f),
            new Vector3(0.08f, 0.26f, 0.04f), new Vector3(0.15f, 0.2f, 0.06f), new Vector3(0.13f, 0.07f, 0.07f), new Vector3(0.25f, 0.3f, 0.15f),
            new Vector3(0.17f, 0.1f, 0.07f), new Vector3(0.14f, 0.09f, 0.04f), new Vector3(0.2f, 0.12f, 0.08f), new Vector3(0.28f, 0.28f, 0.04f),
            new Vector3(0.24f, 0.11f, 0.12f), new Vector3(0.16f, 0.2f, 0.05f), new Vector3(0.1f, 0.18f, 0.015f), new Vector3(0.11f, 0.17f, 0.07f),
        };
        pBoxes = new Prod[16];
        for (int i = 0; i < 16; i++)
            pBoxes[i] = new Prod { mesh = BoxMesh(boxSizes[i], Cell(i % 4, i / 4, 4, 4)), mat = mBoxes, size = boxSizes[i] };

        int[] bottleClass = { 0, 0, 0, 0, 1, 1, 0, 0, 2, 2, 3, 3, 3, 4, 4, 4 };
        pBottles = new Prod[16];
        for (int i = 0; i < 16; i++)
        {
            Vector2[] prof = Profile(bottleClass[i]);
            float rad = 0f;
            foreach (Vector2 p in prof) rad = Mathf.Max(rad, p.x);
            pBottles[i] = new Prod { mesh = LatheMesh(prof, Cell(i % 8, i / 8, 8, 2)), mat = mBottles, size = new Vector3(rad * 2f, prof[prof.Length - 1].y, rad * 2f) };
        }

        pCans = new Prod[16];
        for (int i = 0; i < 16; i++)
        {
            Vector2[] prof = Profile(i < 5 ? 6 : 5);
            pCans[i] = new Prod { mesh = LatheMesh(prof, Cell(i % 8, i / 8, 8, 2)), mat = mCans, size = new Vector3(0.066f, prof[prof.Length - 1].y, 0.066f) };
        }

        Vector3 cigSize = new Vector3(0.055f, 0.088f, 0.022f);
        pCigs = new Prod[16];
        for (int i = 0; i < 16; i++)
            pCigs[i] = new Prod { mesh = BoxMesh(cigSize, Cell(i % 4, i / 4, 4, 4)), mat = mCigs, size = cigSize };

        Vector3 barSize = new Vector3(0.095f, 0.013f, 0.03f);
        pBars = new Prod[8];
        for (int i = 0; i < 8; i++)
            pBars[i] = new Prod { mesh = BoxMesh(barSize, new Rect((i % 2) * 0.5f, 1f - (i / 2 + 1) * 0.125f, 0.5f, 0.125f), true), mat = mCandy, size = barSize };
        Rect caddyRect = new Rect(0f, 0.25f, 0.5f, 0.25f);
        pCaddy = new Prod { mesh = BoxMesh(new Vector3(0.2f, 0.05f, 0.12f), caddyRect), mat = mCandy, size = new Vector3(0.2f, 0.05f, 0.12f) };
        pCaddyLid = new Prod { mesh = BoxMesh(new Vector3(0.2f, 0.1f, 0.006f), caddyRect), mat = mCandy, size = new Vector3(0.2f, 0.1f, 0.006f) };

        Vector3 caseSize = new Vector3(0.4f, 0.14f, 0.27f);
        pCases = new Prod[4];
        for (int i = 0; i < 4; i++)
            pCases[i] = new Prod { mesh = BoxMesh(caseSize, Cell(i % 2, i / 2, 2, 2)), mat = mCases, size = caseSize };

        Material mBags2 = ProdMat("ProdSachets2", "prod_bags2", 0.72f, 0.3f);
        pBags2 = new Prod[8];
        for (int i = 0; i < 8; i++)
            pBags2[i] = new Prod { mesh = BagMesh(bagSize, Cell(i % 4, i / 4, 4, 2), i * 7 + 50), mat = mBags2, size = bagSize };

        Material mBoxes2 = ProdMat("ProdBoites2", "prod_boxes2", 0.35f, 0f);
        Vector3[] box2 =
        {
            new Vector3(0.2f, 0.05f, 0.045f), new Vector3(0.1f, 0.06f, 0.035f), new Vector3(0.22f, 0.3f, 0.09f), new Vector3(0.18f, 0.1f, 0.05f),
            new Vector3(0.12f, 0.16f, 0.04f), new Vector3(0.1f, 0.06f, 0.02f), new Vector3(0.12f, 0.17f, 0.02f), new Vector3(0.2f, 0.12f, 0.06f),
            new Vector3(0.17f, 0.25f, 0.07f), new Vector3(0.22f, 0.07f, 0.16f), new Vector3(0.08f, 0.05f, 0.02f), new Vector3(0.3f, 0.24f, 0.2f),
            new Vector3(0.18f, 0.08f, 0.06f), new Vector3(0.2f, 0.1f, 0.06f), new Vector3(0.1f, 0.19f, 0.015f), new Vector3(0.12f, 0.08f, 0.07f),
        };
        pBoxes2 = new Prod[16];
        for (int i = 0; i < 16; i++)
            pBoxes2[i] = new Prod { mesh = BoxMesh(box2[i], Cell(i % 4, i / 4, 4, 4)), mat = mBoxes2, size = box2[i] };

        Material mTubes = ProdMat("ProdTubes", "prod_tubes", 0.6f, 0.15f);
        pTubes = new Prod[8];
        for (int i = 0; i < 8; i++)
            pTubes[i] = new Prod { mesh = LatheMesh(Profile(10), Cell(i, 0, 8, 1)), mat = mTubes, size = new Vector3(0.078f, 0.24f, 0.078f) };

        Material mJars = ProdMat("ProdPots", "prod_jars", 0.75f, 0f);
        pJars = new Prod[8];
        pHyg = new Prod[8];
        for (int i = 0; i < 8; i++)
        {
            pJars[i] = new Prod { mesh = LatheMesh(Profile(7), Cell(i, 0, 8, 2)), mat = mJars, size = new Vector3(0.08f, 0.13f, 0.08f) };
            pHyg[i] = new Prod { mesh = LatheMesh(Profile(8), Cell(i, 1, 8, 2), 14, 0.6f), mat = mJars, size = new Vector3(0.072f, 0.22f, 0.045f) };
        }

        Material mCups = ProdMat("ProdNouilles", "prod_cups", 0.45f, 0f);
        pCups = new Prod[8];
        for (int i = 0; i < 8; i++)
            pCups[i] = new Prod { mesh = LatheMesh(Profile(9), Cell(i, 0, 8, 1)), mat = mCups, size = new Vector3(0.11f, 0.1f, 0.11f) };

        Material mMags = ProdMat("ProdMagazines", "prod_mags", 0.45f, 0f);
        pMags = new Prod[12];
        Vector3 magSize = new Vector3(0.21f, 0.28f, 0.006f);
        for (int i = 0; i < 12; i++)
        {
            Rect r = new Rect((i % 4) * 0.25f, 1f - (i / 4 + 1) * (341f / 1024f), 0.25f, 341f / 1024f);
            pMags[i] = new Prod { mesh = BoxMesh(magSize, r), mat = mMags, size = magSize };
        }

        Rect blank = new Rect(0f, 0f, 0.01f, 0.01f);
        mCoffeeCup = LatheMesh(Profile(11), blank, 12);
        mSausage = LatheMesh(Profile(12), blank, 10);
        mRoller = LatheMesh(new[] { new Vector2(0.008f, 0f), new Vector2(0.008f, 0.42f) }, blank, 8);

        Vector3 lightSize = new Vector3(0.025f, 0.08f, 0.012f);
        pLighters = new Prod[8];
        for (int i = 0; i < 8; i++)
            pLighters[i] = new Prod { mesh = BoxMesh(lightSize, new Rect(i / 8f, 0f, 1f / 8f, 1f)), mat = mLight, size = lightSize };
    }

    static Prod[] Pick(Prod[] src, params int[] idx)
    {
        Prod[] r = new Prod[idx.Length];
        for (int i = 0; i < idx.Length; i++) r[i] = src[idx[i]];
        return r;
    }

    static Prod[] Mix(params Prod[][] lists)
    {
        List<Prod> r = new List<Prod>();
        foreach (Prod[] l in lists) r.AddRange(l);
        return r.ToArray();
    }

    // ======================= Remplissage d'un rayon =======================
    // a -> e : bord avant de l'etagere (sur la surface). outward : vers le client.
    static void FillShelf(Batch b, Vector3 a, Vector3 e, Vector3 outward, float depth, float maxH, Prod[] pool,
                          int maxRows = 5, int minFace = 2, int maxFace = 4, int stackMax = 1, float missing = 0.07f)
    {
        Vector3 dir = e - a;
        float len = dir.magnitude;
        if (len < 0.05f) return;
        dir /= len;
        Quaternion rot = Quaternion.LookRotation(outward, Vector3.up);

        List<Prod> fit = new List<Prod>();
        float minW = 99f;
        foreach (Prod p in pool)
        {
            if (p.size.y <= maxH) { fit.Add(p); minW = Mathf.Min(minW, p.size.x); }
        }
        if (fit.Count == 0) return;

        float x = 0.005f;
        int guard = 0;
        while (len - x > minW && guard++ < 400)
        {
            Prod p = fit[rng.Next(fit.Count)];
            if (x + p.size.x > len) continue;
            int faces = rng.Next(minFace, maxFace + 1);
            int rows = Mathf.Clamp(Mathf.FloorToInt(depth / (p.size.z + 0.004f)), 1, maxRows);
            int stack = Mathf.Clamp(Mathf.FloorToInt(maxH / (p.size.y + 0.003f)), 1, stackMax);
            for (int f = 0; f < faces && x + p.size.x <= len; f++)
            {
                bool gap = Rnd() < missing;
                for (int r = 0; r < rows; r++)
                {
                    if (r == 0 && gap) continue;
                    for (int s = 0; s < stack; s++)
                    {
                        float jx = (Rnd() - 0.5f) * 0.006f;
                        float yaw = (Rnd() - 0.5f) * 7f;
                        Vector3 pos = a + dir * (x + p.size.x / 2f + jx)
                                      - outward * (0.012f + r * (p.size.z + 0.004f) + p.size.z / 2f)
                                      + Vector3.up * (s * (p.size.y + 0.003f));
                        b.Add(p.mesh, p.mat, pos, rot * Quaternion.Euler(0f, yaw, 0f));
                    }
                }
                x += p.size.x + 0.004f;
            }
            x += 0.008f;
        }
    }

    // ======================= Mobilier =======================

    static readonly float[] GondolaLevels = { 0.12f, 0.45f, 0.78f, 1.11f, 1.42f };
    const float GondolaTop = 1.68f;
    static readonly float[] EndcapLevels = { 0.12f, 0.47f, 0.82f, 1.17f };

    static Material mWhiteMetal, mDarkMetal, mChrome, mBlack, mPeg, mLed, mAcrylic, mBody, mGranite;

    static void PrepareFixtureMats()
    {
        mWhiteMetal = Mat("MetalBlanc", null, null, new Color(0.9f, 0.9f, 0.88f), 0.55f, 0.25f);
        mDarkMetal = Mat("MetalSombre", null, null, new Color(0.18f, 0.19f, 0.2f), 0.5f, 0.5f);
        mChrome = Mat("Chrome", null, null, new Color(0.82f, 0.83f, 0.85f), 0.85f, 0.9f);
        mBlack = Mat("PlastiqueNoirMat", null, null, new Color(0.05f, 0.05f, 0.055f), 0.4f, 0f);
        mPeg = Mat("Pegboard", "pegboard_albedo", "pegboard_normal", Color.white, 0.4f, 0.3f);
        mLed = Emissive("LedBlanche", new Color(1f, 0.95f, 0.88f), 4f);
        mAcrylic = GlassMat();
        mBody = Mat("CorpsComptoir", null, null, new Color(0.1f, 0.14f, 0.3f), 0.45f, 0.1f);
        mGranite = Mat("Granit", "granite_albedo", null, Color.white, 0.82f, 0f);
    }

    static Prod[] dej, salee, sucre, hyg, maison, condim, snacks, tubesMix, bonbons, drinks, cansWarm, energy;

    static void PreparePools()
    {
        dej = Mix(Pick(pBoxes, 0, 1, 15), Pick(pBoxes2, 3, 8, 7), Pick(pJars, 0, 1, 4));
        salee = Mix(Pick(pBoxes, 4, 5, 8), Pick(pJars, 2, 6, 7), pCups, Pick(pBoxes2, 4, 9));
        sucre = Mix(Pick(pBoxes, 2, 3, 10, 14), Pick(pBoxes2, 12, 13, 14));
        hyg = Mix(Pick(pHyg, 0, 1, 2), Pick(pBoxes2, 0, 1), Pick(pBoxes, 12));
        maison = Mix(Pick(pHyg, 3, 4), Pick(pBoxes, 7), Pick(pBoxes2, 11, 2, 6));
        condim = Mix(Pick(pHyg, 5, 6, 7), Pick(pBoxes, 6), Pick(pBoxes2, 15, 5), Pick(pJars, 3, 5));
        snacks = Mix(pBags, Pick(pBags2, 2, 3, 4, 5, 6));
        tubesMix = Mix(pTubes, Pick(pBags, 0, 1, 4));
        bonbons = Mix(Pick(pBags2, 0, 1, 7), Pick(pBoxes, 9), Pick(pBoxes2, 10));
        drinks = Pick(pBottles, 0, 1, 2, 3, 6, 7, 4, 5);
        cansWarm = Pick(pCans, 5, 6, 7, 12, 13, 14, 15);
        energy = Pick(pCans, 0, 1, 2, 3, 4);
    }

    // ======================= Construction =======================

    static void BuildInterior()
    {
        rng = new System.Random(1234);
        batchCounter = 0;
        PrepareFixtureMats();
        PrepareProducts();
        SaveItemVisuals();
        PreparePools();

        BuildSoffits();
        BuildEntrance();
        BuildPresse();
        BuildWallShelving();
        BuildGondola("Gondole1", -3.6f, 2.6f, 7.4f, new[] { dej, salee, salee, condim }, new[] { sucre, null, bonbons, sucre }, "chips", "alcool");
        BuildGondola("Gondole2", -1.35f, 2.6f, 7.4f, new[] { snacks, snacks, tubesMix, snacks }, new[] { drinks, cansWarm, energy, drinks }, "biere", "packs");
        BuildGondola("Gondole3", 0.85f, 4.4f, 7.4f, new[] { hyg, maison }, new[] { tubesMix, bonbons }, "bonbons", "tubes");
        BuildCoolers();
        BuildTabacWall();
        BuildCaisse();
        BuildHotDog();
        BuildSlushKiosk();
        BuildFreezer(new Vector3(3.4f, 0f, 5.6f));
        BuildBeerStack(new Vector3(4.05f, 0f, 7.9f));
        BuildChipRack(new Vector3(2.5f, 0f, 7.4f), Vector3.left);
        BuildSignage();
        BuildClerk();
        BuildServices();
    }

    static void PriceStripAlongZ(Transform t, float x, float y, float z0, float z1, float side)
    {
        PriceStrip(t, x, y, (z0 + z1) / 2f, z1 - z0, side);
    }

    static GameObject AddCollider(Transform t, Vector3 center, Vector3 size)
    {
        GameObject col = new GameObject("Collision");
        col.transform.SetParent(t, false);
        col.transform.position = center;
        col.AddComponent<BoxCollider>().size = size;
        return col;
    }

    // ---------- Soffites (bandeaux bleus en haut des murs) ----------
    static void BuildSoffits()
    {
        Transform t = Group("Soffites");
        Material blue = Mat("SoffiteBleu", null, null, new Color(0.07f, 0.17f, 0.5f), 0.35f, 0f);
        Material band = Mat("BandeauMural", "soffit_band", null, Color.white, 0.35f, 0f, 0.08f);
        float y0 = 2.45f, h = CeilingHeight - y0, yc = y0 + h / 2f, d = 0.4f;

        PlainBox("SoffiteGauche", t, new Vector3(-StoreHalfWidth + d / 2f, yc, (WallThick / 2f + StoreDepth) / 2f), new Vector3(d, h, StoreDepth - WallThick / 2f), blue, false);
        Quad("BandeGauche", t, new Vector3(-StoreHalfWidth + d + 0.002f, yc, (WallThick / 2f + StoreDepth) / 2f), new Vector2(StoreDepth - WallThick / 2f, h), Quaternion.Euler(0f, -90f, 0f), band);
        PlainBox("SoffiteFond", t, new Vector3(0f, yc, StoreDepth - d / 2f), new Vector3(StoreHalfWidth * 2f, h, d), blue, false);
        Quad("BandeFond", t, new Vector3(0f, yc, StoreDepth - d - 0.002f), new Vector2(StoreHalfWidth * 2f - 2f * d, h), Quaternion.identity, band);
        float rz0 = 4.5f;
        PlainBox("SoffiteDroite", t, new Vector3(StoreHalfWidth - d / 2f, yc, (rz0 + StoreDepth) / 2f), new Vector3(d, h, StoreDepth - rz0), blue, false);
        Quad("BandeDroite", t, new Vector3(StoreHalfWidth - d - 0.002f, yc, (rz0 + StoreDepth - d) / 2f), new Vector2(StoreDepth - d - rz0, h), Quaternion.Euler(0f, 90f, 0f), band);
        Quad("BandeDroiteBout", t, new Vector3(StoreHalfWidth - d / 2f, yc, rz0 - 0.002f), new Vector2(d, h), Quaternion.identity, blue);
    }

    // ---------- Entree : tapis, portiques antivol ----------
    static void BuildEntrance()
    {
        Transform t = Group("Entree");
        Batch fx = new Batch();
        Material matMat = Mat("TapisEntree", "entrance_mat", null, Color.white, 0.15f, 0f);
        GameObject m = Quad("TapisEntree", t, new Vector3(0f, 0.004f, 0.75f), new Vector2(1.6f, 1.0f), Quaternion.Euler(90f, 0f, 0f), matMat);
        m.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Material gate = Mat("Portique", null, null, new Color(0.75f, 0.78f, 0.8f), 0.7f, 0.4f);
        foreach (float x in new[] { -1.05f, 1.05f })
        {
            fx.Cube(gate, new Vector3(x, 0.75f, 0.75f), new Vector3(0.05f, 1.5f, 0.42f));
            fx.Cube(mBlack, new Vector3(x, 0.03f, 0.75f), new Vector3(0.12f, 0.06f, 0.5f));
            fx.Cube(mLed, new Vector3(x, 1.49f, 0.75f), new Vector3(0.055f, 0.01f, 0.3f));
            AddCollider(t, new Vector3(x, 0.75f, 0.75f), new Vector3(0.12f, 1.5f, 0.5f));
        }
        fx.Flush(t, "Structure");
    }

    // ---------- Presentoir presse (devant la vitrine de gauche) ----------
    static void BuildPresse()
    {
        Transform t = Group("Presse");
        Batch fx = new Batch();
        Batch pr = new Batch();
        float x0 = -5.7f, x1 = -3.45f, xc = (x0 + x1) / 2f, w = x1 - x0;
        float zB = WallThick / 2f + 0.03f, d = 0.42f;
        Vector3 outward = Vector3.forward;
        fx.Cube(mDarkMetal, new Vector3(xc, 0.05f, zB + d / 2f), new Vector3(w, 0.1f, d));
        foreach (float x in new[] { x0, xc, x1 })
            fx.Cube(mDarkMetal, new Vector3(x, 0.78f, zB + 0.02f), new Vector3(0.03f, 1.56f, 0.03f));
        fx.Cube(mDarkMetal, new Vector3(xc, 1.56f, zB + 0.02f), new Vector3(w, 0.03f, 0.03f));

        // journaux empiles en bas
        for (int i = 0; i < 8; i++)
        {
            float x = x0 + 0.15f + i * 0.27f;
            int n = 6 + rng.Next(8);
            for (int k = 0; k < n; k++)
                pr.Add(pMags[11].mesh, pMags[11].mat, new Vector3(x + (Rnd() - 0.5f) * 0.01f, 0.1f + k * 0.007f, zB + 0.24f), Quaternion.Euler(-90f, (Rnd() - 0.5f) * 6f, 0f));
        }
        // 4 rangees de magazines inclines
        for (int l = 0; l < 4; l++)
        {
            float y = 0.38f + l * 0.3f;
            float z = zB + 0.36f - l * 0.08f;
            fx.Cube(mDarkMetal, new Vector3(xc, y, z), new Vector3(w, 0.01f, 0.1f));
            fx.Cube(mChrome, new Vector3(xc, y + 0.06f, z + 0.05f), new Vector3(w, 0.008f, 0.008f));
            int n = Mathf.FloorToInt(w / 0.225f);
            for (int i = 0; i < n; i++)
            {
                Prod p = pMags[(i * 5 + l * 3) % 11];
                for (int k = 0; k < 3; k++)
                {
                    Vector3 pos = new Vector3(x0 + 0.12f + i * 0.225f, y + 0.005f + k * 0.012f, z - 0.01f - k * 0.012f);
                    pr.Add(p.mesh, p.mat, pos, Quaternion.LookRotation(outward) * Quaternion.Euler(-16f, (Rnd() - 0.5f) * 3f, 0f));
                }
            }
        }
        Material sign = Mat("EnseignePresse", "sign_presse", null, Color.white, 0.4f, 0f, 0.35f);
        Quad("EnseignePresse", t, new Vector3(xc, 1.85f, zB + 0.04f), new Vector2(1.1f, 0.41f), Quaternion.Euler(0f, 180f, 0f), sign);
        fx.Cube(mBlack, new Vector3(xc, 1.85f, zB + 0.025f), new Vector3(1.12f, 0.43f, 0.02f));
        AddCollider(t, new Vector3(xc, 0.8f, zB + d / 2f), new Vector3(w, 1.6f, d));
        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    // ---------- Rayonnage mural (mur de gauche) ----------
    static void BuildWallShelving()
    {
        Transform t = Group("RayonMural");
        Batch fx = new Batch();
        Batch pr = new Batch();
        float z0 = 1.4f, z1 = 8.9f;
        float xBack = -StoreHalfWidth, xFront = -StoreHalfWidth + 0.46f;
        float[] lv = { 0.12f, 0.5f, 0.88f, 1.26f, 1.62f };
        float top = 1.95f;

        TiledBox("FondPerfore", t, new Vector3(xBack + 0.02f, (0.12f + top) / 2f, (z0 + z1) / 2f), new Vector3(0.03f, top - 0.12f, z1 - z0), mPeg, 0.5f);
        fx.Cube(mDarkMetal, new Vector3(xFront - 0.01f, 0.06f, (z0 + z1) / 2f), new Vector3(0.02f, 0.12f, z1 - z0));
        fx.Cube(mWhiteMetal, new Vector3((xBack + xFront) / 2f, top, (z0 + z1) / 2f), new Vector3(0.48f, 0.03f, z1 - z0));

        Prod[][] bayPools = { hyg, maison, salee, dej, Mix(drinks, cansWarm), condim };
        int bays = bayPools.Length;
        float bw = (z1 - z0) / bays;
        for (int k = 0; k <= bays; k++)
            fx.Cube(mWhiteMetal, new Vector3(xBack + 0.06f, top / 2f, z0 + k * bw), new Vector3(0.05f, top, 0.04f));

        for (int l = 0; l < lv.Length; l++)
        {
            float y = lv[l];
            float next = l + 1 < lv.Length ? lv[l + 1] : top;
            if (l > 0) fx.Cube(mWhiteMetal, new Vector3(xBack + 0.24f, y - 0.01f, (z0 + z1) / 2f), new Vector3(0.43f, 0.02f, z1 - z0));
            else fx.Cube(mWhiteMetal, new Vector3((xBack + xFront) / 2f, y - 0.005f, (z0 + z1) / 2f), new Vector3(0.46f, 0.01f, z1 - z0));
            PriceStripAlongZ(t, xFront + 0.003f, y - 0.022f, z0, z1, 1f);
            for (int k = 0; k < bays; k++)
            {
                float back = l == 3 ? 0.2f : 0f;   // avant libre pour les articles qu'on peut prendre
                FillShelf(pr, new Vector3(xFront - back, y, z0 + k * bw + 0.03f), new Vector3(xFront - back, y, z0 + (k + 1) * bw - 0.03f), Vector3.right,
                          0.4f - back, next - y - 0.035f, bayPools[k], 5, 2, 4, 2);
            }
        }
        for (int k = 0; k < bays; k++)
        {
            ShelfPickup sp = Pickup(t, ItemForPool(bayPools[k]), new Vector3(xFront + 0.05f, 0.95f, z0 + (k + 0.5f) * bw), new Vector3(0.06f, 1.8f, bw - 0.04f), false, -1, 2.4f);
            sp.shelfY = lv[3];
            sp.outward = Vector3.right;
        }

        for (float z = z0 + 0.4f; z < z1 - 0.3f; z += 1.3f)
        {
            GameObject box = Model("cardboard_box_01", t, new Vector3(xBack + 0.25f, top + 0.015f, z + (Rnd() - 0.5f) * 0.3f), (Rnd() - 0.5f) * 30f);
            if (box == null) fx.Cube(Mat("Carton", null, null, new Color(0.62f, 0.47f, 0.3f), 0.15f, 0f), new Vector3(xBack + 0.25f, top + 0.17f, z), new Vector3(0.4f, 0.3f, 0.5f));
        }

        AddCollider(t, new Vector3((xBack + xFront) / 2f, 1f, (z0 + z1) / 2f), new Vector3(xFront - xBack, 2f, z1 - z0));
        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    // ---------- Gondole double face ----------
    static void BuildGondola(string name, float gx, float z0, float z1, Prod[][] leftBays, Prod[][] rightBays, string frontKind, string backKind)
    {
        Transform t = Group(name);
        Batch fx = new Batch();
        Batch pr = new Batch();
        float zc = (z0 + z1) / 2f, len = z1 - z0;
        float half = 0.5f;

        TiledBox("FondPerfore", t, new Vector3(gx, (0.12f + GondolaTop) / 2f, zc), new Vector3(0.05f, GondolaTop - 0.12f, len), mPeg, 0.5f);
        fx.Cube(mWhiteMetal, new Vector3(gx, GondolaTop + 0.015f, zc), new Vector3(0.12f, 0.03f, len + 0.02f));
        int bays = leftBays.Length;
        float bw = len / bays;
        for (int k = 0; k <= bays; k++)
            fx.Cube(mWhiteMetal, new Vector3(gx, GondolaTop / 2f, z0 + k * bw), new Vector3(0.09f, GondolaTop, 0.04f));

        foreach (float side in new[] { -1f, 1f })
        {
            Prod[][] pools = side < 0 ? leftBays : rightBays;
            float xFront = gx + side * half;
            fx.Cube(mDarkMetal, new Vector3(gx + side * (half - 0.01f), 0.06f, zc), new Vector3(0.02f, 0.12f, len));
            for (int l = 0; l < GondolaLevels.Length; l++)
            {
                float y = GondolaLevels[l];
                float next = l + 1 < GondolaLevels.Length ? GondolaLevels[l + 1] : GondolaTop;
                fx.Cube(mWhiteMetal, new Vector3(gx + side * 0.275f, y - 0.01f, zc), new Vector3(0.44f, 0.02f, len));
                PriceStripAlongZ(t, xFront + side * 0.003f, y - 0.022f, z0, z1, side);
                for (int k = 0; k < bays; k++)
                {
                    Prod[] pool = pools[k];
                    Vector3 a = new Vector3(xFront, y, z0 + k * bw + 0.03f);
                    Vector3 e = new Vector3(xFront, y, z0 + (k + 1) * bw - 0.03f);
                    Vector3 o = new Vector3(side, 0f, 0f);
                    if (pool == null)
                    {
                        if (l >= 1 && l <= 3) PlaceCaddies(pr, a, e, o);
                        else FillShelf(pr, a, e, o, half - 0.08f, next - y - 0.035f, bonbons);
                        continue;
                    }
                    // a l'etagere de facade, on laisse l'avant libre pour les vrais articles qu'on peut prendre
                    float back = l == 3 ? 0.22f : 0f;
                    FillShelf(pr, a - o * back, e - o * back, o, half - 0.08f - back, next - y - 0.035f, pool, 5, 2, 4, 2);
                }
            }
            // chaque baie : on peut prendre l'article (F), a payer en caisse
            for (int k = 0; k < bays; k++)
            {
                ShelfPickup sp = Pickup(t, ItemForPool(pools[k]), new Vector3(xFront + side * 0.05f, 0.85f, z0 + (k + 0.5f) * bw), new Vector3(0.06f, 1.6f, bw - 0.04f), false, -1, 2.4f);
                sp.shelfY = GondolaLevels[3];
                sp.outward = new Vector3(side, 0f, 0f);
            }
        }

        Endcap(t, fx, pr, gx, z0, -1f, frontKind);
        Endcap(t, fx, pr, gx, z1, 1f, backKind);

        AddCollider(t, new Vector3(gx, 0.85f, zc), new Vector3(1f, 1.7f, len + 0.8f));
        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    static void HookGrid(Batch fx, Batch pr, float gx, float zBack, float sz, Prod[] bags, int rows, float y0)
    {
        Vector3 outward = new Vector3(0f, 0f, sz);
        for (int row = 0; row < rows; row++)
        {
            float y = y0 + row * 0.3f;
            for (int c = 0; c < 4; c++)
            {
                float x = gx - 0.33f + c * 0.22f;
                Vector3 hook = new Vector3(x, y + 0.27f, zBack + sz * 0.03f);
                fx.Cube(mChrome, hook + outward * 0.14f, new Vector3(0.006f, 0.006f, 0.28f));
                Prod p = bags[(row * 3 + c) % bags.Length];
                for (int k = 0; k < 3; k++)
                {
                    Vector3 pos = new Vector3(x, y, zBack + sz * (0.27f - k * 0.075f));
                    pr.Add(p.mesh, p.mat, pos, Quaternion.LookRotation(outward) * Quaternion.Euler(-4f, (Rnd() - 0.5f) * 8f, 0f));
                }
            }
        }
    }

    static void Endcap(Transform t, Batch fx, Batch pr, float gx, float zEdge, float sz, string kind)
    {
        float w = 1.0f, d = 0.38f;
        float zBack = zEdge;
        float zFront = zEdge + sz * d;
        float zc = (zBack + zFront) / 2f;
        Vector3 outward = new Vector3(0f, 0f, sz);
        Pickup(t, ItemForEndcap(kind), new Vector3(gx, 0.85f, zEdge + sz * 0.45f), new Vector3(w - 0.05f, 1.6f, 0.06f), false, -1, 2.4f);

        fx.Cube(mWhiteMetal, new Vector3(gx - w / 2f + 0.02f, GondolaTop / 2f, zc), new Vector3(0.04f, GondolaTop, d));
        fx.Cube(mWhiteMetal, new Vector3(gx + w / 2f - 0.02f, GondolaTop / 2f, zc), new Vector3(0.04f, GondolaTop, d));
        fx.Cube(mDarkMetal, new Vector3(gx, 0.06f, zFront - sz * 0.01f), new Vector3(w, 0.12f, 0.02f));
        fx.Cube(mWhiteMetal, new Vector3(gx, 0.115f, zc), new Vector3(w, 0.01f, d));
        fx.Cube(mWhiteMetal, new Vector3(gx, GondolaTop + 0.015f, zc), new Vector3(w, 0.03f, d));
        PlainBox("FondTete", t, new Vector3(gx, (0.12f + GondolaTop) / 2f, zBack + sz * 0.015f), new Vector3(w - 0.08f, GondolaTop - 0.12f, 0.03f), mPeg, false);

        Vector3 a = new Vector3(gx - w / 2f + 0.06f, 0f, zFront);
        Vector3 e = new Vector3(gx + w / 2f - 0.06f, 0f, zFront);

        string promo = null;
        switch (kind)
        {
            case "chips":
                HookGrid(fx, pr, gx, zBack, sz, pBags, 4, 0.5f);
                FillShelf(pr, a + Vector3.up * 0.12f, e + Vector3.up * 0.12f, outward, d - 0.06f, 0.3f, pBags, 3);
                promo = "promo_chips";
                break;
            case "bonbons":
                HookGrid(fx, pr, gx, zBack, sz, Pick(pBags2, 0, 1, 7, 0), 3, 0.8f);
                fx.Cube(mWhiteMetal, new Vector3(gx, 0.47f - 0.01f, zc), new Vector3(w - 0.08f, 0.02f, d));
                PlaceCaddies(pr, a + Vector3.up * 0.12f, e + Vector3.up * 0.12f, outward);
                PlaceCaddies(pr, a + Vector3.up * 0.47f, e + Vector3.up * 0.47f, outward);
                promo = "promo_bonbons";
                break;
            case "biere":
                for (int layer = 0; layer < 5; layer++)
                {
                    float y = 0.12f + layer * 0.145f;
                    for (int c = 0; c < 2; c++)
                    {
                        Prod p = pCases[(layer + c) % 2 == 0 ? 0 : 1];
                        Vector3 pos = new Vector3(gx - 0.21f + c * 0.42f, y, zc + (Rnd() - 0.5f) * 0.02f);
                        pr.Add(p.mesh, p.mat, pos, Quaternion.LookRotation(outward) * Quaternion.Euler(0f, (Rnd() - 0.5f) * 4f, 0f));
                    }
                }
                for (int l = 0; l < 2; l++)
                {
                    float y = 0.9f + l * 0.36f;
                    fx.Cube(mWhiteMetal, new Vector3(gx, y - 0.01f, zc), new Vector3(w - 0.08f, 0.02f, d));
                    FillShelf(pr, a + Vector3.up * y, e + Vector3.up * y, outward, d - 0.06f, 0.33f, Pick(pCans, 8, 9, 10, 11), 4, 3, 5, 2);
                }
                promo = "promo_biere";
                break;
            default:
                for (int l = 0; l < EndcapLevels.Length; l++)
                {
                    float y = EndcapLevels[l];
                    float next = l + 1 < EndcapLevels.Length ? EndcapLevels[l + 1] : GondolaTop;
                    if (l > 0) fx.Cube(mWhiteMetal, new Vector3(gx, y - 0.01f, zc), new Vector3(w - 0.08f, 0.02f, d));
                    Prod[] pool;
                    if (kind == "alcool") pool = l == 0 ? Pick(pBottles, 8, 9) : Pick(pBottles, 10, 11, 12);
                    else if (kind == "tubes") pool = pTubes;
                    else pool = l == 0 ? Pick(pCases, 2, 3) : Pick(pBottles, 0, 2, 6, 7);
                    FillShelf(pr, a + Vector3.up * y, e + Vector3.up * y, outward, d - 0.06f, next - y - 0.03f, pool, 3, 2, 4);
                }
                if (kind == "packs") promo = "banner_promo";
                if (kind == "tubes") promo = "promo_chips";
                break;
        }

        if (promo != null)
        {
            Material pm = Mat("Promo_" + promo, promo, null, Color.white, 0.3f, 0f, 0.15f);
            bool wide = promo.StartsWith("banner");
            Vector2 size = wide ? new Vector2(0.9f, 0.225f) : new Vector2(0.38f, 0.38f);
            float y = GondolaTop + 0.03f + size.y / 2f;
            Quaternion rot = Quaternion.Euler(0f, sz < 0f ? 0f : 180f, 0f);
            Quad("Promo", t, new Vector3(gx, y, zFront - sz * 0.05f), size, rot, pm);
            Quad("PromoDos", t, new Vector3(gx, y, zFront - sz * 0.052f), size, rot * Quaternion.Euler(0f, 180f, 0f), pm);
        }
    }

    static void PlaceCaddies(Batch pr, Vector3 a, Vector3 e, Vector3 outward)
    {
        Vector3 dir = (e - a).normalized;
        float len = (e - a).magnitude;
        Quaternion rot = Quaternion.LookRotation(outward);
        int n = Mathf.FloorToInt(len / 0.21f);
        for (int i = 0; i < n; i++)
        {
            Vector3 c = a + dir * (0.105f + i * 0.21f);
            for (int row = 0; row < 2; row++)
                Caddy(pr, c - outward * (0.07f + row * 0.13f), rot, rng.Next(8));
        }
    }

    static void Caddy(Batch pr, Vector3 pos, Quaternion rot, int design)
    {
        pr.Add(pCaddy.mesh, pCaddy.mat, pos, rot);
        Vector3 back = rot * Vector3.back;
        pr.Add(pCaddyLid.mesh, pCaddyLid.mat, pos + back * 0.058f + Vector3.up * 0.045f, rot * Quaternion.Euler(-12f, 0f, 0f));
        Prod bar = pBars[design];
        Vector3 right = rot * Vector3.right;
        for (int c = 0; c < 2; c++)
            for (int r = 0; r < 3; r++)
            {
                Vector3 p = pos + right * (c - 0.5f) * 0.097f + back * (r - 1f) * 0.034f + Vector3.up * (0.04f + r * 0.004f);
                pr.Add(bar.mesh, bar.mat, p, rot * Quaternion.Euler(-6f, (Rnd() - 0.5f) * 4f, 0f));
            }
    }

    // ---------- Frigos vitres (mur du fond) ----------
    static void BuildCoolers()
    {
        Transform t = Group("Frigos");
        Batch fx = new Batch();
        Batch pr = new Batch();
        Material frame = Mat("CadreFrigo", null, null, new Color(0.08f, 0.08f, 0.09f), 0.6f, 0.7f);
        Material glow = Emissive("FondFrigoLumineux", new Color(0.92f, 0.96f, 1f), 0.9f);
        Material glass = GlassMat();

        float x0 = -5.9f, x1 = 3.1f;
        int doors = 12;
        float dw = (x1 - x0) / doors;
        float zF = 9.2f, zB = 9.98f, zc = (zF + zB) / 2f;
        float w = x1 - x0, xc = (x0 + x1) / 2f;
        float[] lv = { 0.16f, 0.54f, 0.92f, 1.3f, 1.68f };
        float inTop = 2.06f;

        fx.Cube(frame, new Vector3(xc, 2.26f, zc), new Vector3(w + 0.1f, 0.4f, zB - zF));
        fx.Cube(frame, new Vector3(xc, 0.075f, zc), new Vector3(w + 0.1f, 0.15f, zB - zF));
        fx.Cube(frame, new Vector3(x0 - 0.03f, 1.1f, zc), new Vector3(0.06f, 2.2f, zB - zF));
        fx.Cube(frame, new Vector3(x1 + 0.03f, 1.1f, zc), new Vector3(0.06f, 2.2f, zB - zF));
        fx.Cube(glow, new Vector3(xc, 1.1f, zB - 0.01f), new Vector3(w, 1.9f, 0.02f));
        fx.Cube(mLed, new Vector3(xc, inTop - 0.005f, zc + 0.1f), new Vector3(w, 0.01f, 0.08f));

        string[] sections = { "sign_cooler_soda", "sign_cooler_energy", "sign_cooler_biere" };
        for (int i = 0; i < doors; i++)
        {
            float xl = x0 + i * dw, xr = xl + dw;
            float cx = (xl + xr) / 2f;
            int sec = i / 4;
            fx.Cube(frame, new Vector3(xl, 1.11f, zF + 0.02f), new Vector3(0.06f, 1.92f, 0.07f));
            fx.Cube(mLed, new Vector3(xl, 1.11f, zF + 0.06f), new Vector3(0.025f, 1.86f, 0.01f));
            fx.Cube(frame, new Vector3(cx, 2.045f, zF - 0.025f), new Vector3(dw - 0.02f, 0.03f, 0.03f));
            fx.Cube(frame, new Vector3(cx, 0.165f, zF - 0.025f), new Vector3(dw - 0.02f, 0.03f, 0.03f));
            fx.Cube(frame, new Vector3(xl + 0.03f, 1.1f, zF - 0.025f), new Vector3(0.03f, 1.9f, 0.03f));
            fx.Cube(frame, new Vector3(xr - 0.03f, 1.1f, zF - 0.025f), new Vector3(0.03f, 1.9f, 0.03f));
            GameObject g = Quad("Vitre", t, new Vector3(cx, 1.1f, zF - 0.03f), new Vector2(dw - 0.06f, 1.86f), Quaternion.identity, glass);
            int[] doorItems = { 4, 4, 5, 6, 0, 1, 2, 3 };
            if (i < doorItems.Length)
                Pickup(t, doorItems[i], new Vector3(cx, 1.1f, zF - 0.1f), new Vector3(dw - 0.1f, 1.8f, 0.1f), false, -1, 2.4f);
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            fx.Cube(mChrome, new Vector3(xr - 0.09f, 1.15f, zF - 0.085f), new Vector3(0.022f, 0.7f, 0.022f));
            fx.Cube(mChrome, new Vector3(xr - 0.09f, 1.47f, zF - 0.06f), new Vector3(0.015f, 0.015f, 0.05f));
            fx.Cube(mChrome, new Vector3(xr - 0.09f, 0.83f, zF - 0.06f), new Vector3(0.015f, 0.015f, 0.05f));

            for (int l = 0; l < lv.Length; l++)
            {
                float y = lv[l];
                float next = l + 1 < lv.Length ? lv[l + 1] : inTop;
                fx.Cube(mChrome, new Vector3(cx, y - 0.006f, zc + 0.04f), new Vector3(dw - 0.06f, 0.012f, 0.66f));
                fx.Cube(mWhiteMetal, new Vector3(cx, y - 0.01f, zF + 0.09f), new Vector3(dw - 0.06f, 0.03f, 0.01f));
                Prod[] pool;
                if (sec == 0) pool = l == 0 ? Pick(pBottles, 13, 14, 15) : l == 1 ? Pick(pBottles, 4, 5) : Pick(pBottles, 0, 1, 2, 3, 6, 7);
                else if (sec == 1) pool = l == 0 ? Pick(pBottles, 13, 3) : l >= 3 ? energy : Mix(energy, Pick(pCans, 12, 13, 14, 15));
                else pool = l == 0 ? Pick(pCases, 0, 1, 3) : l <= 2 ? Pick(pBottles, 8, 9) : Pick(pCans, 8, 9, 10, 11);
                bool isCan = pool[0].mat == pCans[0].mat;
                FillShelf(pr, new Vector3(xl + 0.035f, y, zF + 0.1f), new Vector3(xr - 0.035f, y, zF + 0.1f), Vector3.back,
                          0.62f, next - y - 0.03f, pool, 6, 2, 4, isCan ? 2 : 1, 0.04f);
            }
        }
        fx.Cube(frame, new Vector3(x1, 1.11f, zF + 0.02f), new Vector3(0.06f, 1.92f, 0.07f));

        for (int s = 0; s < 3; s++)
        {
            float cx = x0 + (s * 4 + 2) * dw;
            Material sm = Mat("Enseigne_" + sections[s], sections[s], null, Color.white, 0.5f, 0f, 1.6f);
            Quad("EnseigneFrigo", t, new Vector3(cx, 2.26f, zF - 0.012f), new Vector2(dw * 4f - 0.1f, 0.34f), Quaternion.identity, sm);

            GameObject lgo = new GameObject("LumiereFrigo" + s);
            lgo.transform.SetParent(t, false);
            lgo.transform.position = new Vector3(cx, 1.6f, zF + 0.35f);
            Light l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 3f;
            l.intensity = 1.4f;
            l.color = new Color(0.9f, 0.95f, 1f);
            l.lightmapBakeType = LightmapBakeType.Baked;
            l.shadows = LightShadows.None;
        }

        AddCollider(t, new Vector3(xc, 1.2f, zc), new Vector3(w + 0.1f, 2.4f, zB - zF + 0.1f));
        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    // ---------- Mur tabac derriere la caisse ----------
    static void BuildTabacWall()
    {
        Transform t = Group("MurTabac");
        Batch fx = new Batch();
        Batch pr = new Batch();
        Material cab = Mat("MeubleTabac", null, null, new Color(0.13f, 0.13f, 0.15f), 0.55f, 0.2f);
        Material doorMat = Mat("PorteMeuble", null, null, new Color(0.3f, 0.31f, 0.33f), 0.45f, 0.3f);
        Material header = Mat("EnseigneTabac", "sign_tabac", null, Color.white, 0.5f, 0f, 1.8f);

        float z0 = 0.55f, z1 = 4.45f, zc = (z0 + z1) / 2f, len = z1 - z0;
        float xF = StoreHalfWidth - 0.42f, xB = StoreHalfWidth;

        PlainBox("MeubleBas", t, new Vector3(StoreHalfWidth - 0.25f, 0.47f, zc), new Vector3(0.5f, 0.94f, len), cab, true);
        fx.Cube(mWhiteMetal, new Vector3(StoreHalfWidth - 0.26f, 0.955f, zc), new Vector3(0.54f, 0.03f, len + 0.02f));
        for (int i = 0; i < 6; i++)
        {
            float cz = z0 + len * (i + 0.5f) / 6f;
            fx.Cube(doorMat, new Vector3(StoreHalfWidth - 0.505f, 0.5f, cz), new Vector3(0.012f, 0.78f, len / 6f - 0.03f));
            fx.Cube(mChrome, new Vector3(StoreHalfWidth - 0.52f, 0.78f, cz + len / 12f - 0.06f), new Vector3(0.015f, 0.12f, 0.015f));
        }

        // partie haute : tout le mur derriere le vendeur est un mur a cigarettes (z 0.6 - 4.45)
        const int sections = 4;
        z0 = 0.6f; zc = (z0 + z1) / 2f; len = z1 - z0;
        fx.Cube(cab, new Vector3(xB - 0.02f, 1.72f, zc), new Vector3(0.04f, 1.36f, len));
        fx.Cube(cab, new Vector3((xF + xB) / 2f, 2.42f, zc), new Vector3(xB - xF + 0.02f, 0.04f, len));
        fx.Cube(cab, new Vector3((xF + xB) / 2f, 1.04f, zc), new Vector3(xB - xF, 0.03f, len));
        for (int k = 0; k <= sections; k++)
            fx.Cube(cab, new Vector3((xF + xB) / 2f, 1.72f, z0 + k * len / sections), new Vector3(xB - xF, 1.36f, 0.025f));

        for (int r = 0; r < 6; r++)
        {
            float y = 1.06f + r * 0.22f;
            fx.Cube(cab, new Vector3((xF + xB) / 2f, y - 0.005f, zc), new Vector3(xB - xF, 0.01f, len));
            fx.Cube(mAcrylic, new Vector3(xF + 0.005f, y + 0.025f, zc), new Vector3(0.006f, 0.05f, len));
            fx.Cube(mLed, new Vector3(xF + 0.03f, y + 0.2f, zc), new Vector3(0.015f, 0.006f, len));
            PriceStripAlongZ(t, xF - 0.002f, y - 0.012f, z0, z1, -1f);
            for (int k = 0; k < sections; k++)
            {
                float a0 = z0 + k * len / sections + 0.025f, a1 = z0 + (k + 1) * len / sections - 0.025f;
                FillShelf(pr, new Vector3(xF, y, a1), new Vector3(xF, y, a0), Vector3.left, 0.36f, 0.19f, pCigs, 3, 2, 4, 2, 0.03f);
            }
        }

        Quad("EnseigneTabac", t, new Vector3(xF - 0.012f, 2.6f, zc), new Vector2(len, 0.3f), Quaternion.Euler(0f, 90f, 0f), header);
        int[] brands = { 0, 2, 1, 3 };
        for (int k = 0; k < sections; k++)
            Pickup(t, ItemCatalog.CigPackItem, new Vector3(xF - 0.04f, 1.7f, z0 + len * (k + 0.5f) / sections), new Vector3(0.06f, 1.3f, len / sections - 0.04f), true, brands[k], 3.9f);
        fx.Cube(cab, new Vector3((xF + xB) / 2f, 2.65f, zc), new Vector3(xB - xF - 0.02f, 0.4f, len));

        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    // ---------- Vitrine a tickets integree au comptoir (comme dans KEEP GAMBLING) ----------
    // Tickets poses a plat sous une vitre inclinee, eclaires par dessous, ranges par prix :
    // 7 colonnes (1 $ a gauche du client -> 30 $ a droite), 3 jeux par colonne. On les prend directement (F).
    static void BuildTicketCase(Transform parent, Batch fx, float top)
    {
        Transform t = new GameObject("VitrineTickets").transform;
        t.SetParent(parent, false);
        Material cab = Mat("CadreVitrineTickets", null, null, new Color(0.05f, 0.06f, 0.1f), 0.7f, 0.3f);
        Material bed = Emissive("LitVitrineTickets", new Color(1f, 0.97f, 0.92f), 0.9f);
        Material ledBlue = Emissive("LedVitrineTickets", new Color(0.3f, 0.5f, 1f), 4f);
        Material header = Mat("EnteteVitrineTickets", "lotto_wall_header", null, Color.white, 0.5f, 0f, 1.4f);

        float z0 = 0.98f, z1 = 2.68f, zc = (z0 + z1) / 2f, len = z1 - z0;
        float x0 = 3.0f, x1 = 3.7f, d = x1 - x0;
        float hF = top + 0.05f, hB = top + 0.25f;
        float ang = Mathf.Atan2(hB - hF, d) * Mathf.Rad2Deg;
        Quaternion tilt = Quaternion.Euler(0f, 0f, ang);
        Vector3 slope = tilt * Vector3.right;
        Vector3 normal = tilt * Vector3.up;
        float L = d / Mathf.Cos(ang * Mathf.Deg2Rad);
        Vector3 front = new Vector3(x0, hF, 0f);
        Quaternion flat = tilt * Quaternion.Euler(90f, 90f, 0f);   // ticket a plat, le haut vers le vendeur
        Quaternion face = Quaternion.Euler(0f, 90f, 0f);           // tourne vers le client

        // caisson
        fx.Cube(cab, new Vector3(x0 + 0.01f, (top + hF) / 2f + 0.005f, zc), new Vector3(0.02f, hF - top + 0.01f, len));
        fx.Cube(cab, new Vector3(x1 - 0.01f, (top + hB) / 2f + 0.01f, zc), new Vector3(0.02f, hB - top + 0.02f, len));
        fx.Cube(cab, new Vector3((x0 + x1) / 2f, (top + hB) / 2f, z0), new Vector3(d, hB - top, 0.02f));
        fx.Cube(cab, new Vector3((x0 + x1) / 2f, (top + hB) / 2f, z1), new Vector3(d, hB - top, 0.02f));
        fx.Cube(bed, new Vector3((x0 + x1) / 2f, (hF + hB) / 2f - 0.004f, zc), new Vector3(L, 0.006f, len - 0.03f), tilt);

        // vitre + liseres bleus
        Vector3 mid = new Vector3((x0 + x1) / 2f, (hF + hB) / 2f, zc) + normal * 0.028f;
        GameObject glass = Quad("VitreTickets", t, mid, new Vector2(len - 0.02f, L), flat, mAcrylic);
        glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        fx.Cube(ledBlue, new Vector3(x0 - 0.002f, hF + 0.02f, zc), new Vector3(0.012f, 0.012f, len + 0.02f));
        fx.Cube(ledBlue, new Vector3(x1, hB + 0.03f, zc), new Vector3(0.012f, 0.012f, len + 0.02f));
        fx.Cube(ledBlue, mid + new Vector3(0f, 0.005f, z0 - zc), new Vector3(L, 0.012f, 0.012f), tilt);
        fx.Cube(ledBlue, mid + new Vector3(0f, 0.005f, z1 - zc), new Vector3(L, 0.012f, 0.012f), tilt);

        int cols = TicketCatalog.PriceTiers.Length;
        int rows = 3;
        float cw = len / cols;
        for (int c = 0; c < cols; c++)
        {
            float cz = z1 - cw * (c + 0.5f);
            int price = TicketCatalog.PriceTiers[c];
            if (c > 0)
                fx.Cube(mChrome, new Vector3((x0 + x1) / 2f, (hF + hB) / 2f, z1 - cw * c) + normal * 0.012f, new Vector3(L, 0.02f, 0.006f), tilt);

            for (int r = 0; r < rows; r++)
            {
                Vector3 p = front + slope * (L * (r + 0.5f) / rows) + normal * 0.006f;
                p.z = cz;
                GameObject q = TicketSlotQuad(t, TicketCatalog.DesignOf(c, r), p, flat, cw - 0.035f, L / rows - 0.03f);
                TicketSlot slot = q.GetComponent<TicketSlot>();
                slot.viaClerk = false;
                slot.reach = 2.7f;
                q.GetComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.12f);
            }

            // prix : etiquette sur le devant + grand panneau debout a l'arriere
            PriceTag(t, price, new Vector3(x0 - 0.003f, top + 0.028f, cz), face, new Vector2(0.11f, 0.036f));
            Material ph = Mat("EntetePrix_" + price, "price_header_" + price, null, Color.white, 0.5f, 0f, 1.2f);
            float hw = cw - 0.02f, hh = hw * 0.42f;
            fx.Cube(cab, new Vector3(x1 + 0.012f, hB + 0.03f + hh / 2f, cz), new Vector3(0.012f, hh + 0.01f, hw + 0.01f));
            Quad("PanneauPrix_" + price, t, new Vector3(x1 + 0.004f, hB + 0.03f + hh / 2f, cz), new Vector2(hw, hh), face, ph);
        }

        // bandeau au-dessus de la vitrine
        float sy = hB + 0.15f + cw * 0.42f;
        fx.Cube(cab, new Vector3(x1 + 0.012f, sy, zc), new Vector3(0.012f, 0.17f, len));
        Quad("BandeauVitrine", t, new Vector3(x1 + 0.004f, sy, zc), new Vector2(len - 0.02f, 0.16f), face, header);
    }

    // ---------- Mur des tickets derriere le vendeur : 7 colonnes par prix, le vendeur va les chercher ----------
    static void BuildLotteryBackWall()
    {
        Transform t = Group("MurTickets");
        Batch fx = new Batch();
        Material cab = Mat("MeubleJeux", null, null, new Color(0.06f, 0.06f, 0.08f), 0.6f, 0.2f);
        Material back = Emissive("FondJeux", new Color(1f, 0.97f, 0.9f), 1.1f);
        Material header = Mat("EnteteMurJeux", "lotto_wall_header", null, Color.white, 0.5f, 0f, 1.4f);
        float z0 = 0.6f, z1 = 2.62f, zc = (z0 + z1) / 2f, len = z1 - z0;
        float xB = StoreHalfWidth, xF = StoreHalfWidth - 0.3f;
        int cols = TicketCatalog.PriceTiers.Length;
        float cw = len / cols;
        float y0 = 1.02f, yTop = 2.38f;

        fx.Cube(cab, new Vector3(xB - 0.02f, (y0 + yTop) / 2f, zc), new Vector3(0.04f, yTop - y0, len));
        fx.Cube(back, new Vector3(xB - 0.045f, (y0 + yTop) / 2f - 0.08f, zc), new Vector3(0.005f, yTop - y0 - 0.2f, len - 0.04f));
        fx.Cube(cab, new Vector3((xF + xB) / 2f, y0 + 0.01f, zc), new Vector3(xB - xF, 0.02f, len));
        fx.Cube(cab, new Vector3((xF + xB) / 2f, 2.62f, zc), new Vector3(xB - xF, 0.42f, len));
        Quad("EnteteTickets", t, new Vector3(xF - 0.002f, 2.62f, zc), new Vector2(len - 0.04f, 0.32f), Quaternion.Euler(0f, 90f, 0f), header);
        fx.Cube(cab, new Vector3((xF + xB) / 2f, (y0 + yTop) / 2f, z0), new Vector3(xB - xF, yTop - y0, 0.03f));
        fx.Cube(cab, new Vector3((xF + xB) / 2f, (y0 + yTop) / 2f, z1), new Vector3(xB - xF, yTop - y0, 0.03f));

        Quaternion face = Quaternion.Euler(0f, 90f, 0f);                   // tourne vers le client (-X)
        Quaternion tilted = face * Quaternion.Euler(8f, 0f, 0f);
        float[] rowY = { 1.2f, 1.52f, 1.84f, 2.16f };
        for (int c = 0; c < cols; c++)
        {
            float cz = z1 - cw * (c + 0.5f);        // 1 $ a gauche (vu du client), 30 $ a droite
            int price = TicketCatalog.PriceTiers[c];
            Material ph = Mat("EntetePrix_" + price, "price_header_" + price, null, Color.white, 0.5f, 0f, 1.2f);
            Quad("EntetePrix", t, new Vector3(xF + 0.05f, 2.33f, cz), new Vector2(cw - 0.03f, (cw - 0.03f) * 0.42f), face, ph);
            if (c > 0) fx.Cube(mChrome, new Vector3(xF + 0.12f, (y0 + yTop) / 2f, z1 - cw * c), new Vector3(0.12f, yTop - y0, 0.008f));
            for (int r = 0; r < rowY.Length; r++)
            {
                float y = rowY[r];
                fx.Cube(cab, new Vector3(xF + 0.14f, y - 0.155f, cz), new Vector3(0.18f, 0.01f, cw - 0.02f));
                fx.Cube(mAcrylic, new Vector3(xF + 0.05f, y - 0.135f, cz), new Vector3(0.004f, 0.035f, cw - 0.02f));
                int design = TicketCatalog.DesignOf(c, r);
                GameObject q = TicketSlotQuad(t, design, new Vector3(xF + 0.12f, y, cz), tilted, cw - 0.05f, 0.27f);
                TicketSlot slot = q.GetComponent<TicketSlot>();
                slot.viaClerk = true;
                slot.reach = 3.9f;
                q.GetComponent<BoxCollider>().size = new Vector3(1.1f, 1.1f, 0.3f);
                PriceTag(t, price, new Vector3(xF + 0.046f, y - 0.135f, cz), face, new Vector2(0.1f, 0.033f));
            }
        }
        fx.Flush(t, "Structure");
    }

    // ---------- Comptoir en L avec vitrine et grand distributeur de tickets ----------
    static void BuildCaisse()
    {
        Transform t = Group("Comptoir");
        Batch fx = new Batch();
        Batch pr = new Batch();
        Material front = Mat("FacadeComptoir", "counter_front", null, Color.white, 0.4f, 0f, 0.12f);
        Material mat = Mat("TapisComptoir", "counter_mat", null, Color.white, 0.25f, 0f);
        Material header = Mat("BandeauTickets", "dispenser_header", null, Color.white, 0.5f, 0f, 1.5f);
        Material prices = Mat("PrixTickets", "ticket_prices", null, Color.white, 0.5f, 0f, 1.2f);
        Material screen = Emissive("EcranTPE", new Color(0.3f, 0.9f, 0.5f), 1.5f);
        Material backlight = Emissive("RetroeclairageTickets", new Color(1f, 0.95f, 0.85f), 2.2f);
        Material vitrineBack = Mat("FondVitrine", null, null, new Color(0.55f, 0.08f, 0.1f), 0.5f, 0f);

        float top = 1.0f;
        float vz0 = 1.0f, vz1 = 2.4f, vzc = (vz0 + vz1) / 2f;

        // --- corps : vitrine (z 1.0-2.4) + caisson (z 2.4-4.0) + retour (z 4.0-4.6)
        TiledBox("Corps", t, new Vector3(3.4f, 0.48f, 3.2f), new Vector3(0.65f, 0.96f, 1.6f), mBody, 1f);
        TiledBox("Retour", t, new Vector3(3.9125f, 0.48f, 4.3f), new Vector3(1.675f, 0.96f, 0.6f), mBody, 1f);
        PlainBox("SocleVitrine", t, new Vector3(3.4f, 0.175f, vzc), new Vector3(0.65f, 0.35f, vz1 - vz0), mBody, false);
        fx.Cube(mBody, new Vector3(3.715f, 0.66f, vzc), new Vector3(0.02f, 0.62f, vz1 - vz0));
        fx.Cube(vitrineBack, new Vector3(3.7f, 0.66f, vzc), new Vector3(0.005f, 0.6f, vz1 - vz0 - 0.04f));
        fx.Cube(mAcrylic, new Vector3(3.4f, 0.62f, vzc), new Vector3(0.6f, 0.008f, vz1 - vz0 - 0.04f));
        fx.Cube(mLed, new Vector3(3.2f, 0.945f, vzc), new Vector3(0.02f, 0.008f, vz1 - vz0 - 0.06f));
        GameObject gF = Quad("VitreVitrine", t, new Vector3(3.078f, 0.655f, vzc), new Vector2(vz1 - vz0, 0.61f), Quaternion.Euler(0f, 90f, 0f), mAcrylic);
        gF.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        fx.Cube(mBlack, new Vector3(3.078f, 0.655f, vz0 + 0.01f), new Vector3(0.02f, 0.62f, 0.02f));
        fx.Cube(mBlack, new Vector3(3.078f, 0.655f, vz1 - 0.01f), new Vector3(0.02f, 0.62f, 0.02f));
        // contenu de la vitrine : briquets, paquets, piles, chewing-gums
        for (int i = 0; i < 24; i++)
        {
            Prod p = pLighters[i % 8];
            pr.Add(p.mesh, p.mat, new Vector3(3.14f + (i / 12) * 0.05f, 0.35f, vz0 + 0.08f + (i % 12) * 0.05f), Quaternion.LookRotation(Vector3.left));
        }
        FillShelf(pr, new Vector3(3.1f, 0.35f, vz0 + 0.72f), new Vector3(3.1f, 0.35f, vz1 - 0.05f), Vector3.left, 0.5f, 0.24f, pCigs, 4, 2, 3, 2, 0f);
        FillShelf(pr, new Vector3(3.1f, 0.625f, vz0 + 0.05f), new Vector3(3.1f, 0.625f, vz1 - 0.05f), Vector3.left, 0.5f, 0.3f, Pick(pBoxes2, 5, 6, 10, 1), 3, 2, 3, 2, 0f);

        // plans en granit
        TiledBox("PlanGranit", t, new Vector3(3.365f, top - 0.02f, 2.49f), new Vector3(0.81f, 0.04f, 3.06f), mGranite, 0.8f);
        TiledBox("PlanGranitRetour", t, new Vector3(3.875f, top - 0.02f, 4.31f), new Vector3(1.83f, 0.04f, 0.66f), mGranite, 0.8f);
        Quad("FacadeComptoir", t, new Vector3(3.072f, 0.5f, 3.2f), new Vector2(1.58f, 0.82f), Quaternion.Euler(0f, 90f, 0f), front);
        Quad("FacadeRetour", t, new Vector3(3.92f, 0.5f, 4.603f), new Vector2(1.64f, 0.82f), Quaternion.Euler(0f, 180f, 0f), front);
        fx.Cube(mBlack, new Vector3(3.09f, 0.04f, 3.2f), new Vector3(0.04f, 0.08f, 1.6f));
        fx.Cube(mChrome, new Vector3(3.065f, 0.92f, 3.2f), new Vector3(0.012f, 0.012f, 1.6f));
        AddCollider(t, new Vector3(3.4f, 0.5f, vzc), new Vector3(0.7f, 1f, vz1 - vz0));

        // --- finitions premium : liseres lumineux et plinthe chromee
        Material ledBlue = Emissive("LedComptoir", new Color(0.35f, 0.5f, 1f), 3f);
        fx.Cube(ledBlue, new Vector3(3.07f, 0.11f, 2.5f), new Vector3(0.01f, 0.012f, 3.0f));
        fx.Cube(ledBlue, new Vector3(3.92f, 0.11f, 4.605f), new Vector3(1.64f, 0.012f, 0.01f));
        fx.Cube(mChrome, new Vector3(2.962f, top - 0.02f, 2.49f), new Vector3(0.006f, 0.04f, 3.06f));
        fx.Cube(mChrome, new Vector3(3.875f, top - 0.02f, 4.642f), new Vector3(1.83f, 0.04f, 0.006f));

        // --- vitrine a tickets sur le comptoir, devant le vendeur
        BuildTicketCase(t, fx, top);

        // --- zone de paiement
        GameObject m = Quad("TapisComptoir", t, new Vector3(3.22f, top + 0.002f, 3.3f), new Vector2(0.6f, 0.34f), Quaternion.Euler(90f, 90f, 0f), mat);
        m.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        GameObject caisse = new GameObject("CaisseEnregistreuse");
        caisse.transform.SetParent(t, false);
        caisse.transform.position = new Vector3(3.4f, top + 0.18f, 3.4f);
        BoxCollider cbc = caisse.AddComponent<BoxCollider>();
        cbc.isTrigger = true;
        cbc.size = new Vector3(0.6f, 0.36f, 0.55f);
        caisse.AddComponent<CheckoutCounter>();
        // tiroir-caisse cote vendeur : on peut le vider en douce quand il n'est pas la
        GameObject tiroir = new GameObject("TiroirCaisse");
        tiroir.transform.SetParent(t, false);
        tiroir.transform.position = new Vector3(3.66f, top + 0.12f, 3.4f);
        BoxCollider tbc = tiroir.AddComponent<BoxCollider>();
        tbc.isTrigger = true;
        tbc.size = new Vector3(0.22f, 0.26f, 0.5f);
        tiroir.AddComponent<RegisterRob>();
        if (Model("CashRegister_01", t, new Vector3(3.5f, top, 3.4f), 90f) == null)
            PlainBox("Caisse", t, new Vector3(3.5f, top + 0.08f, 3.4f), new Vector3(0.36f, 0.16f, 0.4f), mBlack, false);
        fx.Cube(mBlack, new Vector3(3.14f, top + 0.04f, 3.85f), new Vector3(0.08f, 0.08f, 0.14f), Quaternion.Euler(0f, 0f, 20f));
        Quad("EcranTPE", t, new Vector3(3.114f, top + 0.065f, 3.85f), new Vector2(0.09f, 0.05f), Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(30f, 0f, 0f), screen);
        Model("metal_stool_01", t, new Vector3(4.05f, 0f, 1.35f), 15f, true);

        // presentoir a briquets
        fx.Cube(mBlack, new Vector3(3.15f, top + 0.015f, 2.86f), new Vector3(0.2f, 0.03f, 0.26f));
        for (int i = 0; i < 5; i++)
            for (int j = 0; j < 4; j++)
            {
                Prod p = pLighters[(i + j * 3) % 8];
                pr.Add(p.mesh, p.mat, new Vector3(3.08f + j * 0.045f, top + 0.03f, 2.77f + i * 0.045f), Quaternion.LookRotation(Vector3.left) * Quaternion.Euler(0f, (Rnd() - 0.5f) * 10f, 0f));
            }

        // retour : barres et canettes cote client (face +Z)
        Quaternion toBack = Quaternion.LookRotation(Vector3.forward);
        Caddy(pr, new Vector3(3.3f, top, 4.5f), toBack, 0);
        Caddy(pr, new Vector3(3.52f, top, 4.5f), toBack, 3);
        Caddy(pr, new Vector3(3.74f, top, 4.5f), toBack, 5);
        for (int lvl = 0; lvl < 3; lvl++)
            for (int k = 0; k < 3 - lvl; k++)
            {
                Prod p = pCans[(k + lvl) % 5];
                pr.Add(p.mesh, p.mat, new Vector3(4.1f + (k + lvl * 0.5f) * 0.07f, top + lvl * 0.17f, 4.5f), toBack);
            }

        // enseigne suspendue au-dessus du comptoir
        Material hanging = Mat("EnseigneSuspendue", "hanging_sign", null, Color.white, 0.4f, 0f, 0.5f);
        float hx = 3.3f, hy = 2.3f, hz = 2.2f;
        fx.Cube(mBlack, new Vector3(hx, hy, hz), new Vector3(0.03f, 0.34f, 2.62f));
        Quad("EnseigneFace1", t, new Vector3(hx - 0.017f, hy, hz), new Vector2(2.6f, 0.32f), Quaternion.Euler(0f, 90f, 0f), hanging);
        Quad("EnseigneFace2", t, new Vector3(hx + 0.017f, hy, hz), new Vector2(2.6f, 0.32f), Quaternion.Euler(0f, -90f, 0f), hanging);
        float cable = CeilingHeight - (hy + 0.17f);
        fx.Cube(mBlack, new Vector3(hx, hy + 0.17f + cable / 2f, hz - 1f), new Vector3(0.01f, cable, 0.01f));
        fx.Cube(mBlack, new Vector3(hx, hy + 0.17f + cable / 2f, hz + 1f), new Vector3(0.01f, cable, 0.01f));

        // TV du loto (mur de droite, apres le tabac)
        PlainBox("SupportTV", t, new Vector3(StoreHalfWidth - 0.25f, 1.84f, 4.75f), new Vector3(0.5f, 0.04f, 0.55f), mBlack, false);
        GameObject tv = Model("Television_01", t, new Vector3(StoreHalfWidth - 0.3f, 1.86f, 4.75f), -90f);
        Snap(tv, 0, StoreHalfWidth - 0.02f, true);

        // scanner a tickets sur le comptoir (on y pose le ticket pour le verifier)
        BuildScanner(t, fx, new Vector3(3.16f, top, 4.15f));

        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    static void BuildScanner(Transform parent, Batch fx, Vector3 p)
    {
        Material purple = Mat("ScannerViolet", null, null, new Color(0.42f, 0.08f, 0.55f), 0.65f, 0.2f);
        Material screenMat = Emissive("EcranScanner", new Color(0.02f, 0.08f, 0.16f), 1f);
        Material laserMat = Emissive("LaserScanner", new Color(1f, 0.05f, 0.05f), 0.5f);

        GameObject root = new GameObject("ScannerTickets");
        root.transform.SetParent(parent, false);
        root.transform.position = p + new Vector3(0.02f, 0.15f, 0f);
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(0.24f, 0.3f, 0.28f);

        fx.Cube(purple, p + new Vector3(0f, 0.025f, 0f), new Vector3(0.19f, 0.05f, 0.24f));
        fx.Cube(mBlack, p + new Vector3(-0.01f, 0.051f, 0f), new Vector3(0.15f, 0.002f, 0.19f));
        GameObject laser = PlainBox("FenetreLaser", root.transform, p + new Vector3(-0.01f, 0.053f, 0f), new Vector3(0.11f, 0.002f, 0.15f), laserMat, false);
        fx.Cube(purple, p + new Vector3(0.08f, 0.13f, 0f), new Vector3(0.04f, 0.17f, 0.07f));
        Quaternion tilt = Quaternion.Euler(0f, 0f, -20f);
        Vector3 head = p + new Vector3(0.06f, 0.26f, 0f);
        fx.Cube(purple, head, new Vector3(0.03f, 0.17f, 0.26f), tilt);
        Vector3 normal = tilt * Vector3.left;
        Quaternion screenRot = tilt * Quaternion.Euler(0f, 90f, 0f);
        Quad("EcranScanner", root.transform, head + normal * 0.0165f, new Vector2(0.22f, 0.13f), screenRot, screenMat);
        GameObject anchor = new GameObject("AncrageTexte");
        anchor.transform.SetParent(root.transform, false);
        anchor.transform.position = head + normal * 0.018f;
        anchor.transform.rotation = screenRot;
        GameObject slotGo = new GameObject("PoseTicket");
        slotGo.transform.SetParent(root.transform, false);
        slotGo.transform.position = p + new Vector3(-0.01f, 0.057f, 0f);
        slotGo.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.right);

        TicketScanner sc = root.AddComponent<TicketScanner>();
        sc.slotPoint = slotGo.transform;
        sc.laser = laser.GetComponent<Renderer>();
        sc.screenAnchor = anchor.transform;
    }

    // Enregistre le vrai modele 3D de chaque article (le meme qu'en rayon) pour l'avoir en main a l'identique
    static void SaveItemVisuals()
    {
        Prod[] src = new Prod[ItemCatalog.Items.Length];
        src[0] = pCans[0]; src[1] = pCans[1]; src[2] = pCans[2]; src[3] = pCans[3];
        src[4] = pBottles[2]; src[5] = pBottles[4]; src[6] = pBottles[6];
        src[ItemCatalog.Crousti] = pBags[0];
        src[ItemCatalog.MegaChips] = pBags[1];
        src[ItemCatalog.Snikerz] = pBars[0];
        src[ItemCatalog.Gommes] = pBoxes[9];
        src[ItemCatalog.SodaCan] = pCans[5];
        src[ItemCatalog.IceKafe] = pCans[12];
        src[ItemCatalog.Biere] = pCans[8];
        src[ItemCatalog.Cereales] = pBoxes[0];
        src[ItemCatalog.Lessive] = pBoxes[7];
        src[ItemCatalog.SodaBottle] = pBottles[0];

        string dir = GenDir + "/Articles";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(GenDir, "Articles");
        GameObject sys = GameObject.Find("Systemes");
        if (sys == null) sys = new GameObject("Systemes");
        ItemVisuals iv = sys.GetComponent<ItemVisuals>();
        if (iv == null) iv = sys.AddComponent<ItemVisuals>();
        iv.meshes = new Mesh[src.Length];
        iv.materials = new Material[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            if (src[i] == null) continue;
            string path = dir + "/Article_" + i + ".asset";
            AssetDatabase.DeleteAsset(path);
            Mesh copy = Object.Instantiate(src[i].mesh);
            copy.name = "Article_" + i;
            AssetDatabase.CreateAsset(copy, path);
            iv.meshes[i] = copy;
            iv.materials[i] = src[i].mat;
        }
        EditorUtility.SetDirty(iv);
    }

    // Quel article on recupere en prenant dans un rayon
    static int ItemForPool(Prod[] pool)
    {
        if (pool == null) return ItemCatalog.Snikerz;
        if (pool == energy) return ItemCatalog.Volt;
        if (pool == cansWarm) return ItemCatalog.SodaCan;
        if (pool == drinks) return ItemCatalog.SodaBottle;
        if (pool == snacks) return ItemCatalog.Crousti;
        if (pool == salee || pool == tubesMix) return ItemCatalog.MegaChips;
        if (pool == sucre) return ItemCatalog.Snikerz;
        if (pool == bonbons) return ItemCatalog.Gommes;
        if (pool == hyg || pool == maison) return ItemCatalog.Lessive;
        if (pool == dej || pool == condim) return ItemCatalog.Cereales;
        return ItemCatalog.SodaCan;
    }

    static int ItemForEndcap(string kind)
    {
        switch (kind)
        {
            case "chips": return ItemCatalog.Crousti;
            case "alcool":
            case "biere": return ItemCatalog.Biere;
            case "bonbons": return ItemCatalog.Gommes;
            case "tubes": return ItemCatalog.MegaChips;
            default: return ItemCatalog.SodaCan;
        }
    }

    // Zone ou l'on prend un article (trigger invisible devant le rayon)
    static ShelfPickup Pickup(Transform t, int item, Vector3 center, Vector3 size, bool paid, int brand, float reach)
    {
        GameObject go = new GameObject("Prendre_" + ItemCatalog.Items[item].name);
        go.transform.SetParent(t, false);
        go.transform.position = center;
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = size;
        ShelfPickup sp = go.AddComponent<ShelfPickup>();
        sp.item = item;
        sp.paidAtPickup = paid;
        sp.brand = brand;
        sp.reach = reach;
        return sp;
    }

    // Un ticket expose qu'on peut acheter (F). Taille adaptee au format du ticket.
    static GameObject TicketSlotQuad(Transform t, int design, Vector3 pos, Quaternion rot, float maxW, float maxH)
    {
        float w = TicketCatalog.Widths[design], h = TicketCatalog.Heights[design];
        float k = Mathf.Min(maxW / w, maxH / h);
        Material m = Mat("TicketDesign" + design, "ticket_" + design, null, Color.white, 0.5f, 0f, 0.3f);
        GameObject q = Quad("Ticket_" + TicketCatalog.Names[design], t, pos, new Vector2(w * k, h * k), rot, m);
        q.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.05f);
        TicketSlot slot = q.AddComponent<TicketSlot>();
        slot.design = design;
        slot.recto = Tex("ticket_" + design);
        return q;
    }

    static void PriceTag(Transform t, int price, Vector3 pos, Quaternion rot, Vector2 size)
    {
        Material m = Mat("EtiquettePrix_" + price, "price_tag_" + price, null, Color.white, 0.4f, 0f, 0.6f);
        Quad("Prix_" + price, t, pos, size, rot, m).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------- Mur des jeux : 7 colonnes par prix, tickets eclaires, contre la vitrine de gauche ----------
    static void BuildLottoWall()
    {
        Transform t = Group("MurDesJeux");
        Batch fx = new Batch();
        Material cab = Mat("MeubleJeux", null, null, new Color(0.06f, 0.06f, 0.08f), 0.6f, 0.2f);
        Material back = Emissive("FondJeux", new Color(1f, 0.97f, 0.9f), 1.1f);
        Material header = Mat("EnteteMurJeux", "lotto_wall_header", null, Color.white, 0.5f, 0f, 1.4f);
        Material front = Mat("FacadeComptoir", "counter_front", null, Color.white, 0.4f, 0f, 0.12f);

        float x0 = -5.55f, x1 = -1.35f, xc = (x0 + x1) / 2f, w = x1 - x0;
        float zB = WallThick / 2f + 0.02f;   // contre le muret / la vitre
        float zF = zB + 0.38f;
        int cols = TicketCatalog.PriceTiers.Length;
        float cw = w / cols;
        float yBase = 0.78f, yTop = 2.2f;

        // meuble bas + facade
        PlainBox("Socle", t, new Vector3(xc, yBase / 2f, (zB + zF) / 2f), new Vector3(w, yBase, zF - zB), cab, true);
        Quad("FacadeSocle", t, new Vector3(xc, yBase / 2f + 0.02f, zF + 0.002f), new Vector2(w - 0.1f, yBase - 0.14f), Quaternion.Euler(0f, 180f, 0f), front);
        fx.Cube(mChrome, new Vector3(xc, yBase + 0.01f, (zB + zF) / 2f), new Vector3(w, 0.02f, zF - zB));
        // caisson haut
        fx.Cube(cab, new Vector3(xc, (yBase + yTop) / 2f, zB + 0.02f), new Vector3(w, yTop - yBase, 0.04f));
        fx.Cube(back, new Vector3(xc, (yBase + 0.1f + yTop - 0.3f) / 2f + 0.05f, zB + 0.045f), new Vector3(w - 0.04f, yTop - yBase - 0.35f, 0.005f));
        fx.Cube(cab, new Vector3(x0 + 0.02f, (yBase + yTop) / 2f, (zB + zF) / 2f - 0.08f), new Vector3(0.04f, yTop - yBase, 0.24f));
        fx.Cube(cab, new Vector3(x1 - 0.02f, (yBase + yTop) / 2f, (zB + zF) / 2f - 0.08f), new Vector3(0.04f, yTop - yBase, 0.24f));
        fx.Cube(cab, new Vector3(xc, yTop + 0.18f, zB + 0.13f), new Vector3(w + 0.02f, 0.36f, 0.24f));
        Quad("EnteteMurJeux", t, new Vector3(xc, yTop + 0.18f, zB + 0.252f), new Vector2(w - 0.06f, 0.33f), Quaternion.Euler(0f, 180f, 0f), header);

        Quaternion face = Quaternion.Euler(0f, 180f, 0f);                    // tourne vers l'interieur du magasin (+Z)
        Quaternion tilted = face * Quaternion.Euler(10f, 0f, 0f);             // legerement incline vers le haut
        float[] rowY = { 1.0f, 1.4f, 1.8f };
        for (int c = 0; c < cols; c++)
        {
            float cx = x0 + cw * (c + 0.5f);
            int price = TicketCatalog.PriceTiers[c];
            // en-tete de prix geant
            Material ph = Mat("EntetePrix_" + price, "price_header_" + price, null, Color.white, 0.5f, 0f, 1.2f);
            Quad("EntetePrix", t, new Vector3(cx, yTop - 0.13f, zB + 0.07f), new Vector2(cw - 0.08f, (cw - 0.08f) * 0.5f), face, ph);
            if (c > 0) fx.Cube(mChrome, new Vector3(x0 + cw * c, (yBase + yTop) / 2f, zB + 0.1f), new Vector3(0.012f, yTop - yBase, 0.12f));

            for (int r = 0; r < 3; r++)
            {
                float y = rowY[r];
                // petite tablette avec rebord acrylique
                fx.Cube(cab, new Vector3(cx, y - 0.16f, zB + 0.12f), new Vector3(cw - 0.03f, 0.012f, 0.16f));
                fx.Cube(mAcrylic, new Vector3(cx, y - 0.14f, zB + 0.2f), new Vector3(cw - 0.03f, 0.035f, 0.004f));
                for (int k = 0; k < 2; k++)
                {
                    int design = TicketCatalog.DesignOf(c, r * 2 + k);
                    float tx = cx + (k == 0 ? -1f : 1f) * cw * 0.24f;
                    TicketSlotQuad(t, design, new Vector3(tx, y, zB + 0.11f), tilted, cw * 0.44f, 0.27f);
                    // pile de tickets derriere
                    for (int s = 1; s < 4; s++)
                        fx.Cube(mWhiteMetal, new Vector3(tx, y - s * 0.003f, zB + 0.11f - s * 0.006f), new Vector3(cw * 0.4f, 0.24f, 0.002f), tilted);
                    PriceTag(t, price, new Vector3(tx, y - 0.142f, zB + 0.205f), face, new Vector2(0.1f, 0.035f));
                }
            }
        }
        AddCollider(t, new Vector3(xc, 1.2f, (zB + zF) / 2f), new Vector3(w, 2.4f, zF - zB));
        fx.Flush(t, "Structure");
    }

    // ---------- Le vendeur ----------
    static Transform Point(Transform parent, string name, Vector3 pos, float yaw)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return g.transform;
    }

    // ATM, consigne et poubelles (leurs modeles se fabriquent au lancement du jeu)
    static void BuildServices()
    {
        Transform t = Group("Services");
        Service<AtmMachine>(t, "ATM_BroBank", new Vector3(-2.65f, 0f, 0.42f), 0f);
        Service<RecycleMachine>(t, "Consigne", new Vector3(2.2f, 0f, 0.42f), 0f);
        Service<TrashBin>(t, "Poubelle_Entree", new Vector3(1.4f, 0f, 0.45f), 0f);
        Service<TrashBin>(t, "Poubelle_Fond", new Vector3(2.3f, 0f, 8.6f), 0f);
    }

    static void Service<T>(Transform parent, string name, Vector3 pos, float yaw) where T : Component
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.AddComponent<T>();
    }

    static void BuildClerk()
    {
        Transform t = Group("Vendeur");
        Transform pts = new GameObject("Points").transform;
        pts.SetParent(t, false);
        Transform reg = Point(pts, "Caisse", new Vector3(4.0f, 0f, 3.4f), -90f);
        Transform[] exit = { Point(pts, "Sortie1", new Vector3(5.1f, 0f, 4.2f), 0f), Point(pts, "Sortie2", new Vector3(5.0f, 0f, 4.95f), 0f), Point(pts, "Sortie3", new Vector3(2.4f, 0f, 4.85f), 0f) };
        Transform[] restock = { Point(pts, "Reassort1", new Vector3(1.62f, 0f, 5.6f), -90f), Point(pts, "Reassort2", new Vector3(1.62f, 0f, 6.9f), -90f) };

        GameObject clerk = new GameObject("PNJ_Vendeur");
        clerk.transform.SetParent(t, false);
        clerk.transform.position = reg.position;
        clerk.transform.rotation = reg.rotation;
        CapsuleCollider cap = clerk.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 0.9f, 0f);
        cap.height = 1.8f;
        cap.radius = 0.25f;

        GameObject model = MixamoSetup.Instantiate("Vendeur", clerk.transform);
        Transform hand = null;
        if (model == null) hand = BuildMannequin(clerk.transform);

        ClerkAI ai = clerk.AddComponent<ClerkAI>();
        ai.registerPoint = reg;
        ai.exitPath = exit;
        ai.restockPoints = restock;
        ai.handAnchor = hand;
    }

    // Vendeur provisoire en attendant le personnage Mixamo
    static Transform BuildMannequin(Transform parent)
    {
        Material jean = Mat("Jean", null, null, new Color(0.12f, 0.16f, 0.3f), 0.2f, 0f);
        Material polo = Mat("PoloVendeur", null, null, new Color(0.75f, 0.08f, 0.1f), 0.25f, 0f);
        Material skin = Mat("Peau", null, null, new Color(0.78f, 0.58f, 0.45f), 0.35f, 0f);
        Material cap = Mat("Casquette", null, null, new Color(0.08f, 0.2f, 0.6f), 0.3f, 0f);
        Material shoe = Mat("Basket", null, null, new Color(0.95f, 0.95f, 0.95f), 0.3f, 0f);
        Transform m = new GameObject("Mannequin").transform;
        m.SetParent(parent, false);
        MannequinPart(m, PrimitiveType.Capsule, new Vector3(-0.1f, 0.42f, 0f), new Vector3(0.15f, 0.42f, 0.15f), jean, Vector3.zero);
        MannequinPart(m, PrimitiveType.Capsule, new Vector3(0.1f, 0.42f, 0f), new Vector3(0.15f, 0.42f, 0.15f), jean, Vector3.zero);
        MannequinPart(m, PrimitiveType.Cube, new Vector3(-0.1f, 0.04f, 0.04f), new Vector3(0.12f, 0.08f, 0.26f), shoe, Vector3.zero);
        MannequinPart(m, PrimitiveType.Cube, new Vector3(0.1f, 0.04f, 0.04f), new Vector3(0.12f, 0.08f, 0.26f), shoe, Vector3.zero);
        MannequinPart(m, PrimitiveType.Capsule, new Vector3(0f, 1.15f, 0f), new Vector3(0.42f, 0.36f, 0.26f), polo, Vector3.zero);
        MannequinPart(m, PrimitiveType.Capsule, new Vector3(-0.27f, 1.12f, 0.08f), new Vector3(0.11f, 0.3f, 0.11f), polo, new Vector3(-25f, 0f, 8f));
        MannequinPart(m, PrimitiveType.Capsule, new Vector3(0.27f, 1.12f, 0.08f), new Vector3(0.11f, 0.3f, 0.11f), polo, new Vector3(-25f, 0f, -8f));
        MannequinPart(m, PrimitiveType.Sphere, new Vector3(-0.3f, 0.88f, 0.22f), new Vector3(0.09f, 0.09f, 0.09f), skin, Vector3.zero);
        MannequinPart(m, PrimitiveType.Sphere, new Vector3(0.3f, 0.88f, 0.22f), new Vector3(0.09f, 0.09f, 0.09f), skin, Vector3.zero);
        MannequinPart(m, PrimitiveType.Cylinder, new Vector3(0f, 1.5f, 0f), new Vector3(0.1f, 0.05f, 0.1f), skin, Vector3.zero);
        MannequinPart(m, PrimitiveType.Sphere, new Vector3(0f, 1.66f, 0f), new Vector3(0.22f, 0.25f, 0.23f), skin, Vector3.zero);
        MannequinPart(m, PrimitiveType.Sphere, new Vector3(0f, 1.73f, 0f), new Vector3(0.235f, 0.14f, 0.245f), cap, Vector3.zero);
        MannequinPart(m, PrimitiveType.Cube, new Vector3(0f, 1.71f, 0.14f), new Vector3(0.2f, 0.02f, 0.13f), cap, new Vector3(-8f, 0f, 0f));
        GameObject hand = new GameObject("Main");
        hand.transform.SetParent(m, false);
        hand.transform.localPosition = new Vector3(0.3f, 0.95f, 0.3f);
        return hand.transform;
    }

    static void MannequinPart(Transform m, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3 euler)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(m, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.transform.localRotation = Quaternion.Euler(euler);
        g.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // ---------- Coin hot-dog / cafe (mur de droite) ----------
    // Borne a granite : modele 3D genere (Hi3D, allege a 80 000 triangles) + habillage BRO JUST GAMBLE en haute definition
    const string SlushModel = "Assets/Models/Generated/Borne_granite.glb";
    const string BrandDir = "Assets/Art/Brand/Borne/";

    static void BuildSlushKiosk()
    {
        PlaceSlushKiosk(Group("BorneGranite"), StoreLayout.SlushKiosk, StoreLayout.SlushKioskYaw);
    }

    static void PlaceSlushKiosk(Transform t, Vector3 floorPos, float yaw)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(SlushModel);
        if (asset == null) { Debug.LogWarning("Borne a granite introuvable : " + SlushModel); return; }

        GameObject go = PrefabUtility.InstantiatePrefab(asset) as GameObject;
        if (go == null) go = Object.Instantiate(asset);
        go.name = "Borne_BroJustGamble";
        go.transform.SetParent(t, false);
        go.transform.localScale = Vector3.one * 1.88f;                       // 0.98 unite -> 1,85 m de haut
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.position = Vector3.zero;

        // habillage colle sur les panneaux (coordonnees du modele, face avant = +z)
        Renderer body = go.GetComponentInChildren<Renderer>();
        if (body != null)
        {
            Transform m = body.transform;
            Decal(m, "Bandeau", BrandDir + "Borne_Bandeau.png", new Vector3(-0.032f, 0.4375f, 0.1775f), new Vector2(0.44f, 0.092f), 0.9f);
            Decal(m, "Ecran", BrandDir + "Borne_Ecran.png", new Vector3(-0.031f, 0.0566f, 0.1972f), new Vector2(0.37f, 0.1785f), 1.1f);
            Decal(m, "PanneauBas", BrandDir + "Borne_PanneauBas.png", new Vector3(-0.0295f, -0.350f, 0.1845f), new Vector2(0.4455f, 0.193f), 0.25f);
        }

        if (GetBounds(go, out Bounds b))
            go.transform.position = floorPos - new Vector3(b.center.x, b.min.y, b.center.z);
        AddBoundsCollider(go, t);
    }

    static void Decal(Transform model, string name, string tex, Vector3 modelPos, Vector2 size, float glow)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = name;
        q.transform.SetParent(model, false);
        q.transform.localPosition = new Vector3(-modelPos.x, modelPos.y, modelPos.z);   // glTF -> Unity : x inverse
        q.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);                   // visible depuis l'avant
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        Renderer r = q.GetComponent<Renderer>();
        r.sharedMaterial = Mat("Borne_" + name, null, null, Color.white, 0.75f, 0f, glow, tex);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void BuildHotDog()
    {
        Transform t = Group("CoinHotDog");
        Batch fx = new Batch();
        Material steel = Mat("Inox", null, null, new Color(0.75f, 0.76f, 0.78f), 0.75f, 0.85f);
        Material sausage = Mat("Saucisse", null, null, new Color(0.62f, 0.25f, 0.12f), 0.8f, 0f);
        Material cupMat = Mat("GobeletCarton", null, null, new Color(0.95f, 0.93f, 0.88f), 0.3f, 0f);
        Material red = Mat("RougeMachine", null, null, new Color(0.7f, 0.06f, 0.08f), 0.6f, 0.2f);
        Material buttons = Emissive("BoutonsCafe", new Color(0.3f, 0.8f, 1f), 2f);
        Material darkGlass = Mat("VitreFour", null, null, new Color(0.05f, 0.05f, 0.06f), 0.95f, 0f);
        Material white = Mat("PlastiqueBlanc", null, null, new Color(0.92f, 0.92f, 0.9f), 0.4f, 0f);
        Material sign = Mat("EnseigneHotDog", "sign_hotdog", null, Color.white, 0.4f, 0f, 0.6f);

        float z0 = 5.0f, z1 = 8.6f, zc = (z0 + z1) / 2f;
        float xc = StoreHalfWidth - 0.3f, top = 0.92f;
        PlainBox("Meuble", t, new Vector3(xc, top / 2f, zc), new Vector3(0.6f, top, z1 - z0), mDarkMetal, true);
        TiledBox("Plan", t, new Vector3(xc - 0.01f, top + 0.02f, zc), new Vector3(0.64f, 0.04f, z1 - z0 + 0.04f), mGranite, 0.8f);
        top += 0.04f;
        Quad("EnseigneHotDog", t, new Vector3(StoreHalfWidth - 0.012f, 1.85f, 6.0f), new Vector2(1.3f, 0.49f), Quaternion.Euler(0f, 90f, 0f), sign);
        Material lotto = Mat("AfficheLoto", "poster_lotto", null, Color.white, 0.3f, 0f, 0.25f);
        Quad("AfficheLoto", t, new Vector3(StoreHalfWidth - 0.012f, 1.75f, 7.75f), new Vector2(0.75f, 0.75f), Quaternion.Euler(0f, 90f, 0f), lotto);

        // grill a rouleaux
        float gz = 5.55f;
        fx.Cube(steel, new Vector3(xc, top + 0.05f, gz), new Vector3(0.48f, 0.1f, 0.42f));
        for (int i = 0; i < 9; i++)
        {
            float z = gz - 0.18f + i * 0.045f;
            fx.Add(mRoller, mChrome, new Vector3(xc + 0.21f, top + 0.11f, z), Quaternion.Euler(0f, 0f, 90f), Vector3.one);
            if (i % 2 == 1 || i == 4)
                fx.Add(mSausage, sausage, new Vector3(xc + 0.08f + (Rnd() - 0.5f) * 0.05f, top + 0.123f, z), Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(0f, Rnd() * 360f, 0f), Vector3.one);
        }
        GameObject guard = Quad("ProtectionVitre", t, new Vector3(xc - 0.22f, top + 0.3f, gz), new Vector2(0.44f, 0.3f), Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-20f, 0f, 0f), mAcrylic);
        guard.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        fx.Cube(steel, new Vector3(xc + 0.2f, top + 0.3f, gz), new Vector3(0.02f, 0.4f, 0.42f));

        // machine a cafe + gobelets
        float cz = 6.55f;
        fx.Cube(red, new Vector3(xc + 0.05f, top + 0.32f, cz), new Vector3(0.38f, 0.64f, 0.42f));
        fx.Cube(mBlack, new Vector3(xc - 0.145f, top + 0.42f, cz), new Vector3(0.01f, 0.18f, 0.32f));
        fx.Cube(buttons, new Vector3(xc - 0.152f, top + 0.42f, cz), new Vector3(0.004f, 0.12f, 0.26f));
        fx.Cube(mBlack, new Vector3(xc - 0.1f, top + 0.12f, cz), new Vector3(0.12f, 0.02f, 0.2f));
        for (int s = 0; s < 3; s++)
            for (int k = 0; k < 9; k++)
                fx.Add(mCoffeeCup, cupMat, new Vector3(xc - 0.05f, top + k * 0.018f, 7.0f + s * 0.11f), Quaternion.identity, Vector3.one);
        // sauces
        for (int i = 0; i < 3; i++)
        {
            Prod p = pHyg[5 + i];
            fx.Add(p.mesh, p.mat, new Vector3(xc - 0.12f, top, 7.45f + i * 0.09f), Quaternion.LookRotation(Vector3.left), Vector3.one);
        }
        fx.Cube(steel, new Vector3(xc + 0.05f, top + 0.08f, 7.85f), new Vector3(0.16f, 0.16f, 0.12f));
        // micro-ondes
        fx.Cube(white, new Vector3(xc + 0.05f, top + 0.15f, 8.3f), new Vector3(0.38f, 0.3f, 0.48f));
        fx.Cube(darkGlass, new Vector3(xc - 0.142f, top + 0.15f, 8.27f), new Vector3(0.005f, 0.2f, 0.3f));
        fx.Cube(mBlack, new Vector3(xc - 0.142f, top + 0.15f, 8.48f), new Vector3(0.005f, 0.24f, 0.08f));

        fx.Flush(t, "Structure");
    }

    // ---------- Congelateur coffre a glaces ----------
    static void BuildFreezer(Vector3 p)
    {
        Transform t = Group("Congelateur");
        Batch fx = new Batch();
        Batch pr = new Batch();
        Material white = Mat("CongelateurBlanc", null, null, new Color(0.93f, 0.94f, 0.95f), 0.6f, 0.1f);
        Material inner = Mat("CongelateurInterieur", null, null, new Color(0.8f, 0.85f, 0.9f), 0.5f, 0f);
        Material sign = Mat("Enseigne_sign_cooler_lait", "sign_cooler_lait", null, Color.white, 0.5f, 0f, 1.6f);
        float w = 1.4f, d = 0.7f, h = 0.84f;
        PlainBox("Corps", t, new Vector3(p.x, 0.38f, p.z), new Vector3(w, 0.76f, d), white, true);
        fx.Cube(white, new Vector3(p.x, h - 0.02f, p.z - d / 2f + 0.03f), new Vector3(w, 0.12f, 0.06f));
        fx.Cube(white, new Vector3(p.x, h - 0.02f, p.z + d / 2f - 0.03f), new Vector3(w, 0.12f, 0.06f));
        fx.Cube(white, new Vector3(p.x - w / 2f + 0.03f, h - 0.02f, p.z), new Vector3(0.06f, 0.12f, d));
        fx.Cube(white, new Vector3(p.x + w / 2f - 0.03f, h - 0.02f, p.z), new Vector3(0.06f, 0.12f, d));
        fx.Cube(inner, new Vector3(p.x, 0.765f, p.z), new Vector3(w - 0.1f, 0.01f, d - 0.1f));
        for (int i = 0; i < 11; i++)
            for (int j = 0; j < 5; j++)
            {
                Prod c = pCups[(i * 3 + j) % 8];
                pr.Add(c.mesh, c.mat, new Vector3(p.x - w / 2f + 0.12f + i * 0.115f, 0.77f + (Rnd() * 0.02f), p.z - d / 2f + 0.11f + j * 0.12f), Quaternion.Euler((Rnd() - 0.5f) * 10f, Rnd() * 360f, 0f));
            }
        GameObject g1 = Quad("Couvercle1", t, new Vector3(p.x - w / 4f, h + 0.045f, p.z), new Vector2(w / 2f, d - 0.04f), Quaternion.Euler(90f, 0f, 0f), mAcrylic);
        GameObject g2 = Quad("Couvercle2", t, new Vector3(p.x + w / 4f, h + 0.05f, p.z), new Vector2(w / 2f, d - 0.04f), Quaternion.Euler(90f, 0f, 0f), mAcrylic);
        g1.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        g2.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Quad("Enseigne", t, new Vector3(p.x, 0.5f, p.z - d / 2f - 0.003f), new Vector2(1.2f, 0.24f), Quaternion.identity, sign);
        Pickup(t, 7, new Vector3(p.x, h + 0.08f, p.z), new Vector3(w, 0.16f, d), false, -1, 2.4f);
        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    // ---------- Grille a chips ----------
    static void BuildChipRack(Vector3 p, Vector3 outward)
    {
        Transform t = Group("GrilleChips");
        Batch fx = new Batch();
        Batch pr = new Batch();
        float w = 0.95f, d = 0.45f, h = 1.55f;
        Quaternion face = Quaternion.LookRotation(outward);
        Vector3 right = face * Vector3.right;
        foreach (float sx in new[] { -1f, 1f })
        {
            fx.Cube(mChrome, p + right * sx * w / 2f + outward * d / 2f + Vector3.up * h / 2f, new Vector3(0.02f, h, 0.02f));
            fx.Cube(mChrome, p + right * sx * w / 2f - outward * d / 2f + Vector3.up * (h / 2f + 0.1f), new Vector3(0.02f, h + 0.2f, 0.02f));
        }
        Material header = Mat("Promo_promo_chips", "promo_chips", null, Color.white, 0.3f, 0f, 0.15f);
        Quad("EnteteGrille", t, p - outward * d / 2f + Vector3.up * (h + 0.32f), new Vector2(0.45f, 0.45f), Quaternion.LookRotation(-outward), header);
        Prod[] bags = Mix(pBags, pBags2);
        for (int l = 0; l < 4; l++)
        {
            float y = 0.15f + l * 0.36f;
            fx.Cube(mChrome, p + Vector3.up * y, new Vector3(w, 0.008f, d), face * Quaternion.Euler(14f, 0f, 0f));
            fx.Cube(mChrome, p + Vector3.up * (y + 0.05f) + outward * (d / 2f + 0.02f), new Vector3(w, 0.008f, 0.008f), face);
            for (int c = 0; c < 5; c++)
            {
                Prod b = bags[(l * 5 + c * 3) % bags.Length];
                for (int k = 0; k < 3; k++)
                {
                    float depth = 0.06f + k * 0.12f;
                    float yy = y - 0.05f + depth * Mathf.Tan(14f * Mathf.Deg2Rad);
                    Vector3 pos = p + right * (-w / 2f + 0.1f + c * 0.19f) + outward * (d / 2f - depth) + Vector3.up * yy;
                    pr.Add(b.mesh, b.mat, pos, face * Quaternion.Euler(-20f, (Rnd() - 0.5f) * 10f, 0f));
                }
            }
        }
        AddCollider(t, p + Vector3.up * 0.8f, new Vector3(Mathf.Abs(outward.x) > 0.5f ? d : w, 1.6f, Mathf.Abs(outward.x) > 0.5f ? w : d));
        Pickup(t, ItemCatalog.Crousti, p + Vector3.up * 0.8f, new Vector3(Mathf.Abs(outward.x) > 0.5f ? d + 0.08f : w + 0.08f, 1.68f, Mathf.Abs(outward.x) > 0.5f ? w + 0.08f : d + 0.08f), false, -1, 2.4f);
        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    // ---------- Palette de packs de biere ----------
    static void BuildBeerStack(Vector3 p)
    {
        Transform t = Group("PalettePacks");
        Batch fx = new Batch();
        Batch pr = new Batch();
        Material wood = Mat("BoisPalette", null, null, new Color(0.55f, 0.42f, 0.28f), 0.2f, 0f);
        for (int i = 0; i < 5; i++)
            fx.Cube(wood, new Vector3(p.x - 0.48f + i * 0.24f, 0.115f, p.z), new Vector3(0.1f, 0.02f, 1.0f));
        for (int i = 0; i < 3; i++)
            fx.Cube(wood, new Vector3(p.x, 0.055f, p.z - 0.45f + i * 0.45f), new Vector3(1.2f, 0.1f, 0.1f));
        for (int layer = 0; layer < 5; layer++)
            for (int cx = 0; cx < 2; cx++)
                for (int cz = 0; cz < 3; cz++)
                {
                    if (layer == 4 && cz == 0 && cx == 1) continue;
                    Prod c = pCases[(layer + cx + cz) % 4];
                    Vector3 pos = new Vector3(p.x - 0.21f + cx * 0.42f, 0.125f + layer * 0.142f, p.z - 0.33f + cz * 0.28f);
                    pr.Add(c.mesh, c.mat, pos, Quaternion.LookRotation(Vector3.back) * Quaternion.Euler(0f, (Rnd() - 0.5f) * 5f, 0f));
                }
        Material promo = Mat("Promo_promo_biere", "promo_biere", null, Color.white, 0.3f, 0f, 0.15f);
        float topY = 0.125f + 5 * 0.142f;
        fx.Cube(mBlack, new Vector3(p.x, topY + 0.2f, p.z), new Vector3(0.015f, 0.4f, 0.015f));
        Quad("PromoPack", t, new Vector3(p.x, topY + 0.5f, p.z - 0.01f), new Vector2(0.4f, 0.4f), Quaternion.identity, promo);
        Quad("PromoPackDos", t, new Vector3(p.x, topY + 0.5f, p.z + 0.01f), new Vector2(0.4f, 0.4f), Quaternion.Euler(0f, 180f, 0f), promo);
        AddCollider(t, new Vector3(p.x, 0.45f, p.z), new Vector3(1.2f, 0.9f, 1.0f));
        Pickup(t, ItemCatalog.Biere, new Vector3(p.x, 0.47f, p.z), new Vector3(1.28f, 0.98f, 1.08f), false, -1, 2.4f);
        fx.Flush(t, "Structure");
        pr.Flush(t, "Produits");
    }

    // ---------- Affiches, banderoles, allees, carotte ----------
    static void BuildSignage()
    {
        Transform t = Group("Signaletique");
        Batch fx = new Batch();
        float by = 2.66f;

        string[] left = { "banner_promo", "banner_rush", "banner_hotdog" };
        for (int i = 0; i < left.Length; i++)
        {
            Material m = Mat("Banniere_" + left[i], left[i], null, Color.white, 0.3f, 0f, 0.2f);
            Quad("Banniere", t, new Vector3(-StoreHalfWidth + 0.405f, by, 2.6f + i * 2.6f), new Vector2(1.3f, 0.3f), Quaternion.Euler(0f, -90f, 0f), m);
        }
        string[] back = { "banner_biere", "banner_gagne", "banner_cash" };
        for (int i = 0; i < back.Length; i++)
        {
            Material m = Mat("Banniere_" + back[i], back[i], null, Color.white, 0.3f, 0f, 0.2f);
            Quad("Banniere", t, new Vector3(-4.2f + i * 3.2f, by, StoreDepth - 0.405f), new Vector2(1.3f, 0.3f), Quaternion.identity, m);
        }

        string[] aisles = { "sign_aisle1", "sign_aisle2" };
        float[] ax = { -4.85f, -2.47f };
        for (int i = 0; i < 2; i++)
        {
            Material m = Mat("Allee_" + aisles[i], aisles[i], null, Color.white, 0.4f, 0f, 0.3f);
            Vector3 c = new Vector3(ax[i], 2.28f, 3.5f);
            Quad("Allee", t, c + new Vector3(0f, 0f, -0.012f), new Vector2(1.1f, 0.275f), Quaternion.identity, m);
            Quad("AlleeDos", t, c + new Vector3(0f, 0f, 0.012f), new Vector2(1.1f, 0.275f), Quaternion.Euler(0f, 180f, 0f), m);
            fx.Cube(mBlack, c, new Vector3(1.12f, 0.29f, 0.02f));
            float cable = CeilingHeight - (c.y + 0.145f);
            fx.Cube(mBlack, new Vector3(c.x - 0.45f, c.y + 0.145f + cable / 2f, c.z), new Vector3(0.008f, cable, 0.008f));
            fx.Cube(mBlack, new Vector3(c.x + 0.45f, c.y + 0.145f + cable / 2f, c.z), new Vector3(0.008f, cable, 0.008f));
        }

        string[] hangs = { "banner_gagne", "banner_rush" };
        Vector3[] hp = { new Vector3(0.2f, 2.4f, 1.9f), new Vector3(2.4f, 2.4f, 6.4f) };
        for (int i = 0; i < 2; i++)
        {
            Material m = Mat("Banniere_" + hangs[i], hangs[i], null, Color.white, 0.3f, 0f, 0.2f);
            Vector3 c = hp[i];
            Quad("BanniereSusp", t, c + new Vector3(0f, 0f, -0.006f), new Vector2(1.2f, 0.3f), Quaternion.identity, m);
            Quad("BanniereSuspDos", t, c + new Vector3(0f, 0f, 0.006f), new Vector2(1.2f, 0.3f), Quaternion.Euler(0f, 180f, 0f), m);
            float cable = CeilingHeight - (c.y + 0.15f);
            fx.Cube(mBlack, new Vector3(c.x - 0.5f, c.y + 0.15f + cable / 2f, c.z), new Vector3(0.006f, cable, 0.006f));
            fx.Cube(mBlack, new Vector3(c.x + 0.5f, c.y + 0.15f + cable / 2f, c.z), new Vector3(0.006f, cable, 0.006f));
        }

        Material jackpot = Mat("AfficheJackpot", "poster_jackpot", null, Color.white, 0.3f, 0f, 0.25f);
        Material meal = Mat("AfficheMenu", "poster_meal", null, Color.white, 0.3f, 0f, 0.2f);
        Material winners = Mat("AfficheGagnants", "poster_winners", null, Color.white, 0.3f, 0f, 0.2f);
        Material paperBack = Mat("DosAffiche", null, null, new Color(0.9f, 0.9f, 0.88f), 0.2f, 0f);
        Quad("AfficheJackpot", t, new Vector3(-StoreHalfWidth + 0.012f, 1.6f, 0.95f), new Vector2(0.6f, 0.6f), Quaternion.Euler(0f, -90f, 0f), jackpot);
        foreach (var pw in new[] { (winners, 4.25f) })
        {
            Quad("AfficheVitre", t, new Vector3(pw.Item2, 1.85f, -0.013f), new Vector2(0.7f, 0.7f), Quaternion.identity, pw.Item1);
            Quad("DosAfficheVitre", t, new Vector3(pw.Item2, 1.85f, 0.013f), new Vector2(0.7f, 0.7f), Quaternion.Euler(0f, 180f, 0f), paperBack);
        }

        Material carotte = Mat("Carotte", "sign_carotte", null, Color.white, 0.5f, 0f, 1.6f);
        Vector3 cp = new Vector3(5.2f, 3.05f, -WallThick / 2f - 0.42f);
        fx.Cube(mBlack, new Vector3(cp.x, cp.y + 0.33f, cp.z + 0.2f), new Vector3(0.03f, 0.03f, 0.5f));
        fx.Cube(mBlack, cp, new Vector3(0.04f, 0.62f, 0.32f));
        Quad("CarotteG", t, cp + new Vector3(-0.022f, 0f, 0f), new Vector2(0.3f, 0.6f), Quaternion.Euler(0f, 90f, 0f), carotte);
        Quad("CarotteD", t, cp + new Vector3(0.022f, 0f, 0f), new Vector2(0.3f, 0.6f), Quaternion.Euler(0f, -90f, 0f), carotte);

        fx.Flush(t, "Structure");
    }
}
