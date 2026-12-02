using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Conduite « arcade » simple : accélérer, freiner, tourner, frein à main.
    /// Pas de vraie simulation de roues, pour que ce soit facile à régler.
    /// </summary>
    /// <summary>Type de véhicule : chacun se pilote à sa façon (voir CarController).</summary>
    public enum VehicleKind { Car, Bike, Bicycle, Heli, Plane, Boat }

    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        public static readonly List<CarController> All = new List<CarController>();

        [Header("Type de véhicule")]
        public VehicleKind kind = VehicleKind.Car;
        [Tooltip("Moto / vélo : tout ce qui penche dans les virages (cadre, roues et pilote).")]
        public Transform leanRoot;
        public Transform rotor, tailRotor, propeller;
        [Header("Vol (hélicoptère, avion)")]
        public float heliSpeed = 40f;          // m/s en avant à fond (~145 km/h)
        public float climbSpeed = 9f;          // m/s de montée
        public float takeoffSpeed = 26f;       // avion : vitesse où il vole tout seul (~95 km/h)
        public float stallSpeed = 18f;         // en dessous, il retombe

        public bool IsAircraft => kind == VehicleKind.Heli || kind == VehicleKind.Plane;
        public bool IsTwoWheeler => kind == VehicleKind.Bike || kind == VehicleKind.Bicycle;
        public bool IsBoat => kind == VehicleKind.Boat;
        [Header("Bateau")]
        public float draft = 0.35f;            // de combien la coque s'enfonce sous l'eau
        public float hullLength = 5f;          // longueur (pour l'écume à l'arrière)
        public float waveRock = 1f;            // les petits bateaux dansent plus sur les vagues
        /// <summary>Le bateau est sur l'eau (et non échoué sur la plage).</summary>
        public bool Afloat { get; private set; }
        /// <summary>Où s'assoit le pilote (le cadre qui penche, pour une moto ou un vélo).</summary>
        public Transform SeatParent => leanRoot != null ? leanRoot : transform;
        /// <summary>Puissance du moteur ou des pales (0..1), pour le son des avions et hélicoptères.</summary>
        public float EnginePower { get; private set; }
        /// <summary>Avion : position de la manette des gaz (0..1).</summary>
        public float ThrottleLever { get; private set; }
        public bool Wrecked { get; private set; }

        // ---------- Dégâts : fumée noire, puis feu, puis explosion ----------
        public float health = 100f;
        Transform lastAttacker;
        float burnUntil = -1f, damageSmoke;
        Fire burning;
        /// <summary>Le moteur est en feu : l'explosion approche.</summary>
        public bool OnFire => burnUntil >= 0f && !Wrecked;

        /// <summary>Balles, explosions, gros chocs. À 0, le véhicule prend feu et explose quelques secondes plus tard.</summary>
        public void TakeDamage(float amount, Transform source)
        {
            if (Wrecked || amount <= 0f) return;
            if (source != null) lastAttacker = source;
            health -= amount;
            if (health > 0f || burnUntil >= 0f) return;
            health = 0f;
            if (amount > 120f) { Explode(); return; }   // gros souffle : tout de suite
            burnUntil = Time.time + Random.Range(7f, 9f);   // le temps de sortir
            burning = Fire.Attach(transform, EngineSpot, 30f);
        }

        Vector3 EngineSpot => IsTwoWheeler ? new Vector3(0f, 0.6f, 0.2f) : new Vector3(0f, 0.95f, 1.3f);

        void UpdateDamage()
        {
            if (health < 40f && (damageSmoke -= Time.deltaTime) <= 0f)
            {
                damageSmoke = health < 20f ? 0.06f : 0.15f;
                float dark = Mathf.Clamp01(health / 40f) * 0.45f;
                TireSmoke.Spawn(transform.TransformPoint(EngineSpot), new Color(dark, dark, dark + 0.02f), 1.2f);
            }
            if (burnUntil >= 0f && Time.time >= burnUntil) Explode();
        }
        public float WheelSpinAngle => wheelSpin;
        /// <summary>Hauteur au-dessus du sol (ou d'un toit).</summary>
        public float Altitude
        {
            get
            {
                if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit h, 500f, ~0, QueryTriggerInteraction.Ignore))
                    return Mathf.Max(0f, h.distance - 0.5f);
                return 500f;
            }
        }
        float heading, lean;
        bool grounded;
        public bool Grounded => grounded;

        [Header("Moteur")]
        public float maxSpeed = 28f;          // m/s (environ 100 km/h)
        public float acceleration = 14f;
        public float reverseSpeed = 8f;
        public float brakeForce = 25f;

        [Header("Direction")]
        public float steerAngle = 95f;        // degrés par seconde à pleine vitesse de braquage
        public float grip = 6f;               // adhérence latérale (plus haut = moins de dérapage)
        public float handbrakeGrip = 1.2f;

        [Header("Suspension")]
        public float rideHeight = 0.6f;       // hauteur des points d'appui au-dessus du sol
        public float suspensionLength = 1.0f;
        public float springStrength = 7500f;
        public float springDamping = 2500f;
        public Vector2 wheelBase = new Vector2(0.8f, 1.4f); // demi-largeur, demi-longueur

        [Header("Burn (accélérateur + frein)")]
        public float burnoutSpin = 160f;      // degrés par seconde quand on tourne sur place

        [Header("Caméra quand on conduit")]
        public float cameraDistance = 6.5f;
        public float cameraHeight = 1.5f;

        [Header("Roues (visuel)")]
        public Transform[] frontWheels;
        public Transform[] allWheels;
        public float wheelRadius = 0.4f;

        [Header("Portière et siège conducteur (coordonnées locales)")]
        public Transform door;                       // pivot de la portière (charnière)
        public float doorOpenAngle = 70f;
        public Vector3 seatHip = new Vector3(-0.4f, 0.4f, -0.3f);   // où se placent les hanches du conducteur
        public Vector3 doorStand = new Vector3(-1.9f, 0f, -0.1f);   // où on se tient pour monter
        public float seatRecline = 15f;              // dossier incliné (degrés)

        Rigidbody rb;
        PlayerController driver;
        float steerVisual, wheelSpin, rearSpinExtra;

        public bool HasDriver => driver != null;

        // ---------- Pilote automatique (voitures PNJ) ----------
        /// <summary>Vol déjà signalé (ou voiture du joueur) : le propriétaire n'appelle plus la police.</summary>
        [HideInInspector] public bool theftReported;
        /// <summary>Voiture chère et rare (sportive, hélico, avion) : son propriétaire appelle la police si on la vole.</summary>
        public bool Valuable => modelId == "fulmina" || modelId == "helico" || modelId == "avion" || modelId == "yacht";
        [HideInInspector] public string modelId;      // modèle (pour le garage) : fulmina, petoche, taxi
        [HideInInspector] public Color paint = Color.white;
        [HideInInspector] public TrafficDriver ai;   // non nul : un PNJ conduit
        [HideInInspector] public Vector2 aiInput;     // x = volant (-1..1), y = pédale (-1 frein .. 1 accélérateur)
        [HideInInspector] public bool aiHold;         // le PNJ veut rester arrêté (frein de parking)
        [HideInInspector] public bool aiHorn;
        /// <summary>Conduit par un autre pilote automatique (police) qui remplit aiInput / aiLift.</summary>
        [HideInInspector] public bool aiDriven;
        [HideInInspector] public float aiLift;
        bool HasAI => ai != null || aiDriven;
        public bool IsAI => driver == null && HasAI;
        /// <summary>Le moteur tourne : quelqu'un (joueur ou PNJ) est au volant.</summary>
        public bool EngineOn => !Wrecked && (driver != null || HasAI);
        /// <summary>Le joueur est au volant.</summary>
        public bool PlayerDriving => driver != null;
        /// <summary>Appui sur l'accélérateur (0..1), joueur ou PNJ.</summary>
        public float Throttle => driver != null ? Mathf.Clamp01(Mathf.Abs(BBInput.Drive))
                               : HasAI ? Mathf.Clamp01(aiInput.y) : 0f;
        public bool HornOn => driver != null ? BBInput.Horn : HasAI && aiHorn;
        public Vector3 Velocity => rb != null ? rb.linearVelocity : Vector3.zero;
        public bool IsBurningOut { get; private set; }
        public bool IsSkidding { get; private set; }
        float smokeTimer;
        public float SpeedKmh => rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = 1200f;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.centerOfMass = new Vector3(0, -0.4f, 0); // centre de gravité bas = ne se retourne pas
        }

        void Start() { heading = transform.eulerAngles.y; }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void SetDriver(PlayerController p) { driver = p; }

        /// <summary>Hélicoptère qui apparaît déjà en vol (pales lancées).</summary>
        public void StartEngineInstant() { EnginePower = 1f; heading = transform.eulerAngles.y; }

        // ---------- Traces de gomme ----------
        readonly Dictionary<Transform, Vector3> lastSkidPoint = new Dictionary<Transform, Vector3>();

        /// <summary>
        /// Les roues arrière laissent des traces pendant un burn, un coup de frein à main
        /// à plus de 30 km/h, ou un fort dérapage.
        /// </summary>
        void UpdateSkidMarks()
        {
            if (allWheels == null) return;
            float sideSlip = Mathf.Abs(Vector3.Dot(rb.linearVelocity, transform.right));
            bool skidding = IsBurningOut
                            || (driver != null && BBInput.Brake && SpeedKmh > 30f)
                            || sideSlip > 4f;
            IsSkidding = skidding;
            foreach (var w in allWheels)
            {
                if (w == null || System.Array.IndexOf(frontWheels, w) >= 0) continue;
                if (!skidding) { lastSkidPoint.Remove(w); continue; }
                if (!Physics.Raycast(w.position, Vector3.down, out RaycastHit hit, wheelRadius + 0.5f, ~0,
                                     QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(transform))
                {
                    lastSkidPoint.Remove(w);
                    continue;
                }
                Vector3 p = hit.point;
                if (lastSkidPoint.TryGetValue(w, out var last))
                {
                    if ((p - last).sqrMagnitude > 0.15f * 0.15f)
                    {
                        SkidMarks.AddSegment(last, p, 0.24f);
                        lastSkidPoint[w] = p;
                    }
                }
                else
                {
                    // Début de trace : une petite tache sous la roue
                    SkidMarks.AddSegment(p - transform.forward * 0.15f, p + transform.forward * 0.15f, 0.24f);
                    lastSkidPoint[w] = p;
                }
            }
        }

        /// <summary>Ouvre (true) ou ferme (false) la portière en douceur.</summary>
        public System.Collections.IEnumerator SwingDoor(bool open, float duration = 0.3f)
        {
            if (door == null) yield break;
            if (open) SoundBank.PlayAt(SoundBank.Door(true), door.position, 0.6f);
            Quaternion from = door.localRotation;
            Quaternion to = Quaternion.Euler(0, open ? doorOpenAngle : 0f, 0);
            for (float t = 0; t < 1f; t += Time.deltaTime / duration)
            {
                if (door == null) yield break;   // portière arrachée ou véhicule détruit pendant le mouvement
                door.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            if (door == null) yield break;
            door.localRotation = to;
            if (!open) SoundBank.PlayAt(SoundBank.Door(false), door.position, 0.8f);
        }

        public Vector3 DoorStandWorld
        {
            get
            {
                Vector3 p = transform.TransformPoint(doorStand);
                p.y = transform.position.y;
                return p;
            }
        }

        void Update()
        {
            // Pales et hélice
            if (rotor != null) rotor.Rotate(0f, EnginePower * 1300f * Time.deltaTime, 0f, Space.Self);
            if (tailRotor != null) tailRotor.Rotate(EnginePower * 2200f * Time.deltaTime, 0f, 0f, Space.Self);
            if (propeller != null) propeller.Rotate(0f, 0f, EnginePower * 1800f * Time.deltaTime, Space.Self);
            if (Wrecked) return;
            UpdateDamage();
            // Moto / vélo : on penche dans les virages
            if (leanRoot != null)
            {
                float fwd = Vector3.Dot(rb.linearVelocity, transform.forward);
                float steer = driver != null ? BBInput.Move.x : 0f;
                float target = -steer * Mathf.Clamp01(Mathf.Abs(fwd) / 10f) * 32f;
                lean = Mathf.Lerp(lean, target, 5f * Time.deltaTime);
                leanRoot.localRotation = Quaternion.Euler(0f, 0f, lean);
            }
            if (driver != null && BBInput.ResetPressed && !IsAircraft) Flip();

            // Animation des roues
            float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
            wheelSpin += forwardSpeed / wheelRadius * Mathf.Rad2Deg * Time.deltaTime;
            float burnSpin = IsBurningOut ? 1500f * Time.deltaTime : 0f; // les roues arrière patinent

            UpdateSkidMarks();

            // Fumée de pneus pendant le burn
            if (IsBurningOut && allWheels != null && (smokeTimer -= Time.deltaTime) <= 0f)
            {
                smokeTimer = 0.05f;
                foreach (var w in allWheels)
                    if (w != null && System.Array.IndexOf(frontWheels, w) < 0)
                        TireSmoke.Spawn(w.position - Vector3.up * wheelRadius * 0.7f);
            }
            float targetSteer = driver != null ? BBInput.Move.x * 30f : IsAI ? aiInput.x * 30f : 0f;
            steerVisual = Mathf.Lerp(steerVisual, targetSteer, 10f * Time.deltaTime);
            if (allWheels != null)
                foreach (var w in allWheels)
                {
                    if (w == null) continue;
                    bool front = System.Array.IndexOf(frontWheels, w) >= 0;
                    if (!front) rearSpinExtra += burnSpin / 2f;
                    w.localRotation = Quaternion.Euler(wheelSpin + (front ? 0f : rearSpinExtra), front ? steerVisual : 0f, 0);
                }
        }

        Vector3 lastVelocity;

        /// <summary>
        /// Violence d'un choc pour un engin volant : contre le sol (surface plate), seule la vitesse de descente compte
        /// (on peut se poser vite sur une piste) ; contre un mur ou un véhicule, toute la vitesse compte.
        /// </summary>
        float AircraftImpact(Collision collision)
        {
            Vector3 rv = collision.relativeVelocity;
            if (collision.contactCount > 0)
            {
                Vector3 n = collision.GetContact(0).normal;
                if (Mathf.Abs(n.y) > 0.75f) return Mathf.Abs(Vector3.Dot(rv, n)) * 1.4f;
            }
            return rv.magnitude;
        }

        /// <summary>
        /// Violence réelle d'un choc : seulement la vitesse « dans » l'obstacle (pas celle avec laquelle on glisse le long).
        /// Rouler sur le sol, passer d'une route à une autre ou frôler une bordure ne compte pas comme un accident ;
        /// une grosse réception après un saut compte à moitié.
        /// </summary>
        float ImpactStrength(Collision collision)
        {
            Vector3 rv = collision.relativeVelocity;
            int n = collision.contactCount;
            if (n == 0) return rv.magnitude * 0.5f;
            float best = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 nrm = collision.GetContact(i).normal;
                float into = Mathf.Abs(Vector3.Dot(rv, nrm));
                if (nrm.y > 0.6f) into *= 0.5f;   // le sol (ou un toit) : seulement les grosses réceptions
                best = Mathf.Max(best, into);
            }
            return best;
        }

        // Quand on percute un objet cassable (lampadaire...), on le renverse
        // au lieu de s'arrêter net. Les arbres et les murs, eux, arrêtent la voiture.
        void OnCollisionEnter(Collision collision)
        {
            // Avion ou hélicoptère : un choc un peu violent, et c'est l'explosion
            // Avion ou hélicoptère : un gros choc l'abîme, un très gros le fait exploser
            if (IsAircraft && !Wrecked && collision.collider.GetComponentInParent<Pedestrian>() == null)
            {
                float hit = AircraftImpact(collision), limit = kind == VehicleKind.Plane ? 18f : 15f;
                if (hit > limit * 2f) { Explode(); return; }
                if (hit > limit) { TakeDamage((hit - limit) * 6f, null); return; }
            }
            // Un véhicule PNJ (ou sans conducteur) percute le joueur à pied
            var victim = collision.collider.GetComponentInParent<PlayerController>();
            if (victim != null && driver == null && victim.CurrentCar == null)
            {
                float v = collision.relativeVelocity.magnitude;
                if (v > 4f && PlayerHealth.I != null)
                {
                    victim.TakeHit(rb.linearVelocity);
                    PlayerHealth.I.Damage((v - 4f) * 5f, transform.position);
                }
                return;
            }
            var breakable = collision.collider.GetComponentInParent<Breakable>();
            if (breakable == null)
            {
                // Choc contre un mur, un arbre, une autre voiture : bruit sourd selon la violence
                float impact = ImpactStrength(collision);
                // Accident violent (plus de ~55 km/h de choc) : le conducteur PNJ n'y survit pas
                if (impact > 15f && ai != null)
                    ai.Crash(collision.contactCount > 0 ? collision.GetContact(0).point : transform.position);
                if (impact > 10f) Pedestrian.Spectacle(transform.position, 22f);
                // Gros choc au volant : le joueur est secoué (et blessé)
                if (impact > 16f && !IsAircraft) TakeDamage((impact - 16f) * 1.2f, driver != null ? driver.transform : null);
                if (driver != null && impact > 18f && PlayerHealth.I != null)
                    PlayerHealth.I.Damage((impact - 18f) * 4f, transform.position);
                if (impact > 3f)
                {
                    Vector3 at = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
                    SoundBank.PlayAt(SoundBank.Thud(), at, Mathf.Clamp01(impact / 15f), Random.Range(0.85f, 1.1f));
                }
                return;
            }
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
            breakable.TryBreak(rb, lastVelocity, point);
        }

        void FixedUpdate()
        {
            lastVelocity = rb.linearVelocity;
            IsBurningOut = false;
            if (Wrecked) { EnginePower = Mathf.MoveTowards(EnginePower, 0f, Time.fixedDeltaTime * 0.3f); return; }
            if (kind == VehicleKind.Heli) { HeliPhysics(); return; }
            if (kind == VehicleKind.Plane) { PlanePhysics(); return; }
            if (kind == VehicleKind.Boat) { BoatPhysics(); return; }
            EnginePower = EngineOn ? 1f : 0f;

            int contacts = Suspension();
            grounded = contacts > 0;
            if (contacts == 0)
            {
                // en l'air : pas de contrôle (une moto reste quand même droite)
                if (IsTwoWheeler) rb.MoveRotation(Upright(rb.rotation));
                return;
            }
            CarPhysics();
        }

        /// <summary>
        /// Suspension : 4 « ressorts » invisibles qui maintiennent le véhicule au-dessus du sol.
        /// Ça permet de monter sur les trottoirs sans se bloquer. Renvoie le nombre de ressorts qui touchent.
        /// </summary>
        int Suspension()
        {
            int contacts = 0;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -wheelBase.x : wheelBase.x;
                float sz = (i < 2) ? wheelBase.y : -wheelBase.y;
                Vector3 origin = transform.TransformPoint(new Vector3(sx, rideHeight, sz));
                if (Physics.Raycast(origin, -transform.up, out RaycastHit hit, suspensionLength, ~0,
                                    QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform))
                {
                    contacts++;
                    float compression = (suspensionLength - hit.distance) / suspensionLength;
                    float upSpeed = Vector3.Dot(rb.GetPointVelocity(origin), transform.up);
                    float force = compression * springStrength - upSpeed * springDamping;
                    rb.AddForceAtPosition(transform.up * Mathf.Max(0f, force), origin);
                }
            }
            return contacts;
        }

        /// <summary>Garde une moto ou un vélo droit (sans roulis) : c'est le visuel qui penche.</summary>
        Quaternion Upright(Quaternion r)
        {
            Vector3 f = r * Vector3.forward;
            if (Mathf.Abs(f.y) > 0.98f) return r;
            Quaternion target = Quaternion.LookRotation(f, Vector3.up);
            rb.angularVelocity -= f * Vector3.Dot(rb.angularVelocity, f);
            return Quaternion.Slerp(r, target, 0.5f);
        }

        void CarPhysics()
        {
            Vector2 input = driver != null ? new Vector2(BBInput.Move.x, BBInput.Drive) : IsAI ? aiInput : Vector2.zero;
            bool handbrake = driver != null && BBInput.Brake;
            Vector3 v = rb.linearVelocity;
            float forwardSpeed = Vector3.Dot(v, transform.forward);
            float dt = Time.fixedDeltaTime;

            // Burn : accélérateur + frein ensemble. La voiture reste sur place,
            // les roues arrière patinent et on peut la faire pivoter sur elle-même.
            bool burnout = driver != null && BBInput.Burnout && kind != VehicleKind.Bicycle;
            IsBurningOut = burnout;
            if (burnout)
            {
                // L'axe de rotation est au milieu des roues avant (les roues directrices) :
                // l'avant reste sur place et c'est l'arrière qui balaie le sol.
                Vector3 pivot = transform.TransformPoint(new Vector3(0f, 0f, wheelBase.y));
                float omega = input.x * burnoutSpin * Mathf.Deg2Rad;          // vitesse de rotation (rad/s)
                Vector3 spin = transform.up * omega;
                Vector3 target = Vector3.Cross(spin, rb.worldCenterOfMass - pivot);
                Vector3 vUp = transform.up * Vector3.Dot(v, transform.up);
                Vector3 flat = v - vUp;
                rb.linearVelocity = Vector3.MoveTowards(flat, target, brakeForce * 2f * dt) + vUp;
                rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, spin, 10f * dt);
                return;
            }

            // Accélération / freinage / marche arrière
            // Tout est proportionnel à l'appui sur la gâchette (le clavier donne toujours 100 %).
            float pedal = Mathf.Abs(input.y);
            if (input.y > 0.05f)
            {
                if (forwardSpeed < -0.5f) forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0, brakeForce * pedal * dt);
                else
                {
                    // La vitesse visée dépend de l'appui : à moitié enfoncée, on plafonne à mi-vitesse.
                    float targetSpeed = maxSpeed * pedal;
                    if (forwardSpeed < targetSpeed)
                        forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetSpeed, acceleration * Mathf.Lerp(0.5f, 1f, pedal) * dt);
                    else
                        forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetSpeed, 4f * dt);   // frein moteur doux
                }
            }
            else if (input.y < -0.05f)
            {
                if (forwardSpeed > 0.5f) forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0, Mathf.Max(3f, brakeForce * pedal) * dt);
                else forwardSpeed = Mathf.MoveTowards(forwardSpeed, -reverseSpeed * pedal, acceleration * 0.6f * pedal * dt);
            }
            else
            {
                // roue libre ; sans conducteur, la voiture freine (frein de parking)
                bool parked = driver == null && (!HasAI || aiHold);
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0, (parked ? brakeForce * 0.6f : 3f) * dt);
            }
            if (handbrake) forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0, brakeForce * 0.5f * dt);

            // Adhérence : on efface une partie du glissement sur le côté.
            Vector3 sideways = Vector3.Project(v, transform.right);
            float g = handbrake ? handbrakeGrip : grip;
            sideways = Vector3.Lerp(sideways, Vector3.zero, g * dt);
            float vertical = Vector3.Dot(v, transform.up);

            rb.linearVelocity = transform.forward * forwardSpeed + sideways + transform.up * vertical;

            // En pente, les pneus tiennent : la gravité ne fait pas glisser la voiture sur le côté…
            rb.AddForce(-Vector3.Project(Physics.gravity, transform.right), ForceMode.Acceleration);
            // …et une voiture garée (ou arrêtée par un PNJ) reste immobile, même dans une côte.
            bool parkedNow = driver == null && (!HasAI || aiHold);
            if (parkedNow && Mathf.Abs(forwardSpeed) < 1.5f)
            {
                rb.AddForce(-Vector3.Project(Physics.gravity, transform.forward), ForceMode.Acceleration);
                rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, transform.up * vertical, 6f * dt);
                rb.angularVelocity -= transform.up * Vector3.Dot(rb.angularVelocity, transform.up);
            }

            // Direction : on tourne plus quand on roule (et à l'envers en marche arrière).
            float speedFactor = Mathf.Clamp(forwardSpeed / 8f, -1f, 1f);
            float turn = input.x * steerAngle * speedFactor * dt;
            if (handbrake) turn *= 1.4f;
            Quaternion next = rb.rotation * Quaternion.Euler(0, turn, 0);
            if (IsTwoWheeler) next = Upright(next);
            rb.MoveRotation(next);
        }

        // ---------------- Hélicoptère ----------------

        /// <summary>
        /// Pilotage arcade : RT / Espace monter, LT / Ctrl descendre, stick gauche avant / arrière pour avancer
        /// (l'hélico penche), gauche / droite pour tourner. Les pales mettent ~3 s à prendre leur vitesse.
        /// </summary>
        void HeliPhysics()
        {
            float dt = Time.fixedDeltaTime;
            bool on = driver != null || aiDriven;
            EnginePower = Mathf.MoveTowards(EnginePower, on ? 1f : 0f, dt * (on ? 0.35f : 0.12f));
            int contacts = Suspension();
            grounded = contacts > 0;
            Vector2 mv = driver != null ? Vector2.ClampMagnitude(BBInput.Move, 1f) : aiDriven ? Vector2.ClampMagnitude(aiInput, 1f) : Vector2.zero;
            float lift = driver != null ? BBInput.Lift : aiDriven ? Mathf.Clamp(aiLift, -1f, 1f) : 0f;
            bool flying = EnginePower > 0.85f && (!grounded || lift > 0.05f);

            if (flying)
            {
                rb.AddForce(-Physics.gravity, ForceMode.Acceleration);   // les pales portent l'appareil
                Vector3 flatFwd = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                Vector3 target = flatFwd * mv.y * heliSpeed + Vector3.up * lift * climbSpeed;
                if (grounded && lift < 0.05f) target.y = Mathf.Min(target.y, 0f);
                rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, target, 14f * dt);
                heading += mv.x * 75f * dt;
            }
            else if (grounded)
            {
                // Posé : il ne glisse pas
                Vector3 v = rb.linearVelocity;
                rb.linearVelocity = Vector3.MoveTowards(v, Vector3.up * Mathf.Min(0f, v.y), 10f * dt);
                if (on) heading += mv.x * 30f * dt * EnginePower;
            }
            else if (EnginePower > 0.3f)
            {
                // Pales qui ralentissent : on descend en autorotation
                rb.AddForce(-Physics.gravity * EnginePower * 0.8f, ForceMode.Acceleration);
            }

            // Assiette : il penche vers l'avant pour avancer et dans les virages
            Vector3 flatV = rb.linearVelocity; flatV.y = 0f;
            float fwdSpeed = Vector3.Dot(flatV, Quaternion.Euler(0f, heading, 0f) * Vector3.forward);
            float pitch = grounded && !flying ? 0f : Mathf.Clamp(fwdSpeed / heliSpeed, -1f, 1f) * 16f + mv.y * 6f;
            float roll = grounded && !flying ? 0f : -mv.x * 12f * Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 8f + 0.3f);
            Quaternion wanted = Quaternion.Euler(pitch, heading, roll);
            if (grounded && !flying)
            {
                // Au sol, on suit la pente
                Vector3 f = Vector3.ProjectOnPlane(Quaternion.Euler(0f, heading, 0f) * Vector3.forward, transform.up);
                wanted = Quaternion.LookRotation(f, transform.up);
            }
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, wanted, 4f * dt));
            rb.angularVelocity = Vector3.zero;
            KeepInsideWorld();
        }

        // ---------------- Bateau ----------------

        float sprayTimer;

        /// <summary>
        /// Pilotage arcade : RT / Z avancer, LT / S freiner puis reculer, stick / Q-D pour tourner.
        /// Le bateau flotte sur les vagues, glisse un peu dans les virages, lève le nez en accélérant
        /// et se penche dans les virages. Sans pilote, il reste à l'ancre.
        /// </summary>
        void BoatPhysics()
        {
            float dt = Time.fixedDeltaTime, t = Time.time;
            bool on = driver != null || HasAI;
            Vector2 input = driver != null ? new Vector2(BBInput.Move.x, BBInput.Drive) : IsAI ? aiInput : Vector2.zero;
            Vector3 pos = transform.position;
            float sea = Island.SeaLevel;
            float wave = (0.22f * Mathf.Sin(t * 1.3f + pos.x * 0.08f) + 0.14f * Mathf.Sin(t * 0.9f + pos.z * 0.11f)) * waveRock;
            Afloat = pos.y < sea + 0.6f && CityTerrain.Height(pos.x, pos.z) < sea - 0.2f;
            grounded = Afloat;

            Vector3 v = rb.linearVelocity;
            Vector3 fwdDir = Quaternion.Euler(0f, heading, 0f) * Vector3.forward, rightDir = Quaternion.Euler(0f, heading, 0f) * Vector3.right;
            float fwd = Vector3.Dot(v, fwdDir), side = Vector3.Dot(v, rightDir);
            EnginePower = Mathf.MoveTowards(EnginePower, on ? 0.3f + 0.7f * Mathf.Abs(input.y) : 0f, dt * 2f);

            if (pos.y < sea + 0.6f)
            {
                // La coque flotte : elle suit la surface (et les vagues), sans couler
                float err = sea - draft + wave - pos.y;
                rb.AddForce(-Physics.gravity + Vector3.up * Mathf.Clamp(err * 30f - v.y * 6f, -25f, 25f), ForceMode.Acceleration);
            }
            if (Afloat)
            {
                float pedal = Mathf.Abs(input.y);
                if (input.y > 0.05f) fwd = fwd < -0.5f ? Mathf.MoveTowards(fwd, 0f, brakeForce * dt)
                                                       : Mathf.MoveTowards(fwd, maxSpeed * pedal, acceleration * Mathf.Lerp(0.5f, 1f, pedal) * dt);
                else if (input.y < -0.05f) fwd = fwd > 0.5f ? Mathf.MoveTowards(fwd, 0f, brakeForce * pedal * dt)
                                                            : Mathf.MoveTowards(fwd, -reverseSpeed * pedal, acceleration * 0.5f * dt);
                else fwd = Mathf.MoveTowards(fwd, 0f, (on ? 2f : 4f) * dt);   // l'eau freine ; à l'ancre, il s'arrête
                side = Mathf.MoveTowards(side, 0f, grip * Mathf.Max(1f, Mathf.Abs(side)) * dt);   // ça glisse un peu dans les virages
                // On tourne même lentement (l'hélice pousse), à l'envers en marche arrière
                float steerF = Mathf.Clamp(Mathf.Abs(fwd) / 6f, on ? 0.3f : 0f, 1f) * (fwd < -0.5f ? -1f : 1f);
                heading += input.x * steerAngle * steerF * dt;
                rb.linearVelocity = fwdDir * fwd + rightDir * side + Vector3.up * rb.linearVelocity.y;
            }
            else if (pos.y >= sea + 0.6f && Altitude < 0.6f)
            {
                // Échoué sur la plage : il ne glisse presque plus
                rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, Vector3.up * Mathf.Min(0f, v.y), 6f * dt);
            }

            // Assiette : le nez se lève avec la vitesse, le bateau se penche dans les virages et danse sur l'eau
            float speedF = Mathf.Clamp01(fwd / Mathf.Max(1f, maxSpeed));
            float pitch = -speedF * 6f + Mathf.Sin(t * 1.7f + pos.z * 0.1f) * 2.2f * waveRock * (1f - 0.6f * speedF);
            float roll = -input.x * 9f * Mathf.Clamp01(Mathf.Abs(fwd) / 10f) + Mathf.Sin(t * 1.1f + pos.x * 0.07f) * 2.5f * waveRock;
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.Euler(pitch, heading, roll), 5f * dt));
            rb.angularVelocity = Vector3.zero;

            // L'écume à l'arrière quand on fonce
            if (Afloat && Mathf.Abs(fwd) > 4f && (sprayTimer -= dt) <= 0f)
            {
                sprayTimer = 0.06f;
                Vector3 stern = transform.TransformPoint(new Vector3(0f, 0f, -hullLength * 0.5f));
                stern.y = sea + 0.1f;
                TireSmoke.Spawn(stern + rightDir * Random.Range(-0.6f, 0.6f), new Color(0.95f, 0.98f, 1f), Mathf.Lerp(0.6f, 1.4f, speedF));
            }
            KeepInsideWorld();
        }

        // ---------------- Avion ----------------

        /// <summary>
        /// Pilotage arcade façon GTA V :
        /// RT (Espace) = gaz, LT (Ctrl) = freins / réduire ; stick gauche (Z/S, Q/D) : avant = piquer,
        /// arrière = cabrer, côtés = s'incliner (l'avion vire tout seul quand il est incliné) ;
        /// LB / RB (flèches) = gouverne de direction. Stick lâché : l'avion se remet à plat tout seul.
        /// Décollage : gaz à fond sur la piste, puis tirer le stick vers soi au-delà de ~95 km/h.
        /// Atterrissage : arriver doucement, nez à plat, puis LT pour freiner.
        /// </summary>
        float pitchIn;   // tangage demandé, lissé

        void PlanePhysics()
        {
            float dt = Time.fixedDeltaTime;
            bool on = driver != null;
            Vector2 mv = on ? BBInput.PlaneStick : Vector2.zero;
            float gas = on ? BBInput.PlaneThrottle : 0f, brake = on ? BBInput.PlaneBrake : 0f;
            float rudder = on ? BBInput.Rudder : 0f;
            int contacts = Suspension();
            grounded = contacts > 0;

            // Gaz : RT pousse la manette ; lâché en vol, l'avion garde une vitesse de croisière (pas de décrochage surprise)
            float wantLever = gas > 0.05f ? gas : brake > 0.05f ? 0f : (grounded ? 0f : 0.55f);
            if (!on) wantLever = 0f;
            ThrottleLever = Mathf.MoveTowards(ThrottleLever, wantLever, (wantLever > ThrottleLever ? 0.7f : 0.45f) * dt);
            EnginePower = Mathf.MoveTowards(EnginePower, on ? 0.25f + 0.75f * ThrottleLever : 0f, dt * 0.8f);

            Vector3 v = rb.linearVelocity;
            float speed = Vector3.Dot(v, transform.forward);
            // En vol, c'est la vitesse de l'air qui compte (pas seulement celle dans l'axe du nez) :
            // lever le nez ne fait plus chuter brutalement la vitesse, donc plus de décrochage surprise.
            if (!grounded) speed = Mathf.Max(speed, v.magnitude * 0.97f);
            float target = ThrottleLever * maxSpeed;
            float accel = speed < target ? acceleration : 2f + brake * (grounded ? 10f : 4f);
            speed = Mathf.MoveTowards(speed, target, accel * dt);
            speed += Vector3.Dot(Physics.gravity, transform.forward) * 0.2f * dt;   // en montée on perd un peu de vitesse
            float liftF = Mathf.Clamp01((speed - stallSpeed) / (takeoffSpeed - stallSpeed));
            rb.AddForce(-Physics.gravity * liftF, ForceMode.Acceleration);

            float pitchAngle = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;   // > 0 : nez en haut
            bool pullingUp = mv.y < -0.15f;
            if (grounded && !(liftF > 0.85f && pullingUp) && pitchAngle < 8f)
            {
                // Au sol : il roule comme une voiture (stick ou gouverne pour tourner, LT pour freiner)
                if (!on) speed = Mathf.MoveTowards(speed, 0f, 6f * dt);
                if (brake > 0.05f) speed = Mathf.MoveTowards(speed, 0f, 12f * brake * dt);
                Vector3 side = Vector3.Project(v, transform.right) * (1f - 6f * dt);
                float vertical = Vector3.Dot(v, transform.up);
                rb.linearVelocity = transform.forward * speed + side + transform.up * vertical;
                rb.AddForce(-Vector3.Project(Physics.gravity, transform.right), ForceMode.Acceleration);
                float steer = Mathf.Clamp(mv.x + rudder, -1f, 1f);
                float turn = steer * 40f * Mathf.Clamp01(Mathf.Abs(speed) / 3f) * dt;
                // On remet les ailes à plat et le nez à l'horizontale (atterrissage un peu de travers)
                Quaternion level = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, Vector3.up);
                rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, level, 40f * dt) * Quaternion.Euler(0f, turn, 0f));
                rb.angularVelocity = Vector3.zero;
            }
            else
            {
                // En vol : la vitesse suit le nez (sauf en décrochage, où l'avion s'enfonce)
                Vector3 aligned = transform.forward * speed;
                Vector3 slip = Vector3.Project(v - aligned, Vector3.up) * (1f - liftF);
                rb.linearVelocity = Vector3.Lerp(v, aligned + slip, 5f * dt);

                float bank = Mathf.Asin(Mathf.Clamp(transform.right.y, -1f, 1f)) * Mathf.Rad2Deg;   // > 0 : incliné à gauche
                // Roulis : le stick incline l'avion (60° maximum) ; lâché, il revient à plat
                float wantBank = -mv.x * 60f;
                float rollD = Mathf.Clamp((wantBank - bank) * 2.2f, -90f, 90f) * dt;
                // Tangage : 50°/s ; stick lâché, le nez revient doucement vers l'horizon (pas au-delà de ±70°)
                // (au clavier, l'appui monte progressivement : un petit coup = petit mouvement)
                pitchIn = Mathf.MoveTowards(pitchIn, mv.y, (Mathf.Abs(mv.y) > Mathf.Abs(pitchIn) ? 1.8f : 4f) * dt);
                float pitchD = pitchIn * 35f * dt;
                if (Mathf.Abs(mv.y) < 0.1f) pitchD += Mathf.Clamp(pitchAngle * 0.6f, -12f, 12f) * dt;
                // Montée limitée selon la vitesse (40° au mieux) : on ne peut pas se mettre à la verticale et caler
                float maxClimb = Mathf.Lerp(12f, 40f, Mathf.InverseLerp(stallSpeed, takeoffSpeed * 1.4f, speed));
                if (pitchAngle > maxClimb && pitchD < 0f) pitchD = Mathf.Max(pitchD, (pitchAngle - maxClimb) * 2f * dt);
                if (pitchAngle < -60f && pitchD > 0f) pitchD = 0f;
                if (grounded && pullingUp) pitchD = Mathf.Min(pitchD, -12f * dt);   // rotation au décollage
                // Décrochage : le nez retombe tout seul
                if (liftF < 0.3f) pitchD += (1f - liftF) * 20f * dt;
                // Virage : l'avion incliné tourne (virage coordonné), et la gouverne ajoute un peu de lacet
                float yawD = (-bank * 1.1f + rudder * 30f) * dt;
                rb.MoveRotation(Quaternion.Euler(0f, yawD, 0f) * rb.rotation * Quaternion.Euler(pitchD, 0f, rollD));
                rb.angularVelocity = Vector3.zero;
            }
            KeepInsideWorld();
        }

        /// <summary>Les engins volants ne partent pas au bout du monde : au-delà de la limite, ils sont repoussés.</summary>
        void KeepInsideWorld()
        {
            if (WorldCenter == null) return;
            Vector3 d = transform.position - WorldCenter.Value; d.y = 0f;
            if (d.magnitude > WorldRadius)
            {
                Vector3 back = -d.normalized;
                rb.AddForce(back * 6f, ForceMode.Acceleration);
                if (kind == VehicleKind.Heli || kind == VehicleKind.Boat) heading = Mathf.MoveTowardsAngle(heading, Quaternion.LookRotation(back).eulerAngles.y, 40f * Time.fixedDeltaTime);
                else rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(back, Vector3.up), 25f * Time.fixedDeltaTime));
            }
            if (transform.position.y > 400f) rb.AddForce(Vector3.down * 8f, ForceMode.Acceleration);
        }

        /// <summary>Centre et rayon de la zone où l'on peut voler.</summary>
        public static Vector3? WorldCenter;
        public static float WorldRadius = 450f;

        // ---------------- Explosion ----------------

        /// <summary>Le véhicule explose : épave noircie, dégâts autour, le pilote est éjecté.</summary>
        public void Explode()
        {
            if (Wrecked) return;
            Wrecked = true;
            if (driver != null) driver.EjectFromVehicle(true);   // l'explosion juste après le blesse
            driver = null;
            if (ai != null) ai.Crash(transform.position);
            if (burning != null) Destroy(burning.gameObject);
            if (!IsAircraft)
            {
                // La voiture saute en l'air en tournoyant
                rb.AddForce(Vector3.up * rb.mass * 7f, ForceMode.Impulse);
                rb.AddTorque(Random.onUnitSphere * rb.mass * 3f, ForceMode.Impulse);
            }
            Explosion.Spawn(rb.worldCenterOfMass, 8f, 1f, lastAttacker);
            var burnt = VoxelKit.Solid(VoxelKit.Hex("#1E1B1A"), 0.05f);
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.GetComponentInParent<PlayerController>() == null) r.sharedMaterial = burnt;
            Fire.Attach(transform, rb.centerOfMass + Vector3.up * 0.6f, 25f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { WorldCenter = null; }

        /// <summary>Remet la voiture sur ses roues (touche R).</summary>
        public void Flip()
        {
            transform.position += Vector3.up * 1.5f;
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
