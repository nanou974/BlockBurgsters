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

        [Header("Caméra quand on conduit")]
        public float cameraDistance = 8f;
        public float cameraHeight = 1.8f;

        [Header("Roues (visuel)")]
        public Transform[] frontWheels;
        public Transform[] allWheels;
        public float wheelRadius = 0.4f;

        Rigidbody rb;
        PlayerController driver;
        float steerVisual, wheelSpin;

        public bool HasDriver => driver != null;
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

        void Update()
        {
            if (driver != null && BBInput.ResetPressed) Flip();

            // Animation des roues
            float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
            wheelSpin += forwardSpeed / wheelRadius * Mathf.Rad2Deg * Time.deltaTime;
            float targetSteer = driver != null ? BBInput.Move.x * 30f : 0f;
            steerVisual = Mathf.Lerp(steerVisual, targetSteer, 10f * Time.deltaTime);
            if (allWheels != null)
                foreach (var w in allWheels)
                {
                    if (w == null) continue;
                    bool front = System.Array.IndexOf(frontWheels, w) >= 0;
                    w.localRotation = Quaternion.Euler(wheelSpin, front ? steerVisual : 0f, 0);
                }
        }

        Vector3 lastVelocity;

        // Quand on percute un objet cassable (lampadaire...), on le renverse
        // au lieu de s'arrêter net. Les arbres et les murs, eux, arrêtent la voiture.
        void OnCollisionEnter(Collision collision)
        {
            var breakable = collision.collider.GetComponentInParent<Breakable>();
            if (breakable == null) return;
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
            breakable.TryBreak(rb, lastVelocity, point);
        }

        void FixedUpdate()
        {
            lastVelocity = rb.linearVelocity;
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

            Vector2 input = driver != null ? new Vector2(BBInput.Move.x, BBInput.Drive) : Vector2.zero;
            bool handbrake = driver != null && BBInput.Brake;
            Vector3 v = rb.linearVelocity;
            float forwardSpeed = Vector3.Dot(v, transform.forward);
            float dt = Time.fixedDeltaTime;

            // Accélération / freinage / marche arrière
            if (input.y > 0.1f)
            {
                if (forwardSpeed < -0.5f) forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0, brakeForce * dt);
                else forwardSpeed = Mathf.MoveTowards(forwardSpeed, maxSpeed, acceleration * input.y * dt);
            }
            else if (input.y < -0.1f)
            {
                if (forwardSpeed > 0.5f) forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0, brakeForce * dt);
                else forwardSpeed = Mathf.MoveTowards(forwardSpeed, -reverseSpeed, acceleration * 0.6f * dt);
            }
            else
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0, 3f * dt); // roue libre
            }
            if (handbrake) forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0, brakeForce * 0.5f * dt);

            // Adhérence : on efface une partie du glissement sur le côté.
            Vector3 sideways = Vector3.Project(v, transform.right);
            float g = handbrake ? handbrakeGrip : grip;
            sideways = Vector3.Lerp(sideways, Vector3.zero, g * dt);
            float vertical = Vector3.Dot(v, transform.up);

            rb.linearVelocity = transform.forward * forwardSpeed + sideways + transform.up * vertical;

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
