using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>Roquette du « Gros Pétard » : file tout droit en laissant une traînée de fumée, et explose au premier contact.</summary>
    public class Rocket : MonoBehaviour
    {
        Vector3 velocity;
        Transform shooter;
        float life, smokeTimer;
        float radius;

        public static void Launch(Vector3 from, Vector3 dir, Transform shooter, float blastRadius)
        {
            var go = new GameObject("Roquette");
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dir));
            VoxelKit.Cube("Corps", go.transform, Vector3.zero, new Vector3(0.09f, 0.09f, 0.45f), VoxelKit.Hex("#5A6B3A"), false);
            VoxelKit.Cube("Ogive", go.transform, new Vector3(0, 0, 0.26f), new Vector3(0.07f, 0.07f, 0.1f), VoxelKit.Hex("#E2401A"), false);
            var flame = VoxelKit.Cube("Flamme", go.transform, new Vector3(0, 0, -0.3f), new Vector3(0.08f, 0.08f, 0.18f), VoxelKit.Glow(VoxelKit.Hex("#FFC23A"), 6f), false);
            flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = VoxelKit.Hex("#FFB050"); l.range = 6f; l.intensity = 3f;
            var r = go.AddComponent<Rocket>();
            r.velocity = dir.normalized * 48f;
            r.shooter = shooter;
            r.radius = blastRadius;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            Vector3 step = velocity * dt;
            foreach (var h in Physics.RaycastAll(transform.position, step.normalized, step.magnitude + 0.2f, ~0, QueryTriggerInteraction.Collide))
            {
                if (shooter != null && h.transform.IsChildOf(shooter)) continue;
                if (h.collider.isTrigger && h.collider.GetComponentInParent<Pedestrian>() == null) continue;
                Boom(h.point - step.normalized * 0.2f);
                return;
            }
            transform.position += step;
            velocity += Vector3.down * 1.5f * dt;   // elle pique très légèrement
            transform.rotation = Quaternion.LookRotation(velocity);
            if ((smokeTimer -= dt) <= 0f)
            {
                smokeTimer = 0.025f;
                TireSmoke.Spawn(transform.position - transform.forward * 0.4f, VoxelKit.Hex("#CFCBC5"), 0.7f);
            }
            if (life > 5f) Boom(transform.position);
        }

        void Boom(Vector3 at)
        {
            Explosion.Spawn(at, radius, 1.3f, shooter);
            Destroy(gameObject);
        }
    }

    /// <summary>Grenade « Pétard-Cube » : lancée en cloche, elle rebondit puis explose au bout de 3 s.</summary>
    public class Grenade : MonoBehaviour
    {
        Transform shooter;
        float fuse = 3f, blinkTimer;
        float radius;
        Renderer lamp;

        public static void Throw(Vector3 from, Vector3 velocity, Transform shooter, float blastRadius)
        {
            var go = VoxelKit.Cube("Grenade", null, from, Vector3.one * 0.16f, VoxelKit.Hex("#3E4A2E"), true);
            var lampGo = VoxelKit.Cube("Voyant", go.transform, new Vector3(0, 0.55f, 0), Vector3.one * 0.35f, VoxelKit.Glow(VoxelKit.Hex("#FF2A3A"), 4f), false);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.6f;
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var col = go.GetComponent<Collider>();
            col.material = new PhysicsMaterial("Grenade") { bounciness = 0.4f, dynamicFriction = 0.6f, staticFriction = 0.6f };
            if (shooter != null)
                foreach (var c in shooter.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(col, c);
            var g = go.AddComponent<Grenade>();
            g.shooter = shooter;
            g.radius = blastRadius;
            g.lamp = lampGo.GetComponent<Renderer>();
        }

        void Update()
        {
            fuse -= Time.deltaTime;
            // Le voyant clignote de plus en plus vite
            if ((blinkTimer -= Time.deltaTime) <= 0f)
            {
                blinkTimer = Mathf.Lerp(0.06f, 0.4f, fuse / 3f);
                if (lamp != null) lamp.enabled = !lamp.enabled;
            }
            if (fuse <= 0f)
            {
                Explosion.Spawn(transform.position + Vector3.up * 0.2f, radius, 1.1f, shooter);
                Destroy(gameObject);
            }
        }
    }
}
