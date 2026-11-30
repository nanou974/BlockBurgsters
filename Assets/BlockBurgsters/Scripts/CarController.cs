using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Conduite « arcade » simple : accélérer, freiner, tourner, frein à main.
    /// Pas de vraie simulation de roues, pour que ce soit facile à régler.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        public static readonly List<CarController> All = new List<CarController>();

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
        [HideInInspector] public string modelId;      // modèle (pour le garage) : fulmina, petoche, taxi
        [HideInInspector] public Color paint = Color.white;
        [HideInInspector] public TrafficDriver ai;   // non nul : un PNJ conduit
        [HideInInspector] public Vector2 aiInput;     // x = volant (-1..1), y = pédale (-1 frein .. 1 accélérateur)
        [HideInInspector] public bool aiHold;         // le PNJ veut rester arrêté (frein de parking)
        [HideInInspector] public bool aiHorn;
        public bool IsAI => driver == null && ai != null;
        /// <summary>Le moteur tourne : quelqu'un (joueur ou PNJ) est au volant.</summary>
        public bool EngineOn => driver != null || ai != null;
        /// <summary>Appui sur l'accélérateur (0..1), joueur ou PNJ.</summary>
        public float Throttle => driver != null ? Mathf.Clamp01(Mathf.Abs(BBInput.Drive))
                               : ai != null ? Mathf.Clamp01(aiInput.y) : 0f;
        public bool HornOn => driver != null ? BBInput.Horn : ai != null && aiHorn;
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

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void SetDriver(PlayerController p) { driver = p; }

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
                door.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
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
            if (driver != null && BBInput.ResetPressed) Flip();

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

        // Quand on percute un objet cassable (lampadaire...), on le renverse
        // au lieu de s'arrêter net. Les arbres et les murs, eux, arrêtent la voiture.
        void OnCollisionEnter(Collision collision)
        {
            var breakable = collision.collider.GetComponentInParent<Breakable>();
            if (breakable == null)
            {
                // Choc contre un mur, un arbre, une autre voiture : bruit sourd selon la violence
                float impact = collision.relativeVelocity.magnitude;
                // Accident violent (plus de ~55 km/h de choc) : le conducteur PNJ n'y survit pas
                if (impact > 15f && ai != null)
                    ai.Crash(collision.contactCount > 0 ? collision.GetContact(0).point : transform.position);
                if (impact > 10f) Pedestrian.Spectacle(transform.position, 22f);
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
            // Suspension : 4 « ressorts » invisibles qui maintiennent la voiture au-dessus du sol.
            // Ça permet de monter sur les trottoirs sans se bloquer.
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
            if (contacts == 0) return; // en l'air : pas de contrôle

            Vector2 input = driver != null ? new Vector2(BBInput.Move.x, BBInput.Drive) : IsAI ? aiInput : Vector2.zero;
            bool handbrake = driver != null && BBInput.Brake;
            Vector3 v = rb.linearVelocity;
            float forwardSpeed = Vector3.Dot(v, transform.forward);
            float dt = Time.fixedDeltaTime;

            // Burn : accélérateur + frein ensemble. La voiture reste sur place,
            // les roues arrière patinent et on peut la faire pivoter sur elle-même.
            bool burnout = driver != null && BBInput.Burnout;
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
                bool parked = driver == null && (ai == null || aiHold);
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
            bool parkedNow = driver == null && (ai == null || aiHold);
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
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0, turn, 0));
        }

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
