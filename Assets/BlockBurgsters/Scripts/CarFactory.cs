using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Fabrique des voitures provisoires en micro-voxels.
    /// Modèles 100 % originaux (voir la direction artistique).
    /// La carrosserie laisse des passages de roue : le bas de caisse s'arrête
    /// autour des roues, et le haut de caisse passe au-dessus.
    /// </summary>
    public static partial class CarFactory
    {
        /// <summary>« La Fulmina » : petite sportive rose bonbon, rapide et nerveuse.</summary>
        public static CarController CreateSportsCar(Vector3 position, float yaw, Color? paint = null)
        {
            const float r = 0.38f, wx = 0.86f, wz = 1.35f, len = 4.3f, wid = 1.9f;
            var car = CreateBase("Fulmina (sportive)", position, yaw, new Vector3(wid, 0.95f, len));
            Transform t = car.transform;
            Color body = paint ?? VoxelKit.Hex("#FF4F9A"), bodyDark = paint.HasValue ? paint.Value * 0.85f : VoxelKit.Hex("#D93A80");
            bodyDark.a = 1f;
            Color dark = VoxelKit.Hex("#1B1D24"), glass = VoxelKit.Hex("#1E3A5C"), chrome = VoxelKit.Hex("#D9DCE2");
            float hl = len / 2;

            // Bas de caisse découpé autour des roues
            // L'habitacle (entre les roues) est creux : plancher + parois, pour qu'on puisse s'y asseoir.
            const float cab0 = -0.87f, cab1 = 0.5f;
            LowerBody(t, 0.28f, 2 * r + 0.04f, hl, wz, r + 0.1f, wid, body, cab0, cab1);
            // Haut de caisse devant et derrière l'habitacle, juste au-dessus des roues
            Box(t, "HautDeCaisse", 0.82f, 0.96f, cab1, hl - 0.15f, wid, body, 0.7f);
            Box(t, "HautDeCaisse", 0.82f, 0.96f, -hl, cab0, wid, body, 0.7f);
            Cockpit(t, 0.28f, 0.96f, cab0, cab1, wid, body, dark, -0.8f, 0.45f);
            Box(t, "Nez", 0.82f, 0.9f, hl - 0.15f, hl, wid - 0.1f, body, 0.7f);
            // Capot bombé en deux marches
            Box(t, "Capot", 0.96f, 1.02f, 0.75f, hl - 0.25f, wid - 0.2f, body, 0.7f);
            Box(t, "Prise d'air", 1.02f, 1.06f, 1.0f, 1.6f, 0.5f, dark);
            // Habitacle : pare-brise en escalier, vitres, toit
            // Toit bas de sportive : le pilote est assis très bas et bien incliné
            GlassBox(t, "PareBrise", 0.96f, 1.2f, 0.5f, 0.78f, wid - 0.3f, glass);
            GlassBox(t, "Vitres", 0.96f, 1.44f, -1.05f, 0.5f, wid - 0.3f, glass);
            Box(t, "Toit", 1.44f, 1.52f, -0.95f, 0.4f, wid - 0.36f, body, 0.7f);
            Pillars(t, 0.96f, 1.44f, -1.0f, 0.45f, wid - 0.3f, body);
            Interior(t, new Vector3(-0.4f, 0.38f, -0.3f), 0.36f, dark);
            Door(t, -wid / 2, 0.3f, 0.96f, -0.8f, 0.45f, body, dark);
            // Arrière : plage + aileron
            Box(t, "Malle", 0.96f, 1.03f, -hl + 0.05f, -1.05f, wid - 0.2f, bodyDark, 0.7f);
            VoxelKit.Cube("Aileron", t, new Vector3(0, 1.22f, -hl + 0.2f), new Vector3(wid - 0.1f, 0.06f, 0.35f), dark, false);
            VoxelKit.Cube("PiedAileron", t, new Vector3(-0.6f, 1.11f, -hl + 0.22f), new Vector3(0.08f, 0.18f, 0.12f), dark, false);
            VoxelKit.Cube("PiedAileron", t, new Vector3(0.6f, 1.11f, -hl + 0.22f), new Vector3(0.08f, 0.18f, 0.12f), dark, false);
            // Détails : bas de caisse noir, calandre, rétros, échappements
            Box(t, "Jupe", 0.24f, 0.32f, -wz + r + 0.1f, wz - r - 0.1f, wid + 0.04f, dark);
            VoxelKit.Cube("Calandre", t, new Vector3(0, 0.5f, hl + 0.01f), new Vector3(1.1f, 0.22f, 0.04f), dark, false);
            VoxelKit.Cube("Retro", t, new Vector3(-wid / 2 - 0.08f, 1.08f, 0.4f), new Vector3(0.16f, 0.1f, 0.16f), body, false);
            VoxelKit.Cube("Retro", t, new Vector3(wid / 2 + 0.08f, 1.08f, 0.4f), new Vector3(0.16f, 0.1f, 0.16f), body, false);
            VoxelKit.Cube("Echappement", t, new Vector3(-0.4f, 0.38f, -hl - 0.03f), new Vector3(0.14f, 0.12f, 0.08f), chrome, false, 0.9f);
            VoxelKit.Cube("Echappement", t, new Vector3(0.4f, 0.38f, -hl - 0.03f), new Vector3(0.14f, 0.12f, 0.08f), chrome, false, 0.9f);
            // Phares fins et feux en bandeau
            var head = VoxelKit.Glow(VoxelKit.Hex("#FFF6D0"), 2f);
            var tail = VoxelKit.Glow(VoxelKit.Hex("#FF2A3A"), 2f);
            VoxelKit.Cube("Phare", t, new Vector3(-0.6f, 0.86f, hl + 0.01f), new Vector3(0.45f, 0.08f, 0.04f), head, false);
            VoxelKit.Cube("Phare", t, new Vector3(0.6f, 0.86f, hl + 0.01f), new Vector3(0.45f, 0.08f, 0.04f), head, false);
            VoxelKit.Cube("Feux", t, new Vector3(0, 0.88f, -hl - 0.01f), new Vector3(wid - 0.3f, 0.08f, 0.04f), tail, false);

            var c = Wheels(car, t, wx, wz, r, VoxelKit.Hex("#16171B"), chrome);
            c.door = t.Find("Portiere");
            c.seatHip = new Vector3(-0.4f, 0.38f, -0.3f);
            c.seatRecline = 25f;
            c.doorStand = new Vector3(-wid / 2 - 0.75f, 0f, -0.15f);
            var snd = car.AddComponent<CarAudio>();
            // Moteur 4 cylindres nerveux qui monte haut dans les tours
            snd.idleClip = "moteur_sport_ralenti"; snd.idleClipRpm = 900f;
            snd.driveClip = "moteur_sport_regime"; snd.driveClipRpm = 2000f;
            snd.idleRpm = 950f; snd.maxRpm = 5400f; snd.gears = 6;
            snd.hornPitch = 1.12f;
            snd.engineHz = 70f; snd.engineRoughness = 0.15f;
            snd.hornLowHz = 480f; snd.hornHighHz = 600f;
            c.maxSpeed = 36f;       // ~130 km/h
            c.acceleration = 16f;
            c.steerAngle = 100f;
            c.grip = 7f;
            c.modelId = "fulmina"; c.paint = body;
            return c;
        }

        /// <summary>« La Pétoche » : vieille guimbarde vert pomme, lente mais attachante.</summary>
        public static CarController CreateOldCar(Vector3 position, float yaw, Color? paint = null)
        {
            const float r = 0.4f, wx = 0.76f, wz = 1.1f, len = 3.4f, wid = 1.7f;
            var car = CreateBase("Petoche (guimbarde)", position, yaw, new Vector3(wid, 1.2f, len));
            Transform t = car.transform;
            Color body = paint ?? VoxelKit.Hex("#A6D96A"), bodyDark = paint.HasValue ? paint.Value * 0.85f : VoxelKit.Hex("#8CC255");
            bodyDark.a = 1f;
            Color roof = VoxelKit.Hex("#F3EFD8");
            Color glass = VoxelKit.Hex("#5C7C8F"), rust = VoxelKit.Hex("#B5653A"), chrome = VoxelKit.Hex("#C8CCD2");
            float hl = len / 2;

            // Bas de caisse découpé + gros ailes bombées au-dessus des roues
            const float cab0 = -0.6f, cab1 = 0.6f;
            LowerBody(t, 0.32f, 0.86f, hl, wz, r + 0.1f, wid, body, cab0, cab1);
            Box(t, "AileAvant", 0.86f, 0.98f, wz - r - 0.15f, wz + r + 0.15f, wid + 0.1f, bodyDark, 0.3f);
            Box(t, "AileArriere", 0.86f, 0.98f, -wz - r - 0.15f, -wz + r + 0.15f, wid + 0.1f, bodyDark, 0.3f);
            Box(t, "HautDeCaisse", 0.86f, 1.08f, cab1, hl, wid, body, 0.3f);
            Box(t, "HautDeCaisse", 0.86f, 1.08f, -hl, cab0, wid, body, 0.3f);
            Cockpit(t, 0.32f, 1.08f, cab0, cab1, wid, body, VoxelKit.Hex("#6B4A35"), -0.55f, 0.55f);
            // Capot arrondi en marches
            Box(t, "Capot", 1.08f, 1.14f, 0.6f, hl - 0.15f, wid - 0.3f, body, 0.3f);
            // Cabine haute avec un toit crème bombé
            GlassBox(t, "Vitres", 1.08f, 1.55f, -1.0f, 0.6f, wid - 0.2f, glass);
            Pillars(t, 1.08f, 1.55f, -0.95f, 0.55f, wid - 0.2f, roof);
            Interior(t, new Vector3(-0.38f, 0.44f, -0.3f), 0.4f, VoxelKit.Hex("#6B4A35"));
            Door(t, -wid / 2, 0.34f, 1.08f, -0.55f, 0.55f, body, VoxelKit.Hex("#6B4A35"));
            Box(t, "Toit", 1.55f, 1.65f, -1.05f, 0.65f, wid - 0.15f, roof);
            Box(t, "Toit", 1.65f, 1.71f, -0.85f, 0.45f, wid - 0.45f, roof);
            Box(t, "Coffre", 1.08f, 1.14f, -hl + 0.1f, -1.0f, wid - 0.3f, body, 0.3f);
            // Pare-chocs chromés, calandre, rouille, roue de secours
            VoxelKit.Cube("ParChocs", t, new Vector3(0, 0.45f, hl + 0.06f), new Vector3(wid + 0.06f, 0.14f, 0.12f), chrome, false, 0.8f);
            VoxelKit.Cube("ParChocs", t, new Vector3(0, 0.45f, -hl - 0.06f), new Vector3(wid + 0.06f, 0.14f, 0.12f), chrome, false, 0.8f);
            VoxelKit.Cube("Calandre", t, new Vector3(0, 0.75f, hl + 0.01f), new Vector3(0.6f, 0.25f, 0.04f), chrome, false, 0.8f);
            VoxelKit.Cube("Rouille", t, new Vector3(wid / 2 + 0.01f, 0.55f, -0.3f), new Vector3(0.02f, 0.2f, 0.35f), rust, false);
            VoxelKit.Cube("Rouille", t, new Vector3(-wid / 2 - 0.01f, 0.95f, 0.9f), new Vector3(0.02f, 0.12f, 0.2f), rust, false);
            var spare = new GameObject("RoueDeSecours").transform;
            spare.SetParent(t, false);
            spare.localPosition = new Vector3(0, 0.88f, -hl - 0.12f);
            spare.localRotation = Quaternion.Euler(0, 90, 0);
            VoxelWheel(spare, 0.3f, 0.16f, VoxelKit.Hex("#16171B"), chrome, false);
            // Gros phares ronds (carrés, on est dans un monde en blocs !) et petits feux
            var head = VoxelKit.Glow(VoxelKit.Hex("#FFF6D0"), 2f);
            var tail = VoxelKit.Glow(VoxelKit.Hex("#FF2A3A"), 2f);
            VoxelKit.Cube("Phare", t, new Vector3(-0.55f, 0.78f, hl + 0.01f), new Vector3(0.24f, 0.24f, 0.04f), head, false);
            VoxelKit.Cube("Phare", t, new Vector3(0.55f, 0.78f, hl + 0.01f), new Vector3(0.24f, 0.24f, 0.04f), head, false);
            VoxelKit.Cube("Feu", t, new Vector3(-0.6f, 0.95f, -hl - 0.01f), new Vector3(0.18f, 0.14f, 0.04f), tail, false);
            VoxelKit.Cube("Feu", t, new Vector3(0.6f, 0.95f, -hl - 0.01f), new Vector3(0.18f, 0.14f, 0.04f), tail, false);

            var c = Wheels(car, t, wx, wz, r, VoxelKit.Hex("#16171B"), VoxelKit.Hex("#F3EFD8"));
            c.door = t.Find("Portiere");
            c.seatHip = new Vector3(-0.38f, 0.44f, -0.3f);
            c.seatRecline = 20f;
            c.doorStand = new Vector3(-wid / 2 - 0.75f, 0f, -0.1f);
            var snd = car.AddComponent<CarAudio>();
            // Vieux diesel poussif qui ne monte pas haut
            snd.idleClip = "moteur_vieux_ralenti"; snd.idleClipRpm = 780f;
            snd.driveClip = "moteur_vieux_regime"; snd.driveClipRpm = 1560f;
            snd.idleRpm = 750f; snd.maxRpm = 2900f; snd.gears = 4;
            snd.hornPitch = 0.85f;
            snd.engineHz = 42f; snd.engineRoughness = 0.6f;
            snd.hornLowHz = 330f; snd.hornHighHz = 415f;
            c.maxSpeed = 20f;       // ~70 km/h
            c.acceleration = 8f;
            c.steerAngle = 85f;
            c.grip = 5f;
            c.modelId = "petoche"; c.paint = body;
            return c;
        }

        /// <summary>
        /// Taxi autonome de Blockburg : une guimbarde jaune avec son lumineux « TAXI » sur le toit
        /// (conduit par un smiley, voir NpcFactory.CreateSmiley).
        /// </summary>
        public static CarController CreateTaxi(Vector3 position, float yaw)
        {
            var c = CreateOldCar(position, yaw, VoxelKit.Hex("#FFD23F"));
            c.name = "Taxi";
            c.modelId = "taxi";
            var t = c.transform;
            // Point le plus haut de la carrosserie, pour poser le lumineux dessus
            float top = 0f;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
                if (Mathf.Abs(r.bounds.center.x - t.position.x) < 0.3f && Mathf.Abs(r.bounds.center.z - t.position.z) < 0.6f)
                    top = Mathf.Max(top, r.bounds.max.y - t.position.y);
            VoxelKit.Cube("LumineuxTaxi", t, new Vector3(0, top + 0.13f, -0.1f), new Vector3(0.7f, 0.26f, 0.3f),
                          VoxelKit.Glow(VoxelKit.Hex("#FFF4B0"), 1.6f), false);
            VoxelKit.Cube("Damier", t, new Vector3(-0.86f, 0.62f, 0), new Vector3(0.02f, 0.12f, 1.2f), VoxelKit.Hex("#1B1D24"), false);
            VoxelKit.Cube("Damier", t, new Vector3(0.86f, 0.62f, 0), new Vector3(0.02f, 0.12f, 1.2f), VoxelKit.Hex("#1B1D24"), false);
            return c;
        }

        /// <summary>Boîte définie par ses limites : du bas (y0) au haut (y1), de l'arrière (z0) à l'avant (z1).</summary>
        static void Box(Transform t, string name, float y0, float y1, float z0, float z1, float width, Color c,
                        float smooth = 0.15f)
        {
            VoxelKit.Cube(name, t, new Vector3(0, (y0 + y1) / 2, (z0 + z1) / 2),
                          new Vector3(width, y1 - y0, z1 - z0), c, false, smooth);
        }

        /// <summary>Vitres transparentes (sans ombre portée).</summary>
        static void GlassBox(Transform t, string name, float y0, float y1, float z0, float z1, float width, Color c)
        {
            var g = VoxelKit.Cube(name, t, new Vector3(0, (y0 + y1) / 2, (z0 + z1) / 2),
                                  new Vector3(width, y1 - y0, z1 - z0), VoxelKit.Glass(c), false);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Montants du toit, uniquement sur les côtés (pour ne pas couper l'habitacle).</summary>
        static void Pillars(Transform t, float y0, float y1, float zBack, float zFront, float width, Color c)
        {
            foreach (float x in new[] { -width / 2, width / 2 })
            {
                VoxelKit.Cube("Montant", t, new Vector3(x, (y0 + y1) / 2, zFront), new Vector3(0.06f, y1 - y0, 0.06f), c, false);
                VoxelKit.Cube("Montant", t, new Vector3(x, (y0 + y1) / 2, zBack), new Vector3(0.06f, y1 - y0, 0.08f), c, false);
            }
        }

        /// <summary>Sièges et volant (visibles à travers les vitres). seatHip = hanches du conducteur.</summary>
        static void Interior(Transform t, Vector3 seatHip, float floorTop, Color seat)
        {
            foreach (float x in new[] { seatHip.x, -seatHip.x })
            {
                // Assise et dossier
                float cushion = Mathf.Max(0.06f, seatHip.y - 0.06f - floorTop);
                VoxelKit.Cube("Assise", t, new Vector3(x, floorTop + cushion / 2, seatHip.z + 0.05f),
                              new Vector3(0.45f, cushion, 0.45f), seat, false);
                var back = VoxelKit.Cube("Dossier", t, new Vector3(x, seatHip.y + 0.3f, seatHip.z - 0.3f),
                              new Vector3(0.45f, 0.65f, 0.1f), seat, false);
                back.transform.localRotation = Quaternion.Euler(-20f, 0, 0);
            }
            // Volant devant le conducteur
            var wheel = new GameObject("Volant").transform;
            wheel.SetParent(t, false);
            wheel.localPosition = new Vector3(seatHip.x, seatHip.y + 0.35f, seatHip.z + 0.6f);
            wheel.localRotation = Quaternion.Euler(-60f, 0, 0);
            Color black = VoxelKit.Hex("#16171B");
            VoxelKit.Cube("Jante", wheel, new Vector3(0, 0, 0.15f), new Vector3(0.32f, 0.03f, 0.05f), black, false);
            VoxelKit.Cube("Jante", wheel, new Vector3(0, 0, -0.15f), new Vector3(0.32f, 0.03f, 0.05f), black, false);
            VoxelKit.Cube("Jante", wheel, new Vector3(0.15f, 0, 0), new Vector3(0.05f, 0.03f, 0.32f), black, false);
            VoxelKit.Cube("Jante", wheel, new Vector3(-0.15f, 0, 0), new Vector3(0.05f, 0.03f, 0.32f), black, false);
            VoxelKit.Cube("Colonne", wheel, new Vector3(0, -0.15f, 0), new Vector3(0.05f, 0.3f, 0.05f), black, false);
        }

        /// <summary>
        /// Habitacle creux : un plancher et des parois latérales jusqu'à la ceinture de caisse.
        /// Côté conducteur, la paroi s'arrête là où se trouve la portière.
        /// </summary>
        static void Cockpit(Transform t, float floorY, float beltY, float z0, float z1, float wid, Color body, Color inside,
                            float doorZ0, float doorZ1)
        {
            const float wall = 0.1f;
            VoxelKit.Cube("Plancher", t, new Vector3(0, floorY + 0.04f, (z0 + z1) / 2), new Vector3(wid, 0.08f, z1 - z0), inside, false);
            float y = (floorY + beltY) / 2, h = beltY - floorY;
            // Paroi droite (passager) complète
            VoxelKit.Cube("Paroi", t, new Vector3(wid / 2 - wall / 2, y, (z0 + z1) / 2), new Vector3(wall, h, z1 - z0), body, false, 0.6f);
            // Paroi gauche, interrompue par la portière
            if (doorZ0 - z0 > 0.01f)
                VoxelKit.Cube("Paroi", t, new Vector3(-wid / 2 + wall / 2, y, (z0 + doorZ0) / 2), new Vector3(wall, h, doorZ0 - z0), body, false, 0.6f);
            if (z1 - doorZ1 > 0.01f)
                VoxelKit.Cube("Paroi", t, new Vector3(-wid / 2 + wall / 2, y, (doorZ1 + z1) / 2), new Vector3(wall, h, z1 - doorZ1), body, false, 0.6f);
        }

        /// <summary>
        /// Portière conducteur (côté gauche) : un panneau posé sur le flanc,
        /// qui tourne autour d'une charnière à l'avant.
        /// </summary>
        static void Door(Transform t, float sideX, float y0, float y1, float zBack, float zFront, Color outside, Color inside)
        {
            var hinge = new GameObject("Portiere").transform;
            hinge.SetParent(t, false);
            hinge.localPosition = new Vector3(sideX - 0.03f, 0, zFront);
            float len = zFront - zBack;
            VoxelKit.Cube("Panneau", hinge, new Vector3(0, (y0 + y1) / 2, -len / 2), new Vector3(0.05f, y1 - y0, len), outside, false, 0.6f);
            VoxelKit.Cube("Garniture", hinge, new Vector3(0.03f, (y0 + y1) / 2, -len / 2), new Vector3(0.02f, y1 - y0 - 0.06f, len - 0.06f), inside, false);
            VoxelKit.Cube("Poignee", hinge, new Vector3(-0.035f, y1 - 0.12f, -len + 0.2f), new Vector3(0.03f, 0.04f, 0.14f),
                          VoxelKit.Hex("#D9DCE2"), false, 0.8f);
        }

        /// <summary>Bas de caisse en 3 morceaux (avant, milieu, arrière) qui laissent la place aux roues.</summary>
        static void LowerBody(Transform t, float y0, float y1, float halfLen, float wheelZ, float gap, float width, Color c,
                              float cab0, float cab1)
        {
            Box(t, "BasAvant", y0, y1, wheelZ + gap, halfLen, width, c, 0.6f);
            Box(t, "BasArriere", y0, y1, -halfLen, -wheelZ - gap, width, c, 0.6f);
            // Entre les roues : plein seulement là où il n'y a pas l'habitacle
            float m0 = -wheelZ + gap, m1 = wheelZ - gap;
            if (m1 - cab1 > 0.01f) Box(t, "BasMilieu", y0, y1, Mathf.Max(m0, cab1), m1, width, c, 0.6f);
            if (cab0 - m0 > 0.01f) Box(t, "BasMilieu", y0, y1, m0, Mathf.Min(m1, cab0), width, c, 0.6f);
            // Fond des passages de roue (sombre), pour ne pas voir à travers la voiture
            Color inner = VoxelKit.Hex("#111216");
            Box(t, "PassageAvant", y0, y1, wheelZ - gap, wheelZ + gap, width - 0.9f, inner);
            Box(t, "PassageArriere", y0, y1, -wheelZ - gap, -wheelZ + gap, width - 0.9f, inner);
        }

        static GameObject CreateBase(string name, Vector3 position, float yaw, Vector3 colliderSize)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            go.AddComponent<Rigidbody>();

            // Une seule boîte de collision, sans frottement (pour glisser le long des murs).
            var col = go.AddComponent<BoxCollider>();
            col.size = colliderSize;
            col.center = new Vector3(0, 0.55f + colliderSize.y / 2f, 0);
            col.material = new PhysicsMaterial("Carrosserie")
            {
                dynamicFriction = 0f, staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0.1f
            };
            return go;
        }

        /// <summary>
        /// Roue ronde en voxels : un disque fait de tranches empilées.
        /// Comme elle est ronde, elle ne dépasse plus de la carrosserie en tournant.
        /// </summary>
        static void VoxelWheel(Transform pivot, float radius, float width, Color tire, Color rim, bool outerRight)
        {
            const int rows = 8;
            float step = radius * 2f / rows;
            for (int j = 0; j < rows; j++)
            {
                float y = -radius + step * (j + 0.5f);
                float half = Mathf.Sqrt(Mathf.Max(0f, radius * radius - y * y));
                half = Mathf.Max(step, Mathf.Round(half / step) * step);
                VoxelKit.Cube("Pneu", pivot, new Vector3(0, y, 0), new Vector3(width, step, half * 2f), tire, false);
            }
            // Jante (petit disque clair) et moyeu, côté extérieur
            float side = (outerRight ? 1f : -1f) * (width / 2f + 0.015f);
            float rr = radius * 0.55f;
            for (int j = 0; j < 4; j++)
            {
                float s = rr * 2f / 4f;
                float y = -rr + s * (j + 0.5f);
                float half = Mathf.Max(s, Mathf.Round(Mathf.Sqrt(Mathf.Max(0f, rr * rr - y * y)) / s) * s);
                VoxelKit.Cube("Jante", pivot, new Vector3(side, y, 0), new Vector3(0.03f, s, half * 2f), rim, false, 0.8f);
            }
            VoxelKit.Cube("Moyeu", pivot, new Vector3(side * 1.1f, 0, 0), new Vector3(0.03f, rr * 0.4f, rr * 0.4f),
                          VoxelKit.Hex("#3C4250"), false);
        }

        static CarController Wheels(GameObject car, Transform t, float x, float z, float radius, Color tire, Color rim)
        {
            var c = car.AddComponent<CarController>();
            c.wheelRadius = radius;
            c.wheelBase = new Vector2(x, z);
            var wheels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -x : x;
                float sz = (i < 2) ? z : -z;
                var pivot = new GameObject(i < 2 ? "RoueAvant" : "RoueArriere").transform;
                pivot.SetParent(t, false);
                pivot.localPosition = new Vector3(sx, radius, sz);
                VoxelWheel(pivot, radius, 0.28f, tire, rim, sx > 0);
                wheels[i] = pivot;
            }
            c.allWheels = wheels;
            c.frontWheels = new[] { wheels[0], wheels[1] };
            return c;
        }
    }
}
