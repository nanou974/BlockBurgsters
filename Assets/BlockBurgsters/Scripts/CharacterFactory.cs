using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Fabrique un personnage provisoire en micro-voxels.
    /// Ici : Dylan « Glitch » Ramos, grand et maigre, chemise à carreaux et bretelles.
    /// Plus tard, on le remplacera par un vrai modèle fait dans MagicaVoxel.
    /// </summary>
    public static class CharacterFactory
    {
        public static PlayerController CreateDylan(Vector3 position)
        {
            var root = new GameObject("Dylan (joueur)");
            root.transform.position = position;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 2.0f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 1.0f, 0);
            cc.stepOffset = 0.4f;   // assez pour monter sur un trottoir
            cc.slopeLimit = 50f;

            var player = root.AddComponent<PlayerController>();
            var t = root.transform;

            Color skin = VoxelKit.Hex("#E8B48A");
            Color shirtA = VoxelKit.Hex("#3F6FD8"), shirtB = VoxelKit.Hex("#D8443F");
            Color pants = VoxelKit.Hex("#2E3440"), shoes = VoxelKit.Hex("#F2F2F2");
            Color hair = VoxelKit.Hex("#3B2A20"), strap = VoxelKit.Hex("#1F1F1F");

            // Jambes (pivot à la hanche pour pouvoir les balancer)
            player.leftLeg = Limb("JambeG", t, new Vector3(-0.13f, 0.95f, 0));
            player.rightLeg = Limb("JambeD", t, new Vector3(0.13f, 0.95f, 0));
            foreach (var leg in new[] { player.leftLeg, player.rightLeg })
            {
                VoxelKit.Cube("Pantalon", leg, new Vector3(0, -0.45f, 0), new Vector3(0.18f, 0.9f, 0.2f), pants, false);
                VoxelKit.Cube("Chaussure", leg, new Vector3(0, -0.9f, 0.05f), new Vector3(0.2f, 0.12f, 0.32f), shoes, false);
            }

            // Torse : chemise à carreaux (bandes alternées) rentrée dans le pantalon
            VoxelKit.Cube("Ceinture", t, new Vector3(0, 0.98f, 0), new Vector3(0.44f, 0.1f, 0.24f), pants, false);
            for (int i = 0; i < 5; i++)
                VoxelKit.Cube("Chemise", t, new Vector3(0, 1.08f + i * 0.1f, 0), new Vector3(0.42f, 0.1f, 0.22f),
                              i % 2 == 0 ? shirtA : shirtB, false);
            // Bretelles
            VoxelKit.Cube("Bretelle", t, new Vector3(-0.1f, 1.3f, -0.115f), new Vector3(0.05f, 0.5f, 0.02f), strap, false);
            VoxelKit.Cube("Bretelle", t, new Vector3(0.1f, 1.3f, -0.115f), new Vector3(0.05f, 0.5f, 0.02f), strap, false);
            VoxelKit.Cube("Bretelle", t, new Vector3(-0.1f, 1.3f, 0.115f), new Vector3(0.05f, 0.5f, 0.02f), strap, false);
            VoxelKit.Cube("Bretelle", t, new Vector3(0.1f, 1.3f, 0.115f), new Vector3(0.05f, 0.5f, 0.02f), strap, false);

            // Bras (pivot à l'épaule) avec de grosses mains
            player.leftArm = Limb("BrasG", t, new Vector3(-0.27f, 1.52f, 0));
            player.rightArm = Limb("BrasD", t, new Vector3(0.27f, 1.52f, 0));
            foreach (var arm in new[] { player.leftArm, player.rightArm })
            {
                VoxelKit.Cube("Manche", arm, new Vector3(0, -0.25f, 0), new Vector3(0.12f, 0.5f, 0.14f), shirtA, false);
                VoxelKit.Cube("Main", arm, new Vector3(0, -0.56f, 0), new Vector3(0.17f, 0.17f, 0.17f), skin, false);
            }

            // Grosse tête avec lunettes de geek
            VoxelKit.Cube("Cou", t, new Vector3(0, 1.62f, 0), new Vector3(0.12f, 0.08f, 0.12f), skin, false);
            VoxelKit.Cube("Tete", t, new Vector3(0, 1.86f, 0), new Vector3(0.46f, 0.42f, 0.42f), skin, false);
            VoxelKit.Cube("Cheveux", t, new Vector3(0, 2.1f, -0.02f), new Vector3(0.5f, 0.12f, 0.46f), hair, false);
            VoxelKit.Cube("Meche", t, new Vector3(0.1f, 2.14f, 0.2f), new Vector3(0.22f, 0.1f, 0.1f), hair, false);
            Color glasses = VoxelKit.Hex("#111111");
            VoxelKit.Cube("Lunettes", t, new Vector3(0, 1.9f, 0.215f), new Vector3(0.42f, 0.04f, 0.02f), glasses, false);
            VoxelKit.Cube("Verre", t, new Vector3(-0.11f, 1.88f, 0.215f), new Vector3(0.14f, 0.1f, 0.02f), glasses, false);
            VoxelKit.Cube("Verre", t, new Vector3(0.11f, 1.88f, 0.215f), new Vector3(0.14f, 0.1f, 0.02f), glasses, false);
            VoxelKit.Cube("Oeil", t, new Vector3(-0.11f, 1.88f, 0.228f), new Vector3(0.05f, 0.05f, 0.01f), Color.white, false);
            VoxelKit.Cube("Oeil", t, new Vector3(0.11f, 1.88f, 0.228f), new Vector3(0.05f, 0.05f, 0.01f), Color.white, false);
            VoxelKit.Cube("Bouche", t, new Vector3(0, 1.74f, 0.215f), new Vector3(0.16f, 0.03f, 0.02f), VoxelKit.Hex("#8A3B3B"), false);

            return player;
        }

        static Transform Limb(string name, Transform parent, Vector3 pivot)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = pivot;
            return go;
        }
    }
}
