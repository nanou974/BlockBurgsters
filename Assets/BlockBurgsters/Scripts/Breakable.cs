using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Objet de rue qui se renverse quand une voiture le percute assez vite
    /// (lampadaires, bouches d'incendie). Les arbres et les bâtiments n'ont pas
    /// ce script : ils restent solides.
    /// Quand le joueur s'est éloigné d'environ deux pâtés de maisons, l'objet
    /// est remis en place (comme si la ville l'avait réparé).
    /// </summary>
    public class Breakable : MonoBehaviour
    {
        public enum Kind { Lampadaire, BoucheIncendie }

        public Kind kind = Kind.Lampadaire;
        [Tooltip("Vitesse d'impact minimale pour le casser (km/h).")]
        public float breakSpeedKmh = 15f;
        [Tooltip("Poids de l'objet une fois arraché (kg).")]
        public float mass = 60f;
        [Tooltip("Part de sa vitesse que la voiture garde après le choc.")]
        [Range(0f, 1f)] public float carKeepsSpeed = 0.85f;
        [Tooltip("Distance au joueur (m) au-delà de laquelle l'objet est réparé.")]
        public float repairDistance = 84f;   // ~2 pâtés de maisons

        public bool IsBroken { get; private set; }

        // État d'origine, pour pouvoir tout remettre en place
        Transform originalParent;
        Vector3 originalPos;
        Quaternion originalRot;
        readonly Dictionary<Renderer, Material> originalMats = new Dictionary<Renderer, Material>();
        WaterJet jet;
        static Transform player;
        float nextCheck;

        void Start()
        {
            originalParent = transform.parent;
            originalPos = transform.localPosition;
            originalRot = transform.localRotation;
            foreach (var r in GetComponentsInChildren<Renderer>()) originalMats[r] = r.sharedMaterial;
        }

        /// <summary>Appelé par la voiture au moment du choc.</summary>
        public bool TryBreak(Rigidbody car, Vector3 carVelocityBeforeHit, Vector3 hitPoint)
        {
            if (IsBroken) return false;
            if (carVelocityBeforeHit.magnitude * 3.6f < breakSpeedKmh) return false;
            IsBroken = true;
            Vector3 basePoint = transform.position;

            // L'objet devient « physique » : il tombe et roule.
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = carVelocityBeforeHit * 0.8f + Vector3.up * 2f;
            // Il bascule autour du point de choc
            rb.AddForceAtPosition(carVelocityBeforeHit.normalized * mass * 4f, hitPoint + Vector3.up * 1.5f,
                                  ForceMode.Impulse);

            if (kind == Kind.Lampadaire)
            {
                // La lampe s'éteint, et le métal sonne
                foreach (var r in GetComponentsInChildren<Renderer>())
                    if (r.name == "Lampe") r.sharedMaterial = VoxelKit.Solid(VoxelKit.Hex("#6B6B60"));
                SoundBank.PlayAt(SoundBank.Clang(), hitPoint, 0.9f, Random.Range(0.9f, 1.1f));
            }
            else
            {
                // Bouche d'incendie : un geyser jaillit de sa base
                SoundBank.PlayAt(SoundBank.Thud(), hitPoint, 0.9f, 1.3f);
                jet = WaterJet.Create(basePoint);
            }

            // La voiture garde presque toute sa vitesse, et ne se cogne pas une 2e fois tout de suite.
            if (car != null)
            {
                car.linearVelocity = carVelocityBeforeHit * carKeepsSpeed;
                StartCoroutine(IgnoreCar(car));
            }
            return true;
        }

        void Update()
        {
            if (!IsBroken || Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            if (player == null)
            {
                var p = FindFirstObjectByType<PlayerController>();
                if (p == null) return;
                player = p.transform;
            }
            Vector3 home = originalParent != null ? originalParent.TransformPoint(originalPos) : originalPos;
            Vector3 d = player.position - home;
            d.y = 0f;
            if (d.magnitude > repairDistance) Repair();
        }

        /// <summary>Remet l'objet debout à sa place d'origine.</summary>
        public void Repair()
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                Destroy(rb);
            }
            transform.SetParent(originalParent, false);
            transform.localPosition = originalPos;
            transform.localRotation = originalRot;
            foreach (var kv in originalMats)
                if (kv.Key != null) kv.Key.sharedMaterial = kv.Value;
            if (jet != null) Destroy(jet.gameObject);
            IsBroken = false;
        }

        IEnumerator IgnoreCar(Rigidbody car)
        {
            var mine = GetComponentsInChildren<Collider>();
            var theirs = car.GetComponentsInChildren<Collider>();
            foreach (var a in mine) foreach (var b in theirs) Physics.IgnoreCollision(a, b, true);
            yield return new WaitForSeconds(0.4f);
            foreach (var a in mine) foreach (var b in theirs)
                if (a != null && b != null) Physics.IgnoreCollision(a, b, false);
        }
    }
}
