using System.Collections;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Objet de rue qui se renverse quand une voiture le percute assez vite
    /// (lampadaires, bouches d'incendie). Les arbres et les bâtiments n'ont pas
    /// ce script : ils restent solides.
    /// </summary>
    public class Breakable : MonoBehaviour
    {
        [Tooltip("Vitesse d'impact minimale pour le casser (km/h).")]
        public float breakSpeedKmh = 15f;
        [Tooltip("Poids de l'objet une fois arraché (kg).")]
        public float mass = 60f;
        [Tooltip("Part de sa vitesse que la voiture garde après le choc.")]
        [Range(0f, 1f)] public float carKeepsSpeed = 0.85f;

        public bool IsBroken { get; private set; }

        /// <summary>Appelé par la voiture au moment du choc.</summary>
        public bool TryBreak(Rigidbody car, Vector3 carVelocityBeforeHit, Vector3 hitPoint)
        {
            if (IsBroken) return false;
            if (carVelocityBeforeHit.magnitude * 3.6f < breakSpeedKmh) return false;
            IsBroken = true;

            // L'objet devient « physique » : il tombe et roule.
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            Vector3 push = carVelocityBeforeHit * 0.8f + Vector3.up * 2f;
            rb.linearVelocity = push;
            // Il bascule autour du point de choc
            rb.AddForceAtPosition(carVelocityBeforeHit.normalized * mass * 4f, hitPoint + Vector3.up * 1.5f,
                                  ForceMode.Impulse);

            // Les lampes s'éteignent
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.name == "Lampe") r.sharedMaterial = VoxelKit.Solid(VoxelKit.Hex("#6B6B60"));

            // La voiture garde presque toute sa vitesse, et ne se cogne pas une 2e fois tout de suite.
            if (car != null)
            {
                car.linearVelocity = carVelocityBeforeHit * carKeepsSpeed;
                StartCoroutine(IgnoreCar(car));
            }
            return true;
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
