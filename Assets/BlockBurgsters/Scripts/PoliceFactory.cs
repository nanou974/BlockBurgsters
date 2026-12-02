using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>Les véhicules de la police de Blockburg (dessins originaux).</summary>
    public static partial class CarFactory
    {
        static readonly Color PoliceNavy = new Color(0.11f, 0.16f, 0.32f);

        /// <summary>« L'Intercepteur » : une Fulmina blanche à bandes bleu marine, gyrophares rouge et bleu.</summary>
        public static CarController CreatePoliceCar(Vector3 position, float yaw)
        {
            var c = CreateSportsCar(position, yaw, VoxelKit.Hex("#F3F4F7"));
            c.gameObject.name = "Intercepteur (police)";
            Transform t = c.transform;
            const float wid = 1.9f, len = 4.3f;
            // Bandes latérales, capot noir et pare-buffle
            foreach (float side in new[] { -1f, 1f })
                VoxelKit.Cube("Bande", t, new Vector3(side * (wid / 2f + 0.012f), 0.89f, 0.2f), new Vector3(0.02f, 0.09f, len - 0.5f), PoliceNavy, false);
            VoxelKit.Cube("Capot", t, new Vector3(0, 1.03f, 1.25f), new Vector3(wid - 0.25f, 0.02f, 1.3f), PoliceNavy, false);
            VoxelKit.Cube("PareBuffle", t, new Vector3(0, 0.55f, len / 2f + 0.12f), new Vector3(1.3f, 0.3f, 0.08f), VoxelKit.Hex("#111318"), false);

            // Rampe de gyrophares sur le toit
            VoxelKit.Cube("Rampe", t, new Vector3(0, 1.57f, -0.3f), new Vector3(1.2f, 0.07f, 0.3f), VoxelKit.Hex("#1B1D24"), false);
            Gyro(t, "GyroRouge", new Vector3(-0.3f, 1.66f, -0.3f), VoxelKit.Hex("#FF2A3A"));
            Gyro(t, "GyroBleu", new Vector3(0.3f, 1.66f, -0.3f), VoxelKit.Hex("#2A6BFF"));

            // « POLICE » sur les deux flancs (le côté conducteur suit la portière)
            var left = SideLabel(t, new Vector3(-wid / 2f - 0.03f, 0.66f, -0.2f), 90f);
            if (c.door != null) left.SetParent(c.door, true);
            SideLabel(t, new Vector3(wid / 2f + 0.03f, 0.66f, -0.2f), -90f);

            c.modelId = "police";
            c.maxSpeed = 32f;       // ~115 km/h (un peu moins nerveuse que les sportives)
            c.acceleration = 15f;
            return c;
        }

        /// <summary>L'hélicoptère de la police : une Libellule bleu marine avec projecteur.</summary>
        public static CarController CreatePoliceHeli(Vector3 position, float yaw)
        {
            var c = CreateHeli(position, yaw, PoliceNavy);
            c.gameObject.name = "Libellule (police)";
            Transform t = c.transform;
            SideLabel(t, new Vector3(-0.2f, 1.75f, -2.6f), 90f, 0.035f);
            SideLabel(t, new Vector3(0.2f, 1.75f, -2.6f), -90f, 0.035f);
            // Projecteur sous le nez, braqué vers le sol devant
            var spot = new GameObject("Projecteur");
            spot.transform.SetParent(t, false);
            spot.transform.localPosition = new Vector3(0f, 0.4f, 1.6f);
            spot.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            var l = spot.AddComponent<Light>();
            l.type = LightType.Spot; l.range = 70f; l.spotAngle = 28f; l.intensity = 30f;
            l.color = VoxelKit.Hex("#FFF4D6");
            VoxelKit.Cube("Lampe", t, new Vector3(0f, 0.45f, 1.6f), new Vector3(0.25f, 0.2f, 0.25f), VoxelKit.Glow(VoxelKit.Hex("#FFF4D6"), 3f), false);
            Gyro(t, "GyroRouge", new Vector3(-0.3f, 2.42f, -0.9f), VoxelKit.Hex("#FF2A3A"));
            Gyro(t, "GyroBleu", new Vector3(0.3f, 2.42f, -0.9f), VoxelKit.Hex("#2A6BFF"));
            c.modelId = "helico_police";
            c.StartEngineInstant();
            return c;
        }

        static void Gyro(Transform t, string name, Vector3 pos, Color color)
        {
            var g = VoxelKit.Cube(name, t, pos, new Vector3(0.5f, 0.13f, 0.26f), VoxelKit.Glow(color, 5f), false);
            var l = new GameObject("Lumiere").AddComponent<Light>();
            l.transform.SetParent(g.transform, false);
            l.transform.localPosition = Vector3.up * 0.3f;
            l.type = LightType.Point; l.color = color; l.range = 12f; l.intensity = 4f;
            l.shadows = LightShadows.None;
        }

        static Font policeFont;

        static Transform SideLabel(Transform parent, Vector3 localPos, float yaw, float size = 0.03f)
        {
            if (policeFont == null) policeFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("POLICE");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = policeFont; tm.text = "POLICE"; tm.fontSize = 64; tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold; tm.color = PoliceNavy;
            go.GetComponent<MeshRenderer>().sharedMaterial = VoxelKit.TextMat(policeFont);
            return go.transform;
        }
    }
}
