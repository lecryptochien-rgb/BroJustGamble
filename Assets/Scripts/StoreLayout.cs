using UnityEngine;

// Le plan du magasin, a UN seul endroit. Si on change la disposition du Bro Market, on ne touche qu'ici.
// Rectangles au sol : x0, x1, z0, z1 (en metres). Le magasin va de x -6 a 6 et de z 0 (porte) a 10 (fond).
public static class StoreLayout
{
    public static readonly Vector4 BehindCounter = new Vector4(3.75f, 5.4f, 0.7f, 4.7f);   // cote vendeur
    public static readonly Vector4 DoorZone = new Vector4(-1.2f, 1.2f, -0.6f, 0.35f);       // sortie (anti-vol)
    public static readonly Vector3 DoorPushBack = new Vector3(0f, 0f, 1.1f);
    public static readonly Vector3 OutsideRespawn = new Vector3(0f, 0.05f, -2.2f);
    public static readonly Vector3 CounterFront = new Vector3(2.4f, 0f, 3.4f);              // devant la caisse, cote client
    public static readonly Vector3 ClerkWaypoint = new Vector3(1.9f, 0f, 2.6f);             // passage pour aller a l'avant

    // zones libres ou le vendeur peut aller ramasser un dechet
    public static readonly Vector4[] ClerkReachable =
    {
        new Vector4(-2.5f, 2.8f, 0.6f, 2.5f),
        new Vector4(-0.4f, 2.8f, 2.5f, 4.6f),
    };

    // zones de sol libres (dechets du boulot, pieces perdues)
    public static readonly Vector4[] FloorAreas =
    {
        new Vector4(-2.5f, 2.6f, 0.6f, 2.4f),
        new Vector4(-5.2f, -4.4f, 2.8f, 8.3f),
        new Vector4(-2.8f, -2.2f, 2.8f, 8.3f),
        new Vector4(-0.6f, 0.1f, 2.8f, 8.3f),
        new Vector4(1.6f, 2.6f, 2.8f, 4.2f),
        new Vector4(-4.5f, 2.5f, 8.1f, 8.8f),
    };
    public static readonly Vector4 Parking = new Vector4(-5f, 5f, -6f, -1.2f);
    // borne a granite (modele 3D), dans le coin du fond a droite, face au magasin
    public static readonly Vector3 SlushKiosk = new Vector3(5.5f, 0f, 9.15f);
    public const float SlushKioskYaw = -90f;

    public static readonly Vector3 CartonSpawn = new Vector3(4.7f, 0.3f, 9.3f);             // livraison, au fond
    public static readonly Vector3 DeliveryZone = new Vector3(-4.8f, 0f, 5.0f);             // rayon a remplir

    public static bool In(Vector4 r, Vector3 p) { return p.x > r.x && p.x < r.y && p.z > r.z && p.z < r.w; }

    public static bool InAny(Vector4[] rs, Vector3 p)
    {
        foreach (Vector4 r in rs) if (In(r, p)) return true;
        return false;
    }

    public static Vector3 RandomIn(Vector4 r, float y)
    {
        return new Vector3(Random.Range(r.x, r.y), y, Random.Range(r.z, r.w));
    }
}
