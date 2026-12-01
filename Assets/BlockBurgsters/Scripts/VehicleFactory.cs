using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les deux-roues et les engins volants de Blockburg (modèles originaux, en micro-voxels) :
    /// la moto « Zigzag », le vélo « Pédalo », l'hélicoptère « Libellule » et l'avion « Albatros ».
    /// </summary>
    public static partial class CarFactory
    {
        static void Part(Transform t, string name, Vector3 pos, Vector3 size, Color c, float rotX = 0f, float smooth = 0.3f)
        {
            var g = VoxelKit.Cube(name, t, pos, size, c, false, smooth);
            if (rotX != 0f) g.transform.localRotation = Quaternion.Euler(rotX, 0f, 0f);
        }

        static Transform WheelAt(Transform parent, string name, Vector3 pos, float r, float width, Color tire, Color rim)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;
            VoxelWheel(pivot, r, width, tire, rim, pos.x >= 0f);
            return pivot;
        }

        /// <summary>Règle la suspension selon la masse (même tenue que les voitures).</summary>
        static void Springs(CarController c, float mass)
        {
            c.GetComponent<Rigidbody>().mass = mass;
            float k = mass / 1200f;
            c.springStrength = 7500f * k;
            c.springDamping = 2500f * k;
        }

        // ---------------- Moto ----------------

        /// <summary>« La Zigzag » : moto sportive carénée, très rapide (~150 km/h) et agile.</summary>
        public static CarController CreateMoto(Vector3 position, float yaw, Color? paint = null)
        {
            var go = CreateBase("Zigzag (moto)", position, yaw, new Vector3(0.55f, 0.8f, 2.0f));
            go.GetComponent<BoxCollider>().center = new Vector3(0f, 0.35f + 0.4f, 0f);
            Transform root = go.transform;
            var frame = new GameObject("Cadre").transform;
            frame.SetParent(root, false);
            Color body = paint ?? VoxelKit.Hex("#22E8FF");
            Color dark = VoxelKit.Hex("#1B1D24"), metal = VoxelKit.Hex("#5A606B"), chrome = VoxelKit.Hex("#D9DCE2");

            Part(frame, "Moteur", new Vector3(0, 0.52f, 0.02f), new Vector3(0.3f, 0.34f, 0.5f), metal);
            Part(frame, "Reservoir", new Vector3(0, 0.95f, 0.2f), new Vector3(0.36f, 0.24f, 0.55f), body, 0f, 0.7f);
            Part(frame, "Carenage", new Vector3(0, 0.9f, 0.6f), new Vector3(0.42f, 0.42f, 0.3f), body, -20f, 0.7f);
            Part(frame, "FlancG", new Vector3(-0.17f, 0.68f, 0.3f), new Vector3(0.04f, 0.3f, 0.6f), body, 0f, 0.7f);
            Part(frame, "FlancD", new Vector3(0.17f, 0.68f, 0.3f), new Vector3(0.04f, 0.3f, 0.6f), body, 0f, 0.7f);
            var shield = VoxelKit.Cube("BulleAvant", frame, new Vector3(0, 1.17f, 0.62f), new Vector3(0.34f, 0.22f, 0.04f),
                                       VoxelKit.Glass(VoxelKit.Hex("#2E4A66")), false);
            shield.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Part(frame, "Selle", new Vector3(0, 0.9f, -0.25f), new Vector3(0.3f, 0.1f, 0.5f), dark);
            Part(frame, "Queue", new Vector3(0, 0.98f, -0.62f), new Vector3(0.24f, 0.14f, 0.35f), body, 10f, 0.7f);
            Part(frame, "Fourche", new Vector3(0, 0.68f, 0.7f), new Vector3(0.12f, 0.62f, 0.07f), chrome, -22f, 0.8f);
            Part(frame, "Bras", new Vector3(0, 0.42f, -0.4f), new Vector3(0.14f, 0.07f, 0.6f), metal, 8f);
            Part(frame, "Guidon", new Vector3(0, 1.08f, 0.45f), new Vector3(0.62f, 0.05f, 0.05f), dark);
            Part(frame, "Echappement", new Vector3(0.18f, 0.48f, -0.45f), new Vector3(0.1f, 0.1f, 0.55f), chrome, -8f, 0.9f);
            VoxelKit.Cube("Phare", frame, new Vector3(0, 0.95f, 0.77f), new Vector3(0.18f, 0.1f, 0.03f), VoxelKit.Glow(VoxelKit.Hex("#FFF6D0"), 2f), false);
            VoxelKit.Cube("Feu", frame, new Vector3(0, 1.0f, -0.8f), new Vector3(0.14f, 0.05f, 0.03f), VoxelKit.Glow(VoxelKit.Hex("#FF2A3A"), 2f), false);

            const float r = 0.32f;
            var front = WheelAt(frame, "RoueAvant", new Vector3(0, r, 0.74f), r, 0.14f, VoxelKit.Hex("#16171B"), chrome);
            var rear = WheelAt(frame, "RoueArriere", new Vector3(0, r, -0.7f), r, 0.18f, VoxelKit.Hex("#16171B"), chrome);

            var c = go.AddComponent<CarController>();
            c.kind = VehicleKind.Bike;
            c.leanRoot = frame;
            c.wheelRadius = r;
            c.wheelBase = new Vector2(0.18f, 0.72f);
            c.allWheels = new[] { front, rear };
            c.frontWheels = new[] { front };
            Springs(c, 230f);
            c.maxSpeed = 42f; c.acceleration = 18f; c.reverseSpeed = 3f; c.brakeForce = 30f;
            c.steerAngle = 115f; c.grip = 8f; c.handbrakeGrip = 2f; c.burnoutSpin = 200f;
            c.seatHip = new Vector3(0f, 0.92f, -0.18f);
            c.seatRecline = -22f;
            c.doorStand = new Vector3(-1.0f, 0f, -0.1f);
            c.cameraDistance = 4.8f; c.cameraHeight = 1.4f;
            c.modelId = "moto"; c.paint = body;

            var snd = go.AddComponent<CarAudio>();
            snd.idleClip = "moto_ralenti"; snd.idleClipRpm = 1100f;
            snd.driveClip = "moto_regime"; snd.driveClipRpm = 2400f;
            snd.idleRpm = 1100f; snd.maxRpm = 4600f; snd.gears = 6;
            snd.hornPitch = 1.3f; snd.engineHz = 85f; snd.engineRoughness = 0.35f;
            snd.engineVolume = 0.7f;
            return c;
        }

        // ---------------- Vélo ----------------

        /// <summary>« Le Pédalo » : vélo de ville jaune. Pas rapide (~40 km/h), mais silencieux et qui se faufile partout.</summary>
        public static CarController CreateBicycle(Vector3 position, float yaw, Color? paint = null)
        {
            var go = CreateBase("Pedalo (velo)", position, yaw, new Vector3(0.45f, 0.7f, 1.6f));
            go.GetComponent<BoxCollider>().center = new Vector3(0f, 0.35f + 0.35f, 0f);
            Transform root = go.transform;
            var frame = new GameObject("Cadre").transform;
            frame.SetParent(root, false);
            Color body = paint ?? VoxelKit.Hex("#FFE14F");
            Color dark = VoxelKit.Hex("#1B1D24"), chrome = VoxelKit.Hex("#C8CCD2");

            Part(frame, "TubeHaut", new Vector3(0, 0.86f, 0.06f), new Vector3(0.05f, 0.05f, 0.62f), body, -6f);
            Part(frame, "TubeBas", new Vector3(0, 0.62f, 0.18f), new Vector3(0.05f, 0.05f, 0.62f), body, -42f);
            Part(frame, "TubeSelle", new Vector3(0, 0.66f, -0.16f), new Vector3(0.05f, 0.58f, 0.05f), body, -15f);
            Part(frame, "Hauban", new Vector3(0, 0.6f, -0.36f), new Vector3(0.04f, 0.04f, 0.5f), body, 40f);
            Part(frame, "Base", new Vector3(0, 0.36f, -0.28f), new Vector3(0.04f, 0.04f, 0.5f), body);
            Part(frame, "Fourche", new Vector3(0, 0.62f, 0.46f), new Vector3(0.05f, 0.62f, 0.05f), chrome, -18f, 0.8f);
            Part(frame, "Potence", new Vector3(0, 1.0f, 0.4f), new Vector3(0.05f, 0.2f, 0.05f), chrome, -18f, 0.8f);
            Part(frame, "Guidon", new Vector3(0, 1.08f, 0.38f), new Vector3(0.52f, 0.04f, 0.04f), dark);
            Part(frame, "Selle", new Vector3(0, 0.97f, -0.24f), new Vector3(0.13f, 0.06f, 0.24f), dark);
            Part(frame, "Pedalier", new Vector3(0, 0.36f, 0.02f), new Vector3(0.1f, 0.1f, 0.1f), chrome, 0f, 0.8f);
            Part(frame, "Panier", new Vector3(0, 0.95f, 0.62f), new Vector3(0.3f, 0.18f, 0.22f), VoxelKit.Hex("#B07A4A"));

            const float r = 0.33f;
            var front = WheelAt(frame, "RoueAvant", new Vector3(0, r, 0.55f), r, 0.06f, dark, chrome);
            var rear = WheelAt(frame, "RoueArriere", new Vector3(0, r, -0.5f), r, 0.06f, dark, chrome);

            var c = go.AddComponent<CarController>();
            c.kind = VehicleKind.Bicycle;
            c.leanRoot = frame;
            c.wheelRadius = r;
            c.wheelBase = new Vector2(0.15f, 0.52f);
            c.allWheels = new[] { front, rear };
            c.frontWheels = new[] { front };
            Springs(c, 95f);
            c.maxSpeed = 11f; c.acceleration = 4.5f; c.reverseSpeed = 1.5f; c.brakeForce = 14f;
            c.steerAngle = 130f; c.grip = 9f;
            c.seatHip = new Vector3(0f, 0.98f, -0.2f);
            c.seatRecline = -14f;
            c.doorStand = new Vector3(-0.9f, 0f, -0.1f);
            c.cameraDistance = 4.2f; c.cameraHeight = 1.4f;
            c.modelId = "velo"; c.paint = body;
            var a = go.AddComponent<VehicleLoopAudio>();
            a.clip = "velo_roulement"; a.followSpeed = true; a.volume = 0.5f; a.minPitch = 0.8f; a.maxPitch = 1.3f;
            return c;
        }

        // ---------------- Hélicoptère ----------------

        /// <summary>« La Libellule » : hélicoptère léger violet et blanc, 4 places.</summary>
        public static CarController CreateHeli(Vector3 position, float yaw, Color? paint = null)
        {
            var go = CreateBase("Libellule (helicoptere)", position, yaw, new Vector3(1.9f, 1.9f, 4.2f));
            go.GetComponent<BoxCollider>().center = new Vector3(0f, 0.3f + 0.95f, 0.1f);
            Transform t = go.transform;
            Color body = paint ?? VoxelKit.Hex("#7B5CFF"), white = VoxelKit.Hex("#F3F0E8"), dark = VoxelKit.Hex("#1B1D24"), metal = VoxelKit.Hex("#8C939E");
            var glass = VoxelKit.Glass(VoxelKit.Hex("#5C8FB5"), 0.3f);

            Part(t, "Plancher", new Vector3(0, 0.62f, 0.3f), new Vector3(1.8f, 0.16f, 3.0f), dark);
            Part(t, "Caisse", new Vector3(0, 0.86f, -0.3f), new Vector3(1.8f, 0.4f, 1.8f), body, 0f, 0.7f);
            Part(t, "Nez", new Vector3(0, 0.8f, 1.55f), new Vector3(1.6f, 0.4f, 0.5f), body, 0f, 0.7f);
            Part(t, "Toit", new Vector3(0, 2.2f, -0.2f), new Vector3(1.6f, 0.3f, 2.4f), white, 0f, 0.7f);
            Part(t, "Arriere", new Vector3(0, 1.55f, -1.15f), new Vector3(1.6f, 1.0f, 0.7f), body, 0f, 0.7f);
            Part(t, "Bande", new Vector3(0, 1.1f, -0.3f), new Vector3(1.82f, 0.12f, 1.8f), white);
            var bubble = VoxelKit.Cube("Verriere", t, new Vector3(0, 1.55f, 0.75f), new Vector3(1.7f, 1.1f, 1.6f), glass, false);
            bubble.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Part(t, "Montant", new Vector3(-0.83f, 1.55f, 0.05f), new Vector3(0.06f, 1.1f, 0.08f), white);
            Part(t, "Montant", new Vector3(0.83f, 1.55f, 0.05f), new Vector3(0.06f, 1.1f, 0.08f), white);
            Part(t, "Siege", new Vector3(-0.4f, 0.82f, 0.4f), new Vector3(0.5f, 0.2f, 0.5f), dark);
            Part(t, "Siege", new Vector3(0.4f, 0.82f, 0.4f), new Vector3(0.5f, 0.2f, 0.5f), dark);
            Part(t, "Dossier", new Vector3(-0.4f, 1.2f, 0.1f), new Vector3(0.5f, 0.6f, 0.1f), dark);
            Part(t, "Dossier", new Vector3(0.4f, 1.2f, 0.1f), new Vector3(0.5f, 0.6f, 0.1f), dark);
            Part(t, "Manche", new Vector3(-0.4f, 1.0f, 0.95f), new Vector3(0.05f, 0.4f, 0.05f), dark, 15f);
            // Poutre de queue, dérive, rotor anticouple
            Part(t, "Poutre", new Vector3(0, 1.75f, -3.3f), new Vector3(0.32f, 0.32f, 3.8f), body, -3f, 0.7f);
            Part(t, "Derive", new Vector3(0, 2.25f, -5.1f), new Vector3(0.1f, 1.0f, 0.55f), white, 15f);
            Part(t, "Empennage", new Vector3(0, 1.85f, -4.6f), new Vector3(1.1f, 0.06f, 0.35f), white);
            var tail = new GameObject("RotorArriere").transform;
            tail.SetParent(t, false);
            tail.localPosition = new Vector3(0.2f, 2.25f, -5.15f);
            VoxelKit.Cube("Pale", tail, Vector3.zero, new Vector3(0.04f, 1.2f, 0.12f), metal, false);
            VoxelKit.Cube("Pale", tail, Vector3.zero, new Vector3(0.04f, 0.12f, 1.2f), metal, false);
            // Patins
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                Part(t, "Patin", new Vector3(x, 0.07f, 0.3f), new Vector3(0.1f, 0.08f, 3.4f), metal, 0f, 0.6f);
                Part(t, "Jambe", new Vector3(x * 0.92f, 0.33f, 1.0f), new Vector3(0.07f, 0.5f, 0.07f), metal);
                Part(t, "Jambe", new Vector3(x * 0.92f, 0.33f, -0.6f), new Vector3(0.07f, 0.5f, 0.07f), metal);
            }
            // Rotor principal
            Part(t, "Mat", new Vector3(0, 2.5f, -0.1f), new Vector3(0.16f, 0.3f, 0.16f), metal);
            var rotor = new GameObject("Rotor").transform;
            rotor.SetParent(t, false);
            rotor.localPosition = new Vector3(0, 2.68f, -0.1f);
            VoxelKit.Cube("Pale", rotor, Vector3.zero, new Vector3(0.28f, 0.04f, 10f), dark, false);
            VoxelKit.Cube("Pale", rotor, Vector3.zero, new Vector3(10f, 0.04f, 0.28f), dark, false);
            VoxelKit.Cube("Moyeu", rotor, Vector3.zero, new Vector3(0.35f, 0.12f, 0.35f), metal, false);
            VoxelKit.Cube("Feu", t, new Vector3(0, 0.55f, -0.8f), new Vector3(0.12f, 0.08f, 0.12f), VoxelKit.Glow(VoxelKit.Hex("#FF3B6B"), 4f), false);

            var c = go.AddComponent<CarController>();
            c.kind = VehicleKind.Heli;
            c.rotor = rotor; c.tailRotor = tail;
            c.wheelBase = new Vector2(0.9f, 1.3f);
            Springs(c, 1500f);
            c.heliSpeed = 40f; c.climbSpeed = 9f;
            c.seatHip = new Vector3(-0.4f, 0.98f, 0.45f);
            c.seatRecline = 8f;
            c.doorStand = new Vector3(-1.8f, 0f, 0.5f);
            c.cameraDistance = 13f; c.cameraHeight = 3f;
            c.modelId = "helico"; c.paint = body;
            var a = go.AddComponent<VehicleLoopAudio>();
            a.clip = "helico"; a.volume = 1f; a.minPitch = 0.45f; a.maxPitch = 1f; a.maxDistance = 260f;
            return c;
        }

        // ---------------- Avion ----------------

        /// <summary>« L'Albatros » : petit avion à hélice et aile haute, blanc à bande rouge (~215 km/h).</summary>
        public static CarController CreatePlane(Vector3 position, float yaw)
        {
            var go = CreateBase("Albatros (avion)", position, yaw, new Vector3(1.3f, 1.5f, 7.4f));
            Transform t = go.transform;
            go.GetComponent<BoxCollider>().center = new Vector3(0f, 0.55f + 0.75f, -0.3f);
            var wingCol = go.AddComponent<BoxCollider>();
            wingCol.center = new Vector3(0f, 2.5f, 0.9f);
            wingCol.size = new Vector3(10.6f, 0.2f, 1.6f);
            wingCol.material = go.GetComponent<BoxCollider>().material;

            Color white = VoxelKit.Hex("#F3F0E8"), red = VoxelKit.Hex("#E8324A"), dark = VoxelKit.Hex("#1B1D24"), metal = VoxelKit.Hex("#8C939E");
            var glass = VoxelKit.Glass(VoxelKit.Hex("#5C8FB5"), 0.3f);

            Part(t, "Fuselage", new Vector3(0, 1.3f, -0.3f), new Vector3(1.3f, 0.9f, 6.4f), white, 0f, 0.7f);
            Part(t, "Bande", new Vector3(0, 1.35f, -0.3f), new Vector3(1.32f, 0.16f, 6.4f), red);
            Part(t, "Capot", new Vector3(0, 1.6f, 2.55f), new Vector3(1.15f, 1.0f, 1.0f), white, 0f, 0.7f);
            Part(t, "Nez", new Vector3(0, 1.55f, 3.15f), new Vector3(0.9f, 0.8f, 0.3f), red, 0f, 0.7f);
            Part(t, "Dos", new Vector3(0, 2.0f, -1.8f), new Vector3(1.0f, 0.5f, 3.2f), white, 4f, 0.7f);
            Part(t, "Queue", new Vector3(0, 1.75f, -3.6f), new Vector3(0.6f, 0.6f, 0.8f), white, 0f, 0.7f);
            var cab = VoxelKit.Cube("Verriere", t, new Vector3(0, 2.1f, 1.05f), new Vector3(1.2f, 0.75f, 2.0f), glass, false);
            cab.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Part(t, "Siege", new Vector3(-0.3f, 1.05f, 0.7f), new Vector3(0.45f, 0.2f, 0.45f), dark);
            Part(t, "Siege", new Vector3(0.3f, 1.05f, 0.7f), new Vector3(0.45f, 0.2f, 0.45f), dark);
            Part(t, "Dossier", new Vector3(-0.3f, 1.4f, 0.4f), new Vector3(0.45f, 0.55f, 0.08f), dark);
            Part(t, "Dossier", new Vector3(0.3f, 1.4f, 0.4f), new Vector3(0.45f, 0.55f, 0.08f), dark);
            Part(t, "TableauDeBord", new Vector3(0, 1.75f, 1.75f), new Vector3(1.1f, 0.3f, 0.15f), dark);
            // Aile haute avec bouts rouges, et ses haubans
            Part(t, "Aile", new Vector3(0, 2.5f, 0.9f), new Vector3(10.6f, 0.14f, 1.6f), white, 0f, 0.7f);
            Part(t, "BoutAile", new Vector3(-5.1f, 2.5f, 0.9f), new Vector3(0.6f, 0.16f, 1.62f), red);
            Part(t, "BoutAile", new Vector3(5.1f, 2.5f, 0.9f), new Vector3(0.6f, 0.16f, 1.62f), red);
            foreach (float x in new[] { -1f, 1f })
            {
                var s = VoxelKit.Cube("Hauban", t, new Vector3(x * 1.6f, 1.75f, 0.9f), new Vector3(0.06f, 1.7f, 0.1f), metal, false);
                s.transform.localRotation = Quaternion.Euler(0f, 0f, x * 62f);
            }
            // Empennage
            Part(t, "Stabilisateur", new Vector3(0, 1.85f, -3.75f), new Vector3(3.6f, 0.1f, 0.9f), white);
            Part(t, "Derive", new Vector3(0, 2.6f, -3.8f), new Vector3(0.1f, 1.3f, 1.0f), red, -12f);
            // Hélice
            var prop = new GameObject("Helice").transform;
            prop.SetParent(t, false);
            prop.localPosition = new Vector3(0, 1.55f, 3.35f);
            VoxelKit.Cube("Pale", prop, Vector3.zero, new Vector3(0.16f, 2.2f, 0.05f), dark, false);
            VoxelKit.Cube("Pale", prop, Vector3.zero, new Vector3(2.2f, 0.16f, 0.05f), dark, false);
            VoxelKit.Cube("Cone", prop, new Vector3(0, 0, 0.08f), new Vector3(0.28f, 0.28f, 0.22f), red, false);
            VoxelKit.Cube("Feu", t, new Vector3(-5.4f, 2.5f, 0.9f), new Vector3(0.1f, 0.1f, 0.2f), VoxelKit.Glow(VoxelKit.Hex("#FF2A3A"), 3f), false);
            VoxelKit.Cube("Feu", t, new Vector3(5.4f, 2.5f, 0.9f), new Vector3(0.1f, 0.1f, 0.2f), VoxelKit.Glow(VoxelKit.Hex("#2AFF6A"), 3f), false);

            // Train d'atterrissage : roue avant + deux roues principales
            Color tire = VoxelKit.Hex("#16171B");
            Part(t, "JambeAvant", new Vector3(0, 0.6f, 2.6f), new Vector3(0.08f, 0.7f, 0.08f), metal);
            var nose = WheelAt(t, "RoueAvant", new Vector3(0, 0.28f, 2.6f), 0.28f, 0.14f, tire, metal);
            Part(t, "JambeG", new Vector3(-0.85f, 0.6f, 0.2f), new Vector3(0.08f, 0.7f, 0.08f), metal);
            Part(t, "JambeD", new Vector3(0.85f, 0.6f, 0.2f), new Vector3(0.08f, 0.7f, 0.08f), metal);
            var left = WheelAt(t, "RoueArriere", new Vector3(-1.1f, 0.32f, 0.2f), 0.32f, 0.16f, tire, metal);
            var right = WheelAt(t, "RoueArriere", new Vector3(1.1f, 0.32f, 0.2f), 0.32f, 0.16f, tire, metal);

            var c = go.AddComponent<CarController>();
            c.kind = VehicleKind.Plane;
            c.propeller = prop;
            c.wheelRadius = 0.3f;
            c.wheelBase = new Vector2(1.1f, 1.4f);
            c.allWheels = new[] { nose, left, right };
            c.frontWheels = new[] { nose };
            Springs(c, 1100f);
            c.maxSpeed = 60f; c.acceleration = 7f; c.takeoffSpeed = 26f; c.stallSpeed = 17f;
            c.seatHip = new Vector3(-0.3f, 1.2f, 0.75f);
            c.seatRecline = 12f;
            c.doorStand = new Vector3(-1.6f, 0f, -1.9f);
            c.cameraDistance = 15f; c.cameraHeight = 3.5f;
            c.modelId = "avion"; c.paint = white;
            var a = go.AddComponent<VehicleLoopAudio>();
            a.clip = "avion"; a.volume = 1f; a.minPitch = 0.5f; a.maxPitch = 1.15f; a.maxDistance = 320f;
            return c;
        }
    }

    /// <summary>
    /// Son en boucle d'un véhicule sans boîte de vitesses : pales d'hélicoptère, moteur d'avion,
    /// roulement du vélo. Le volume et la hauteur suivent la puissance (ou la vitesse).
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class VehicleLoopAudio : MonoBehaviour
    {
        public string clip;
        public bool followSpeed;          // vélo : le son suit la vitesse plutôt que le moteur
        public float volume = 0.8f, minPitch = 0.6f, maxPitch = 1.2f, maxDistance = 200f;
        CarController car;
        AudioSource src;

        void Start()
        {
            car = GetComponent<CarController>();
            var c = SoundBank.Rec(clip);
            if (c == null) c = followSpeed ? SoundBank.Rolling() : SoundBank.Engine(28f, 0.6f);
            src = SoundBank.AddLoop(gameObject, c, 0f, 6f, maxDistance);
            src.time = Random.Range(0f, c.length * 0.9f);
        }

        bool bellWas;

        void Update()
        {
            // Vélo : le klaxon est une sonnette
            bool bell = followSpeed && car.HornOn;
            if (bell && !bellWas)
            {
                var b = SoundBank.Rec("velo_sonnette");
                if (b != null) SoundBank.PlayAt(b, transform.position + Vector3.up, 0.7f, 1f, 0.5f);
            }
            bellWas = bell;
            float level = followSpeed ? Mathf.Clamp01(car.SpeedKmh / (car.maxSpeed * 3.6f)) : car.EnginePower;
            src.volume = volume * Mathf.Clamp01(level * 1.4f);
            src.pitch = Mathf.Lerp(minPitch, maxPitch, level) * Time.timeScale;
        }
    }
}
