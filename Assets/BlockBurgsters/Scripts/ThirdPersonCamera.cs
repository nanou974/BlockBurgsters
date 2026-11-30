using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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

        [Header("Sensation de vitesse (en voiture)")]
        public float baseFov = 65f;
        public float maxExtraFov = 22f;          // le champ de vision s'élargit avec la vitesse
        public float maxExtraDistance = 2.5f;    // la caméra recule un peu
        public float shakeAmount = 0.06f;        // tremblement à haute vitesse (mètres)
        public float maxMotionBlur = 0.45f;
        public float speedForFullEffect = 130f;  // km/h

        float distance, height, yaw, pitch = 15f;
        float wantedDistance;
        float speedFx;          // 0 = à l'arrêt / à pied, 1 = pleine vitesse
        Camera cam;
        Volume blurVolume;
        MotionBlur motionBlur;

        void Start()
        {
            distance = wantedDistance = defaultDistance;
            height = defaultHeight;
            if (target != null) yaw = target.eulerAngles.y;
            LockCursor(true);
            cam = GetComponent<Camera>();
            SetupMotionBlur();
        }

        /// <summary>Flou de mouvement (post-traitement URP), dosé selon la vitesse.</summary>
        void SetupMotionBlur()
        {
            if (cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            motionBlur = profile.Add<MotionBlur>(true);
            motionBlur.intensity.Override(maxMotionBlur);
            motionBlur.quality.Override(MotionBlurQuality.Medium);

            var go = new GameObject("Flou de vitesse");
            blurVolume = go.AddComponent<Volume>();
            blurVolume.isGlobal = true;
            blurVolume.priority = 10f;
            blurVolume.sharedProfile = profile;
            blurVolume.weight = 0f;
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

            // Sensation de vitesse : plus on va vite, plus le champ s'élargit, la caméra recule et tremble
            float kmh = 0f;
            if (target.TryGetComponent<CarController>(out var driven)) kmh = driven.SpeedKmh;
            speedFx = Mathf.Lerp(speedFx, Mathf.Clamp01(kmh / speedForFullEffect), 3f * Time.deltaTime);
            float fx = speedFx * speedFx;   // l'effet monte surtout dans les hautes vitesses
            if (cam != null) cam.fieldOfView = baseFov + maxExtraFov * fx;
            if (blurVolume != null) blurVolume.weight = fx;

            distance = Mathf.Lerp(distance, wantedDistance + maxExtraDistance * fx, 5f * Time.deltaTime);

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

            // Léger tremblement au-delà de la moitié de la vitesse max
            float shake = Mathf.Clamp01((speedFx - 0.5f) * 2f) * shakeAmount;
            if (shake > 0f)
            {
                float t = Time.time * 18f;
                transform.position += transform.right * (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * shake * 2f
                                    + transform.up * (Mathf.PerlinNoise(0.7f, t) - 0.5f) * shake * 2f;
            }
        }
    }
}
