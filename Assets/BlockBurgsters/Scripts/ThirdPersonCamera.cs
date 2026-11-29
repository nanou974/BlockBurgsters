using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Caméra à la 3e personne qui tourne autour de la cible avec la souris
    /// et se rapproche quand un mur est dans le chemin.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float defaultDistance = 5f;
        public float defaultHeight = 1.6f;
        public float mouseSensitivity = 3f;
        public float minPitch = -30f, maxPitch = 70f;

        float distance, height, yaw, pitch = 15f;
        float wantedDistance;

        void Start()
        {
            distance = wantedDistance = defaultDistance;
            height = defaultHeight;
            if (target != null) yaw = target.eulerAngles.y;
            LockCursor(true);
        }

        public void SetTarget(Transform t, float dist, float h)
        {
            target = t;
            wantedDistance = dist;
            height = h;
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void LateUpdate()
        {
            if (BBInput.EscapePressed) LockCursor(false);
            if (BBInput.ClickPressed) LockCursor(true);
            if (target == null) return;

            {
                // Souris (seulement quand elle est capturée) + joystick droit de la manette
                Vector2 look = BBInput.StickLook;
                if (Cursor.lockState == CursorLockMode.Locked) look += BBInput.Look;
                yaw += look.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - look.y * mouseSensitivity, minPitch, maxPitch);
                wantedDistance = Mathf.Clamp(wantedDistance - BBInput.Scroll, 2.5f, 15f);

                // En voiture : si on ne touche pas la souris, la caméra se replace doucement derrière.
                if (look.sqrMagnitude < 0.01f && target.TryGetComponent<CarController>(out var car) && car.SpeedKmh > 15f)
                    yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, 2f * Time.deltaTime);
            }

            distance = Mathf.Lerp(distance, wantedDistance, 5f * Time.deltaTime);

            Vector3 pivot = target.position + Vector3.up * height;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 wanted = pivot - rot * Vector3.forward * distance;

            // Si un mur se trouve entre la cible et la caméra, on se rapproche.
            Vector3 dir = wanted - pivot;
            float d = dir.magnitude;
            var hits = Physics.SphereCastAll(pivot, 0.25f, dir.normalized, d, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(target) || target.IsChildOf(hit.transform)) continue;
                if (hit.distance < d) d = hit.distance;
            }

            transform.position = pivot + dir.normalized * Mathf.Max(d, 0.5f);
            transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
        }
    }
}
