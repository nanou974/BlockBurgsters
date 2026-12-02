using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les voitures garées : dans les places de stationnement le long de certains trottoirs de la ville,
    /// dans les allées des maisons et sur les parkings. Elles n'apparaissent qu'autour du joueur (sinon
    /// la ville serait trop lourde), et on peut les voler comme n'importe quelle voiture.
    /// </summary>
    public class ParkedCars : MonoBehaviour
    {
        /// <summary>Distance entre le bord du trottoir et le milieu d'une voiture garée.</summary>
        public const float BayOffset = 1.35f;
        const float BayLength = 5.8f, SpawnRadius = 130f, DespawnRadius = 190f;

        class Spot
        {
            public Vector2 p; public float yaw; public bool rich;
            public int seed;
            public CarController car; public Vector3 home;
            public bool away;   // la voiture est partie (volée, détruite) : on attend que le joueur s'éloigne
        }

        static readonly List<Spot> spots = new List<Spot>();
        static Material pad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { spots.Clear(); pad = null; }

        static void Add(Vector2 p, float yaw, bool rich, int seed) => spots.Add(new Spot { p = p, yaw = yaw, rich = rich, seed = seed });

        // ---------------- Les emplacements ----------------

        /// <summary>L'allée d'une maison (dalle claire), avec souvent la voiture de la famille, le nez vers la rue.</summary>
        public static void Driveway(Transform parent, Vector2 p, float yaw, System.Random rnd, bool rich = false)
        {
            if (pad == null) pad = VoxelKit.Solid(VoxelKit.Hex("#C9C4BA"));
            if (!rich)
            {
                var g = VoxelKit.Cube("Allee", parent, new Vector3(p.x, CityTerrain.Height(p.x, p.y) + 0.03f, p.y), new Vector3(2.8f, 0.06f, 5.6f), Color.white, false);
                g.GetComponent<Renderer>().sharedMaterial = pad;
                g.transform.rotation = CityTerrain.Tilt(p.x, p.y, yaw);
            }
            if (rnd.NextDouble() < (rich ? 0.8 : 0.6)) Add(p, yaw, rich, rnd.Next());
        }

        /// <summary>
        /// Les places le long des trottoirs de la ville : sur environ une rue sur deux (d'un côté ou des deux),
        /// une file de places peintes entre le trottoir et la voie de circulation.
        /// </summary>
        public static void CityCurbs(Transform parent, float road)
        {
            var root = new GameObject("Places de stationnement").transform;
            root.SetParent(parent, false);
            var rnd = new System.Random(77);
            int n = CityGrid.N;
            Color white = VoxelKit.Hex("#F2F2EC");
            for (int axis = 0; axis < 2; axis++)            // 0 : rues nord-sud (en x), 1 : rues est-ouest (en z)
            {
                float[] A = axis == 0 ? CityGrid.X : CityGrid.Z, B = axis == 0 ? CityGrid.Z : CityGrid.X;
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j < n; j++)
                        foreach (int side in new[] { -1, 1 })
                        {
                            if ((side < 0 && i == 0) || (side > 0 && i == n)) continue;   // pas de trottoir côté extérieur
                            if (rnd.NextDouble() < 0.45) continue;
                            float c = A[i] + side * (road / 2f - BayOffset);                 // l'axe de la file
                            float s0 = B[j] + road / 2f + 4.5f, s1 = B[j + 1] - road / 2f - 4.5f;
                            int bays = Mathf.FloorToInt((s1 - s0) / BayLength);
                            if (bays < 2) continue;
                            float start = (s0 + s1) / 2f - bays * BayLength / 2f;
                            // Sens des voitures de ce côté (on roule à droite)
                            Vector2 nrm = axis == 0 ? new Vector2(side, 0f) : new Vector2(0f, side);
                            Vector2 dir = new Vector2(-nrm.y, nrm.x);
                            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                            Vector2 P(float along, float off) => axis == 0 ? new Vector2(c + off * side, along) : new Vector2(along, c + off * side);
                            int painted = 0;
                            for (int b = 0; b < bays; b++)
                            {
                                float mid = start + (b + 0.5f) * BayLength;
                                Vector2 q = P(mid, 0f);
                                if (CityGrid.AvenueDistance(q.x, q.y) < CityGrid.AvenueHalf + 4f) continue;
                                painted++;
                                // Les traits qui séparent les places
                                Mark(root, P(start + b * BayLength, 0f), new Vector3(0.12f, 0.02f, 2.5f), axis == 0 ? 90f : 0f, white);
                                if (b == bays - 1) Mark(root, P(start + bays * BayLength, 0f), new Vector3(0.12f, 0.02f, 2.5f), axis == 0 ? 90f : 0f, white);
                                // La ligne qui sépare les places de la voie
                                Mark(root, P(mid, -1.25f), new Vector3(0.12f, 0.02f, BayLength), axis == 0 ? 0f : 90f, white);
                                if (rnd.NextDouble() < 0.65) Add(q, yaw, false, rnd.Next());
                            }
                        }
            }
        }

        static void Mark(Transform parent, Vector2 p, Vector3 size, float yaw, Color c)
        {
            var m = VoxelKit.Cube("Place", parent, new Vector3(p.x, CityTerrain.Height(p.x, p.y) + 0.03f, p.y), size, c, false);
            m.transform.rotation = CityTerrain.Tilt(p.x, p.y, yaw);
        }

        /// <summary>Un petit parking au bout d'une route (disque de rayon r) : des voitures en épi tout autour.</summary>
        public static void Lot(Vector2 c, float r, Vector2 entry, int seed)
        {
            var rnd = new System.Random(seed);
            float a0 = Mathf.Atan2(entry.y, entry.x);
            foreach (float da in new[] { 100f, 140f, 180f, 220f, 260f })
            {
                float a = a0 + da * Mathf.Deg2Rad;
                Vector2 u = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 p = c + u * (r - 2.8f);
                float yaw = Mathf.Atan2(-u.x, -u.y) * Mathf.Rad2Deg;   // le nez vers le milieu
                if (rnd.NextDouble() < 0.75) Add(p, yaw, false, rnd.Next());
            }
        }

        // ---------------- Apparition autour du joueur ----------------

        float next;
        int spawnedThisTick;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.25f;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 me = cam.transform.position;
            spawnedThisTick = 0;
            foreach (var s in spots)
            {
                float dx = s.p.x - me.x, dz = s.p.y - me.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (s.car != null)
                {
                    bool moved = s.car.HasDriver || s.car.Wrecked || (s.car.transform.position - s.home).sqrMagnitude > 4f;
                    if (moved) { s.car = null; s.away = true; continue; }       // volée ou abîmée : elle vit sa vie
                    if (d > DespawnRadius) { Destroy(s.car.gameObject); s.car = null; }
                    continue;
                }
                if (s.away) { if (d > DespawnRadius + 20f) s.away = false; continue; }
                if (d < SpawnRadius && spawnedThisTick < 2) Spawn(s);
            }
        }

        void Spawn(Spot s)
        {
            float ground = CityTerrain.Height(s.p.x, s.p.y);
            float baseY = ground;
            if (Physics.Raycast(new Vector3(s.p.x, ground + 5f, s.p.y), Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.point.y - ground > 1.6f) { s.away = true; return; }   // quelque chose est posé là (arbre, abri…)
                baseY = Mathf.Max(ground, hit.point.y);
            }
            var rot = Quaternion.Euler(0f, s.yaw, 0f);
            Vector3 at = new Vector3(s.p.x, baseY, s.p.y);
            if (Physics.CheckBox(at + Vector3.up * 1.3f, new Vector3(1.05f, 0.5f, 2.4f), rot, ~0, QueryTriggerInteraction.Ignore))
            {
                s.away = true;   // une voiture (ou quelqu'un) est déjà là : on réessaiera plus tard
                return;
            }
            spawnedThisTick++;
            var rnd = new System.Random(s.seed);
            Vector3 pos = at + Vector3.up * 0.6f;
            Color paint = Color.HSVToRGB((float)rnd.NextDouble(), 0.25f + 0.55f * (float)rnd.NextDouble(), 0.55f + 0.45f * (float)rnd.NextDouble());
            double k = rnd.NextDouble();
            CarController car;
            if (s.rich || k < 0.35) car = CarFactory.CreateSportsCar(pos, s.yaw, paint);
            else if (k < 0.9) car = CarFactory.CreateOldCar(pos, s.yaw, paint);
            else car = CarFactory.CreateMoto(pos, s.yaw, paint);
            if (car == null) return;
            car.name += " (garee)";
            s.car = car;
            s.home = car.transform.position;
        }
    }
}
