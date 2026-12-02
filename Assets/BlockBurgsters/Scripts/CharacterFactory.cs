using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Fabrique un personnage provisoire en micro-voxels.
    /// Dylan « Glitch » Ramos : grand et maigre, chemise à carreaux et bretelles.
    /// Victor Blockmann : petit, trapu et ventru, costume beige.
    /// Chaque membre a deux articulations (épaule + coude, hanche + genou).
    /// Les formes sont « arrondies » en coupant les arêtes des cubes (biseau).
    /// Plus tard, on le remplacera par un vrai modèle fait dans MagicaVoxel.
    /// </summary>
    public static class CharacterFactory
    {
        public enum Hero { Dylan, Victor }

        public static PlayerController CreateDylan(Vector3 position) => CreatePlayer(position, Hero.Dylan);

        /// <summary>Le joueur : capsule de collision + contrôleur, puis le corps du personnage choisi.</summary>
        public static PlayerController CreatePlayer(Vector3 position, Hero hero)
        {
            var root = new GameObject("Joueur");
            root.transform.position = position;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 2.0f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 1.0f, 0);
            cc.stepOffset = 0.4f;   // assez pour monter sur un trottoir
            cc.slopeLimit = 50f;

            var player = root.AddComponent<PlayerController>();
            BuildBody(player, hero);
            return player;
        }

        /// <summary>Construit (ou reconstruit, au changement de personnage) le corps sous le joueur.</summary>
        public static void BuildBody(PlayerController player, Hero hero)
        {
            player.gameObject.name = hero == Hero.Victor ? "Victor (joueur)" : "Dylan (joueur)";
            if (hero == Hero.Victor) BuildVictor(player); else BuildDylan(player);
        }

        static void BuildDylan(PlayerController player)
        {
            var t = player.transform;

            Color skin = VoxelKit.Hex("#E8B48A"), skinDark = VoxelKit.Hex("#D69C72");
            var outfit = Wardrobe.Worn(Hero.Dylan);   // tenue achetée chez Fringues Cubik
            Color shirt = Wardrobe.C(outfit.main), check = Wardrobe.C(outfit.accent);
            Color pants = Wardrobe.C(outfit.pants), shoes = VoxelKit.Hex("#F2F2F2"), sole = VoxelKit.Hex("#C9CCD3");
            Color hair = VoxelKit.Hex("#3B2A20"), strap = VoxelKit.Hex("#1F1F1F"), buckle = VoxelKit.Hex("#C9A94A");

            // ---------- Jambes : hanche -> cuisse -> genou -> tibia -> chaussure ----------
            for (int side = -1; side <= 1; side += 2)
            {
                var hip = Joint(side < 0 ? "HancheG" : "HancheD", t, new Vector3(side * 0.11f, 0.95f, 0));
                Rounded("Cuisse", hip, new Vector3(0, -0.23f, 0), new Vector3(0.17f, 0.48f, 0.19f), pants, 0.03f);
                var knee = Joint("Genou", hip, new Vector3(0, -0.45f, 0));
                Rounded("Tibia", knee, new Vector3(0, -0.2f, 0), new Vector3(0.155f, 0.42f, 0.17f), pants, 0.03f);
                Rounded("Chaussure", knee, new Vector3(0, -0.4f, 0.05f), new Vector3(0.19f, 0.12f, 0.31f), shoes, 0.03f);
                VoxelKit.Cube("Semelle", knee, new Vector3(0, -0.455f, 0.05f), new Vector3(0.195f, 0.03f, 0.32f), sole, false);
                if (side < 0) { player.leftLeg = hip; player.leftKnee = knee; }
                else { player.rightLeg = hip; player.rightKnee = knee; }
            }

            // ---------- Bassin et torse ----------
            Rounded("Bassin", t, new Vector3(0, 0.96f, 0), new Vector3(0.4f, 0.14f, 0.22f), pants, 0.03f);
            VoxelKit.Cube("Ceinture", t, new Vector3(0, 1.04f, 0), new Vector3(0.41f, 0.06f, 0.23f), strap, false);
            VoxelKit.Cube("Boucle", t, new Vector3(0, 1.04f, 0.118f), new Vector3(0.07f, 0.05f, 0.01f), buckle, false, 0.8f);
            // Torse un peu plus large aux épaules qu'à la taille (chemise rentrée)
            Rounded("Taille", t, new Vector3(0, 1.15f, 0), new Vector3(0.38f, 0.18f, 0.21f), shirt, 0.04f);
            Rounded("Poitrine", t, new Vector3(0, 1.36f, 0), new Vector3(0.42f, 0.3f, 0.23f), shirt, 0.05f);
            // Carreaux : bandes rouges qui croisent sur le devant et le dos
            foreach (float z in new[] { 0.117f, -0.117f })
            {
                VoxelKit.Cube("Carreau", t, new Vector3(0, 1.3f, z), new Vector3(0.32f, 0.04f, 0.01f), check, false);
                VoxelKit.Cube("Carreau", t, new Vector3(0, 1.42f, z), new Vector3(0.32f, 0.04f, 0.01f), check, false);
                VoxelKit.Cube("Carreau", t, new Vector3(-0.09f, 1.36f, z), new Vector3(0.04f, 0.2f, 0.01f), check, false);
                VoxelKit.Cube("Carreau", t, new Vector3(0.09f, 1.36f, z), new Vector3(0.04f, 0.2f, 0.01f), check, false);
                float zw = Mathf.Sign(z) * 0.107f; // la taille est un peu plus fine
                VoxelKit.Cube("Carreau", t, new Vector3(0, 1.16f, zw), new Vector3(0.28f, 0.04f, 0.01f), check, false);
            }
            // Col de chemise
            VoxelKit.Cube("Col", t, new Vector3(0, 1.52f, 0.03f), new Vector3(0.2f, 0.05f, 0.16f), Color.white, false);
            // Bretelles (devant et dos), par-dessus les carreaux
            foreach (float x in new[] { -0.12f, 0.12f })
            {
                foreach (float sz in new[] { 1f, -1f })
                {
                    VoxelKit.Cube("Bretelle", t, new Vector3(x, 1.37f, sz * 0.123f), new Vector3(0.05f, 0.22f, 0.01f), strap, false);
                    VoxelKit.Cube("Bretelle", t, new Vector3(x, 1.165f, sz * 0.112f), new Vector3(0.05f, 0.19f, 0.01f), strap, false);
                    VoxelKit.Cube("Bretelle", t, new Vector3(x, 1.495f, sz * 0.09f), new Vector3(0.05f, 0.05f, 0.06f), strap, false);
                }
            }

            // ---------- Bras : épaule -> bras -> coude -> avant-bras -> grosse main ----------
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = Joint(side < 0 ? "EpauleG" : "EpauleD", t, new Vector3(side * 0.27f, 1.47f, 0));
                Rounded("Epaule", shoulder, new Vector3(0, 0, 0), new Vector3(0.15f, 0.14f, 0.16f), shirt, 0.03f);
                Rounded("Bras", shoulder, new Vector3(0, -0.15f, 0), new Vector3(0.12f, 0.3f, 0.13f), shirt, 0.025f);
                var elbow = Joint("Coude", shoulder, new Vector3(0, -0.29f, 0));
                // manches retroussées : avant-bras en peau
                VoxelKit.Cube("Revers", elbow, new Vector3(0, -0.02f, 0), new Vector3(0.13f, 0.05f, 0.14f), shirt, false);
                Rounded("AvantBras", elbow, new Vector3(0, -0.14f, 0), new Vector3(0.1f, 0.22f, 0.11f), skin, 0.02f);
                Rounded("Main", elbow, new Vector3(0, -0.31f, 0.01f), new Vector3(0.15f, 0.16f, 0.15f), skin, 0.035f);
                VoxelKit.Cube("Pouce", elbow, new Vector3(-side * 0.07f, -0.28f, 0.06f), new Vector3(0.05f, 0.08f, 0.05f), skin, false);
                if (side < 0) { player.leftArm = shoulder; player.leftElbow = elbow; }
                else { player.rightArm = shoulder; player.rightElbow = elbow; }
            }

            // ---------- Cou et tête (bien attachée !) ----------
            Rounded("Cou", t, new Vector3(0, 1.58f, 0), new Vector3(0.12f, 0.16f, 0.12f), skin, 0.02f);
            var head = Joint("Tete", t, new Vector3(0, 1.64f, 0)); // base de la tête
            Rounded("Crane", head, new Vector3(0, 0.21f, 0), new Vector3(0.44f, 0.42f, 0.4f), skin, 0.07f);
            Rounded("Machoire", head, new Vector3(0, 0.05f, 0.02f), new Vector3(0.34f, 0.1f, 0.34f), skin, 0.03f);
            // Oreilles et nez
            VoxelKit.Cube("Oreille", head, new Vector3(-0.23f, 0.2f, 0), new Vector3(0.04f, 0.1f, 0.07f), skinDark, false);
            VoxelKit.Cube("Oreille", head, new Vector3(0.23f, 0.2f, 0), new Vector3(0.04f, 0.1f, 0.07f), skinDark, false);
            VoxelKit.Cube("Nez", head, new Vector3(0, 0.17f, 0.215f), new Vector3(0.06f, 0.08f, 0.05f), skinDark, false);
            // Cheveux en bataille : calotte arrondie + mèches
            Rounded("Cheveux", head, new Vector3(0, 0.4f, -0.02f), new Vector3(0.47f, 0.1f, 0.44f), hair, 0.04f);
            VoxelKit.Cube("Nuque", head, new Vector3(0, 0.3f, -0.2f), new Vector3(0.44f, 0.18f, 0.06f), hair, false);
            VoxelKit.Cube("Patte", head, new Vector3(-0.215f, 0.3f, -0.05f), new Vector3(0.04f, 0.14f, 0.22f), hair, false);
            VoxelKit.Cube("Patte", head, new Vector3(0.215f, 0.3f, -0.05f), new Vector3(0.04f, 0.14f, 0.22f), hair, false);
            VoxelKit.Cube("Meche", head, new Vector3(0.08f, 0.44f, 0.16f), new Vector3(0.2f, 0.08f, 0.12f), hair, false);
            VoxelKit.Cube("Epi", head, new Vector3(-0.08f, 0.48f, -0.06f), new Vector3(0.06f, 0.08f, 0.06f), hair, false);
            // Lunettes de geek, yeux, sourcils, bouche
            Color frame = VoxelKit.Hex("#111111");
            VoxelKit.Cube("Pont", head, new Vector3(0, 0.25f, 0.205f), new Vector3(0.06f, 0.02f, 0.02f), frame, false);
            foreach (float x in new[] { -0.1f, 0.1f })
            {
                VoxelKit.Cube("Monture", head, new Vector3(x, 0.24f, 0.205f), new Vector3(0.15f, 0.12f, 0.02f), frame, false);
                VoxelKit.Cube("Verre", head, new Vector3(x, 0.24f, 0.212f), new Vector3(0.11f, 0.08f, 0.01f), VoxelKit.Hex("#DDEEFF"), false, 0.9f);
                VoxelKit.Cube("Oeil", head, new Vector3(x, 0.235f, 0.218f), new Vector3(0.04f, 0.05f, 0.01f), VoxelKit.Hex("#1A1A1A"), false);
                VoxelKit.Cube("Sourcil", head, new Vector3(x, 0.32f, 0.205f), new Vector3(0.1f, 0.025f, 0.02f), hair, false);
                VoxelKit.Cube("Branche", head, new Vector3(x > 0 ? 0.215f : -0.215f, 0.25f, 0.1f), new Vector3(0.015f, 0.02f, 0.2f), frame, false);
            }
            VoxelKit.Cube("Bouche", head, new Vector3(0.02f, 0.1f, 0.2f), new Vector3(0.14f, 0.03f, 0.02f), VoxelKit.Hex("#8A3B3B"), false);
            VoxelKit.Cube("Sourire", head, new Vector3(0.1f, 0.115f, 0.2f), new Vector3(0.03f, 0.03f, 0.02f), VoxelKit.Hex("#8A3B3B"), false);
        }

        /// <summary>
        /// Victor Blockmann, promoteur immobilier véreux : petit, trapu et ventru,
        /// costume beige trois pièces, cravate bordeaux, montre en or, crâne dégarni et grosse moustache.
        /// </summary>
        static void BuildVictor(PlayerController player)
        {
            var t = player.transform;
            Color skin = VoxelKit.Hex("#F0BE98"), skinDark = VoxelKit.Hex("#DDA27C");
            var outfit = Wardrobe.Worn(Hero.Victor);   // tenue achetée chez Fringues Cubik
            Color suit = Wardrobe.C(outfit.main), suitDark = Color.Lerp(suit, Color.black, 0.1f), shirt = Wardrobe.C(outfit.pants);
            Color tie = Wardrobe.C(outfit.accent), shoes = VoxelKit.Hex("#5A3420"), sole = VoxelKit.Hex("#3A2214");
            Color hair = VoxelKit.Hex("#9A9590"), gold = VoxelKit.Hex("#E0B23A");

            // ---------- Jambes courtes ----------
            for (int side = -1; side <= 1; side += 2)
            {
                var hip = Joint(side < 0 ? "HancheG" : "HancheD", t, new Vector3(side * 0.14f, 0.86f, 0));
                Rounded("Cuisse", hip, new Vector3(0, -0.21f, 0), new Vector3(0.22f, 0.44f, 0.24f), suit, 0.03f);
                var knee = Joint("Genou", hip, new Vector3(0, -0.41f, 0));
                Rounded("Tibia", knee, new Vector3(0, -0.18f, 0), new Vector3(0.2f, 0.38f, 0.21f), suit, 0.03f);
                Rounded("Chaussure", knee, new Vector3(0, -0.37f, 0.05f), new Vector3(0.21f, 0.11f, 0.32f), shoes, 0.03f);
                VoxelKit.Cube("Semelle", knee, new Vector3(0, -0.42f, 0.05f), new Vector3(0.215f, 0.03f, 0.33f), sole, false);
                if (side < 0) { player.leftLeg = hip; player.leftKnee = knee; }
                else { player.rightLeg = hip; player.rightKnee = knee; }
            }

            // ---------- Bassin, gros ventre et torse large ----------
            Rounded("Bassin", t, new Vector3(0, 0.88f, 0), new Vector3(0.52f, 0.16f, 0.3f), suit, 0.04f);
            Rounded("Ventre", t, new Vector3(0, 1.06f, 0.04f), new Vector3(0.56f, 0.3f, 0.42f), suit, 0.08f);
            Rounded("Poitrine", t, new Vector3(0, 1.3f, 0), new Vector3(0.58f, 0.28f, 0.34f), suit, 0.06f);
            // Gilet et chemise visibles dans l'ouverture de la veste
            VoxelKit.Cube("Chemise", t, new Vector3(0, 1.33f, 0.172f), new Vector3(0.16f, 0.24f, 0.01f), shirt, false);
            VoxelKit.Cube("Gilet", t, new Vector3(0, 1.1f, 0.252f), new Vector3(0.2f, 0.22f, 0.01f), suitDark, false);
            VoxelKit.Cube("Cravate", t, new Vector3(0, 1.32f, 0.18f), new Vector3(0.06f, 0.22f, 0.01f), tie, false);
            VoxelKit.Cube("Cravate", t, new Vector3(0, 1.17f, 0.259f), new Vector3(0.07f, 0.1f, 0.01f), tie, false);
            VoxelKit.Cube("Noeud", t, new Vector3(0, 1.44f, 0.18f), new Vector3(0.07f, 0.05f, 0.02f), tie, false);
            foreach (float x in new[] { -0.13f, 0.13f })
                VoxelKit.Cube("Revers", t, new Vector3(x, 1.36f, 0.175f), new Vector3(0.09f, 0.18f, 0.01f), suitDark, false);
            for (int b = 0; b < 3; b++)
                VoxelKit.Cube("Bouton", t, new Vector3(0.06f, 1.0f + b * 0.07f, 0.256f), new Vector3(0.025f, 0.025f, 0.01f), VoxelKit.Hex("#6B5A3A"), false);
            VoxelKit.Cube("Pochette", t, new Vector3(-0.19f, 1.36f, 0.175f), new Vector3(0.08f, 0.03f, 0.01f), tie, false);
            VoxelKit.Cube("Col", t, new Vector3(0, 1.45f, 0.04f), new Vector3(0.24f, 0.05f, 0.22f), shirt, false);

            // ---------- Bras épais ----------
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = Joint(side < 0 ? "EpauleG" : "EpauleD", t, new Vector3(side * 0.34f, 1.4f, 0));
                Rounded("Epaule", shoulder, Vector3.zero, new Vector3(0.18f, 0.16f, 0.2f), suit, 0.04f);
                Rounded("Bras", shoulder, new Vector3(0, -0.14f, 0), new Vector3(0.15f, 0.28f, 0.16f), suit, 0.03f);
                var elbow = Joint("Coude", shoulder, new Vector3(0, -0.27f, 0));
                Rounded("AvantBras", elbow, new Vector3(0, -0.11f, 0), new Vector3(0.14f, 0.2f, 0.15f), suit, 0.03f);
                VoxelKit.Cube("Manchette", elbow, new Vector3(0, -0.22f, 0), new Vector3(0.12f, 0.04f, 0.13f), shirt, false);
                Rounded("Main", elbow, new Vector3(0, -0.3f, 0.01f), new Vector3(0.15f, 0.15f, 0.15f), skin, 0.035f);
                VoxelKit.Cube("Pouce", elbow, new Vector3(-side * 0.07f, -0.27f, 0.06f), new Vector3(0.05f, 0.08f, 0.05f), skin, false);
                if (side < 0)
                {
                    VoxelKit.Cube("Montre", elbow, new Vector3(0, -0.215f, 0), new Vector3(0.135f, 0.035f, 0.145f), gold, false, 0.9f);
                    player.leftArm = shoulder; player.leftElbow = elbow;
                }
                else
                {
                    VoxelKit.Cube("Chevaliere", elbow, new Vector3(side * 0.07f, -0.33f, 0.05f), new Vector3(0.03f, 0.03f, 0.04f), gold, false, 0.9f);
                    player.rightArm = shoulder; player.rightElbow = elbow;
                }
            }

            // ---------- Tête ronde, double menton, crâne dégarni ----------
            Rounded("Cou", t, new Vector3(0, 1.49f, 0), new Vector3(0.18f, 0.1f, 0.18f), skin, 0.03f);
            var head = Joint("Tete", t, new Vector3(0, 1.52f, 0));
            Rounded("Crane", head, new Vector3(0, 0.22f, 0), new Vector3(0.46f, 0.42f, 0.42f), skin, 0.08f);
            Rounded("Menton", head, new Vector3(0, 0.04f, 0.04f), new Vector3(0.38f, 0.1f, 0.36f), skin, 0.04f);
            VoxelKit.Cube("Oreille", head, new Vector3(-0.24f, 0.2f, 0), new Vector3(0.04f, 0.11f, 0.08f), skinDark, false);
            VoxelKit.Cube("Oreille", head, new Vector3(0.24f, 0.2f, 0), new Vector3(0.04f, 0.11f, 0.08f), skinDark, false);
            VoxelKit.Cube("Nez", head, new Vector3(0, 0.18f, 0.225f), new Vector3(0.08f, 0.09f, 0.06f), VoxelKit.Hex("#E39A80"), false);
            // Couronne de cheveux gris sur les côtés et derrière (le dessus est chauve et brillant)
            VoxelKit.Cube("Nuque", head, new Vector3(0, 0.27f, -0.205f), new Vector3(0.44f, 0.16f, 0.05f), hair, false);
            VoxelKit.Cube("Tempe", head, new Vector3(-0.225f, 0.28f, -0.04f), new Vector3(0.04f, 0.13f, 0.28f), hair, false);
            VoxelKit.Cube("Tempe", head, new Vector3(0.225f, 0.28f, -0.04f), new Vector3(0.04f, 0.13f, 0.28f), hair, false);
            VoxelKit.Cube("Calvitie", head, new Vector3(0, 0.432f, 0), new Vector3(0.34f, 0.01f, 0.3f), VoxelKit.Hex("#F8D2B2"), false, 0.7f);
            // Yeux plissés, sourcils broussailleux, grosse moustache, cigare
            foreach (float x in new[] { -0.1f, 0.1f })
            {
                VoxelKit.Cube("Oeil", head, new Vector3(x, 0.255f, 0.212f), new Vector3(0.06f, 0.03f, 0.01f), VoxelKit.Hex("#1A1A1A"), false);
                VoxelKit.Cube("Sourcil", head, new Vector3(x, 0.31f, 0.212f), new Vector3(0.12f, 0.04f, 0.02f), hair, false);
            }
            VoxelKit.Cube("Moustache", head, new Vector3(0, 0.12f, 0.225f), new Vector3(0.26f, 0.06f, 0.04f), hair, false);
            VoxelKit.Cube("Moustache", head, new Vector3(-0.12f, 0.1f, 0.222f), new Vector3(0.06f, 0.06f, 0.04f), hair, false);
            VoxelKit.Cube("Moustache", head, new Vector3(0.12f, 0.1f, 0.222f), new Vector3(0.06f, 0.06f, 0.04f), hair, false);
            VoxelKit.Cube("Cigare", head, new Vector3(0.08f, 0.075f, 0.28f), new Vector3(0.035f, 0.035f, 0.14f), VoxelKit.Hex("#6B4226"), false);
            var ember = VoxelKit.Cube("Braise", head, new Vector3(0.08f, 0.075f, 0.355f), new Vector3(0.036f, 0.036f, 0.015f), VoxelKit.Glow(VoxelKit.Hex("#FF6A1A"), 3f), false);
            ember.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Point d'articulation vide (on tourne ce point pour plier le membre).</summary>
        static Transform Joint(string name, Transform parent, Vector3 pivot)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = pivot;
            return go;
        }

        /// <summary>
        /// Cube aux arêtes coupées : 3 boîtes croisées, chacune raccourcie de « bevel »
        /// sur deux axes. Vu de n'importe quel côté, les coins sont arrondis.
        /// </summary>
        static void Rounded(string name, Transform parent, Vector3 pos, Vector3 size, Color c, float bevel)
        {
            float b = bevel * 2f;
            VoxelKit.Cube(name, parent, pos, new Vector3(size.x, size.y - b, size.z - b), c, false);
            VoxelKit.Cube(name, parent, pos, new Vector3(size.x - b, size.y, size.z - b), c, false);
            VoxelKit.Cube(name, parent, pos, new Vector3(size.x - b, size.y - b, size.z), c, false);
        }
    }
}
