using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Niveau de recherche (0 à 5 étoiles), façon GTA :
    /// - un crime vu par un policier compte tout de suite ; vu seulement par des passants, ils appellent la police
    ///   (l'étoile arrive 3 s plus tard) ;
    /// - frapper un passant ne compte que si un policier le voit ; tuer, tirer en ville, voler une voiture de police… oui ;
    /// - pour semer la police : sortir du cercle de recherche et ne plus être vu pendant quelques secondes.
    /// </summary>
    public static class Wanted
    {
        public static int Stars { get; private set; }
        public static Vector3 LastSeenPos { get; set; }
        public static float LastSeenTime { get; set; } = -99f;
        public static bool SeenNow { get; set; }
        public static float LastChangeTime { get; private set; } = -99f;

        static int pendingStars;
        static float pendingAt = -1f;
        static Vector3 pendingPos;

        /// <summary>Rayon du cercle de recherche autour du dernier endroit où l'on a été vu.</summary>
        public static float SearchRadius => 25f + Stars * 15f;
        /// <summary>Temps sans être vu (hors du cercle) pour perdre UNE étoile : elles baissent une à une.</summary>
        public static float LoseTime => 5f + Stars * 1.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Stars = 0; pendingAt = -1f; LastSeenTime = -99f; }

        public static void Clear() { Stars = 0; pendingAt = -1f; LastChangeTime = Time.time; }

        /// <summary>La police perd la trace petit à petit : une étoile de moins.</summary>
        public static void Drop()
        {
            if (Stars <= 0) return;
            Stars--;
            pendingAt = -1f;
            LastChangeTime = Time.time;
        }

        public static void Set(int stars, Vector3 where)
        {
            stars = Mathf.Clamp(stars, 0, 5);
            if (stars > Stars)
            {
                LastChangeTime = Time.time;
                if (Stars == 0)
                {
                    var radio = SoundBank.Rec("radio_police");
                    if (radio != null) SoundBank.PlayAt(radio, where, 0.35f, 1f, 0f);
                }
            }
            Stars = stars;
            LastSeenPos = where;
            LastSeenTime = Time.time;
        }

        /// <summary>Un policier voit-il ce point (moins de 45 m, rien entre les deux) ?</summary>
        public static bool CopSees(Vector3 where)
        {
            foreach (var c in Pedestrian.Cops)
            {
                if (c == null || c.IsDead || c.IsDown) continue;
                if (Visible(c.transform.position + Vector3.up * 1.6f, where, 45f)) return true;
            }
            foreach (var d in PoliceDriver.All)
                if (d != null && d.Chasing && Visible(d.transform.position + Vector3.up * 1.4f, where, 50f)) return true;
            return false;
        }

        /// <summary>Ligne de vue libre (on ignore véhicules et passants).</summary>
        public static bool Visible(Vector3 eye, Vector3 target, float range)
        {
            Vector3 d = target - eye;
            if (d.magnitude > range) return false;
            foreach (var h in Physics.RaycastAll(eye, d.normalized, d.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<CarController>() != null) continue;
                if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
                if (h.collider.attachedRigidbody != null && !h.collider.attachedRigidbody.isKinematic) continue;
                return false;
            }
            return true;
        }

        static bool CivilianWitness(Vector3 where, Pedestrian victim)
        {
            foreach (var p in Pedestrian.All)
            {
                if (p == victim || p.IsDown || p.Tough) continue;
                if ((p.transform.position - where).sqrMagnitude < 25f * 25f) return true;
            }
            return false;
        }

        /// <summary>
        /// Un crime : au moins « atLeast » étoiles. Vu par un policier : tout de suite (+ copSeenBonus).
        /// Sinon, si un passant l'a vu, il appelle la police (3 s). onlyIfCop : ne compte que si un policier voit.
        /// </summary>
        public static void Crime(Vector3 where, int atLeast, Pedestrian victim = null, bool onlyIfCop = false, int copSeenBonus = 0)
        {
            if (PlayerHealth.I != null && PlayerHealth.I.Incapacitated) return;
            if (CopSees(where))
            {
                Set(Mathf.Max(Stars + copSeenBonus, atLeast), where);
                return;
            }
            if (onlyIfCop || Stars >= atLeast) return;
            if (!CivilianWitness(where, victim)) return;
            if (pendingAt < 0f || atLeast > pendingStars)
            {
                pendingStars = Mathf.Max(pendingStars, atLeast);
                pendingAt = Time.time + 3f;
                pendingPos = where;
            }
        }

        // ---------- Crimes du joueur ----------

        public static void OnAssault(Pedestrian victim)
        {
            if (victim.IsCop) Set(Mathf.Max(Stars, 2), victim.transform.position);
            else Crime(victim.transform.position, 1, victim, onlyIfCop: true);
        }

        public static void OnKill(Pedestrian victim)
        {
            if (victim.IsCop) Set(Stars < 3 ? 3 : Stars + 1, victim.transform.position);
            else Crime(victim.transform.position, 1, victim, copSeenBonus: 1);
        }

        public static void OnGunshot(Vector3 where) => Crime(where, 1, null, copSeenBonus: 0);
        /// <summary>
        /// Vol de voiture : pas d'étoile en soi. Seulement si un policier le voit,
        /// ou si c'est une voiture chère et rare : son propriétaire appelle la police (l'étoile arrive ~8 s plus tard).
        /// </summary>
        public static void OnCarTheft(CarController car, Vector3 where, bool carjack)
        {
            if (car == null || car.theftReported) return;
            car.theftReported = true;
            if (PlayerHealth.I != null && PlayerHealth.I.Incapacitated) return;
            if (CopSees(where)) { Set(Mathf.Max(Stars, 1), where); return; }
            if (!car.Valuable || Stars >= 1) return;
            if (pendingAt < 0f || pendingStars < 1)
            {
                pendingStars = Mathf.Max(pendingStars, 1);
                pendingAt = Time.time + (carjack ? 5f : 8f);
                pendingPos = where;
            }
        }
        public static void OnPoliceCarStolen(Vector3 where) => Set(Mathf.Max(Stars, 2), where);

        /// <summary>Appelé chaque image par PoliceManager : appels des témoins.</summary>
        public static void Tick()
        {
            if (pendingAt >= 0f && Time.time >= pendingAt)
            {
                if (pendingStars > Stars) Set(pendingStars, pendingPos);
                pendingAt = -1f; pendingStars = 0;
            }
        }
    }

    /// <summary>
    /// La police : fait venir des voitures (et un hélicoptère dès 3 étoiles), sait si elle voit le joueur,
    /// et le laisse filer s'il sort du cercle de recherche sans être vu.
    /// </summary>
    public class PoliceManager : MonoBehaviour
    {
        TrafficSystem ts;
        PlayerController player;
        float nextSpawn, nextSight, unseenTime;
        CarController heli;

        static readonly int[] CarsPerStar = { 0, 1, 2, 3, 3, 4 };

        void Start()
        {
            ts = TrafficSystem.I;
            player = FindFirstObjectByType<PlayerController>();
        }

        void Update()
        {
            if (player == null || ts == null) return;
            Wanted.Tick();
            int stars = Wanted.Stars;

            if (Time.time >= nextSight)
            {
                nextSight = Time.time + 0.25f;
                Vector3 target = player.transform.position + Vector3.up * 1.2f;
                bool seen = stars > 0 && (Wanted.CopSees(target) || (heli != null && !heli.Wrecked && Flat(heli.transform.position - target).magnitude < 90f && Wanted.Visible(heli.transform.position + Vector3.down * 1.5f, target, 140f)));
                Wanted.SeenNow = seen;
                if (seen) { Wanted.LastSeenPos = player.transform.position; Wanted.LastSeenTime = Time.time; }
            }
            if (stars > 0)
            {
                // Semer la police : pas vu, et assez loin du dernier endroit où on l'a été
                bool outside = Flat(player.transform.position - Wanted.LastSeenPos).magnitude > Wanted.SearchRadius;
                if (!Wanted.SeenNow && outside) unseenTime += Time.deltaTime; else if (Wanted.SeenNow) unseenTime = 0f;
                if (unseenTime > Wanted.LoseTime) { Wanted.Drop(); unseenTime = 0f; }
            }
            else unseenTime = 0f;

            // Renforts
            if (stars > 0 && Time.time >= nextSpawn && !(PlayerHealth.I != null && PlayerHealth.I.Incapacitated))
            {
                nextSpawn = Time.time + 6f;
                int active = 0;
                foreach (var d in PoliceDriver.All) if (d.Chasing) active++;
                if (active < CarsPerStar[stars]) SpawnCar();
                if (stars >= 3 && (heli == null || heli.Wrecked)) SpawnHeli();
            }
            Cleanup(stars);
        }

        int spawnCount;

        /// <summary>
        /// Les renforts partent du commissariat, sur la rue devant le poste (jamais sur un toit).
        /// Si le joueur est juste à côté du poste, ils viennent d'une rue de la ville assez loin de lui.
        /// </summary>
        void SpawnCar()
        {
            Vector3 best = Vector3.zero; float yaw = 0f; bool found = false;
            var station = ShopZone.Find(ShopKind.Police);
            if (station != null && Flat(station.carSpot - player.transform.position).magnitude > 60f)
            {
                // La rue devant le poste : voie qui part vers le joueur, voitures décalées l'une derrière l'autre
                int i = CityGrid.NearestX(station.carSpot.x);
                bool north = player.transform.position.z >= station.carSpot.z;
                float x = CityGrid.X[i] + (north ? TrafficSystem.Lane : -TrafficSystem.Lane);
                yaw = north ? 0f : 180f;
                float[] offsets = { 0f, -8f, 8f, -14f, 14f };
                for (int k = 0; k < offsets.Length && !found; k++)
                {
                    float z = station.carSpot.z + offsets[(k + spawnCount) % offsets.Length];
                    var p = new Vector3(x, 0f, z);
                    if (!Clear(p)) continue;
                    best = p; found = true;
                }
            }
            if (!found)
            {
                // Une rue de la grille à 110-170 m du joueur, libre, de préférence hors de l'écran
                Camera cam = Camera.main;
                float bestScore = float.MinValue; bool alongX = true;
                for (int tries = 0; tries < 40; tries++)
                {
                    int i = Random.Range(0, ts.n + 1), j = Random.Range(0, ts.n + 1);
                    bool ax = Random.value < 0.5f;
                    if (ax && i >= ts.n || !ax && j >= ts.n) continue;
                    Vector3 a = ts.Node(new Vector2Int(i, j));
                    Vector3 b = ts.Node(new Vector2Int(i + (ax ? 1 : 0), j + (ax ? 0 : 1)));
                    Vector3 p = Vector3.Lerp(a, b, Random.Range(0.3f, 0.7f));
                    float d = Flat(p - player.transform.position).magnitude;
                    if (d < 90f || !Clear(p)) continue;
                    float score = -Mathf.Abs(d - 140f);
                    if (cam != null && Vector3.Dot(cam.transform.forward, (p - cam.transform.position).normalized) > 0.5f) score -= 40f;
                    if (score > bestScore) { bestScore = score; best = p; alongX = ax; found = true; }
                }
                if (!found) return;   // on réessaiera au prochain renfort
                Vector3 toPlayer = player.transform.position - best;
                yaw = alongX ? (toPlayer.x >= 0f ? 90f : -90f) : (toPlayer.z >= 0f ? 0f : 180f);
            }
            spawnCount++;
            var car = CarFactory.CreatePoliceCar(new Vector3(best.x, CityTerrain.Height(best.x, best.z) + 0.6f, best.z), yaw);
            var pd = car.gameObject.AddComponent<PoliceDriver>();
            pd.Init(ts, Wanted.Stars >= 2 ? 2 : 1);
        }

        /// <summary>La place est libre au ras du sol (pas de voiture, de mur ni de bâtiment dessus).</summary>
        static bool Clear(Vector3 p)
        {
            float g = CityTerrain.Height(p.x, p.z);
            if (Physics.CheckBox(new Vector3(p.x, g + 1.3f, p.z), new Vector3(1.4f, 1.1f, 3f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return false;
            // Rien au-dessus non plus (passage couvert, métro aérien, bâtiment)
            return !Physics.Raycast(new Vector3(p.x, g + 3f, p.z), Vector3.up, 30f, ~0, QueryTriggerInteraction.Ignore);
        }

        void SpawnHeli()
        {
            Vector3 dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 p = player.transform.position + dir * 150f;
            p.y = CityTerrain.Height(p.x, p.z) + 60f;
            heli = CarFactory.CreatePoliceHeli(p, Quaternion.LookRotation(-dir).eulerAngles.y);
            heli.gameObject.AddComponent<PoliceHeliPilot>();
        }

        void Cleanup(int stars)
        {
            if (stars > 0) return;
            // Plus recherché : les policiers loin du joueur rentrent au poste
            for (int k = PoliceDriver.All.Count - 1; k >= 0; k--)
            {
                var d = PoliceDriver.All[k];
                if (d == null) continue;
                if (Flat(d.transform.position - player.transform.position).magnitude > 90f) d.Despawn();
            }
            for (int k = Pedestrian.Cops.Count - 1; k >= 0; k--)
            {
                var c = Pedestrian.Cops[k];
                if (c == null || c.IsDead) continue;
                if (Flat(c.transform.position - player.transform.position).magnitude > 70f) Destroy(c.gameObject);
            }
            if (heli != null && !heli.Wrecked && Flat(heli.transform.position - player.transform.position).magnitude > 200f)
            {
                Destroy(heli.gameObject);
                heli = null;
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }

    /// <summary>
    /// Pilote d'une voiture de police : sirène, gyrophare, poursuite par les routes jusqu'au joueur.
    /// À pied, le joueur voit les policiers descendre pour l'arrêter (1 étoile) ou lui tirer dessus (2+).
    /// </summary>
    public class PoliceDriver : MonoBehaviour
    {
        public static readonly List<PoliceDriver> All = new List<PoliceDriver>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { All.Clear(); }

        CarController car;
        TrafficSystem ts;
        PlayerController player;
        readonly List<Pedestrian> crew = new List<Pedestrian>();
        AudioSource siren;
        GameObject red, blue;
        Vector2Int goalNode = new Vector2Int(-1, -1);
        float stuckTime, reverseUntil, nextShot;
        bool dismounted;
        public bool Chasing => !dismounted && car != null && !car.Wrecked && crew.Count > 0;

        public void Init(TrafficSystem system, int officers)
        {
            ts = system;
            car = GetComponent<CarController>();
            car.aiDriven = true;
            player = FindFirstObjectByType<PlayerController>();
            for (int k = 0; k < officers; k++)
            {
                var cop = NpcFactory.CreateCop(transform.position);
                cop.SitIn(car);
                if (k == 1)
                {
                    // Le coéquipier sur le siège passager
                    cop.transform.localPosition += new Vector3(-2f * car.seatHip.x, 0f, 0f);
                }
                crew.Add(cop);
            }
            var clip = SoundBank.Rec("sirene_police");
            if (clip != null) siren = SoundBank.AddLoop(gameObject, clip, 0.75f, 8f, 160f);
            var r = transform.Find("GyroRouge"); var b = transform.Find("GyroBleu");
            if (r != null) red = r.gameObject;
            if (b != null) blue = b.gameObject;
        }

        void Update()
        {
            if (car == null) return;
            bool lights = !car.Wrecked && (Wanted.Stars > 0 || !dismounted);
            bool phase = Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
            if (red != null && red.activeSelf != (lights && phase)) red.SetActive(lights && phase);
            if (blue != null && blue.activeSelf != (lights && !phase)) blue.SetActive(lights && !phase);
            if (siren != null) siren.volume = Wanted.Stars > 0 && !car.Wrecked ? 0.75f : 0f;
            if (car.Wrecked && !dismounted)
            {
                // Voiture détruite avec l'équipage à bord
                dismounted = true;
                foreach (var c in crew) if (c != null) c.DieSeated();
                crew.Clear();
            }
            crew.RemoveAll(c => c == null || c.IsDead);
            if (car.Wrecked || player == null) { car.aiInput = Vector2.zero; return; }
            if (car.PlayerDriving) return;   // le joueur l'a volée
            // Sécurité : une voiture coincée en hauteur (sur un toit, un mur) est rappelée au poste
            if (!dismounted && transform.position.y > CityTerrain.Height(transform.position.x, transform.position.z) + 3f && car.SpeedKmh < 5f)
            {
                perchedTime += Time.deltaTime;
                if (perchedTime > 2f) { Despawn(); return; }
            }
            else perchedTime = 0f;

            if (dismounted && !stolen && crew.Count > 0 && TryRemount()) { }
            if (dismounted || crew.Count == 0) { car.aiInput = Vector2.zero; car.aiHold = true; return; }
            if (Wanted.Stars == 0) { car.aiInput = Vector2.zero; car.aiHold = true; return; }

            // Code de conduite : on suit le suspect, on ne le percute pas, on n'écrase personne
            Vector3 target = Wanted.SeenNow ? player.transform.position : Wanted.LastSeenPos;
            var pc = player.CurrentCar;
            bool tailing = pc != null && Wanted.SeenNow;
            if (tailing)
            {
                // On se cale derrière sa voiture (pas sur elle)
                Vector3 fwd = pc.Velocity.sqrMagnitude > 4f ? pc.Velocity.normalized : pc.transform.forward;
                target = pc.transform.position - Flat(fwd) * 9f;
            }
            float dist = Flat(target - transform.position).magnitude;
            float suspectDist = Flat(player.transform.position - transform.position).magnitude;

            // Le joueur est à pied tout près : on freine bien avant, on s'arrête et on descend
            if (player.CurrentCar == null && Wanted.SeenNow && suspectDist < 22f)
            {
                car.aiInput = new Vector2(0f, car.SpeedKmh > 4f ? -1f : 0f);
                car.aiHold = car.SpeedKmh < 4f;
                if (car.SpeedKmh < 6f) Dismount();
                return;
            }
            car.aiHold = false;

            // Tirs depuis la voiture : seulement quand c'est très grave (4 étoiles et plus)
            if (Wanted.Stars >= 4 && Wanted.SeenNow && suspectDist < 30f && Time.time >= nextShot)
            {
                nextShot = Time.time + Random.Range(1.4f, 2.2f);
                Pedestrian.PoliceShot(transform.position + Vector3.up * 1.4f + transform.right * 0.9f, transform, 0.3f);
            }

            // Vitesse voulue : on ralentit en approchant du suspect, on ne fonce jamais dessus
            float wantKmh = MaxKmh;
            if (tailing)
            {
                float suspectKmh = pc.SpeedKmh;
                if (suspectDist < 30f) wantKmh = Mathf.Min(wantKmh, suspectKmh + (suspectDist - 12f) * 2f);
            }
            else if (Wanted.SeenNow && suspectDist < 60f) wantKmh = Mathf.Min(wantKmh, 15f + (suspectDist - 22f) * 1.6f);
            // Quelqu'un (piéton, joueur à pied) ou le suspect juste devant : coup de frein
            if (SomeoneAhead()) wantKmh = 0f;
            limitKmh = Mathf.Max(0f, wantKmh);
            Vector3 waypoint = NextWaypoint(target);
            Steer(waypoint);
        }

        Vector3 NextWaypoint(Vector3 target)
        {
            Vector3 me = transform.position;
            if (Flat(target - me).magnitude < 25f) return target;
            Vector2Int tn = NearestNode(target);
            Vector2Int cn = NearestNode(me);
            if (goalNode.x < 0) goalNode = cn;
            Vector3 g = ts.Node(goalNode);
            if (Flat(g - me).magnitude < 7f || goalNode == tn && Flat(target - g).magnitude < 12f)
            {
                if (goalNode == tn) return target;
                // Prochain carrefour vers la cible (on reste d'abord dans l'axe où l'on roule)
                Vector2Int d = tn - goalNode;
                bool movingX = Mathf.Abs(transform.forward.x) > Mathf.Abs(transform.forward.z);
                Vector2Int step;
                if (d.x != 0 && (movingX || d.y == 0)) step = new Vector2Int(System.Math.Sign(d.x), 0);
                else step = new Vector2Int(0, System.Math.Sign(d.y));
                goalNode += step;
                g = ts.Node(goalNode);
            }
            return g;
        }

        Vector2Int NearestNode(Vector3 p)
        {
            return CityGrid.NearestNode(p);
        }

        void Steer(Vector3 waypoint)
        {
            Vector3 local = transform.InverseTransformPoint(waypoint);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float steer = Mathf.Clamp(angle / 30f, -1f, 1f);
            float dist = Flat(waypoint - transform.position).magnitude;
            float throttle = 1f;
            float kmh = car.SpeedKmh;
            if (Mathf.Abs(angle) > 35f && dist < 25f) throttle = kmh > 45f ? -0.6f : 0.5f;   // on ralentit avant de tourner
            if (Mathf.Abs(angle) > 120f && dist < 12f) throttle = 0.4f;
            // Limitation de vitesse (code de conduite et voiture moins nerveuse)
            if (kmh > limitKmh + 4f) throttle = kmh > limitKmh + 15f ? -1f : -0.3f;
            else if (kmh > limitKmh - 3f) throttle = Mathf.Min(throttle, 0.15f);
            if (limitKmh < 1f) throttle = kmh > 3f ? -1f : 0f;

            // Coincé : marche arrière en braquant de l'autre côté
            if (Time.time < reverseUntil) { car.aiInput = new Vector2(-steer, -1f); return; }
            if (throttle > 0.3f && kmh < 4f && limitKmh > 5f) stuckTime += Time.deltaTime; else stuckTime = 0f;
            if (stuckTime > 1.4f) { reverseUntil = Time.time + 1.3f; stuckTime = 0f; }
            car.aiInput = new Vector2(steer, throttle);
            car.aiHorn = false;
        }

        bool stolen;
        float perchedTime;
        const float MaxKmh = 105f;
        float limitKmh = MaxKmh;

        /// <summary>Un piéton, un policier ou le joueur (à pied ou en voiture) juste devant le capot ?</summary>
        bool SomeoneAhead()
        {
            float look = 5f + car.SpeedKmh / 3.6f * 0.9f;   // environ une seconde d'avance
            Vector3 o = transform.position + Vector3.up * 1f + transform.forward * 2.6f;
            var hits = Physics.SphereCastAll(o, 1.3f, transform.forward, look, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<Pedestrian>() != null) return true;
                if (h.collider.GetComponentInParent<PlayerController>() != null) return true;
                var other = h.collider.GetComponentInParent<CarController>();
                if (other != null && other == player.CurrentCar) return true;
            }
            return false;
        }

        /// <summary>Le joueur repart en voiture : l'équipage, revenu près de sa voiture, remonte et reprend la poursuite.</summary>
        bool TryRemount()
        {
            if (Wanted.Stars == 0 || player.CurrentCar == null) return false;
            if (Flat(player.transform.position - transform.position).magnitude < 25f) return false;
            foreach (var c in crew) if (c.IsDown || Flat(c.transform.position - transform.position).magnitude > 20f) return false;
            for (int k = 0; k < crew.Count; k++)
            {
                crew[k].SitIn(car);
                if (crew[k].copGun != null) crew[k].copGun.SetActive(false);
                if (k == 1) crew[k].transform.localPosition += new Vector3(-2f * car.seatHip.x, 0f, 0f);
            }
            dismounted = false;
            car.aiHold = false;
            return true;
        }

        /// <summary>Les policiers descendent pour courir après le joueur.</summary>
        public void Dismount()
        {
            if (dismounted) return;
            dismounted = true;
            car.aiInput = Vector2.zero;
            car.aiHold = true;
            for (int k = 0; k < crew.Count; k++)
            {
                var side = k == 0 ? -transform.right : transform.right;
                crew[k].LeaveCarAsCop(transform.position + side * 1.8f + transform.forward * (k * 0.6f));
            }
        }

        /// <summary>Le joueur vole la voiture de police : les policiers sont éjectés.</summary>
        public void OnPlayerTakes()
        {
            Dismount();
            stolen = true;
            car.aiDriven = false;
            if (siren != null) siren.volume = 0f;
            Wanted.OnPoliceCarStolen(transform.position);
        }

        public void Despawn()
        {
            foreach (var c in crew) if (c != null) Destroy(c.gameObject);
            Destroy(gameObject);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }

    /// <summary>Hélicoptère de police (3 étoiles et plus) : tourne au-dessus du joueur, un tireur d'élite à bord (4+).</summary>
    public class PoliceHeliPilot : MonoBehaviour
    {
        CarController heli;
        PlayerController player;
        float orbit, nextShot;
        Pedestrian pilot;
        GameObject red, blue;

        void Start()
        {
            heli = GetComponent<CarController>();
            heli.aiDriven = true;
            heli.StartEngineInstant();
            player = FindFirstObjectByType<PlayerController>();
            pilot = NpcFactory.CreateCop(transform.position);
            pilot.SitIn(heli);
            orbit = Random.Range(0f, 360f);
        }

        void Update()
        {
            if (heli == null || player == null) return;
            if (red == null) { var r = transform.Find("GyroRouge"); if (r != null) red = r.gameObject; }
            if (blue == null) { var b = transform.Find("GyroBleu"); if (b != null) blue = b.gameObject; }
            bool phase = Mathf.Repeat(Time.time * 3f, 1f) < 0.5f && !heli.Wrecked;
            if (red != null) red.SetActive(phase);
            if (blue != null) blue.SetActive(!phase && !heli.Wrecked);
            if (heli.Wrecked) { if (pilot != null) { pilot.DieSeated(); pilot = null; } enabled = false; return; }
            if (heli.PlayerDriving) { heli.aiDriven = false; enabled = false; return; }
            Vector3 center = Wanted.Stars > 0 ? (Wanted.SeenNow ? player.transform.position : Wanted.LastSeenPos) : transform.position + transform.forward * 200f;
            orbit += Time.deltaTime * 12f;
            Vector3 want = center + Quaternion.Euler(0f, orbit, 0f) * Vector3.forward * 28f;
            float ground = Mathf.Max(CityTerrain.Height(want.x, want.z), center.y);
            want.y = ground + 32f;
            Vector3 to = want - transform.position;
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            // Il regarde vers le point à atteindre, puis avance
            float yawTo = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward, Vector3.up), flat.sqrMagnitude > 1f ? flat : transform.forward, Vector3.up);
            heli.aiInput = new Vector2(Mathf.Clamp(yawTo / 30f, -1f, 1f), Mathf.Clamp(flat.magnitude / 25f, 0f, 1f) * (Mathf.Abs(yawTo) < 60f ? 1f : 0.2f));
            heli.aiLift = Mathf.Clamp(to.y / 6f, -1f, 1f);

            if (Wanted.Stars >= 4 && Wanted.SeenNow && Time.time >= nextShot)
            {
                nextShot = Time.time + Random.Range(2.2f, 3.2f);
                Pedestrian.PoliceShot(transform.position + Vector3.down * 0.5f, transform, 0.35f, 14f, "arme_sniper");
            }
        }
    }

    /// <summary>Petite icône d'étoile dessinée par programme (pour le niveau de recherche).</summary>
    public static class StarIcon
    {
        static Texture2D tex;
        public static Texture2D Get()
        {
            if (tex != null) return tex;
            const int S = 32;
            tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 15f : 6.5f;
                pts[i] = new Vector2(16f + Mathf.Cos(a) * r, 16f + Mathf.Sin(a) * r);
            }
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // 4 échantillons par pixel pour des bords doux
                int inside = 0;
                for (int s = 0; s < 4; s++)
                {
                    var p = new Vector2(x + 0.25f + (s % 2) * 0.5f, y + 0.25f + (s / 2) * 0.5f);
                    bool c = false;
                    for (int i = 0, j = 9; i < 10; j = i++)
                        if ((pts[i].y > p.y) != (pts[j].y > p.y) && p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x) c = !c;
                    if (c) inside++;
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, inside / 4f));
            }
            tex.Apply();
            return tex;
        }
    }
}
