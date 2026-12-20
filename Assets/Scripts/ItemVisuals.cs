using UnityEngine;

// Les vrais modeles 3D des articles (les memes que sur les rayons), remplis par le constructeur du magasin.
public class ItemVisuals : MonoBehaviour
{
    public static ItemVisuals Instance { get; private set; }
    public Mesh[] meshes;
    public Material[] materials;

    void Awake() { Instance = this; }

    public bool Has(int item) => meshes != null && item >= 0 && item < meshes.Length && meshes[item] != null && materials[item] != null;

    // Cree l'article centre sur son origine, face avant vers -Z (vers la camera quand on le tient)
    public GameObject Build(int item)
    {
        GameObject root = new GameObject("Article_" + ItemCatalog.Items[item].name);
        GameObject g = new GameObject("Modele");
        g.transform.SetParent(root.transform, false);
        g.AddComponent<MeshFilter>().sharedMesh = meshes[item];
        MeshRenderer r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = materials[item];
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        g.transform.localPosition = g.transform.localRotation * -meshes[item].bounds.center;
        return root;
    }
}
