using System.Collections;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Personnage à la 3e personne : marche, course, saut,
    /// et monte dans une voiture avec la touche E.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Vitesses (mètres par seconde)")]
        public float walkSpeed = 3.5f;
        public float runSpeed = 7.5f;
        public float jumpHeight = 1.2f;
        public float gravity = -20f;
        public float turnSpeed = 12f;

        [Header("Voitures")]
        public float enterDistance = 3.5f;

        [HideInInspector] public Transform leftLeg, rightLeg, leftArm, rightArm;
        [HideInInspector] public Transform leftKnee, rightKnee, leftElbow, rightElbow;
        float airTime;

        CharacterController controller;
        ThirdPersonCamera cam;
        Vector3 velocity;
        float walkCycle;

        public CarController CurrentCar { get; private set; }
        public CarController NearbyCar { get; private set; }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        void Start()
        {
            cam = FindFirstObjectByType<ThirdPersonCamera>();
        }

        void Update()
        {
            if (busy) return; // en train de monter ou descendre

            if (CurrentCar != null)
            {
                // Au volant : la voiture gère tout, on attend juste la touche E pour sortir.
                PoseSitting(0.5f);
                if (BBInput.InteractPressed) StartCoroutine(ExitRoutine());
                return;
            }

            NearbyCar = FindNearestCar();
            if (BBInput.InteractPressed && NearbyCar != null)
            {
                StartCoroutine(EnterRoutine(NearbyCar));
                return;
            }

            Move();
            AnimateLimbs();
        }

        void Move()
        {
            Vector2 input = Vector2.ClampMagnitude(BBInput.Move, 1f);

            // On avance dans la direction où regarde la caméra (à plat).
            Transform camT = cam != null ? cam.transform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(camT.right, Vector3.up).normalized;
            Vector3 dir = forward * input.y + right * input.x;

            float speed = BBInput.Run ? runSpeed : walkSpeed;
            Vector3 horizontal = dir * speed;

            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            if (controller.isGrounded)
            {
                if (velocity.y < 0f) velocity.y = -2f; // reste collé au sol
                if (BBInput.JumpPressed) velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            velocity.y += gravity * Time.deltaTime;

            controller.Move((horizontal + Vector3.up * velocity.y) * Time.deltaTime);
            float before = walkCycle;
            walkCycle += horizontal.magnitude * Time.deltaTime * 2.2f;
            currentSpeed = horizontal.magnitude;

            // Bruit de pas : un pas à chaque demi-cycle de marche
            if (controller.isGrounded && Mathf.Floor(walkCycle / Mathf.PI) != Mathf.Floor(before / Mathf.PI))
                SoundBank.PlayAt(SoundBank.RandomStep(), transform.position, BBInput.Run ? 0.55f : 0.35f,
                                 Random.Range(0.92f, 1.08f), 0.6f);
        }

        float currentSpeed;

        void AnimateLimbs()
        {
            // Balancement des bras et des jambes, plus fort quand on court.
            airTime = controller.isGrounded ? 0f : airTime + Time.deltaTime;
            bool inAir = airTime > 0.15f;
            float amount = Mathf.Clamp01(currentSpeed / runSpeed) * 50f;
            float swing = Mathf.Sin(walkCycle) * amount;
            float bend = Mathf.Cos(walkCycle);

            // Hanches et épaules
            float hipL = swing, hipR = -swing;
            // Genoux : la jambe qui revient vers l'avant se plie
            float kneeL = Mathf.Max(0f, -bend) * amount * 1.4f + 4f;
            float kneeR = Mathf.Max(0f, bend) * amount * 1.4f + 4f;
            // Coudes : toujours un peu pliés, davantage en courant
            float elbow = -12f - amount * 0.9f;

            if (inAir)
            {
                hipL = -35f; hipR = 10f; kneeL = 60f; kneeR = 30f; elbow = -70f;
                swing = 60f;
            }

            Set(leftLeg, hipL); Set(rightLeg, hipR);
            Set(leftKnee, kneeL); Set(rightKnee, kneeR);
            Set(leftArm, -swing * 0.8f); Set(rightArm, inAir ? -swing * 0.8f : swing * 0.8f);
            Set(leftElbow, elbow); Set(rightElbow, elbow);
        }

        static void Set(Transform t, float angleX, float blend = 0.5f)
        {
            if (t != null) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(angleX, 0, 0), blend);
        }

        /// <summary>Position assise : cuisses à l'horizontale, mains sur le volant.</summary>
        void PoseSitting(float blend)
        {
            float lean = CurrentCar != null ? CurrentCar.seatRecline : 15f;
            Set(leftLeg, -93f + lean, blend); Set(rightLeg, -93f + lean, blend);
            Set(leftKnee, 80f, blend); Set(rightKnee, 80f, blend);
            Set(leftArm, -55f, blend); Set(rightArm, -55f, blend);
            Set(leftElbow, -35f, blend); Set(rightElbow, -35f, blend);
        }

        CarController FindNearestCar()
        {
            CarController best = null;
            float bestDist = enterDistance;
            foreach (var car in CarController.All)
            {
                float d = Vector3.Distance(transform.position, car.transform.position);
                if (d < bestDist) { bestDist = d; best = car; }
            }
            return best;
        }

        bool busy;
        float HipHeight => leftLeg != null ? leftLeg.localPosition.y : 0.95f;

        /// <summary>
        /// Monter en voiture : marcher jusqu'à la portière, l'ouvrir,
        /// s'asseoir au volant, refermer.
        /// </summary>
        IEnumerator EnterRoutine(CarController car)
        {
            busy = true;
            NearbyCar = null;

            // 1. Marcher jusqu'à la portière (2 secondes maximum)
            for (float time = 0f; time < 2f; time += Time.deltaTime)
            {
                Vector3 to = car.DoorStandWorld - transform.position;
                to.y = 0f;
                if (to.magnitude < 0.15f) break;
                Vector3 dir = to.normalized;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
                controller.Move((dir * walkSpeed + Vector3.down * 2f) * Time.deltaTime);
                currentSpeed = walkSpeed;
                walkCycle += walkSpeed * Time.deltaTime * 2.2f;
                AnimateLimbs();
                yield return null;
            }
            currentSpeed = 0f;

            // 2. Se tourner vers la voiture
            Quaternion faceCar = Quaternion.LookRotation(Vector3.ProjectOnPlane(car.transform.right, Vector3.up));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, faceCar, t);
                AnimateLimbs();
                yield return null;
            }

            // 3. Ouvrir la portière
            yield return StartCoroutine(car.SwingDoor(true));

            // 4. Se glisser sur le siège
            controller.enabled = false;
            transform.SetParent(car.transform, true);
            Quaternion seatRot = Quaternion.Euler(-car.seatRecline, 0f, 0f);
            Vector3 seatPos = car.seatHip - seatRot * new Vector3(0f, HipHeight, 0f);
            Vector3 startPos = transform.localPosition;
            Quaternion startRot = transform.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
            {
                float e = Mathf.SmoothStep(0f, 1f, t);
                transform.localPosition = Vector3.Lerp(startPos, seatPos, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.08f;
                transform.localRotation = Quaternion.Slerp(startRot, seatRot, e);
                PoseSitting(0.15f);
                yield return null;
            }
            transform.localPosition = seatPos;
            transform.localRotation = seatRot;

            // 5. Prendre le volant et refermer
            CurrentCar = car;
            car.SetDriver(this);
            if (cam != null) cam.SetTarget(car.transform, car.cameraDistance, car.cameraHeight);
            yield return StartCoroutine(car.SwingDoor(false));
            busy = false;
        }

        /// <summary>Descendre : la voiture s'arrête, on ouvre, on sort, on referme.</summary>
        IEnumerator ExitRoutine()
        {
            busy = true;
            var car = CurrentCar;
            car.SetDriver(null);   // sans conducteur, la voiture freine toute seule
            CurrentCar = null;

            // 1. Attendre que la voiture soit (presque) arrêtée
            for (float time = 0f; time < 2.5f && car.SpeedKmh > 3f; time += Time.deltaTime)
            {
                PoseSitting(0.5f);
                yield return null;
            }

            // 2. Ouvrir la portière (si la place est libre côté conducteur)
            Vector3 standWorld = car.DoorStandWorld;
            bool blocked = Physics.CheckCapsule(standWorld + Vector3.up * 0.5f, standWorld + Vector3.up * 1.5f, 0.35f,
                                                ~0, QueryTriggerInteraction.Ignore);
            Vector3 standLocal = car.doorStand;
            if (blocked) standLocal.x = -standLocal.x; // on sort par l'autre côté
            else yield return StartCoroutine(car.SwingDoor(true));

            if (cam != null) cam.SetTarget(transform, cam.defaultDistance, cam.defaultHeight);

            // 3. Sortir du siège
            Vector3 startPos = transform.localPosition;
            Quaternion startRot = transform.localRotation;
            Quaternion outRot = Quaternion.Euler(0f, standLocal.x < 0 ? -90f : 90f, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                float e = Mathf.SmoothStep(0f, 1f, t);
                transform.localPosition = Vector3.Lerp(startPos, standLocal, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.08f;
                transform.localRotation = Quaternion.Slerp(startRot, outRot, e);
                currentSpeed = 0f;
                AnimateLimbsStanding(0.15f);
                yield return null;
            }

            // 4. Debout, on reprend le contrôle et on referme
            transform.SetParent(null, true);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            transform.position += Vector3.up * 0.05f;
            velocity = Vector3.zero;
            controller.enabled = true;
            if (!blocked) StartCoroutine(car.SwingDoor(false));
            busy = false;
        }

        void AnimateLimbsStanding(float blend)
        {
            Set(leftLeg, 0f, blend); Set(rightLeg, 0f, blend);
            Set(leftKnee, 4f, blend); Set(rightKnee, 4f, blend);
            Set(leftArm, 0f, blend); Set(rightArm, 0f, blend);
            Set(leftElbow, -12f, blend); Set(rightElbow, -12f, blend);
        }

        void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        }
    }
}
