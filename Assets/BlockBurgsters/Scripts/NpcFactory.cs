using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Fabrique les habitants de Blockburg en micro-voxels : silhouettes, vêtements, coiffures
    /// et caractère tirés au hasard. Le caractère se voit un peu sur la tenue :
    /// l'influenceur est fluo avec des lunettes de soleil, le pressé en costume-cravate,
    /// le râleur a les cheveux gris et la moustache, le peureux porte un sweat à capuche.
    /// </summary>
    public static class NpcFactory
    {
        static readonly string[] Skins = { "#F2C9A5", "#E8B48A", "#C98E64", "#A86F48", "#7A4E33", "#5A3824" };
        static readonly string[] Hairs = { "#2B1E16", "#3B2A20", "#6B4A2E", "#C8A060", "#E8D9A8", "#B04A2A", "#1A1A1A" };
        static readonly string[] Tops = { "#FF7A59", "#4FB3FF", "#7BD389", "#FFD84F", "#B58CFF", "#FF5C8A", "#F2F2F2", "#2E3440", "#3FA7A0" };
        static readonly string[] Pants = { "#2E3440", "#3B4A6B", "#5B4636", "#7A7F88", "#1F2A44", "#C2B280" };

        public static Pedestrian CreateRandom(Vector3 position)
        {
            var mood = (Pedestrian.Mood)Random.Range(0, 5);
            return Create(position, mood, false);
        }

        /// <summary>Un policier de Blockburg : uniforme bleu marine, casquette, insigne, pistolet.</summary>
        public static Pedestrian CreateCop(Vector3 position)
        {
            var ped = Create(position, Pedestrian.Mood.Policier, false);
            ped.gameObject.name = "Policier";
            ped.RegisterCop();
            return ped;
        }

        /// <summary>Un voyou du gang des Cubards : bandana rouge, pistolet, posté à son coin de rue.</summary>
        public static Pedestrian CreateThug(Vector3 position, bool boss = false)
        {
            var ped = Create(position, boss ? Pedestrian.Mood.Presse : Pedestrian.Mood.Raleur, false);
            ped.gameObject.name = boss ? "Chef des Cubards" : "Voyou (Cubards)";
            Color red = Hex(boss ? "#F2C230" : "#D8202E");
            if (ped.head != null)
            {
                VoxelKit.Cube("Bandana", ped.head, new Vector3(0, 0.34f, 0), new Vector3(0.42f, 0.08f, 0.4f), red, false);
                VoxelKit.Cube("Noeud", ped.head, new Vector3(0, 0.31f, -0.22f), new Vector3(0.08f, 0.1f, 0.06f), red, false);
            }
            if (ped.rightElbow != null)
            {
                var gun = new GameObject("Pistolet").transform;
                gun.SetParent(ped.rightElbow, false);
                gun.localPosition = new Vector3(0, -0.3f, 0.07f);
                gun.localRotation = Quaternion.Euler(90f, 0f, 0f);
                VoxelKit.Cube("Canon", gun, new Vector3(0, 0, 0.06f), new Vector3(0.05f, 0.06f, 0.2f), Hex(boss ? "#C9A94A" : "#1A1A1A"), false);
                VoxelKit.Cube("Crosse", gun, new Vector3(0, -0.06f, -0.02f), new Vector3(0.045f, 0.11f, 0.06f), Hex("#2A2A2A"), false);
                gun.gameObject.SetActive(false);
                ped.copGun = gun.gameObject;
            }
            ped.MakeThug(position, boss ? 160f : 90f);
            return ped;
        }

        /// <summary>Le chauffeur des taxis autonomes : un gros smiley jaune.</summary>
        public static Pedestrian CreateSmiley(Vector3 position) => Create(position, Pedestrian.Mood.Calme, true);

        static Pedestrian Create(Vector3 position, Pedestrian.Mood mood, bool smiley)
        {
            var root = new GameObject(smiley ? "Smiley (taxi)" : "Passant (" + mood + ")");
            root.transform.position = position;
            var ped = root.AddComponent<Pedestrian>();
            ped.mood = mood;

            // Silhouette : un « corps » mis à l'échelle (grand et maigre, trapu, petit…)
            var body = new GameObject("Corps").transform;
            body.SetParent(root.transform, false);
            float[][] shapes = { new[] { 1f, 1f }, new[] { 0.9f, 1.08f }, new[] { 1.22f, 0.96f }, new[] { 1.05f, 0.9f }, new[] { 1.1f, 1.04f } };
            var shape = shapes[Random.Range(0, shapes.Length)];
            body.localScale = new Vector3(shape[0], shape[1], shape[0]);
            ped.body = body;

            Color skin = Hex(Pick(Skins)), hair = Hex(Pick(Hairs));
            Color top = Hex(Pick(Tops)), pants = Hex(Pick(Pants));
            Color shoes = Hex(Random.value < 0.5f ? "#F2F2F2" : "#2A2A2A");
            bool hood = false, suit = false, shades = false, grey = false, police = false, cap = Random.value < 0.25f;
            switch (mood)
            {
                case Pedestrian.Mood.Influenceur:
                    top = Hex(Pick(new[] { "#FF4FD8", "#22E8FF", "#C6FF3D", "#FF8A00" })); shades = true; cap = false; break;
                case Pedestrian.Mood.Presse:
                    top = Hex(Pick(new[] { "#2E3440", "#3B4A6B", "#4A4A4A" })); pants = top; suit = true; cap = false;
                    shoes = Hex("#1A1A1A"); break;
                case Pedestrian.Mood.Raleur:
                    hair = Hex(Pick(new[] { "#BFC3C9", "#9EA3AA", "#E6E6E6" })); grey = true; break;
                case Pedestrian.Mood.Peureux:
                    hood = true; cap = false; break;
                case Pedestrian.Mood.Policier:
                    top = Hex("#22325E"); pants = Hex("#18213D"); shoes = Hex("#111111"); cap = false; police = true; break;
            }
            if (smiley) { top = Hex("#2E3440"); pants = Hex("#2E3440"); skin = Hex("#FFD23F"); }

            Transform t = body;
            // ---------- Jambes ----------
            for (int side = -1; side <= 1; side += 2)
            {
                var hip = Joint(side < 0 ? "HancheG" : "HancheD", t, new Vector3(side * 0.1f, 0.92f, 0));
                Rounded("Cuisse", hip, new Vector3(0, -0.22f, 0), new Vector3(0.16f, 0.46f, 0.18f), pants, 0.03f);
                var knee = Joint("Genou", hip, new Vector3(0, -0.44f, 0));
                Rounded("Tibia", knee, new Vector3(0, -0.2f, 0), new Vector3(0.15f, 0.4f, 0.16f), pants, 0.03f);
                Rounded("Chaussure", knee, new Vector3(0, -0.4f, 0.05f), new Vector3(0.18f, 0.11f, 0.3f), shoes, 0.03f);
                if (side < 0) { ped.leftLeg = hip; ped.leftKnee = knee; } else { ped.rightLeg = hip; ped.rightKnee = knee; }
            }
            // ---------- Torse ----------
            Rounded("Bassin", t, new Vector3(0, 0.94f, 0), new Vector3(0.38f, 0.14f, 0.21f), pants, 0.03f);
            Rounded("Torse", t, new Vector3(0, 1.2f, 0), new Vector3(0.4f, 0.42f, 0.22f), top, 0.05f);
            if (suit)
            {
                VoxelKit.Cube("Chemise", t, new Vector3(0, 1.3f, 0.112f), new Vector3(0.12f, 0.22f, 0.01f), Color.white, false);
                VoxelKit.Cube("Cravate", t, new Vector3(0, 1.25f, 0.118f), new Vector3(0.05f, 0.26f, 0.01f), Hex("#C8323C"), false);
            }
            if (hood)
            {
                VoxelKit.Cube("Poche", t, new Vector3(0, 1.08f, 0.113f), new Vector3(0.26f, 0.1f, 0.01f), top * 0.85f, false);
                Rounded("Capuche", t, new Vector3(0, 1.43f, -0.12f), new Vector3(0.34f, 0.12f, 0.12f), top * 0.9f, 0.03f);
            }
            if (police)
            {
                // Insigne doré, ceinturon, écusson « POLICE » dans le dos
                VoxelKit.Cube("Insigne", t, new Vector3(-0.1f, 1.3f, 0.113f), new Vector3(0.07f, 0.08f, 0.01f), VoxelKit.Glow(Hex("#FFD23F"), 0.6f), false);
                VoxelKit.Cube("Ceinturon", t, new Vector3(0, 1.0f, 0), new Vector3(0.41f, 0.06f, 0.23f), Hex("#111111"), false);
                VoxelKit.Cube("Ecusson", t, new Vector3(0, 1.3f, -0.113f), new Vector3(0.26f, 0.07f, 0.01f), Hex("#E8E9EE"), false);
                VoxelKit.Cube("Radio", t, new Vector3(0.14f, 1.36f, 0.115f), new Vector3(0.05f, 0.09f, 0.02f), Hex("#111111"), false);
            }
            else if (Random.value < 0.3f && !suit)
            {
                // Sac à dos
                Rounded("Sac", t, new Vector3(0, 1.2f, -0.17f), new Vector3(0.3f, 0.34f, 0.12f), Hex(Pick(Tops)), 0.03f);
            }
            // ---------- Bras ----------
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = Joint(side < 0 ? "EpauleG" : "EpauleD", t, new Vector3(side * 0.26f, 1.38f, 0));
                Rounded("Bras", shoulder, new Vector3(0, -0.13f, 0), new Vector3(0.12f, 0.3f, 0.13f), top, 0.025f);
                var elbow = Joint("Coude", shoulder, new Vector3(0, -0.27f, 0));
                Rounded("AvantBras", elbow, new Vector3(0, -0.12f, 0), new Vector3(0.1f, 0.22f, 0.11f), suit || hood ? top : skin, 0.02f);
                Rounded("Main", elbow, new Vector3(0, -0.28f, 0.01f), new Vector3(0.13f, 0.13f, 0.13f), skin, 0.03f);
                if (side < 0) { ped.leftArm = shoulder; ped.leftElbow = elbow; }
                else
                {
                    ped.rightArm = shoulder; ped.rightElbow = elbow;
                    // Téléphone (caché tant qu'on ne s'en sert pas)
                    var phone = new GameObject("Telephone").transform;
                    phone.SetParent(elbow, false);
                    phone.localPosition = new Vector3(0, -0.3f, 0.08f);
                    VoxelKit.Cube("Coque", phone, Vector3.zero, new Vector3(0.09f, 0.16f, 0.02f), Hex("#1A1A1A"), false);
                    VoxelKit.Cube("Ecran", phone, new Vector3(0, 0, 0.011f), new Vector3(0.075f, 0.13f, 0.005f), VoxelKit.Glow(Hex("#7FD6FF"), 1.2f), false);
                    phone.gameObject.SetActive(false);
                    ped.phone = phone.gameObject;
                    if (police)
                    {
                        // Pistolet de service (sorti seulement quand il tire)
                        var gun = new GameObject("Pistolet").transform;
                        gun.SetParent(elbow, false);
                        gun.localPosition = new Vector3(0, -0.3f, 0.07f);
                        gun.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        VoxelKit.Cube("Canon", gun, new Vector3(0, 0, 0.06f), new Vector3(0.05f, 0.06f, 0.2f), Hex("#1A1A1A"), false);
                        VoxelKit.Cube("Crosse", gun, new Vector3(0, -0.06f, -0.02f), new Vector3(0.045f, 0.11f, 0.06f), Hex("#2A2A2A"), false);
                        gun.gameObject.SetActive(false);
                        ped.copGun = gun.gameObject;
                    }
                }
            }
            // ---------- Tête ----------
            Rounded("Cou", t, new Vector3(0, 1.47f, 0), new Vector3(0.11f, 0.1f, 0.11f), skin, 0.02f);
            var head = Joint("Tete", t, new Vector3(0, 1.5f, 0));
            ped.head = head;
            if (smiley)
            {
                // Grosse boule jaune qui sourit
                Rounded("Boule", head, new Vector3(0, 0.25f, 0), new Vector3(0.52f, 0.5f, 0.48f), skin, 0.1f);
                foreach (float x in new[] { -0.1f, 0.1f })
                    VoxelKit.Cube("Oeil", head, new Vector3(x, 0.32f, 0.24f), new Vector3(0.06f, 0.11f, 0.02f), Hex("#1A1A1A"), false);
                VoxelKit.Cube("Sourire", head, new Vector3(0, 0.15f, 0.24f), new Vector3(0.22f, 0.04f, 0.02f), Hex("#1A1A1A"), false);
                VoxelKit.Cube("Sourire", head, new Vector3(-0.13f, 0.19f, 0.235f), new Vector3(0.04f, 0.06f, 0.02f), Hex("#1A1A1A"), false);
                VoxelKit.Cube("Sourire", head, new Vector3(0.13f, 0.19f, 0.235f), new Vector3(0.04f, 0.06f, 0.02f), Hex("#1A1A1A"), false);
                VoxelKit.Cube("Casquette", head, new Vector3(0, 0.52f, -0.02f), new Vector3(0.5f, 0.08f, 0.46f), Hex("#1B1D24"), false);
                VoxelKit.Cube("Visiere", head, new Vector3(0, 0.49f, 0.25f), new Vector3(0.4f, 0.03f, 0.14f), Hex("#1B1D24"), false);
            }
            else
            {
                Rounded("Crane", head, new Vector3(0, 0.2f, 0), new Vector3(0.38f, 0.4f, 0.36f), skin, 0.06f);
                VoxelKit.Cube("Nez", head, new Vector3(0, 0.17f, 0.19f), new Vector3(0.05f, 0.07f, 0.04f), skin * 0.9f, false);
                foreach (float x in new[] { -0.085f, 0.085f })
                {
                    if (shades) VoxelKit.Cube("Lunettes", head, new Vector3(x, 0.24f, 0.185f), new Vector3(0.13f, 0.07f, 0.02f), Hex("#111111"), false);
                    else VoxelKit.Cube("Oeil", head, new Vector3(x, 0.24f, 0.185f), new Vector3(0.04f, 0.05f, 0.01f), Hex("#1A1A1A"), false);
                    VoxelKit.Cube("Sourcil", head, new Vector3(x, 0.3f, 0.183f), new Vector3(0.09f, 0.02f, 0.01f), hair * 0.8f, false);
                }
                if (shades) VoxelKit.Cube("Pont", head, new Vector3(0, 0.25f, 0.185f), new Vector3(0.05f, 0.02f, 0.02f), Hex("#111111"), false);
                if (grey) VoxelKit.Cube("Moustache", head, new Vector3(0, 0.11f, 0.185f), new Vector3(0.14f, 0.04f, 0.02f), hair, false);
                VoxelKit.Cube("Bouche", head, new Vector3(0, 0.08f, 0.183f), new Vector3(0.1f, 0.025f, 0.01f), Hex("#8A3B3B"), false);

                int style = Random.Range(0, 4);
                if (police)
                {
                    // Casquette plate de policier, bandeau à damier et petit insigne
                    Color navy = Hex("#18213D");
                    VoxelKit.Cube("Casquette", head, new Vector3(0, 0.43f, 0), new Vector3(0.44f, 0.1f, 0.42f), navy, false);
                    VoxelKit.Cube("Bandeau", head, new Vector3(0, 0.37f, 0), new Vector3(0.41f, 0.05f, 0.39f), Hex("#E8E9EE"), false);
                    VoxelKit.Cube("Visiere", head, new Vector3(0, 0.36f, 0.23f), new Vector3(0.36f, 0.03f, 0.13f), Hex("#0C0F1A"), false);
                    VoxelKit.Cube("Plaque", head, new Vector3(0, 0.43f, 0.215f), new Vector3(0.07f, 0.06f, 0.01f), VoxelKit.Glow(Hex("#FFD23F"), 0.6f), false);
                }
                else if (cap)
                {
                    Color cc = Hex(Pick(Tops));
                    VoxelKit.Cube("Casquette", head, new Vector3(0, 0.42f, -0.01f), new Vector3(0.4f, 0.1f, 0.38f), cc, false);
                    VoxelKit.Cube("Visiere", head, new Vector3(0, 0.38f, 0.22f), new Vector3(0.32f, 0.03f, 0.14f), cc, false);
                }
                else if (hood)
                {
                    Rounded("Capuche", head, new Vector3(0, 0.24f, -0.03f), new Vector3(0.44f, 0.46f, 0.38f), top * 0.9f, 0.06f);
                }
                else if (style == 0)   // cheveux courts
                {
                    Rounded("Cheveux", head, new Vector3(0, 0.38f, -0.01f), new Vector3(0.4f, 0.08f, 0.38f), hair, 0.03f);
                    VoxelKit.Cube("Nuque", head, new Vector3(0, 0.28f, -0.17f), new Vector3(0.39f, 0.16f, 0.05f), hair, false);
                }
                else if (style == 1)   // cheveux longs
                {
                    Rounded("Cheveux", head, new Vector3(0, 0.38f, -0.01f), new Vector3(0.41f, 0.09f, 0.39f), hair, 0.03f);
                    VoxelKit.Cube("Longs", head, new Vector3(0, 0.12f, -0.17f), new Vector3(0.41f, 0.5f, 0.07f), hair, false);
                    VoxelKit.Cube("Meche", head, new Vector3(-0.19f, 0.2f, -0.04f), new Vector3(0.05f, 0.3f, 0.22f), hair, false);
                    VoxelKit.Cube("Meche", head, new Vector3(0.19f, 0.2f, -0.04f), new Vector3(0.05f, 0.3f, 0.22f), hair, false);
                }
                else if (style == 2)   // chignon
                {
                    Rounded("Cheveux", head, new Vector3(0, 0.38f, -0.01f), new Vector3(0.4f, 0.08f, 0.38f), hair, 0.03f);
                    Rounded("Chignon", head, new Vector3(0, 0.46f, -0.1f), new Vector3(0.16f, 0.14f, 0.16f), hair, 0.03f);
                    VoxelKit.Cube("Nuque", head, new Vector3(0, 0.28f, -0.17f), new Vector3(0.39f, 0.16f, 0.05f), hair, false);
                }
                // style 3 : crâne rasé
            }

            // Point d'exclamation de colère au-dessus de la tête (caché au départ)
            var bang = new GameObject("Colere").transform;
            bang.SetParent(root.transform, false);
            bang.localPosition = new Vector3(0, 2.35f * shape[1], 0);
            var red = VoxelKit.Glow(Hex("#FF2E3A"), 1.5f);
            VoxelKit.Cube("Barre", bang, new Vector3(0, 0.12f, 0), new Vector3(0.09f, 0.3f, 0.09f), red, false);
            VoxelKit.Cube("Point", bang, new Vector3(0, -0.12f, 0), new Vector3(0.09f, 0.09f, 0.09f), red, false);
            bang.gameObject.SetActive(false);
            ped.angryMark = bang.gameObject;

            // Pastille « LIVE » quand il diffuse en direct sur BlockTok (cachée au départ)
            var live = new GameObject("Live").transform;
            live.SetParent(root.transform, false);
            live.localPosition = new Vector3(0, 2.3f * shape[1], 0);
            VoxelKit.Cube("Pastille", live, Vector3.zero, new Vector3(0.42f, 0.16f, 0.04f), VoxelKit.Glow(Hex("#FF1744"), 2.2f), false);
            VoxelKit.Cube("Point", live, new Vector3(-0.14f, 0, 0.025f), new Vector3(0.06f, 0.06f, 0.01f), Color.white, false);
            foreach (float x in new[] { -0.04f, 0.03f, 0.1f, 0.16f })
                VoxelKit.Cube("Lettre", live, new Vector3(x, 0, 0.025f), new Vector3(0.025f, 0.09f, 0.01f), Color.white, false);
            live.gameObject.SetActive(false);
            ped.liveMark = live.gameObject;

            // Collision : une capsule « détecteur » (les voitures passent à travers mais le PNJ le sent)
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.radius = 0.35f;
            capsule.height = 1.8f * shape[1];
            capsule.center = new Vector3(0, capsule.height / 2f, 0);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            return ped;
        }

        static string Pick(string[] a) => a[Random.Range(0, a.Length)];
        static Color Hex(string h) => VoxelKit.Hex(h);

        static Transform Joint(string name, Transform parent, Vector3 pivot)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = pivot;
            return go;
        }

        static void Rounded(string name, Transform parent, Vector3 pos, Vector3 size, Color c, float bevel)
        {
            c.a = 1f;
            float b = bevel * 2f;
            VoxelKit.Cube(name, parent, pos, new Vector3(size.x, size.y - b, size.z - b), c, false);
            VoxelKit.Cube(name, parent, pos, new Vector3(size.x - b, size.y, size.z - b), c, false);
            VoxelKit.Cube(name, parent, pos, new Vector3(size.x - b, size.y - b, size.z), c, false);
        }
    }
}
