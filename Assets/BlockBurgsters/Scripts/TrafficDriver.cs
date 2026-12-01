using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Pilote automatique d'une voiture PNJ. Il suit sa voie (on roule à droite),
    /// choisit au hasard tout droit / à gauche / à droite à chaque carrefour,
    /// s'arrête aux feux rouges, freine derrière les voitures et devant les piétons,
    /// et klaxonne quand on lui bloque la route.
    /// Il commande la voiture comme un joueur : volant + pédale (CarController.aiInput).
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class TrafficDriver : MonoBehaviour
    {
        public float cruiseSpeed = 11f;       // m/s (~40 km/h)
        public float rightTurnSpeed = 4.5f;
        public float leftTurnSpeed = 6f;
        public float patience = 2.5f;         // secondes bloqué avant de klaxonner

        // Réglages pour les bus (lignes fixes, véhicule long, arrêts)
        /// <summary>Itinéraire imposé : au carrefour « nœud », en arrivant dans la direction « dir », où aller (null = au hasard).</summary>
        public System.Func<Vector2Int, Vector2Int, Vector2Int?> route;
        public float noseOffset = 1.2f;       // où commence le regard vers l'avant (le nez du véhicule)
        public float stopExtra = 0f;          // recule la ligne d'arrêt aux feux (véhicule long)
        /// <summary>Distance jusqu'à un point où il faut s'arrêter (arrêt de bus), 999 = aucun.</summary>
        [System.NonSerialized] public float extraStop = 999f;

        CarController car;
        TrafficSystem ts;
        Pedestrian seated;                    // le PNJ assis au volant

        // Trajet : une suite de points sur la voie, avec une vitesse maxi pour atteindre chaque point
        readonly List<Vector3> path = new List<Vector3>();
        readonly List<float> limit = new List<float>();
        readonly List<int> stopAxis = new List<int>();   // -1 : rien ; 0 : ligne de feu axe z ; 1 : axe x
        int idx;
        Vector2Int nextNode, dir;

        float blockedTime, scanTimer, flippedTime, stuckTime;
        float obstacleDist = 999f;
        Transform obstacle;
        Transform ignoreCar; float ignoreUntil;

        public bool Honking => car != null && car.aiHorn;
        bool crashed;                 // conducteur tué dans un accident
        float hornStuckUntil;

        /// <summary>Choc violent : le conducteur meurt, la voiture s'arrête (et le klaxon reste parfois coincé).</summary>
        public void Crash(Vector3 where)
        {
            if (crashed) return;
            crashed = true;
            if (seated != null) seated.DieSeated();
            hornStuckUntil = Random.value < 0.6f ? Time.time + Random.Range(4f, 9f) : 0f;
            Pedestrian.Spectacle(where, 25f);
        }
        float annoyedUntil;

        /// <summary>On a frappé sa voiture : il klaxonne de colère.</summary>
        public void Annoy() { annoyedUntil = Time.time + 1.5f; }

        public void Init(TrafficSystem system, Pedestrian driver)
        {
            ts = system;
            car = GetComponent<CarController>();
            car.ai = this;
            cruiseSpeed = Mathf.Min(cruiseSpeed * Random.Range(0.85f, 1.15f), car.maxSpeed * 0.8f);
            patience = Random.Range(1.2f, 4f);
            seated = driver;
            if (seated != null) seated.SitIn(car);
            Replan();
        }

        // ---------------- Trajet ----------------

        void Add(Vector3 p, float speed, int axis = -1)
        {
            p.y = 0f;
            path.Add(p); limit.Add(speed); stopAxis.Add(axis);
        }

        /// <summary>Recalcule un trajet depuis la position actuelle (départ, ou après avoir été poussé).</summary>
        void Replan()
        {
            path.Clear(); limit.Clear(); stopAxis.Clear();
            Vector3 pos = transform.position, fwd = transform.forward;
            float road = ts.road;
            bool alongX = Mathf.Abs(fwd.x) > Mathf.Abs(fwd.z);
            dir = alongX ? new Vector2Int(fwd.x > 0 ? 1 : -1, 0) : new Vector2Int(0, fwd.z > 0 ? 1 : -1);
            // Route la plus proche et prochain carrefour devant nous (les rues ne sont pas régulièrement espacées)
            int lane = alongX ? CityGrid.NearestZ(pos.z) : CityGrid.NearestX(pos.x);
            float a = alongX ? CityGrid.Fraction(CityGrid.X, pos.x) : CityGrid.Fraction(CityGrid.Z, pos.z);
            int s = alongX ? dir.x : dir.y;
            int next = s > 0 ? Mathf.FloorToInt(a + 0.3f) + 1 : Mathf.CeilToInt(a - 0.3f) - 1;
            if (next < 0 || next > ts.n) { dir = -dir; s = -s; next = s > 0 ? Mathf.FloorToInt(a) + 1 : Mathf.CeilToInt(a) - 1; }
            next = Mathf.Clamp(next, 0, ts.n);
            nextNode = alongX ? new Vector2Int(next, lane) : new Vector2Int(lane, next);
            OnAvenue(pos, fwd);

            // On rejoint la voie un peu plus loin devant
            Vector3 node = ts.Node(nextNode), f = ts.SegDir(nextNode - dir, dir), r = TrafficSystem.RightOf(f);
            float along = Vector3.Dot(pos - node, f);
            Add(pos, cruiseSpeed);
            Add(node + f * Mathf.Min(along + 3f, -(road / 2f + 6f)) + r * TrafficSystem.Lane, cruiseSpeed);
            AppendIntersection();
            idx = 1;
        }

        /// <summary>Sur l'avenue en diagonale ? Alors on la suit (prochain carrefour en étoile devant nous).</summary>
        void OnAvenue(Vector3 pos, Vector3 fwd)
        {
            var nodes = CityGrid.AvenueNodes;
            if (nodes.Length < 2 || CityGrid.AvenueDistance(pos) > 4.5f) return;
            for (int k = 0; k < nodes.Length - 1; k++)
            {
                Vector3 a = ts.Node(nodes[k]), b = ts.Node(nodes[k + 1]), ab = Flat(b - a);
                float t = Vector3.Dot(Flat(pos - a), ab) / ab.sqrMagnitude;
                if (t < -0.05f || t > 1.05f) continue;
                if (Vector3.Dot(fwd, ab) >= 0f) { dir = nodes[k + 1] - nodes[k]; nextNode = nodes[k + 1]; }
                else { dir = nodes[k] - nodes[k + 1]; nextNode = nodes[k]; }
                return;
            }
        }

        /// <summary>Ajoute au trajet : la ligne d'arrêt du prochain carrefour, puis la sortie choisie
        /// (y compris l'avenue en diagonale, aux carrefours en étoile).</summary>
        void AppendIntersection()
        {
            float road = ts.road, lane = TrafficSystem.Lane;
            Vector3 c = ts.Node(nextNode);
            Vector3 f = ts.SegDir(nextNode - dir, dir), r = TrafficSystem.RightOf(f);
            bool diag = dir.x != 0 && dir.y != 0;
            float stop = road / 2f + 5.5f + stopExtra + (diag ? 3f : 0f);   // l'avant reste avant le passage piéton
            float enter = road / 2f + 3f + (diag ? 3f : 0f);

            Add(c - f * stop + r * lane, cruiseSpeed, dir.x != 0 ? 1 : 0);

            // Choix de la sortie : tout droit (plus souvent), ou une autre rue, sans sortir de la ville
            var options = new List<Vector2Int>();
            foreach (var d in TrafficSystem.AllDirs)
            {
                if (d == -dir || !CityGrid.Linked(nextNode, d)) continue;
                options.Add(d);
                if (d == dir) options.Add(d);
            }
            Vector2Int d2 = options.Count > 0 ? options[Random.Range(0, options.Count)] : -dir;
            if (route != null)
            {
                var want = route(nextNode, dir);
                if (want.HasValue && want.Value != -dir && CityGrid.Linked(nextNode, want.Value)) d2 = want.Value;
            }

            Vector3 f2 = d2 == -dir ? -f : ts.SegDir(nextNode, d2), r2 = TrafficSystem.RightOf(f2);
            float enter2 = road / 2f + 3f + (d2.x != 0 && d2.y != 0 ? 3f : 0f);
            float turn = Vector3.SignedAngle(f, f2, Vector3.up);   // > 0 : à droite
            if (Mathf.Abs(turn) < 20f)
            {
                // Tout droit (l'avenue peut faire un léger coude)
                Add(c + f2 * enter2 + r2 * lane, cruiseSpeed);
            }
            else
            {
                // Virage en courbe (Bézier) entre la voie d'arrivée et la voie de sortie
                float v = turn > 0f ? rightTurnSpeed : leftTurnSpeed;
                Vector3 p0 = c - f * enter + r * lane;
                Vector3 p2 = c + f2 * enter2 + r2 * lane;
                Vector3 p1 = d2 == -dir ? c + f * (road / 2f) : Intersect(p0, f, p2, f2);
                Add(p0, v);
                for (int k = 1; k <= 6; k++)
                {
                    float t = k / 6f;
                    Add((1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2, v);
                }
            }
            nextNode += d2;
            dir = d2;
        }

        /// <summary>Croisement (à plat) des droites (a, da) et (b, db) : le point de contrôle du virage.</summary>
        static Vector3 Intersect(Vector3 a, Vector3 da, Vector3 b, Vector3 db)
        {
            float cross = da.x * db.z - da.z * db.x;
            if (Mathf.Abs(cross) < 0.1f) return (a + b) / 2f;
            Vector3 ab = b - a;
            float t = (ab.x * db.z - ab.z * db.x) / cross;
            return a + da * t;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // ---------------- Conduite ----------------

        void FixedUpdate()
        {
            if (car == null || car.ai != this) return;
            float dt = Time.fixedDeltaTime;
            if (crashed)
            {
                car.aiInput = Vector2.zero;
                car.aiHold = true;
                car.aiHorn = Time.time < hornStuckUntil;
                return;
            }
            Vector3 pos = Flat(transform.position);
            float v = Vector3.Dot(car.Velocity, transform.forward);

            // Voiture sur le toit ou sur le flanc : on la remet sur ses roues
            if (transform.up.y < 0.4f) { if ((flippedTime += dt) > 2f) { car.Flip(); flippedTime = 0f; Replan(); } }
            else flippedTime = 0f;

            // Avancer dans la liste des points
            while (idx < path.Count)
            {
                Vector3 a = path[idx - 1], b = path[idx], ab = b - a;
                float t = ab.sqrMagnitude > 0.01f ? Vector3.Dot(pos - a, ab) / ab.sqrMagnitude : 1f;
                // (on ne « valide » jamais une ligne d'arrêt juste en s'en approchant : il faut la franchir)
                if (t >= 1f || (stopAxis[idx] < 0 && (b - pos).sqrMagnitude < 1f)) idx++;
                else break;
            }
            while (idx >= path.Count - 8) AppendIntersection();
            // On oublie les vieux points
            if (idx > 20) { path.RemoveRange(0, 10); limit.RemoveRange(0, 10); stopAxis.RemoveRange(0, 10); idx -= 10; }

            Vector3 proj = Project(pos);
            if ((proj - pos).sqrMagnitude > 8f * 8f) { Replan(); return; }

            // Volant : on vise un point plus loin sur le trajet (« poursuite pure »)
            float look = Mathf.Max(5f, Mathf.Abs(v) * 0.9f);
            Vector3 target = Along(proj, look);
            Vector3 fwd = Flat(transform.forward).normalized;
            float alpha = Vector3.SignedAngle(fwd, target - pos, Vector3.up) * Mathf.Deg2Rad;
            float yawRate = 2f * Mathf.Max(Mathf.Abs(v), 2f) * Mathf.Sin(alpha) / look * Mathf.Rad2Deg;
            float sf = Mathf.Clamp(Mathf.Abs(v) / 8f, 0.25f, 1f);
            float steer = Mathf.Clamp(yawRate / (car.steerAngle * sf), -1f, 1f);

            // Vitesse voulue : limites du trajet (on freine avant les virages)
            float desired = limit[idx];
            float dist = (path[idx] - pos).magnitude;
            for (int k = idx + 1; k < path.Count && dist < 45f; k++)
            {
                desired = Mathf.Min(desired, Mathf.Sqrt(limit[k] * limit[k] + 2f * 3f * dist));
                dist += (path[k] - path[k - 1]).magnitude;
            }
            float stopDist = DistanceToRedLight(pos, v);
            if (stopDist < 999f) desired = Mathf.Min(desired, stopDist < 0.6f ? 0f : Mathf.Sqrt(2f * 3.5f * (stopDist - 0.6f)));

            // Obstacles devant (voitures, piétons, joueur) : on regarde le long du trajet
            if ((scanTimer -= dt) <= 0f) { scanTimer = 0.1f; obstacleDist = ScanAhead(pos, proj, Mathf.Abs(v), out obstacle); }
            if (obstacleDist < 999f)
                desired = Mathf.Min(desired, obstacleDist < 4f ? 0f : Mathf.Sqrt(2f * 4f * (obstacleDist - 4f)));
            if (extraStop < 999f)
                desired = Mathf.Min(desired, extraStop < 0.4f ? 0f : Mathf.Sqrt(2f * 2.2f * (extraStop - 0.4f)));

            // Pédale
            float pedal; bool hold = false;
            if (desired < 0.3f && v < 0.8f) { pedal = 0f; hold = true; }
            else if (v > desired + 0.6f) pedal = v < 0.8f ? 0f : -Mathf.Clamp((v - desired) / 4f, 0.15f, 1f);
            else pedal = Mathf.Clamp01(desired / car.maxSpeed);
            car.aiInput = new Vector2(steer, pedal);
            car.aiHold = hold;

            // Bloqué par quelqu'un : on s'impatiente et on klaxonne
            bool blockedByObstacle = obstacleDist < 6f && v < 1f && stopDist >= 999f;
            if (blockedByObstacle) blockedTime += dt; else blockedTime = 0f;
            if (blockedTime > patience)
            {
                // petits coups de klaxon répétés
                car.aiHorn = Mathf.Repeat(Time.time * 0.7f + GetInstanceID() * 0.13f, 1.6f) < 0.35f;
                // Deux PNJ coincés l'un devant l'autre (au milieu d'un carrefour) : l'un des deux passe
                if (obstacle != null && blockedTime > patience + 1.5f)
                {
                    var other = obstacle.GetComponentInParent<TrafficDriver>();
                    if (other != null && GetInstanceID() < other.GetInstanceID())
                    {
                        ignoreCar = other.transform; ignoreUntil = Time.time + 2.5f; blockedTime = 0f;
                    }
                }
            }
            else car.aiHorn = false;
            if (Time.time < annoyedUntil) car.aiHorn = Mathf.Repeat(Time.time * 3f, 1f) < 0.6f;

            // Coincé contre un trottoir ou un mur sans raison : on recalcule
            if (v < 0.3f && desired > 3f) { if ((stuckTime += dt) > 5f) { stuckTime = 0f; Replan(); } }
            else stuckTime = 0f;
        }

        /// <summary>Distance jusqu'à la prochaine ligne d'arrêt si le feu nous demande de nous arrêter (999 sinon).</summary>
        float DistanceToRedLight(Vector3 pos, float v)
        {
            float dist = (path[idx] - pos).magnitude;
            for (int k = idx; k < path.Count && dist < 60f; k++)
            {
                if (k > idx) dist += (path[k] - path[k - 1]).magnitude;
                if (stopAxis[k] < 0) continue;
                var light = TrafficSystem.LightFor(stopAxis[k] == 1);
                if (light == TrafficSystem.Light.Green) return 999f;
                // Orange : on passe si on est trop près pour s'arrêter
                if (light == TrafficSystem.Light.Yellow && dist < v * v / (2f * 5f) + 1f) return 999f;
                return dist;
            }
            return 999f;
        }

        /// <summary>Point du trajet le plus proche de pos (sur le segment en cours).</summary>
        Vector3 Project(Vector3 pos)
        {
            Vector3 a = path[idx - 1], b = path[idx], ab = b - a;
            float t = ab.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector3.Dot(pos - a, ab) / ab.sqrMagnitude) : 1f;
            return a + ab * t;
        }

        /// <summary>Le point situé « dist » mètres plus loin sur le trajet, à partir de from.</summary>
        Vector3 Along(Vector3 from, float dist)
        {
            Vector3 p = from;
            for (int k = idx; k < path.Count; k++)
            {
                float seg = (path[k] - p).magnitude;
                if (seg >= dist) return p + (path[k] - p) / seg * dist;
                dist -= seg;
                p = path[k];
            }
            return p;
        }

        /// <summary>Regarde le long du trajet s'il y a quelque chose devant (voiture, piéton, joueur, mur…).</summary>
        float ScanAhead(Vector3 pos, Vector3 proj, float speed, out Transform hitThing)
        {
            hitThing = null;
            float range = 7f + speed * 1.6f;
            Vector3 from = transform.position + Vector3.up * 1f + transform.forward * noseOffset;
            float travelled = 0f, step = 4f;
            for (float s = step; s <= range + 0.01f; s += step)
            {
                Vector3 to = Along(proj, s);
                to.y = CityTerrain.Height(to.x, to.z) + 1f;
                Vector3 d = to - from;
                float len = d.magnitude;
                if (len < 0.01f) continue;
                var hits = Physics.SphereCastAll(from, 0.7f, d / len, len, ~0, QueryTriggerInteraction.Collide);
                float best = 999f;
                foreach (var h in hits)
                {
                    var col = h.collider;
                    if (col.transform.IsChildOf(transform)) continue;
                    bool ped = col.GetComponentInParent<Pedestrian>() != null;
                    if (col.isTrigger && !ped) continue;
                    if (!ped && h.normal.y > 0.6f) continue;          // le sol, la route
                    var other = col.attachedRigidbody != null ? col.attachedRigidbody.transform : col.transform;
                    if (ignoreCar != null && Time.time < ignoreUntil && other.IsChildOf(ignoreCar)) continue;
                    bool mover = ped || col.GetComponentInParent<CarController>() != null || col.GetComponent<CharacterController>() != null;
                    if (h.distance <= 0f && !mover) continue;          // on frôle déjà un trottoir : pas un obstacle
                    if (h.distance < best) { best = h.distance; hitThing = other; }
                }
                if (best < 999f) return travelled + best;
                travelled += len;
                from = to;
            }
            return 999f;
        }

        // ---------------- Vol de voiture ----------------

        /// <summary>Le joueur s'approche pour voler la voiture : le PNJ freine et ne conduit plus.</summary>
        public void StopForCarjack()
        {
            if (car == null) car = GetComponent<CarController>();
            car.ai = null;
            car.aiInput = Vector2.zero;
            car.aiHorn = false;
            car.aiHold = false;
            enabled = false;
        }

        /// <summary>La portière est ouverte : le conducteur est éjecté sur la chaussée.</summary>
        public void EjectDriver(Vector3 thief)
        {
            if (seated != null)
            {
                Vector3 side = car.DoorStandWorld - transform.position;
                side.y = 0f;
                Vector3 p = car.DoorStandWorld + side.normalized * 0.9f + transform.forward * 0.6f;
                seated.LeaveCar(p, thief);
                seated = null;
            }
            Destroy(this);
        }

        void OnDestroy()
        {
            if (car != null && car.ai == this) { car.ai = null; car.aiHorn = false; }
        }
    }
}
