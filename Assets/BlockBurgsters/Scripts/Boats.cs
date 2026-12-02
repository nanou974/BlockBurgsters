using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les bateaux de Blockburg (modèles originaux, en micro-voxels) : le hors-bord « Requin »,
    /// le scooter des mers « Ricochet » et le yacht « Le Magnat ». Ils se pilotent comme une voiture
    /// (voir CarController.BoatPhysics). Le point d'origine est sous la coque, qui s'enfonce de « draft » m.
    /// </summary>
    public static partial class CarFactory
    {
        static GameObject BoatBase(string name, Vector3 position, float yaw, Vector3 size)
        {
            var go = CreateBase(name, position, yaw, size);
            go.GetComponent<BoxCollider>().center = new Vector3(0f, size.y / 2f, 0f);
            return go;
        }

        static CarController BoatSetup(GameObject go, string model, Color paint, float mass, float maxSpeed, float accel, float steer)
        {
            var c = go.AddComponent<CarController>();
            c.kind = VehicleKind.Boat;
            go.GetComponent<Rigidbody>().mass = mass;
            c.maxSpeed = maxSpeed; c.acceleration = accel; c.reverseSpeed = 5f; c.brakeForce = 9f;
            c.steerAngle = steer; c.grip = 1.6f;
            c.modelId = model; c.paint = paint;
            var a = go.AddComponent<VehicleLoopAudio>();
            a.clip = "bateau"; a.volume = 0.8f; a.minPitch = 0.55f; a.maxPitch = 1.25f; a.maxDistance = 220f;
            return c;
        }

        /// <summary>« Le Requin » : hors-bord sportif, coque blanche et pont coloré (~100 km/h).</summary>
        public static CarController CreateSpeedboat(Vector3 position, float yaw, Color? paint = null)
        {
            var go = BoatBase("Requin (hors-bord)", position, yaw, new Vector3(2.3f, 1.3f, 6.2f));
            Transform t = go.transform;
            Color body = paint ?? VoxelKit.Hex("#E8324A"), white = VoxelKit.Hex("#F6F4EE"), dark = VoxelKit.Hex("#1B1D24"), metal = VoxelKit.Hex("#8C939E");
            var glass = VoxelKit.Glass(VoxelKit.Hex("#5C8FB5"), 0.35f);
            // La coque : plus étroite et relevée à l'avant
            Part(t, "Coque", new Vector3(0, 0.45f, -0.4f), new Vector3(2.3f, 0.9f, 4.6f), white, 0f, 0.6f);
            Part(t, "Coque avant", new Vector3(0, 0.6f, 2.2f), new Vector3(1.7f, 0.8f, 1.2f), white, -8f, 0.6f);
            Part(t, "Etrave", new Vector3(0, 0.75f, 2.9f), new Vector3(0.9f, 0.6f, 0.6f), white, -14f, 0.6f);
            Part(t, "Bande", new Vector3(0, 0.75f, -0.4f), new Vector3(2.32f, 0.18f, 4.6f), body);
            Part(t, "Bande avant", new Vector3(0, 0.85f, 2.2f), new Vector3(1.72f, 0.16f, 1.2f), body, -8f);
            Part(t, "Pont avant", new Vector3(0, 1.05f, 1.9f), new Vector3(1.6f, 0.12f, 1.8f), body, -4f, 0.7f);
            Part(t, "Cockpit", new Vector3(0, 0.92f, -0.8f), new Vector3(2.0f, 0.06f, 3.0f), VoxelKit.Hex("#C9B79A"));
            Part(t, "Banquette", new Vector3(0, 1.1f, -2.1f), new Vector3(1.9f, 0.35f, 0.6f), white);
            Part(t, "Siege", new Vector3(-0.45f, 1.1f, 0.1f), new Vector3(0.6f, 0.3f, 0.6f), white);
            Part(t, "Dossier", new Vector3(-0.45f, 1.5f, -0.2f), new Vector3(0.6f, 0.6f, 0.12f), white);
            Part(t, "Console", new Vector3(-0.45f, 1.3f, 0.75f), new Vector3(0.8f, 0.7f, 0.4f), dark);
            Part(t, "Volant", new Vector3(-0.45f, 1.7f, 0.55f), new Vector3(0.45f, 0.45f, 0.06f), dark, -30f);
            var ws = VoxelKit.Cube("Pare-brise", t, new Vector3(0, 1.55f, 1.05f), new Vector3(2.0f, 0.5f, 0.06f), glass, false);
            ws.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Part(t, "Moteur", new Vector3(0, 1.05f, -3.0f), new Vector3(0.6f, 0.8f, 0.5f), dark, 0f, 0.6f);
            Part(t, "Embase", new Vector3(0, 0.25f, -3.15f), new Vector3(0.25f, 0.8f, 0.3f), metal);
            Part(t, "Main courante", new Vector3(-1.1f, 1.15f, 1.6f), new Vector3(0.05f, 0.05f, 1.6f), metal);
            Part(t, "Main courante", new Vector3(1.1f, 1.15f, 1.6f), new Vector3(0.05f, 0.05f, 1.6f), metal);
            VoxelKit.Cube("Feu", t, new Vector3(-1.16f, 1.0f, 2.0f), new Vector3(0.05f, 0.1f, 0.2f), VoxelKit.Glow(VoxelKit.Hex("#FF2A3A"), 3f), false);
            VoxelKit.Cube("Feu", t, new Vector3(1.16f, 1.0f, 2.0f), new Vector3(0.05f, 0.1f, 0.2f), VoxelKit.Glow(VoxelKit.Hex("#2AFF6A"), 3f), false);
            var c = BoatSetup(go, "horsbord", body, 900f, 28f, 9f, 70f);
            c.draft = 0.35f; c.hullLength = 6f; c.waveRock = 1f;
            c.seatHip = new Vector3(-0.45f, 1.35f, 0.1f); c.seatRecline = 8f;
            c.doorStand = new Vector3(-2.0f, 0f, -0.4f);
            c.cameraDistance = 9f; c.cameraHeight = 2.4f;
            return c;
        }

        /// <summary>« Le Ricochet » : scooter des mers, nerveux et sautillant (~85 km/h).</summary>
        public static CarController CreateJetski(Vector3 position, float yaw, Color? paint = null)
        {
            var go = BoatBase("Ricochet (scooter des mers)", position, yaw, new Vector3(1.1f, 0.9f, 3.0f));
            Transform t = go.transform;
            Color body = paint ?? VoxelKit.Hex("#FFD23F"), dark = VoxelKit.Hex("#1B1D24"), white = VoxelKit.Hex("#F6F4EE");
            Part(t, "Coque", new Vector3(0, 0.35f, -0.2f), new Vector3(1.1f, 0.7f, 2.4f), white, 0f, 0.6f);
            Part(t, "Nez", new Vector3(0, 0.55f, 1.2f), new Vector3(0.8f, 0.6f, 0.7f), body, -12f, 0.7f);
            Part(t, "Capot", new Vector3(0, 0.78f, 0.55f), new Vector3(0.95f, 0.3f, 0.9f), body, 0f, 0.7f);
            Part(t, "Selle", new Vector3(0, 0.85f, -0.5f), new Vector3(0.5f, 0.25f, 1.3f), dark);
            Part(t, "Guidon", new Vector3(0, 1.15f, 0.55f), new Vector3(0.9f, 0.08f, 0.08f), dark);
            Part(t, "Colonne", new Vector3(0, 1.0f, 0.6f), new Vector3(0.12f, 0.35f, 0.12f), dark, -20f);
            Part(t, "Repose-pieds", new Vector3(-0.5f, 0.6f, -0.4f), new Vector3(0.15f, 0.05f, 1.2f), dark);
            Part(t, "Repose-pieds", new Vector3(0.5f, 0.6f, -0.4f), new Vector3(0.15f, 0.05f, 1.2f), dark);
            Part(t, "Bande", new Vector3(0, 0.6f, -0.2f), new Vector3(1.12f, 0.12f, 2.4f), body);
            var c = BoatSetup(go, "jetski", body, 350f, 24f, 11f, 95f);
            c.draft = 0.25f; c.hullLength = 3f; c.waveRock = 1.4f;
            c.seatHip = new Vector3(0f, 1.05f, -0.45f); c.seatRecline = -6f;
            c.doorStand = new Vector3(-1.4f, 0f, -0.3f);
            c.cameraDistance = 6.5f; c.cameraHeight = 1.9f;
            return c;
        }

        /// <summary>« Le Magnat » : yacht de luxe à deux ponts, lent mais majestueux (~55 km/h).</summary>
        public static CarController CreateYacht(Vector3 position, float yaw)
        {
            var go = BoatBase("Le Magnat (yacht)", position, yaw, new Vector3(5.2f, 2.6f, 16f));
            Transform t = go.transform;
            Color white = VoxelKit.Hex("#F6F4EE"), navy = VoxelKit.Hex("#1F3A5F"), teak = VoxelKit.Hex("#B98A5A"), dark = VoxelKit.Hex("#1B1D24"), gold = VoxelKit.Hex("#E2B33C");
            var glass = VoxelKit.Glass(VoxelKit.Hex("#2E4A66"), 0.6f);
            Part(t, "Coque", new Vector3(0, 1.1f, -0.8f), new Vector3(5.2f, 2.2f, 13f), white, 0f, 0.6f);
            Part(t, "Coque avant", new Vector3(0, 1.3f, 6.4f), new Vector3(3.6f, 1.9f, 2.4f), white, -6f, 0.6f);
            Part(t, "Etrave", new Vector3(0, 1.5f, 7.8f), new Vector3(1.6f, 1.5f, 1.2f), white, -12f, 0.6f);
            Part(t, "Liseré", new Vector3(0, 0.55f, -0.8f), new Vector3(5.22f, 0.3f, 13f), navy);
            Part(t, "Liseré or", new Vector3(0, 1.9f, -0.8f), new Vector3(5.22f, 0.1f, 13f), gold);
            Part(t, "Pont", new Vector3(0, 2.22f, 0f), new Vector3(4.9f, 0.06f, 14.5f), teak);
            // Le salon (premier pont) et le pont supérieur
            Part(t, "Salon", new Vector3(0, 3.1f, -1.2f), new Vector3(4.2f, 1.7f, 7f), white, 0f, 0.6f);
            var w1 = VoxelKit.Cube("Vitres", t, new Vector3(0, 3.2f, -1.2f), new Vector3(4.25f, 0.8f, 6.4f), glass, false);
            w1.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Part(t, "Pont superieur", new Vector3(0, 4.05f, -1.8f), new Vector3(4.4f, 0.2f, 8.5f), white);
            Part(t, "Timonerie", new Vector3(0, 4.7f, 0.2f), new Vector3(3.2f, 1.1f, 2.6f), white, 0f, 0.6f);
            var w2 = VoxelKit.Cube("Vitres", t, new Vector3(0, 4.8f, 1.52f), new Vector3(3f, 0.6f, 0.05f), glass, false);
            w2.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            Part(t, "Mat radar", new Vector3(0, 5.6f, -0.4f), new Vector3(0.2f, 0.9f, 0.2f), white);
            Part(t, "Radar", new Vector3(0, 6.05f, -0.4f), new Vector3(1.4f, 0.12f, 0.25f), dark);
            Part(t, "Banquette", new Vector3(0, 2.5f, -6.2f), new Vector3(3.8f, 0.5f, 0.9f), navy);
            Part(t, "Jacuzzi", new Vector3(0, 4.3f, -4.6f), new Vector3(2f, 0.3f, 1.8f), white);
            VoxelKit.Cube("Eau", t, new Vector3(0, 4.46f, -4.6f), new Vector3(1.7f, 0.04f, 1.5f), VoxelKit.Glow(VoxelKit.Hex("#3FD0F0"), 0.6f), false);
            Part(t, "Bain de soleil", new Vector3(0, 2.4f, 5.2f), new Vector3(2.6f, 0.3f, 2f), white);
            foreach (float x in new[] { -2.5f, 2.5f })
                Part(t, "Rambarde", new Vector3(x, 2.65f, 1.5f), new Vector3(0.05f, 0.05f, 11f), VoxelKit.Hex("#C9CED6"));
            Part(t, "Barre", new Vector3(-0.6f, 4.7f, 1.2f), new Vector3(0.4f, 0.4f, 0.05f), gold, -30f);
            VoxelKit.Cube("Feu", t, new Vector3(0, 6.2f, -0.4f), new Vector3(0.2f, 0.2f, 0.2f), VoxelKit.Glow(VoxelKit.Hex("#FFFFFF"), 3f), false);
            Airfield.Label(t, t.position + t.rotation * new Vector3(0f, 1.4f, -7.32f), "LE MAGNAT", gold, 0.05f, t.eulerAngles.y);
            var c = BoatSetup(go, "yacht", white, 9000f, 15f, 3.5f, 32f);
            c.draft = 0.6f; c.hullLength = 15f; c.waveRock = 0.35f;
            c.seatHip = new Vector3(-0.6f, 4.55f, 0.6f); c.seatRecline = 5f;
            c.doorStand = new Vector3(-3.4f, 0f, -4f);
            c.cameraDistance = 22f; c.cameraHeight = 6f;
            return c;
        }
    }
}
