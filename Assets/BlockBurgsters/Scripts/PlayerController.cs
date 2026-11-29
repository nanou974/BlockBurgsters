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
            if (CurrentCar != null)
            {
                // Au volant : la voiture gère tout, on attend juste la touche E pour sortir.
                if (BBInput.InteractPressed) ExitCar();
                return;
            }

            NearbyCar = FindNearestCar();
            if (BBInput.InteractPressed && NearbyCar != null)
            {
                EnterCar(NearbyCar);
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
            walkCycle += horizontal.magnitude * Time.deltaTime * 2.2f;
            currentSpeed = horizontal.magnitude;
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

        static void Set(Transform t, float angleX)
        {
            if (t != null) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(angleX, 0, 0), 0.5f);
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

        void EnterCar(CarController car)
        {
            CurrentCar = car;
            car.SetDriver(this);
            controller.enabled = false;
            SetVisible(false);
            transform.SetParent(car.transform, true);
            if (cam != null) cam.SetTarget(car.transform, car.cameraDistance, car.cameraHeight);
        }

        void ExitCar()
        {
            var car = CurrentCar;
            CurrentCar = null;
            car.SetDriver(null);
            transform.SetParent(null, true);

            // On ressort côté conducteur (à gauche), ou à droite si c'est bouché.
            Vector3 exit = car.transform.position - car.transform.right * 2.2f;
            if (Physics.CheckCapsule(exit + Vector3.up * 0.5f, exit + Vector3.up * 1.5f, 0.4f))
                exit = car.transform.position + car.transform.right * 2.2f;
            exit.y = car.transform.position.y + 0.5f;

            transform.position = exit;
            transform.rotation = Quaternion.Euler(0, car.transform.eulerAngles.y, 0);
            velocity = Vector3.zero;
            controller.enabled = true;
            SetVisible(true);
            if (cam != null) cam.SetTarget(transform, cam.defaultDistance, cam.defaultHeight);
        }

        void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        }
    }
}
