using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BlockBurgsters
{
    /// <summary>
    /// Caméra à la 3e personne qui tourne autour de la cible avec la souris ou le joystick droit,
    /// et se rapproche quand un mur est dans le chemin. Avec la manette, elle revient d'elle-même
    /// derrière le joueur quand on lâche le joystick ; avec la souris, elle reste où on l'a mise.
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
        bool lookingWithStick = true;  // le joueur regarde autour de lui avec la manette (et pas la souris)
        float stickIdle = 10f;  // temps depuis qu'il a lâché le joystick droit
        float lookIdle = 10f;   // temps depuis la dernière action sur la caméra (souris ou stick)
        Vector3 lastTargetPos;

        [Header("Recentrage (manette)")]
        public float recenterDelay = 0.8f;       // secondes après avoir lâché le joystick droit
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

        float hitShake;

        /// <summary>Visée (LT) : caméra par-dessus l'épaule, plus proche, champ de vision resserré.</summary>
        public static bool Aiming;
        /// <summary>Lunette du fusil de précision : gros zoom pendant la visée.</summary>
        public static bool Scoped;
        float scopeBlend;
        float aimBlend;
        public float Pitch => pitch;

        /// <summary>Secousse brève (un coup qui porte, un choc).</summary>
        public void Shake(float amount) { hitShake = Mathf.Max(hitShake, amount); }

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

        /// <summary>Le personnage se déplace-t-il ? (pour ne recentrer que pendant la marche)</summary>
        bool IsWalking()
        {
            Vector3 delta = target.position - lastTargetPos;
            delta.y = 0f;
            return Time.deltaTime > 0f && delta.magnitude / Time.deltaTime > 1f;
        }

        void LateUpdate()
        {
            if (GameMenu.IsOpen) return;   // jeu en pause : le menu a la souris
            if (BBInput.ClickPressed) LockCursor(true);
            if (target == null) return;

            // Roue des armes ou menu de boutique ouverts : le joystick droit ne tourne plus la caméra
            if (!PlayerCombat.WheelOpen && !ShopMenu.IsOpen)
            {
                // Souris (seulement quand elle est capturée) + joystick droit de la manette
                // Sensibilités réglables dans le menu (caméra, visée, lunette ; souris et manette séparément)
                Vector2 stick = BBInput.StickLook * (Aiming ? (Scoped ? GameSettings.PadScope : GameSettings.PadAim) : GameSettings.PadLook);
                if (GameSettings.InvertPadY) stick.y = -stick.y;
                Vector2 mouse = Cursor.lockState == CursorLockMode.Locked ? BBInput.Look : Vector2.zero;
                mouse *= Aiming ? (Scoped ? GameSettings.MouseScope : GameSettings.MouseAim) : GameSettings.MouseLook;
                if (GameSettings.InvertMouseY) mouse.y = -mouse.y;
                Vector2 look = stick + mouse;
                yaw += look.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - look.y * mouseSensitivity, minPitch, maxPitch);
                wantedDistance = Mathf.Clamp(wantedDistance - BBInput.Scroll, 2.5f, 15f);

                // On retient avec quoi le joueur regarde autour de lui en dernier.
                if (stick.sqrMagnitude > 0.0001f) { lookingWithStick = true; stickIdle = 0f; }
                else if (mouse.sqrMagnitude > 0.01f) { lookingWithStick = false; lookIdle = 0f; }
                else stickIdle += Time.deltaTime;
                if (stick.sqrMagnitude > 0.0001f || mouse.sqrMagnitude > 0.01f) lookIdle = 0f; else lookIdle += Time.deltaTime;

                // En avion ou en hélico, la caméra se replace toujours derrière l'appareil (souris comprise)
                if (target.TryGetComponent<CarController>(out var flyer) && flyer.IsAircraft && !Aiming && lookIdle > recenterDelay)
                {
                    yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, 3.5f * Time.deltaTime);
                    float nose = -Mathf.Asin(Mathf.Clamp(target.forward.y, -1f, 1f)) * Mathf.Rad2Deg;   // le nez qui monte fait monter la caméra
                    pitch = Mathf.LerpAngle(pitch, Mathf.Clamp(12f + nose * 0.6f, minPitch, maxPitch), 2.5f * Time.deltaTime);
                }

                // Manette : quand on lâche le joystick droit, la caméra revient doucement derrière
                // (derrière la voiture, ou derrière le personnage quand il marche).
                // Souris : la caméra reste là où on l'a mise.
                if (lookingWithStick && !Aiming && stick.sqrMagnitude < 0.0001f && stickIdle > recenterDelay)
                {
                    bool inCar = target.TryGetComponent<CarController>(out var car);
                    bool moving = inCar ? car.SpeedKmh > 3f : target.TryGetComponent<PlayerController>(out _) && IsWalking();
                    if (moving)
                    {
                        float speed = inCar ? 3f : 1.5f;
                        // À pied, on ne suit que si le personnage s'éloigne à peu près devant la caméra
                        // (sinon, en marchant de côté, la caméra tournerait en rond autour de lui).
                        bool follow = inCar || Mathf.Abs(Mathf.DeltaAngle(yaw, target.eulerAngles.y)) < 60f;
                        if (follow) yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, speed * Time.deltaTime);
                        pitch = Mathf.LerpAngle(pitch, 12f, speed * Time.deltaTime);
                    }
                }
            }

            lastTargetPos = target.position;

            // Sensation de vitesse : plus on va vite, plus le champ s'élargit, la caméra recule et tremble
            float kmh = 0f;
            if (target.TryGetComponent<CarController>(out var driven)) kmh = driven.IsAircraft ? driven.SpeedKmh * 0.35f : driven.SpeedKmh;
            speedFx = Mathf.Lerp(speedFx, Mathf.Clamp01(kmh / speedForFullEffect), 3f * Time.deltaTime);
            float fx = speedFx * speedFx;   // l'effet monte surtout dans les hautes vitesses
            bool onFoot = target.TryGetComponent<PlayerController>(out _);
            aimBlend = Mathf.MoveTowards(aimBlend, Aiming && onFoot ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            float aim = aimBlend * aimBlend * (3f - 2f * aimBlend);
            scopeBlend = Mathf.MoveTowards(scopeBlend, Aiming && Scoped && onFoot ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(GameSettings.Fov + maxExtraFov * fx - 15f * aim, 12f, scopeBlend);
            if (blurVolume != null) blurVolume.weight = fx;

            distance = Mathf.Lerp(distance, wantedDistance + maxExtraDistance * fx, 5f * Time.deltaTime);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            // En visée : par-dessus l'épaule droite
            Vector3 pivot = target.position + Vector3.up * Mathf.Lerp(height, 1.55f, aim)
                          + Quaternion.Euler(0, yaw, 0) * Vector3.right * 0.6f * aim;
            Vector3 wanted = pivot - rot * Vector3.forward * Mathf.Lerp(distance, 2.2f, aim);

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
            transform.rotation = aim > 0.01f ? rot : Quaternion.LookRotation(pivot - transform.position, Vector3.up);

            // Léger tremblement au-delà de la moitié de la vitesse max
            float shake = Mathf.Clamp01((speedFx - 0.5f) * 2f) * shakeAmount + hitShake;
            hitShake = Mathf.MoveTowards(hitShake, 0f, Time.deltaTime * 1.2f);
            if (shake > 0f)
            {
                float t = Time.time * 18f;
                transform.position += transform.right * (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * shake * 2f
                                    + transform.up * (Mathf.PerlinNoise(0.7f, t) - 0.5f) * shake * 2f;
            }
        }
    }
}
