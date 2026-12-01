using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Explosions (avion qui s'écrase, et plus tard grenades, roquettes, voitures en feu) :
    /// boule de feu en voxels, éclair de lumière, débris, souffle et dégâts autour.
    /// </summary>
    public static class Explosion
    {
        public static void Spawn(Vector3 pos, float radius, float power, Transform source)
        {
            // Son : vrai enregistrement si présent, sinon un gros boum grave
            var clip = SoundBank.Rec("explosion");
            if (clip != null) SoundBank.PlayAt(clip, pos, 1f, Random.Range(0.9f, 1.05f), 0.2f);
            else SoundBank.PlayAt(SoundBank.Thud(), pos, 1f, 0.35f, 0.2f);

            var fx = new GameObject("Explosion");
            fx.transform.position = pos;
            fx.AddComponent<ExplosionFx>().Init(radius);

            // Souffle et dégâts
            bool hurtPlayer = false;
            var hitCars = new System.Collections.Generic.HashSet<CarController>();
            foreach (var col in Physics.OverlapSphere(pos, radius, ~0, QueryTriggerInteraction.Collide))
            {
                // (ClosestPoint ne marche pas sur le sol en maillage : on prend sa boîte englobante)
                var mc = col as MeshCollider;
                Vector3 cp = mc != null && !mc.convex ? col.bounds.ClosestPoint(pos) : col.ClosestPoint(pos);
                float d = Vector3.Distance(cp, pos);
                float k = 1f - Mathf.Clamp01(d / radius);
                var ped = col.GetComponentInParent<Pedestrian>();
                if (ped != null) { ped.TakeShot(40f + 160f * k * power, ped.transform.position - pos, source); continue; }
                if (col.isTrigger) continue;
                var car = col.GetComponentInParent<CarController>();
                var rb = col.attachedRigidbody;
                if (rb != null && !rb.isKinematic)
                    rb.AddExplosionForce(rb.mass * 9f * power, pos, radius * 1.3f, 1.5f, ForceMode.Impulse);
                if (car != null && car.ai != null && k > 0.3f) car.ai.Crash(pos);
                // Les véhicules proches prennent feu… et peuvent sauter à leur tour (réaction en chaîne)
                if (car != null && hitCars.Add(car)) car.TakeDamage(30f + 150f * k * power, source);
                var player = col.GetComponentInParent<PlayerController>();
                if (player != null && player.CurrentCar == null && !hurtPlayer)
                {
                    hurtPlayer = true;
                    player.TakeHit(player.transform.position - pos);
                    if (PlayerHealth.I != null) PlayerHealth.I.Damage(20f + 100f * k * power, pos);
                }
            }
            Pedestrian.Gunshot(pos, source);
            // Une explosion causée par le joueur : la police arrive (2 étoiles)
            var me = Object.FindFirstObjectByType<PlayerController>();
            if (me != null && source != null && (source == me.transform || (me.CurrentCar != null && source == me.CurrentCar.transform)))
                Wanted.Crime(pos, 2);
            Pedestrian.Spectacle(pos, 40f);

            var cam = Object.FindFirstObjectByType<ThirdPersonCamera>();
            if (cam != null)
            {
                float dist = Vector3.Distance(cam.transform.position, pos);
                cam.Shake(Mathf.Clamp01(1f - dist / 60f) * 0.6f * power);
            }
        }
    }

    /// <summary>Boule de feu qui grossit puis s'éteint, éclair de lumière et débris.</summary>
    public class ExplosionFx : MonoBehaviour
    {
        Transform[] balls;
        Vector3[] dirs;
        Light flash;
        float t, radius;

        public void Init(float r)
        {
            radius = r;
            int n = 14;
            balls = new Transform[n];
            dirs = new Vector3[n];
            string[] colors = { "#FFF2A8", "#FFC23A", "#FF7A1A", "#E2401A", "#3A3330" };
            for (int i = 0; i < n; i++)
            {
                Color c = VoxelKit.Hex(colors[Mathf.Min(i / 3, colors.Length - 1)]);
                var mat = i < 12 ? VoxelKit.Glow(c, 4f - i * 0.25f) : VoxelKit.Solid(c);
                var b = VoxelKit.Cube("Flamme", transform, Vector3.zero, Vector3.one * 0.3f, mat, false);
                b.transform.localRotation = Random.rotation;
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                balls[i] = b.transform;
                dirs[i] = (Random.onUnitSphere + Vector3.up * 0.6f).normalized * Random.Range(0.3f, 1f);
            }
            flash = gameObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = VoxelKit.Hex("#FFB050");
            flash.range = r * 4f;
            flash.intensity = 12f;
            // Débris qui volent
            for (int i = 0; i < 10; i++)
            {
                var d = VoxelKit.Cube("Debris", null, transform.position + Random.insideUnitSphere, Vector3.one * Random.Range(0.12f, 0.35f),
                                      VoxelKit.Hex(i % 2 == 0 ? "#2A2624" : "#5A5450"), false);
                var rb = d.AddComponent<Rigidbody>();
                rb.mass = 5f;
                d.AddComponent<BoxCollider>();
                rb.linearVelocity = (Random.onUnitSphere + Vector3.up) * Random.Range(6f, 14f);
                rb.angularVelocity = Random.insideUnitSphere * 10f;
                Destroy(d, Random.Range(4f, 7f));
            }
            Destroy(gameObject, 1.6f);
        }

        void Update()
        {
            t += Time.deltaTime;
            float grow = Mathf.Clamp01(t / 0.35f);
            float fade = Mathf.Clamp01((t - 0.4f) / 1.1f);
            for (int i = 0; i < balls.Length; i++)
            {
                balls[i].localPosition = dirs[i] * radius * 0.55f * grow + Vector3.up * t * 2f;
                float s = radius * 0.45f * Mathf.Sin(grow * Mathf.PI * 0.5f) * (1f - fade) * (0.6f + 0.4f * dirs[i].magnitude);
                balls[i].localScale = Vector3.one * Mathf.Max(0.01f, s);
            }
            flash.intensity = 12f * (1f - Mathf.Clamp01(t / 0.6f));
        }
    }

    /// <summary>Feu qui brûle sur une épave pendant un moment (flammes voxel qui dansent + fumée).</summary>
    public class Fire : MonoBehaviour
    {
        Transform[] flames;
        float life, t, smokeTimer;
        Light glow;

        public static Fire Attach(Transform parent, Vector3 localPos, float duration)
        {
            var go = new GameObject("Feu");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var f = go.AddComponent<Fire>();
            f.life = duration;
            f.Build();
            return f;
        }

        void Build()
        {
            flames = new Transform[6];
            for (int i = 0; i < flames.Length; i++)
            {
                var c = VoxelKit.Hex(i % 3 == 0 ? "#FFD34A" : i % 3 == 1 ? "#FF8A1E" : "#F2461C");
                var b = VoxelKit.Cube("Flamme", transform, new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.6f, 0.6f)),
                                      Vector3.one * 0.4f, VoxelKit.Glow(c, 3f), false);
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                flames[i] = b.transform;
            }
            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = VoxelKit.Hex("#FF9040");
            glow.range = 9f;
            glow.intensity = 3f;
            var loop = SoundBank.Rec("feu");
            if (loop != null) SoundBank.AddLoop(gameObject, loop, 0.5f, 3f, 40f);
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01((t - life + 3f) / 3f);   // s'éteint sur les 3 dernières secondes
            for (int i = 0; i < flames.Length; i++)
            {
                float w = Mathf.PerlinNoise(t * 4f, i * 1.7f);
                var p = flames[i].localPosition;
                p.y = 0.2f + w * 0.6f;
                flames[i].localPosition = p;
                flames[i].localScale = new Vector3(0.35f, 0.5f + w * 0.7f, 0.35f) * k;
                flames[i].rotation = Quaternion.Euler(0f, t * 90f + i * 40f, 0f);
            }
            glow.intensity = (2.5f + Mathf.PerlinNoise(t * 6f, 0.3f) * 2f) * k;
            if ((smokeTimer -= Time.deltaTime) <= 0f && k > 0.2f)
            {
                smokeTimer = 0.12f;
                TireSmoke.Spawn(transform.position + Vector3.up * 1.2f);
            }
            if (t > life) Destroy(gameObject);
        }
    }
}
