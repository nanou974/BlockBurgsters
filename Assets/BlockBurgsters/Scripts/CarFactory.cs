using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Fabrique des voitures provisoires en micro-voxels.
    /// Modèles 100 % originaux (voir la direction artistique).
    /// </summary>
    public static class CarFactory
    {
        /// <summary>« La Fulmina » : petite sportive rose bonbon, rapide et nerveuse.</summary>
        public static CarController CreateSportsCar(Vector3 position, float yaw)
        {
            var car = CreateBase("Fulmina (sportive)", position, yaw, new Vector3(1.9f, 0.7f, 4.3f));
            Transform t = car.transform;
            Color body = VoxelKit.Hex("#FF4F9A"), dark = VoxelKit.Hex("#1B1D24");
            Color glass = VoxelKit.Hex("#1E3A5C");

            // Carrosserie basse et allongée
            VoxelKit.Cube("Caisse", t, new Vector3(0, 0.62f, 0), new Vector3(1.9f, 0.45f, 4.3f), body, false, 0.7f);
            VoxelKit.Cube("Capot", t, new Vector3(0, 0.9f, 1.25f), new Vector3(1.8f, 0.12f, 1.6f), body, false, 0.7f);
            VoxelKit.Cube("Habitacle", t, new Vector3(0, 1.05f, -0.25f), new Vector3(1.55f, 0.45f, 1.9f), glass, false, 0.9f);
            VoxelKit.Cube("Toit", t, new Vector3(0, 1.3f, -0.35f), new Vector3(1.45f, 0.08f, 1.3f), body, false, 0.7f);
            VoxelKit.Cube("Aileron", t, new Vector3(0, 1.15f, -2.05f), new Vector3(1.8f, 0.08f, 0.35f), dark, false);
            VoxelKit.Cube("PiedAileron", t, new Vector3(-0.6f, 0.98f, -2.0f), new Vector3(0.08f, 0.3f, 0.12f), dark, false);
            VoxelKit.Cube("PiedAileron", t, new Vector3(0.6f, 0.98f, -2.0f), new Vector3(0.08f, 0.3f, 0.12f), dark, false);
            Lights(t, 2.16f, -2.16f, 0.7f, 0.65f);

            var c = Wheels(car, t, 0.82f, 1.35f, 0.38f);
            c.maxSpeed = 36f;       // ~130 km/h
            c.acceleration = 16f;
            c.steerAngle = 100f;
            c.grip = 7f;
            return c;
        }

        /// <summary>« La Pétoche » : vieille guimbarde vert pomme, lente mais attachante.</summary>
        public static CarController CreateOldCar(Vector3 position, float yaw)
        {
            var car = CreateBase("Petoche (guimbarde)", position, yaw, new Vector3(1.7f, 1.2f, 3.4f));
            Transform t = car.transform;
            Color body = VoxelKit.Hex("#A6D96A"), roof = VoxelKit.Hex("#F3EFD8");
            Color glass = VoxelKit.Hex("#5C7C8F"), rust = VoxelKit.Hex("#B5653A");

            // Carrosserie haute et bombée
            VoxelKit.Cube("Caisse", t, new Vector3(0, 0.75f, 0), new Vector3(1.7f, 0.65f, 3.4f), body, false, 0.3f);
            VoxelKit.Cube("Habitacle", t, new Vector3(0, 1.35f, -0.15f), new Vector3(1.5f, 0.6f, 2.0f), glass, false, 0.6f);
            VoxelKit.Cube("Toit", t, new Vector3(0, 1.7f, -0.15f), new Vector3(1.55f, 0.12f, 2.05f), roof, false);
            VoxelKit.Cube("Rouille", t, new Vector3(0.86f, 0.6f, -1.0f), new Vector3(0.02f, 0.25f, 0.4f), rust, false);
            VoxelKit.Cube("ParChocs", t, new Vector3(0, 0.45f, 1.75f), new Vector3(1.75f, 0.15f, 0.1f), VoxelKit.Hex("#C8CCD2"), false, 0.8f);
            VoxelKit.Cube("ParChocs", t, new Vector3(0, 0.45f, -1.75f), new Vector3(1.75f, 0.15f, 0.1f), VoxelKit.Hex("#C8CCD2"), false, 0.8f);
            Lights(t, 1.71f, -1.71f, 0.85f, 0.55f);

            var c = Wheels(car, t, 0.75f, 1.1f, 0.4f);
            c.maxSpeed = 20f;       // ~70 km/h
            c.acceleration = 8f;
            c.steerAngle = 85f;
            c.grip = 5f;
            c.wheelBase = new Vector2(0.75f, 1.1f);
            return c;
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

        static void Lights(Transform t, float front, float back, float y, float x)
        {
            var head = VoxelKit.Glow(VoxelKit.Hex("#FFF6D0"), 2f);
            var tail = VoxelKit.Glow(VoxelKit.Hex("#FF2A3A"), 2f);
            VoxelKit.Cube("Phare", t, new Vector3(-x, y, front), new Vector3(0.35f, 0.15f, 0.05f), head, false);
            VoxelKit.Cube("Phare", t, new Vector3(x, y, front), new Vector3(0.35f, 0.15f, 0.05f), head, false);
            VoxelKit.Cube("Feu", t, new Vector3(-x, y, back), new Vector3(0.35f, 0.12f, 0.05f), tail, false);
            VoxelKit.Cube("Feu", t, new Vector3(x, y, back), new Vector3(0.35f, 0.12f, 0.05f), tail, false);
        }

        static CarController Wheels(GameObject car, Transform t, float x, float z, float radius)
        {
            var c = car.AddComponent<CarController>();
            c.wheelRadius = radius;
            c.wheelBase = new Vector2(x, z);
            var wheels = new Transform[4];
            Color tire = VoxelKit.Hex("#16171B"), rim = VoxelKit.Hex("#D9DCE2");
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -x : x;
                float sz = (i < 2) ? z : -z;
                var pivot = new GameObject(i < 2 ? "RoueAvant" : "RoueArriere").transform;
                pivot.SetParent(t, false);
                pivot.localPosition = new Vector3(sx, radius, sz);
                VoxelKit.Cube("Pneu", pivot, Vector3.zero, new Vector3(0.3f, radius * 2, radius * 2), tire, false);
                VoxelKit.Cube("Jante", pivot, new Vector3(sx > 0 ? 0.13f : -0.13f, 0, 0),
                              new Vector3(0.06f, radius, radius), rim, false, 0.8f);
                wheels[i] = pivot;
            }
            c.allWheels = wheels;
            c.frontWheels = new[] { wheels[0], wheels[1] };
            return c;
        }
    }
}
