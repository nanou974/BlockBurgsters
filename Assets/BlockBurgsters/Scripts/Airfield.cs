using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// L'aérodrome de Blockburg, à l'est de la ville : une piste de ~250 m, un hangar, une tour de contrôle
    /// et une hélisurface. Une route le relie au quartier. L'avion et l'hélicoptère y attendent le joueur.
    /// </summary>
    public static class Airfield
    {
        /// <summary>Zone à aplanir (à donner à CityTerrain avant de construire la ville).</summary>
        public static Rect FlatZone(float total) => Rect.MinMaxRect(total + 20f, -60f, total + 80f, total + 60f);

        public static void Build(Transform parent, float total, float road, float pitch)
        {
            var root = new GameObject("Aerodrome").transform;
            root.SetParent(parent, false);
            float rx = total + 36f;              // axe de la piste
            float z0 = -50f, z1 = total + 50f;
            float za = CityGrid.Z[Mathf.Min(1, CityGrid.N)];   // axe de la route d'accès (prolonge la 2e rue est-ouest)
            float H(float x, float z) => CityTerrain.Height(x, z);

            var asphalt = VoxelKit.Solid(VoxelKit.Hex("#3C4048"), 0.3f);
            var concrete = VoxelKit.Solid(VoxelKit.Hex("#A9ADB5"), 0.2f);
            CityTerrain.Sheet("Piste", root, rx - 8f, z0, rx + 8f, z1, 4f, 0.05f, asphalt, true);
            CityTerrain.Sheet("RouteAerodrome", root, total - 2f, za - road / 2f, rx - 7.9f, za + road / 2f, 2f, 0.04f,
                              VoxelKit.Solid(VoxelKit.Hex("#4A4E57"), 0.3f), true);
            CityTerrain.Sheet("Parking", root, rx + 7.9f, za - 24f, rx + 38f, za + 24f, 4f, 0.05f, concrete, true);

            // Marquages de piste : axe en pointillés, seuils rayés, numéros, balises lumineuses
            var white = VoxelKit.Solid(VoxelKit.Hex("#F3F0E8"));
            for (float z = z0 + 18f; z < z1 - 18f; z += 14f)
                Flat(root, "Axe", new Vector3(rx, H(rx, z) + 0.08f, z), new Vector3(0.45f, 0.02f, 6f), white);
            foreach (float zt in new[] { z0 + 6f, z1 - 6f })
                for (int i = -3; i <= 3; i++)
                {
                    if (i == 0) continue;
                    float x = rx + i * 1.8f;
                    Flat(root, "Seuil", new Vector3(x, H(x, zt) + 0.08f, zt), new Vector3(0.9f, 0.02f, 8f), white);
                }
            var lamp = VoxelKit.Glow(VoxelKit.Hex("#FFE14F"), 2.5f);
            for (float z = z0 + 2f; z <= z1 - 2f; z += 20f)
                foreach (float x in new[] { rx - 8.3f, rx + 8.3f })
                    VoxelKit.Cube("Balise", root, new Vector3(x, H(x, z) + 0.2f, z), new Vector3(0.25f, 0.3f, 0.25f), lamp, false);

            // Hangar ouvert vers la piste
            float hx = rx + 30f, hz = za + 12f, hy = H(hx, hz);
            Color wall = VoxelKit.Hex("#8FA3B8"), roof = VoxelKit.Hex("#5E6E80");
            VoxelKit.Cube("Hangar", root, new Vector3(hx + 7.5f, hy + 4f, hz), new Vector3(0.6f, 8f, 18f), wall);
            VoxelKit.Cube("Hangar", root, new Vector3(hx, hy + 4f, hz - 9f), new Vector3(15f, 8f, 0.6f), wall);
            VoxelKit.Cube("Hangar", root, new Vector3(hx, hy + 4f, hz + 9f), new Vector3(15f, 8f, 0.6f), wall);
            VoxelKit.Cube("Toit", root, new Vector3(hx, hy + 8.3f, hz), new Vector3(15.6f, 0.6f, 18.6f), roof);
            VoxelKit.Cube("Linteau", root, new Vector3(hx - 7.5f, hy + 7.4f, hz), new Vector3(0.6f, 1.2f, 18f), wall);
            VoxelKit.Cube("Enseigne", root, new Vector3(hx - 7.9f, hy + 7.4f, hz), new Vector3(0.1f, 0.9f, 14f), VoxelKit.Hex("#14161C"), false);
            Label(root, new Vector3(hx - 7.98f, hy + 7.4f, hz), "AÉRODROME DE BLOCKBURG", VoxelKit.Hex("#22E8FF"), 0.09f);

            // Tour de contrôle
            float tx = rx + 34f, tz = za - 18f, ty = H(tx, tz);
            VoxelKit.Cube("Tour", root, new Vector3(tx, ty + 5f, tz), new Vector3(3f, 10f, 3f), VoxelKit.Hex("#E8E9EE"));
            var cabin = VoxelKit.Cube("Vigie", root, new Vector3(tx, ty + 11f, tz), new Vector3(4.4f, 2.2f, 4.4f),
                                      VoxelKit.Glass(VoxelKit.Hex("#2E8FA3"), 0.55f), true);
            cabin.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            VoxelKit.Cube("ToitTour", root, new Vector3(tx, ty + 12.3f, tz), new Vector3(4.8f, 0.4f, 4.8f), VoxelKit.Hex("#5E6E80"));
            VoxelKit.Cube("Antenne", root, new Vector3(tx, ty + 14f, tz), new Vector3(0.15f, 3f, 0.15f), VoxelKit.Hex("#9AA0A8"), false);
            VoxelKit.Cube("FeuTour", root, new Vector3(tx, ty + 15.6f, tz), Vector3.one * 0.35f, VoxelKit.Glow(VoxelKit.Hex("#FF3B6B"), 4f), false);

            // Manche à air
            float wx = rx + 12f, wz = z0 + 30f, wy = H(wx, wz);
            VoxelKit.Cube("Mat", root, new Vector3(wx, wy + 2.5f, wz), new Vector3(0.12f, 5f, 0.12f), VoxelKit.Hex("#C8CCD2"), false);
            for (int i = 0; i < 4; i++)
                VoxelKit.Cube("Manche", root, new Vector3(wx + 0.4f + i * 0.45f, wy + 4.8f - i * 0.08f, wz),
                              new Vector3(0.45f, 0.4f - i * 0.06f, 0.4f - i * 0.06f), VoxelKit.Hex(i % 2 == 0 ? "#FF7A1A" : "#F3F0E8"), false);

            // Hélisurface : carré clair, cercle jaune et grand H
            float px = rx + 20f, pz = za - 12f, py = H(px, pz) + 0.1f;
            Flat(root, "Helisurface", new Vector3(px, py, pz), new Vector3(12f, 0.04f, 12f), VoxelKit.Solid(VoxelKit.Hex("#6B707A")));
            var yellow = VoxelKit.Solid(VoxelKit.Hex("#FFD23F"));
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                var seg = Flat(root, "Cercle", new Vector3(px + Mathf.Cos(a) * 4.8f, py + 0.03f, pz + Mathf.Sin(a) * 4.8f), new Vector3(0.4f, 0.02f, 1.3f), yellow);
                seg.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            Flat(root, "H", new Vector3(px - 1.2f, py + 0.03f, pz), new Vector3(0.6f, 0.02f, 3.6f), white);
            Flat(root, "H", new Vector3(px + 1.2f, py + 0.03f, pz), new Vector3(0.6f, 0.02f, 3.6f), white);
            Flat(root, "H", new Vector3(px, py + 0.03f, pz), new Vector3(1.8f, 0.02f, 0.6f), white);

            // Les appareils (ils reviennent s'ils sont détruits)
            Vector3 planeSpot = new Vector3(rx, 0f, z0 + 16f);
            VehicleSpawnPoint.Create(root, () => CarFactory.CreatePlane(CityTerrain.OnGround(planeSpot, 0.6f), 0f), planeSpot);
            Vector3 heliSpot = new Vector3(px, 0f, pz);
            VehicleSpawnPoint.Create(root, () => CarFactory.CreateHeli(CityTerrain.OnGround(heliSpot, 0.65f), -90f), heliSpot);
            // Un deuxième avion garé devant le hangar
            Vector3 plane2 = new Vector3(hx - 2f, 0f, hz);
            VehicleSpawnPoint.Create(root, () => CarFactory.CreatePlane(CityTerrain.OnGround(plane2, 0.6f), -90f), plane2);

            CarController.WorldCenter = new Vector3(total / 2f, 0f, total / 2f);
            CarController.WorldRadius = 420f;
        }

        static GameObject Flat(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var g = VoxelKit.Cube(name, parent, pos, size, mat, false);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        static Font font;

        static void Label(Transform parent, Vector3 pos, string text, Color color, float size)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Texte");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.text = text; tm.fontSize = 64; tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold; tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }

    /// <summary>
    /// Emplacement d'un véhicule qui réapparaît : quand il est détruit (ou a disparu), un neuf revient
    /// à sa place dès que le joueur est assez loin.
    /// </summary>
    public class VehicleSpawnPoint : MonoBehaviour
    {
        System.Func<CarController> make;
        CarController current;
        Vector3 spot;
        float goneSince = -1f;
        Transform player;

        public static void Create(Transform parent, System.Func<CarController> make, Vector3 spot)
        {
            var go = new GameObject("Emplacement");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<VehicleSpawnPoint>();
            s.make = make;
            s.spot = spot;
            s.current = make();
        }

        void Update()
        {
            bool gone = current == null || current.Wrecked;
            if (!gone) { goneSince = -1f; return; }
            if (goneSince < 0f) goneSince = Time.time;
            if (player == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) player = pc.transform;
            }
            Vector3 d = player != null ? player.position - spot : Vector3.one * 999f;
            d.y = 0f;
            if (Time.time - goneSince > 20f && d.magnitude > 60f)
            {
                if (current != null) Destroy(current.gameObject);
                current = make();
                goneSince = -1f;
            }
        }
    }
}
