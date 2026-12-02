using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// L'aéroport international de Blockburg, sur sa grande île plate au nord-est (reliée par le pont de l'A1
    /// et par le Pont du Port) : une piste de 460 m, un tarmac, l'aérogare, une tour de contrôle, un hangar
    /// et une hélisurface. L'avion et l'hélicoptère y attendent le joueur.
    /// </summary>
    public static class Airfield
    {
        /// <summary>Le centre des installations.</summary>
        public static Vector2 B => Island.AirC + new Vector2(0f, 12f);
        public static Rect Runway => Rect.MinMaxRect(B.x - 230f, B.y + 31f, B.x + 230f, B.y + 49f);
        public static Rect Apron => Rect.MinMaxRect(B.x - 150f, B.y - 35f, B.x + 30f, B.y + 22f);
        public static Rect Taxiway => Rect.MinMaxRect(B.x - 112f, B.y + 20f, B.x - 92f, B.y + 33f);
        public static Rect Terminal => Rect.MinMaxRect(B.x - 125f, B.y - 72f, B.x - 15f, B.y - 44f);
        public static Rect Forecourt => Rect.MinMaxRect(B.x - 125f, B.y - 90f, B.x - 15f, B.y - 72f);
        public static Rect Hangar => Rect.MinMaxRect(B.x + 45f, B.y - 28f, B.x + 75f, B.y - 3f);
        /// <summary>Sur le tarmac, près des avions (missions, carte).</summary>
        public static Vector3 Spot => new Vector3(B.x - 60f, 0f, B.y - 10f);

        public static void Build(Transform parent)
        {
            var root = new GameObject("Aeroport").transform;
            root.SetParent(parent, false);
            float H(float x, float z) => CityTerrain.Height(x, z);
            var asphalt = VoxelKit.Solid(VoxelKit.Hex("#3C4048"), 0.3f);
            var concrete = VoxelKit.Solid(VoxelKit.Hex("#A9ADB5"), 0.2f);
            void Sheet(string name, Rect r, Material m, float lift) => CityTerrain.Sheet(name, root, r.xMin, r.yMin, r.xMax, r.yMax, 4f, lift, m, true);
            Rect rw = Runway, ap = Apron;
            Sheet("Piste", rw, asphalt, 0.06f);
            Sheet("Tarmac", ap, concrete, 0.05f);
            Sheet("Taxiway", Taxiway, asphalt, 0.055f);
            Sheet("Parvis", Forecourt, concrete, 0.05f);

            // Marquages de piste : axe en pointillés, seuils rayés, balises lumineuses
            var white = VoxelKit.Solid(VoxelKit.Hex("#F3F0E8"));
            float rz = rw.center.y;
            for (float x = rw.xMin + 24f; x < rw.xMax - 24f; x += 16f)
                Flat(root, "Axe", new Vector3(x, H(x, rz) + 0.1f, rz), new Vector3(7f, 0.02f, 0.5f), white);
            foreach (float xt in new[] { rw.xMin + 7f, rw.xMax - 7f })
                for (int i = -3; i <= 3; i++)
                {
                    if (i == 0) continue;
                    float z = rz + i * 2.2f;
                    Flat(root, "Seuil", new Vector3(xt, H(xt, z) + 0.1f, z), new Vector3(9f, 0.02f, 1f), white);
                }
            var lamp = VoxelKit.Glow(VoxelKit.Hex("#FFE14F"), 2.5f);
            for (float x = rw.xMin + 2f; x <= rw.xMax - 2f; x += 20f)
                foreach (float z in new[] { rw.yMin - 0.4f, rw.yMax + 0.4f })
                    VoxelKit.Cube("Balise", root, new Vector3(x, H(x, z) + 0.2f, z), new Vector3(0.25f, 0.3f, 0.25f), lamp, false);

            // L'aérogare : un grand hall vitré, son toit blanc, son enseigne néon côté route
            Rect tr = Terminal;
            float ty = H(tr.center.x, tr.center.y);
            var glass = VoxelKit.Glass(VoxelKit.Hex("#2E8FA3"), 0.55f);
            var hall = VoxelKit.Cube("Hall", root, new Vector3(tr.center.x, ty + 5f, tr.center.y), new Vector3(tr.width, 10f, tr.height), glass, true);
            hall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            VoxelKit.Cube("Toit", root, new Vector3(tr.center.x, ty + 10.5f, tr.center.y), new Vector3(tr.width + 6f, 1f, tr.height + 8f), VoxelKit.Hex("#F1F1EE"));
            for (float x = tr.xMin; x <= tr.xMax + 0.1f; x += 11f)
                foreach (float z in new[] { tr.yMin - 3.5f, tr.yMax + 3.5f })
                    VoxelKit.Cube("Poteau", root, new Vector3(x, ty + 5f, z), new Vector3(0.6f, 10f, 0.6f), VoxelKit.Hex("#D8D8D2"));
            VoxelKit.Cube("Enseigne", root, new Vector3(tr.center.x, ty + 12.2f, tr.yMin - 1f), new Vector3(46f, 2.4f, 0.3f), VoxelKit.Hex("#14161C"), false);
            Label(root, new Vector3(tr.center.x, ty + 12.2f, tr.yMin - 1.2f), "AÉROPORT INTERNATIONAL DE BLOCKBURG", VoxelKit.Hex("#22E8FF"), 0.11f, 0f);

            // Hangar ouvert vers la piste
            Rect hg = Hangar;
            float hy = H(hg.center.x, hg.center.y);
            Color wall = VoxelKit.Hex("#8FA3B8"), roof = VoxelKit.Hex("#5E6E80");
            VoxelKit.Cube("Hangar", root, new Vector3(hg.xMin, hy + 4.5f, hg.center.y), new Vector3(0.6f, 9f, hg.height), wall);
            VoxelKit.Cube("Hangar", root, new Vector3(hg.xMax, hy + 4.5f, hg.center.y), new Vector3(0.6f, 9f, hg.height), wall);
            VoxelKit.Cube("Hangar", root, new Vector3(hg.center.x, hy + 4.5f, hg.yMin), new Vector3(hg.width, 9f, 0.6f), wall);
            VoxelKit.Cube("Toit", root, new Vector3(hg.center.x, hy + 9.3f, hg.center.y), new Vector3(hg.width + 0.6f, 0.6f, hg.height + 0.6f), roof);
            VoxelKit.Cube("Linteau", root, new Vector3(hg.center.x, hy + 8.4f, hg.yMax), new Vector3(hg.width, 1.2f, 0.6f), wall);
            Label(root, new Vector3(hg.center.x, hy + 8.4f, hg.yMax + 0.35f), "HANGAR CUBE-AIR", VoxelKit.Hex("#FFD23F"), 0.07f, 180f);

            // Tour de contrôle
            float tx = B.x + 20f, tz = B.y - 60f, tty = H(tx, tz);
            VoxelKit.Cube("Tour", root, new Vector3(tx, tty + 8f, tz), new Vector3(4f, 16f, 4f), VoxelKit.Hex("#E8E9EE"));
            var cabin = VoxelKit.Cube("Vigie", root, new Vector3(tx, tty + 17.2f, tz), new Vector3(6f, 2.6f, 6f), glass, true);
            cabin.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            VoxelKit.Cube("ToitTour", root, new Vector3(tx, tty + 18.8f, tz), new Vector3(6.6f, 0.5f, 6.6f), VoxelKit.Hex("#5E6E80"));
            VoxelKit.Cube("Antenne", root, new Vector3(tx, tty + 20.6f, tz), new Vector3(0.15f, 3.2f, 0.15f), VoxelKit.Hex("#9AA0A8"), false);
            VoxelKit.Cube("FeuTour", root, new Vector3(tx, tty + 22.3f, tz), Vector3.one * 0.35f, VoxelKit.Glow(VoxelKit.Hex("#FF3B6B"), 4f), false);

            // Manche à air
            float wx = rw.xMin + 40f, wz = rw.yMin - 12f, wy = H(wx, wz);
            VoxelKit.Cube("Mat", root, new Vector3(wx, wy + 2.5f, wz), new Vector3(0.12f, 5f, 0.12f), VoxelKit.Hex("#C8CCD2"), false);
            for (int i = 0; i < 4; i++)
                VoxelKit.Cube("Manche", root, new Vector3(wx + 0.4f + i * 0.45f, wy + 4.8f - i * 0.08f, wz),
                              new Vector3(0.45f, 0.4f - i * 0.06f, 0.4f - i * 0.06f), VoxelKit.Hex(i % 2 == 0 ? "#FF7A1A" : "#F3F0E8"), false);

            // Hélisurface : carré clair, cercle jaune et grand H
            float px = B.x + 110f, pz = B.y - 10f, py = H(px, pz) + 0.1f;
            Flat(root, "Helisurface", new Vector3(px, py, pz), new Vector3(14f, 0.04f, 14f), VoxelKit.Solid(VoxelKit.Hex("#6B707A")));
            var yellow = VoxelKit.Solid(VoxelKit.Hex("#FFD23F"));
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                var seg = Flat(root, "Cercle", new Vector3(px + Mathf.Cos(a) * 5.4f, py + 0.03f, pz + Mathf.Sin(a) * 5.4f), new Vector3(0.4f, 0.02f, 1.4f), yellow);
                seg.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            Flat(root, "H", new Vector3(px - 1.2f, py + 0.03f, pz), new Vector3(0.6f, 0.02f, 3.6f), white);
            Flat(root, "H", new Vector3(px + 1.2f, py + 0.03f, pz), new Vector3(0.6f, 0.02f, 3.6f), white);
            Flat(root, "H", new Vector3(px, py + 0.03f, pz), new Vector3(1.8f, 0.02f, 0.6f), white);

            // Les appareils (ils reviennent s'ils sont détruits) : un avion en bout de piste, un sur le tarmac, l'hélico
            Vector3 planeSpot = new Vector3(rw.xMin + 16f, 0f, rz);
            VehicleSpawnPoint.Create(root, () => CarFactory.CreatePlane(CityTerrain.OnGround(planeSpot, 0.6f), 90f), planeSpot);
            Vector3 plane2 = new Vector3(B.x - 60f, 0f, B.y + 2f);
            VehicleSpawnPoint.Create(root, () => CarFactory.CreatePlane(CityTerrain.OnGround(plane2, 0.6f), 90f), plane2);
            Vector3 heliSpot = new Vector3(px, 0f, pz);
            VehicleSpawnPoint.Create(root, () => CarFactory.CreateHeli(CityTerrain.OnGround(heliSpot, 0.65f), -90f), heliSpot);

            CarController.WorldCenter = Island.Center;
            CarController.WorldRadius = Mathf.Max(Island.MaxR + 300f, (Island.AirC - Island.C).magnitude + Island.AirA + 250f);
        }

        static GameObject Flat(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var g = VoxelKit.Cube(name, parent, pos, size, mat, false);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        static Font font;

        internal static void Label(Transform parent, Vector3 pos, string text, Color color, float size, float yaw)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Texte");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.text = text; tm.fontSize = 64; tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold; tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = VoxelKit.TextMat(font);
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
