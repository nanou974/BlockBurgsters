using System.Collections;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Personnage à la 3e personne : marche, course, saut, monte dans une voiture avec la touche E,
    /// grimpe aux échelles (E) et ouvre un parachute pendant une chute (saut).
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
        [Tooltip("Distance maxi (m) entre le personnage et la carrosserie pour monter en voiture.")]
        public float enterDistance = 3f;

        [HideInInspector] public Transform leftLeg, rightLeg, leftArm, rightArm;
        [HideInInspector] public Transform leftKnee, rightKnee, leftElbow, rightElbow;
        float airTime;

        CharacterController controller;
        ThirdPersonCamera cam;
        Vector3 velocity;
        float walkCycle;

        [Header("Échelles et parachute")]
        public float climbSpeed = 2.5f, climbRunSpeed = 4f;
        public float parachuteFallSpeed = 1.8f; // vitesse de descente sous la voile, stick au neutre (m/s)
        public float parachuteDiveFall = 4.5f;  // stick en avant : on pique
        public float parachuteFlareFall = 0.9f; // stick en arrière : on freine
        public float parachuteGlide = 5f;       // vitesse de vol plané (m/s)
        float chuteSpeed;

        [Header("Bagarre")]
        public float punchDuration = 0.32f;
        public float kickDuration = 0.5f;
        float attackTime = -1f;       // -1 : pas d'attaque en cours
        bool attackKick, attackHitDone, punchLeft;
        Vector3 knockback;            // recul quand on se prend un coup
        public bool IsAttacking => attackTime >= 0f;
        public bool Busy => busy;
        bool attackStrong;            // coup fort (pied, ou batte)
        /// <summary>Boutique devant laquelle on se tient (Y / E pour entrer).</summary>
        public ShopZone NearbyShop { get; private set; }
        /// <summary>En voiture, garé devant son garage (Y / E pour y ranger la voiture).</summary>
        public ShopZone NearbyGarage { get; private set; }

        public CarController CurrentCar { get; private set; }
        public CarController NearbyCar { get; private set; }
        public Ladder NearbyLadder { get; private set; }
        public bool IsClimbing => climbing != null || hanging;
        public bool IsHanging => hanging;
        public bool ParachuteOpen { get; private set; }
        /// <summary>En chute libre, assez vite pour ouvrir le parachute.</summary>
        public bool CanOpenParachute => !ParachuteOpen && climbing == null && !hanging && !controller.isGrounded && velocity.y < -6f;

        Ladder climbing;
        bool nearbyLadderFromTop;
        float climbCycle;
        GameObject parachute;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        void Start()
        {
            cam = FindFirstObjectByType<ThirdPersonCamera>();
            if (GetComponent<PlayerCombat>() == null) gameObject.AddComponent<PlayerCombat>();
            if (GetComponent<PlayerHealth>() == null) gameObject.AddComponent<PlayerHealth>();
        }

        void Update()
        {
            if (busy) return; // en train de monter ou descendre
            if (PlayerHealth.Down)
            {
                // Mort ou arrêté : plus de contrôle, on retombe juste au sol
                NearbyCar = null; NearbyShop = null; NearbyLadder = null; NearbyGarage = null;
                if (controller.enabled && CurrentCar == null)
                {
                    velocity.y = controller.isGrounded ? -2f : velocity.y + gravity * Time.deltaTime;
                    controller.Move((knockback + Vector3.up * velocity.y) * Time.deltaTime);
                    knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * Time.deltaTime);
                }
                return;
            }
            if (ShopMenu.IsOpen || Time.frameCount <= ShopMenu.ClosedFrame + 1) { NearbyCar = null; NearbyShop = null; AnimateLimbsStanding(0.2f); return; }   // dans une boutique

            if (CurrentCar != null)
            {
                // Au volant : la voiture gère tout, on attend juste la touche E pour sortir
                // (devant son garage, E range la voiture).
                PoseSitting(0.5f);
                NearbyGarage = CurrentCar.SpeedKmh < 25f && !CurrentCar.IsAircraft && !CurrentCar.IsBoat && !GarageHall.Holds(CurrentCar) ? ShopZone.GarageNear(CurrentCar.transform.position) : null;
                if (BBInput.InteractPressed)
                {
                    if (NearbyGarage != null && Inventory.Garage.Count < Inventory.GarageSlots) StartCoroutine(StoreCarRoutine());
                    else StartCoroutine(ExitRoutine());
                }
                return;
            }
            NearbyGarage = null;

            if (climbing != null) { ClimbUpdate(); return; }
            if (hanging) { HangUpdate(); return; }

            // Dans l'eau : on nage (et RB pour plonger)
            if (UpdateWater())
            {
                NearbyShop = null; NearbyLadder = null;
                // À la nage, on peut grimper à bord d'un bateau
                NearbyCar = FindNearestCar();
                if (NearbyCar != null && !NearbyCar.IsBoat) NearbyCar = null;
                if (NearbyCar != null && BBInput.InteractPressed)
                {
                    swimming = false;
                    ResetVisual();
                    StartCoroutine(EnterRoutine(NearbyCar));
                    return;
                }
                SwimUpdate();
                return;
            }

            // Pendant un coup, on finit le geste avant tout le reste
            if (attackTime >= 0f) { Move(); UpdateAttack(); return; }

            // Devant une boutique : Y / E pour entrer
            NearbyShop = controller.isGrounded ? ShopZone.Near(transform.position) : null;
            if (NearbyShop != null && BBInput.InteractPressed)
            {
                ShopMenu.Open(NearbyShop);
                return;
            }

            NearbyCar = FindNearestCar();
            NearbyLadder = NearbyCar == null && controller.isGrounded
                ? Ladder.FindGrabbable(transform.position, out nearbyLadderFromTop) : null;
            if (BBInput.InteractPressed && NearbyCar != null)
            {
                StartCoroutine(EnterRoutine(NearbyCar));
                return;
            }
            // On prend l'échelle en marchant vers elle (ou avec E / Y)
            if (NearbyLadder != null && (BBInput.InteractPressed || WalkingInto(NearbyLadder, nearbyLadderFromTop)))
            {
                StartCoroutine(GrabLadder(NearbyLadder, nearbyLadderFromTop));
                return;
            }

            // Bagarre : coup de poing (X / clic gauche) ou coup de pied (RT / clic droit)
            // (avec une arme à feu en main, RT tire : voir PlayerCombat)
            if (attackTime < 0f && controller.isGrounded && !ParachuteOpen && !PlayerCombat.WheelOpen && !PlayerCombat.HoldingGun)
            {
                if (BBInput.PunchPressed) StartAttack(false);
                else if (BBInput.KickPressed) StartAttack(true);
            }

            Move();
            if (attackTime >= 0f) UpdateAttack();
            else AnimateLimbs();
        }

        // ---------------- Bagarre ----------------

        /// <summary>Une pose complète du corps (angles en degrés), pour animer les coups image par image.</summary>
        struct Pose
        {
            public float hipL, kneeL, hipR, kneeR;     // jambes
            public float armL, elbL, armR, elbR;       // bras
            public float rollL, rollR;                 // bras ramenés vers le centre (crochet, direct)
            public float yaw, pitch, drop;             // rotation du buste, penché en avant, accroupi (m)

            public static Pose Lerp(Pose a, Pose b, float t)
            {
                float L(float x, float y) => Mathf.Lerp(x, y, t);
                return new Pose
                {
                    hipL = L(a.hipL, b.hipL), kneeL = L(a.kneeL, b.kneeL), hipR = L(a.hipR, b.hipR), kneeR = L(a.kneeR, b.kneeR),
                    armL = L(a.armL, b.armL), elbL = L(a.elbL, b.elbL), armR = L(a.armR, b.armR), elbR = L(a.elbR, b.elbR),
                    rollL = L(a.rollL, b.rollL), rollR = L(a.rollR, b.rollR),
                    yaw = L(a.yaw, b.yaw), pitch = L(a.pitch, b.pitch), drop = L(a.drop, b.drop),
                };
            }

            /// <summary>La même pose avec la gauche et la droite inversées.</summary>
            public Pose Mirror()
            {
                return new Pose
                {
                    hipL = hipR, kneeL = kneeR, hipR = hipL, kneeR = kneeL,
                    armL = armR, elbL = elbR, armR = armL, elbR = elbL,
                    rollL = -rollR, rollR = -rollL, yaw = -yaw, pitch = pitch, drop = drop,
                };
            }
        }

        // Garde de boxe : poings devant le visage, pied gauche devant
        static readonly Pose Guard = new Pose { hipL = -18, kneeL = 18, hipR = 14, kneeR = 10, armL = -62, elbL = -125, armR = -55, elbR = -130, rollL = 8, rollR = -8, drop = 0.06f };
        // Direct du droit : on arme (épaule en arrière), on frappe (bras tendu, buste qui tourne), on revient
        static readonly Pose PunchWind = new Pose { hipL = -20, kneeL = 22, hipR = 18, kneeR = 14, armL = -65, elbL = -125, armR = -20, elbR = -145, rollR = 10, yaw = 18, pitch = -3, drop = 0.1f };
        static readonly Pose PunchHit = new Pose { hipL = -24, kneeL = 26, hipR = 22, kneeR = 6, armL = -50, elbL = -130, armR = -93, elbR = -2, rollL = 10, rollR = -14, yaw = -28, pitch = 10, drop = 0.12f };
        // Coup de pied de face : genou monté (armé), jambe qui se détend, buste en arrière pour l'équilibre
        static readonly Pose KickWind = new Pose { hipL = 6, kneeL = 18, hipR = -80, kneeR = 105, armL = -60, elbL = -120, armR = -45, elbR = -110, pitch = -6, drop = 0.06f };
        static readonly Pose KickHit = new Pose { hipL = 10, kneeL = 12, hipR = -98, kneeR = 0, armL = -35, elbL = -80, armR = 25, elbR = -30, rollL = -20, rollR = 25, pitch = -14, drop = 0.04f };
        // Écrasement au sol : on lève le genou puis on frappe du talon vers le bas
        static readonly Pose StompWind = new Pose { hipL = 4, kneeL = 16, hipR = -75, kneeR = 100, armL = -40, elbL = -90, armR = -30, elbR = -80, rollL = -15, rollR = 15, pitch = 6, drop = 0.04f };
        static readonly Pose StompHit = new Pose { hipL = -6, kneeL = 32, hipR = -22, kneeR = 8, armL = -20, elbL = -60, armR = 10, elbR = -50, rollL = -20, rollR = 20, pitch = 16, drop = 0.18f };
        // Coup de poing au sol : accroupi, penché, le poing qui descend
        static readonly Pose GroundWind = new Pose { hipL = -78, kneeL = 110, hipR = -40, kneeR = 120, armL = -50, elbL = -100, armR = -120, elbR = -100, yaw = 12, pitch = 28, drop = 0.42f };
        static readonly Pose GroundHit = new Pose { hipL = -80, kneeL = 112, hipR = -42, kneeR = 122, armL = -45, elbL = -90, armR = -20, elbR = -5, rollR = -10, yaw = -12, pitch = 40, drop = 0.5f };

        Transform visual;             // tout le corps, qu'on peut tourner / pencher / baisser pendant un coup
        Pedestrian attackTarget;
        bool attackGround;

        /// <summary>Range le corps sous un objet « Visuel » qu'on peut animer sans bouger la capsule de collision.</summary>
        void EnsureVisual()
        {
            if (visual != null) return;
            visual = new GameObject("Visuel").transform;
            var kids = new System.Collections.Generic.List<Transform>();
            foreach (Transform c in transform) kids.Add(c);
            visual.SetParent(transform, false);
            foreach (var c in kids) c.SetParent(visual, false);
        }

        void StartAttack(bool kick)
        {
            EnsureVisual();
            attackKick = kick;
            attackTime = 0f;
            attackHitDone = false;
            bool bat = !kick && (Inventory.Current == "batte" || Inventory.Current == "couteau");
            attackStrong = kick || (bat && Inventory.Current == "batte");
            if (!kick) punchLeft = !bat && !punchLeft;   // on alterne gauche / droite (la batte est dans la main droite)
            // Visée automatique : le passant le plus proche devant nous (debout ou à terre)
            attackTarget = null;
            float best = 2.6f;
            foreach (var p in Pedestrian.All)
            {
                Vector3 d = p.transform.position - transform.position;
                if (Mathf.Abs(d.y) > 1.5f) continue;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist < best && (dist < 0.8f || Vector3.Dot(d / dist, transform.forward) > 0.25f)) { best = dist; attackTarget = p; }
            }
            foreach (var p in Pedestrian.Bodies)   // les corps au sol aussi
            {
                if (p == null) continue;
                Vector3 d = p.transform.position - transform.position; d.y = 0f;
                float dist = d.magnitude;
                if (dist < best && (dist < 0.8f || Vector3.Dot(d / dist, transform.forward) > 0.25f)) { best = dist; attackTarget = p; }
            }
            attackGround = attackTarget != null && attackTarget.IsDown;
        }

        float AttackDuration => attackKick ? (attackGround ? 0.55f : kickDuration + 0.1f) : (attackGround ? 0.5f : punchDuration + 0.06f);

        void UpdateAttack()
        {
            float dur = AttackDuration;
            float prevT = Mathf.Clamp01(attackTime / dur);
            attackTime += Time.deltaTime;
            float t = Mathf.Clamp01(attackTime / dur);

            // Se tourner vers la cible
            if (attackTarget != null)
            {
                Vector3 d = attackTarget.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 14f * Time.deltaTime);
            }

            Pose wind, hit;
            if (attackKick) { wind = attackGround ? StompWind : KickWind; hit = attackGround ? StompHit : KickHit; }
            else { wind = attackGround ? GroundWind : PunchWind; hit = attackGround ? GroundHit : PunchHit; }
            if (!attackKick && punchLeft) { wind = wind.Mirror(); hit = hit.Mirror(); }

            // 3 temps : armer (35 %), frapper (20 %), revenir en garde puis au repos
            const float w = 0.35f, h = 0.55f;
            Pose pose;
            if (t < w) pose = Pose.Lerp(Guard, wind, Ease(t / w));
            else if (t < h) pose = Pose.Lerp(wind, hit, EaseIn((t - w) / (h - w)));
            else if (t < 0.8f) pose = Pose.Lerp(hit, Guard, Ease((t - h) / (0.8f - h)));
            else pose = Guard;
            ApplyPose(pose, t < 0.8f ? 1f : 1f - (t - 0.8f) / 0.2f);

            // Petit élan vers l'avant pendant la frappe (pas au sol)
            if (!attackGround && t > w && prevT < h)
            {
                float lunge = attackKick ? 0.25f : 0.4f;
                float a0 = Mathf.Clamp01((prevT - w) / (h - w)), a1 = Mathf.Clamp01((t - w) / (h - w));
                Vector3 fwd = transform.forward;
                if (attackTarget != null)
                {
                    Vector3 d = attackTarget.transform.position - transform.position; d.y = 0f;
                    if (d.magnitude < 0.9f) lunge = 0f;   // déjà au contact
                }
                controller.Move(fwd * lunge * (a1 - a0) + Vector3.down * 0.05f);
            }

            // Le coup porte quand le bras (ou la jambe) arrive au bout
            if (!attackHitDone && t >= h - 0.05f) { attackHitDone = true; DealHit(); }
            if (t >= 1f) { attackTime = -1f; ResetVisual(); }
        }

        static float Ease(float x) => x * x * (3f - 2f * x);
        static float EaseIn(float x) => x * x;

        /// <summary>Applique une pose (weight = 1 : pose entière, 0 : on laisse l'animation de marche).</summary>
        void ApplyPose(Pose p, float weight)
        {
            float b = Mathf.Clamp01(weight);
            SetFull(leftLeg, p.hipL, 0f, b); SetFull(leftKnee, p.kneeL, 0f, b);
            SetFull(rightLeg, p.hipR, 0f, b); SetFull(rightKnee, p.kneeR, 0f, b);
            SetFull(leftArm, p.armL, p.rollL, b); SetFull(leftElbow, p.elbL, 0f, b);
            SetFull(rightArm, p.armR, p.rollR, b); SetFull(rightElbow, p.elbR, 0f, b);
            if (visual != null)
            {
                visual.localPosition = Vector3.down * p.drop * b;
                visual.localRotation = Quaternion.Euler(p.pitch * b, p.yaw * b, 0f);
            }
        }

        static void SetFull(Transform t, float pitch, float roll, float blend)
        {
            if (t != null) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(pitch, 0f, roll), blend);
        }

        void ResetVisual()
        {
            if (visual == null) return;
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
        }

        /// <summary>Dégâts d'un coup avec l'arme blanche en main (couteau, batte) ; -1 = poing ou pied.</summary>
        float MeleeDamage => !attackKick && Inventory.Current != "poings" && Inventory.CurrentDef.melee ? Inventory.CurrentDef.damage : -1f;

        void DealHit()
        {
            float reach = attackKick ? 1.05f : 0.85f;
            Vector3 center = transform.position + Vector3.up * (attackKick ? 0.75f : 1.35f) + transform.forward * reach;
            bool touched = false, solid = false;
            var done = new System.Collections.Generic.HashSet<Object>();

            // La cible visée (même à terre) est touchée si elle est à portée
            if (attackTarget != null)
            {
                Vector3 d = attackTarget.transform.position - transform.position; d.y = 0f;
                if (d.magnitude < (attackGround ? 2.1f : 1.6f))
                {
                    attackTarget.TakeHit(transform.forward, attackStrong, transform, MeleeDamage);
                    done.Add(attackTarget);
                    touched = true;
                    center = attackTarget.transform.position + Vector3.up * (attackGround ? 0.25f : 1.2f);
                }
            }
            if (attackGround) center = transform.position + transform.forward * 0.9f + Vector3.up * 0.3f;

            foreach (var col in Physics.OverlapSphere(center, 0.55f, ~0, QueryTriggerInteraction.Collide))
            {
                if (col.transform.IsChildOf(transform)) continue;
                var ped = col.GetComponentInParent<Pedestrian>();
                if (ped != null)
                {
                    if (done.Add(ped)) { ped.TakeHit(transform.forward, attackStrong, transform, MeleeDamage); touched = true; }
                    continue;
                }
                if (col.isTrigger) continue;
                var car = col.GetComponentInParent<CarController>();
                if (car != null)
                {
                    if (done.Add(car))
                    {
                        var rb = car.GetComponent<Rigidbody>();
                        if (rb != null) rb.AddForceAtPosition(transform.forward * (attackKick ? 1800f : 600f), center, ForceMode.Impulse);
                        var ai = car.GetComponent<TrafficDriver>();
                        if (ai != null) ai.Annoy();
                        touched = true;
                    }
                    continue;
                }
                if (attackGround) continue;   // le sol lui-même
                solid = true;   // mur, lampadaire, arbre…
            }
            // Vrais bruitages : coup qui porte (visage / corps), choc sur un obstacle, ou coup dans le vide
            bool knife = !attackKick && Inventory.Current == "couteau";
            AudioClip clip = touched ? SoundBank.Rec(knife ? "couteau" : !attackKick && !attackGround ? "coup_visage" : "coup_poing")
                           : solid ? SoundBank.Rec("coup_poing") : SoundBank.Rec("coup_air");
            if (clip != null)
                SoundBank.PlayAt(clip, center, touched ? 0.9f : solid ? 0.45f : 0.5f, Random.Range(0.92f, 1.08f), 0.6f);
            else if (touched || solid)
                SoundBank.PlayAt(SoundBank.Thud(), center, touched ? (attackKick ? 0.9f : 0.7f) : 0.4f, Random.Range(1.3f, 1.7f));
            // Petite secousse de caméra quand ça touche
            if (touched && cam != null) cam.Shake(attackKick ? 0.25f : 0.15f);
        }

        /// <summary>On se prend un coup (un passant qui se défend) : petit recul.</summary>
        public void TakeHit(Vector3 dir)
        {
            dir.y = 0f;
            knockback = dir.normalized * 4.5f;
            if (PlayerHealth.I != null) PlayerHealth.I.Damage(7f, transform.position - dir);
            var clip = SoundBank.Rec("coup_visage");
            if (clip != null) SoundBank.PlayAt(clip, transform.position + Vector3.up * 1.3f, 0.8f, Random.Range(0.9f, 1.05f), 0.5f);
            else SoundBank.PlayAt(SoundBank.Thud(), transform.position + Vector3.up * 1.3f, 0.7f, Random.Range(1.3f, 1.6f));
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
            if (runJump && !controller.isGrounded && dir.sqrMagnitude > 0.01f) speed = Mathf.Max(speed, runSpeed * 1.1f);
            if (PlayerCombat.AimSlow) speed = walkSpeed * 0.75f;   // en visée, on avance au pas
            if (attackTime >= 0f) speed *= 0.15f;   // on se pose pour frapper
            Vector3 horizontal = dir * speed + knockback;
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * Time.deltaTime);

            if (dir.sqrMagnitude > 0.01f && !ParachuteOpen && attackTime < 0f)
            {
                Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            if (controller.isGrounded)
            {
                // Grosse chute sans parachute : ça fait mal (à partir de ~4 m)
                if (velocity.y < -13f && PlayerHealth.I != null)
                {
                    PlayerHealth.I.Damage((-velocity.y - 13f) * 9f, transform.position + Vector3.down);
                    var thud = SoundBank.Rec("chute_corps");
                    if (thud != null) SoundBank.PlayAt(thud, transform.position, 0.6f, 1f, 0.5f);
                }
                if (velocity.y < 0f) velocity.y = -2f; // reste collé au sol
                if (ParachuteOpen) SetParachute(false);
                runJump = false;
                if (BBInput.JumpPressed)
                {
                    // Saut d'élan : en courant, on saute plus haut et on garde sa vitesse en l'air (de toit en toit)
                    runJump = BBInput.Run && currentSpeed > walkSpeed + 1f;
                    velocity.y = Mathf.Sqrt(jumpHeight * (runJump ? 1.4f : 1f) * -2f * gravity);
                }
            }
            else if (BBInput.JumpPressed && CanOpenParachute)
            {
                SetParachute(true);
            }

            if (ParachuteOpen)
            {
                // Sous la voile, on pilote comme un parapente :
                // stick à gauche / à droite = tourner, en avant = piquer (plus vite), en arrière = freiner (plus lent).
                float pitchIn = input.y;   // -1 .. 1
                float fall = pitchIn >= 0f ? Mathf.Lerp(parachuteFallSpeed, parachuteDiveFall, pitchIn)
                                           : Mathf.Lerp(parachuteFallSpeed, parachuteFlareFall, -pitchIn);
                float glide = pitchIn >= 0f ? Mathf.Lerp(parachuteGlide, parachuteGlide * 1.6f, pitchIn)
                                            : Mathf.Lerp(parachuteGlide, parachuteGlide * 0.4f, -pitchIn);
                transform.Rotate(0f, input.x * 70f * Time.deltaTime, 0f);
                velocity.y = Mathf.MoveTowards(velocity.y, -fall, 25f * Time.deltaTime);
                chuteSpeed = Mathf.MoveTowards(chuteSpeed, glide, 6f * Time.deltaTime);
                horizontal = transform.forward * chuteSpeed;
                parachute.transform.localRotation = Quaternion.Euler(pitchIn * 12f + Mathf.Sin(Time.time * 1.3f) * 3f, 0, -input.x * 18f);
            }
            else velocity.y += gravity * Time.deltaTime;

            controller.Move((horizontal + Vector3.up * velocity.y) * Time.deltaTime);
            // En l'air, face à un mur : on s'agrippe au rebord s'il est à portée de mains
            if (!controller.isGrounded && !ParachuteOpen && attackTime < 0f && velocity.y < 4f && Time.time > regrabTime && TryGrabLedge()) return;
            float before = walkCycle;
            walkCycle += horizontal.magnitude * Time.deltaTime * 2.2f;
            currentSpeed = horizontal.magnitude;

            // Bruit de pas : un pas à chaque demi-cycle de marche
            if (controller.isGrounded && Mathf.Floor(walkCycle / Mathf.PI) != Mathf.Floor(before / Mathf.PI))
                SoundBank.PlayAt(SoundBank.RandomStep(), transform.position, BBInput.Run ? 0.55f : 0.35f,
                                 Random.Range(0.92f, 1.08f), 0.6f);
        }

        // ---------------- Nage ----------------

        bool swimming;
        float breathTimer = BreathMax, drownTick, swimPhase, swimPitch;
        public const float BreathMax = 25f;    // secondes d'apnée
        public bool IsSwimming => swimming;
        /// <summary>La tête sous l'eau ?</summary>
        public bool IsUnderwater => swimming && transform.position.y + 1.65f < Island.SeaLevel;
        /// <summary>Réserve d'air, de 0 à 1.</summary>
        public float Breath => breathTimer / BreathMax;
        float SurfaceFeet => Island.SeaLevel - 1.45f;   // pieds sous l'eau, la tête dehors

        /// <summary>Entre ou sort de l'eau selon la profondeur ; vrai si l'on nage.</summary>
        bool UpdateWater()
        {
            float feet = transform.position.y;
            float sea = Island.SeaLevel;
            bool was = swimming;
            if (!swimming) swimming = feet < sea - 1.3f;
            else if (feet > sea - 0.95f) swimming = false;   // on a pied : on sort en marchant
            if (swimming && !was)
            {
                if (ParachuteOpen) SetParachute(false);
                runJump = false;
                velocity.y = Mathf.Max(velocity.y, -7f);   // l'eau freine la chute (pas de dégâts)
                var splash = SoundBank.Rec("chute_corps");
                if (splash != null) SoundBank.PlayAt(splash, transform.position, 0.35f, 0.6f, 0.4f);
            }
            else if (!swimming && was)
            {
                ResetVisual();
                velocity.y = 0f;
            }
            if (!swimming)
            {
                breathTimer = Mathf.Min(BreathMax, breathTimer + Time.deltaTime * BreathMax / 3f);
                return false;
            }
            return true;
        }

        void SwimUpdate()
        {
            EnsureVisual();
            float dt = Time.deltaTime;
            Vector2 input = Vector2.ClampMagnitude(BBInput.Move, 1f);
            Transform camT = cam != null ? cam.transform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(camT.right, Vector3.up).normalized;
            Vector3 dir = forward * input.y + right * input.x;
            bool dive = BBInput.DiveHeld;
            float speed = BBInput.Run ? 3.8f : 2.3f;
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * 0.6f * dt);
            }

            // Vertical : RB pour descendre ; sinon on remonte doucement vers la surface (Espace / A pour remonter vite)
            float feet = transform.position.y;
            float vy;
            if (dive) vy = -2.6f;
            else if (feet < SurfaceFeet - 0.15f) vy = BBInput.Brake ? 3f : 1.3f;   // Espace / A : on remonte vite
            else vy = (SurfaceFeet - feet) * 4f;
            velocity.y = Mathf.MoveTowards(velocity.y, vy, 9f * dt);

            controller.Move((dir * speed + knockback) * dt + Vector3.up * velocity.y * dt);
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * dt);
            currentSpeed = dir.magnitude * speed;

            // Apnée : sous l'eau, l'air baisse ; à zéro, on se noie petit à petit
            if (IsUnderwater)
            {
                breathTimer -= dt;
                if (breathTimer <= 0f)
                {
                    breathTimer = 0f;
                    drownTick += dt;
                    if (drownTick >= 1f && PlayerHealth.I != null) { drownTick = 0f; PlayerHealth.I.Damage(12f, transform.position); }
                }
            }
            else { breathTimer = Mathf.Min(BreathMax, breathTimer + dt * BreathMax / 3f); drownTick = 0f; }

            AnimateSwim(dir.sqrMagnitude > 0.01f, dive || feet < SurfaceFeet - 0.4f);
        }

        /// <summary>Crawl en surface, brasse sous l'eau, battements de jambes sur place.</summary>
        void AnimateSwim(bool moving, bool under)
        {
            float rate = moving ? (BBInput.Run ? 6.5f : 4.5f) : 2.5f;
            swimPhase += Time.deltaTime * rate;
            float sn = Mathf.Sin(swimPhase);
            // Corps : allongé quand on avance, piqué vers le bas quand on plonge, droit sur place
            float wantPitch = moving ? (BBInput.DiveHeld ? 110f : 78f) : (under && BBInput.DiveHeld ? 140f : 0f);
            swimPitch = Mathf.MoveTowards(swimPitch, wantPitch, 220f * Time.deltaTime);
            float lay = Mathf.Clamp01(swimPitch / 78f);
            visual.localRotation = Quaternion.Euler(swimPitch, 0f, moving && !under ? sn * 10f : 0f);
            visual.localPosition = new Vector3(0f, 1.1f * lay, -0.9f * lay);
            if (moving && !under)
            {
                // Crawl : les bras tournent l'un après l'autre
                Set(leftArm, -90f - 90f * sn, 1f); Set(rightArm, -90f + 90f * sn, 1f);
                Set(leftElbow, -20f, 0.5f); Set(rightElbow, -20f, 0.5f);
            }
            else if (moving)
            {
                // Brasse sous l'eau : les bras s'ouvrent et reviennent ensemble
                float a = -150f + 60f * (0.5f + 0.5f * sn);
                Set(leftArm, a, 0.6f); Set(rightArm, a, 0.6f);
                Set(leftElbow, -30f * (0.5f - 0.5f * sn), 0.6f); Set(rightElbow, -30f * (0.5f - 0.5f * sn), 0.6f);
            }
            else
            {
                // Sur place : on fait du surplace, les bras qui godillent
                Set(leftArm, -40f + sn * 25f, 0.5f); Set(rightArm, -40f - sn * 25f, 0.5f);
                Set(leftElbow, -40f, 0.5f); Set(rightElbow, -40f, 0.5f);
            }
            float kick = Mathf.Sin(swimPhase * 2.2f) * (moving ? 22f : 14f);
            Set(leftLeg, kick, 0.6f); Set(rightLeg, -kick, 0.6f);
            Set(leftKnee, 12f + Mathf.Max(0f, kick) * 0.6f, 0.6f); Set(rightKnee, 12f + Mathf.Max(0f, -kick) * 0.6f, 0.6f);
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
            if (ParachuteOpen)
            {
                // Pendu sous la voile, les mains sur les suspentes, les jambes qui pendent
                Set(leftArm, -165f); Set(rightArm, -165f);
                Set(leftElbow, -20f); Set(rightElbow, -20f);
                Set(leftLeg, -10f + Mathf.Sin(Time.time * 2f) * 8f); Set(rightLeg, -10f - Mathf.Sin(Time.time * 2f) * 8f);
                Set(leftKnee, 15f); Set(rightKnee, 15f);
                return;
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
            var v = CurrentCar != null ? CurrentCar : seatTarget;
            if (v != null && v.IsTwoWheeler)
            {
                // À califourchon, penché vers le guidon ; à vélo, on pédale
                float c = v.kind == VehicleKind.Bicycle ? v.WheelSpinAngle * 0.5f * Mathf.Deg2Rad : 0f;
                float pl = v.kind == VehicleKind.Bicycle ? Mathf.Sin(c) * 22f : 0f;
                float kl = v.kind == VehicleKind.Bicycle ? Mathf.Cos(c) * 25f : 0f;
                Set(leftLeg, -62f + pl, blend); Set(rightLeg, -62f - pl, blend);
                Set(leftKnee, 78f + kl, blend); Set(rightKnee, 78f - kl, blend);
                Set(leftArm, -62f, blend); Set(rightArm, -62f, blend);
                Set(leftElbow, -15f, blend); Set(rightElbow, -15f, blend);
                return;
            }
            float lean = CurrentCar != null ? CurrentCar.seatRecline : 15f;
            // Jambes allongées vers le pédalier, pour que les pieds restent dans l'habitacle
            Set(leftLeg, -100f + lean, blend); Set(rightLeg, -100f + lean, blend);
            Set(leftKnee, 15f, blend); Set(rightKnee, 15f, blend);
            Set(leftArm, -55f, blend); Set(rightArm, -55f, blend);
            Set(leftElbow, -35f, blend); Set(rightElbow, -35f, blend);
        }

        CarController FindNearestCar()
        {
            CarController best = null;
            float bestDist = enterDistance;
            Vector3 me = transform.position + Vector3.up * 0.9f;
            foreach (var car in CarController.All)
            {
                if (car.Wrecked) continue;
                // Distance jusqu'à la carrosserie (pas jusqu'au centre) : on peut monter depuis 2 ou 3 m
                var col = car.GetComponent<Collider>();
                Vector3 closest = col != null && col.enabled ? col.ClosestPoint(me) : car.transform.position;
                closest.y = me.y = 0f;
                float d = Vector3.Distance(me, closest);
                me.y = transform.position.y + 0.9f;
                if (d < bestDist) { bestDist = d; best = car; }
            }
            return best;
        }

        // ---------------- Échelles ----------------

        /// <summary>
        /// Le joueur pousse-t-il vers l'échelle ? En bas : vers le mur. En haut, sur le toit : vers le vide.
        /// </summary>
        bool WalkingInto(Ladder ladder, bool fromTop)
        {
            Vector2 input = BBInput.Move;
            if (input.sqrMagnitude < 0.25f) return false;
            Transform camT = cam != null ? cam.transform : transform;
            Vector3 f = Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized;
            Vector3 r = Vector3.ProjectOnPlane(camT.right, Vector3.up).normalized;
            Vector3 dir = (f * input.y + r * input.x).normalized;
            Vector3 towards = fromTop ? ladder.outward : -ladder.outward;
            if (Vector3.Dot(dir, towards) < 0.7f) return false;
            // et il faut être bien en face, pas à côté
            Vector3 p = transform.position;
            Vector3 along = Vector3.Cross(Vector3.up, ladder.outward);
            float side = Vector3.Dot(p - ladder.wallBase, along);
            if (Mathf.Abs(side) > 0.6f) return false;
            float dist = Vector3.Dot(p - ladder.wallBase, ladder.outward);
            return fromTop ? dist > -0.9f : dist < 1.0f;
        }

        /// <summary>S'accrocher à l'échelle (par le bas, ou par le haut depuis le toit).</summary>
        IEnumerator GrabLadder(Ladder ladder, bool fromTop)
        {
            busy = true;
            NearbyLadder = null;
            controller.enabled = false;
            velocity = Vector3.zero;
            Quaternion face = Quaternion.LookRotation(-ladder.outward);
            if (fromTop)
            {
                // Se retourner au bord du toit, puis enjamber et descendre sur les barreaux
                yield return Glide(ladder.ClimbPoint(ladder.topY + 0.05f), face, 0.35f);
                yield return Glide(ladder.ClimbPoint(ladder.topY - 1.9f), face, 0.45f);
            }
            else
            {
                float y = Mathf.Clamp(transform.position.y, ladder.bottomY, ladder.topY - 2f);
                yield return Glide(ladder.ClimbPoint(y), face, 0.25f);
            }
            climbing = ladder;
            busy = false;
        }

        void ClimbUpdate()
        {
            float dt = Time.deltaTime;
            if (BBInput.JumpPressed || BBInput.InteractPressed) { ReleaseLadder(); return; }   // on lâche

            float v = Mathf.Clamp(BBInput.Move.y, -1f, 1f) * (BBInput.Run ? climbRunSpeed : climbSpeed);
            float y = transform.position.y + v * dt;
            if (y <= climbing.bottomY && v < 0f)
            {
                transform.position = climbing.ClimbPoint(climbing.bottomY);
                ReleaseLadder();
                return;
            }
            if (y >= climbing.topY - 0.9f && v > 0f) { StartCoroutine(ClimbOver()); return; }

            transform.position = climbing.ClimbPoint(Mathf.Max(y, climbing.bottomY));
            transform.rotation = Quaternion.LookRotation(-climbing.outward);
            climbCycle += v * dt * 2.6f;
            PoseClimbing(climbCycle);

            // un petit bruit métallique de temps en temps
            float before = climbCycle - v * dt * 2.6f;
            if (Mathf.Floor(climbCycle / Mathf.PI) != Mathf.Floor(before / Mathf.PI))
                SoundBank.PlayAt(SoundBank.RandomStep(), transform.position, 0.25f, 1.25f, 0.6f);
        }

        // ---------------- Parkour : s'agripper aux rebords ----------------

        bool hanging, runJump;
        Vector3 hangNormal;      // normale du mur (vers nous)
        float hangLedgeY;        // hauteur du rebord
        float regrabTime;

        /// <summary>
        /// Cherche un rebord devant nous : un mur à moins de 0,8 m à hauteur de poitrine, dont le dessus
        /// est plat, entre 1 m et 2,6 m au-dessus de nos pieds, avec la place de se tenir debout.
        /// </summary>
        bool FindLedge(Vector3 feet, Vector3 fwd, out Vector3 edge, out Vector3 normal, out float ledgeY)
        {
            edge = normal = Vector3.zero; ledgeY = 0f;
            if (!Physics.Raycast(feet + Vector3.up * 1.3f, fwd, out var wall, 0.8f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (wall.collider.attachedRigidbody != null) return false;   // pas sur les voitures
            Vector3 n = wall.normal; n.y = 0f;
            if (n.sqrMagnitude < 0.5f) return false;
            n.Normalize();
            if (Vector3.Dot(n, -fwd) < 0.5f) return false;
            Vector3 probe = new Vector3(wall.point.x, feet.y + 2.9f, wall.point.z) - n * 0.3f;
            if (!Physics.Raycast(probe, Vector3.down, out var top, 2.0f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (top.normal.y < 0.7f) return false;
            float y = top.point.y;
            if (y < feet.y + 1.0f || y > feet.y + 2.6f) return false;
            // Il faut de la place pour se hisser et se tenir debout là-haut
            Vector3 stand = new Vector3(wall.point.x, y, wall.point.z) - n * 0.55f;
            if (Physics.CheckCapsule(stand + Vector3.up * 0.4f, stand + Vector3.up * 1.7f, 0.28f, ~0, QueryTriggerInteraction.Ignore)) return false;
            edge = new Vector3(wall.point.x, y, wall.point.z);
            normal = n; ledgeY = y;
            return true;
        }

        bool TryGrabLedge()
        {
            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (!FindLedge(transform.position, fwd, out Vector3 edge, out Vector3 n, out float y)) return false;
            hanging = true;
            runJump = false;
            hangNormal = n; hangLedgeY = y;
            controller.enabled = false;
            velocity = Vector3.zero;
            transform.position = edge + n * 0.38f + Vector3.down * 1.95f;
            transform.rotation = Quaternion.LookRotation(-n);
            SoundBank.PlayAt(SoundBank.RandomStep(), edge, 0.5f, 0.8f, 0.6f);
            return true;
        }

        /// <summary>Suspendu au rebord : avant / saut = se hisser, arrière / E = lâcher, gauche / droite = se décaler.</summary>
        void HangUpdate()
        {
            PoseHanging(0f);
            if (BBInput.JumpPressed || BBInput.Move.y > 0.5f) { StartCoroutine(PullUp()); return; }
            if (BBInput.InteractPressed || BBInput.Move.y < -0.5f) { DropFromLedge(); return; }
            float side = BBInput.Move.x;
            if (Mathf.Abs(side) > 0.2f)
            {
                // On se décale le long du rebord, tant qu'il continue
                Vector3 along = Vector3.Cross(Vector3.up, hangNormal).normalized;   // vers la droite quand on fait face au mur
                Vector3 step = -along * side * 1.4f * Time.deltaTime;
                Vector3 feet = transform.position + step;
                if (FindLedge(feet + hangNormal * 0.05f + Vector3.up * (1.95f - 1.8f), -hangNormal, out Vector3 edge, out Vector3 n, out float y)
                    && Mathf.Abs(y - hangLedgeY) < 0.3f)
                {
                    hangNormal = n; hangLedgeY = y;
                    transform.position = edge + n * 0.38f + Vector3.down * 1.95f;
                    transform.rotation = Quaternion.LookRotation(-n);
                    PoseHanging(Time.time * 8f);
                }
            }
        }

        void DropFromLedge()
        {
            hanging = false;
            transform.position += hangNormal * 0.25f;
            controller.enabled = true;
            velocity = Vector3.zero;
            regrabTime = Time.time + 0.6f;
        }

        /// <summary>On se hisse sur le toit : les bras tirent, une jambe passe par-dessus, on se relève.</summary>
        IEnumerator PullUp()
        {
            busy = true;
            Quaternion face = Quaternion.LookRotation(-hangNormal);
            Vector3 edge = transform.position - hangNormal * 0.38f + Vector3.up * 1.95f;
            yield return Glide(edge + hangNormal * 0.3f + Vector3.down * 0.9f, face, 0.3f);
            yield return Glide(edge - hangNormal * 0.55f + Vector3.up * 0.05f, face, 0.35f);
            hanging = false;
            controller.enabled = true;
            velocity = Vector3.zero;
            regrabTime = Time.time + 0.4f;
            busy = false;
        }

        void PoseHanging(float cycle)
        {
            float s = Mathf.Sin(cycle) * 10f;
            Set(leftArm, -170f + s); Set(rightArm, -170f - s);
            Set(leftElbow, -10f); Set(rightElbow, -10f);
            Set(leftLeg, -8f - s); Set(rightLeg, 4f + s);
            Set(leftKnee, 15f); Set(rightKnee, 10f);
        }

        /// <summary>Arrivé en haut : on passe par-dessus le rebord et on pose les pieds sur le toit.</summary>
        IEnumerator ClimbOver()
        {
            busy = true;
            var l = climbing;
            Quaternion face = Quaternion.LookRotation(-l.outward);
            yield return Glide(l.ClimbPoint(l.topY + 0.1f), face, 0.3f);
            yield return Glide(l.RoofPoint + Vector3.up * 0.05f, face, 0.35f);
            ReleaseLadder();
            busy = false;
        }

        void ReleaseLadder()
        {
            climbing = null;
            controller.enabled = true;
            velocity = Vector3.zero;
        }

        /// <summary>Déplace le personnage en douceur (sans physique) vers une position.</summary>
        IEnumerator Glide(Vector3 to, Quaternion rot, float duration)
        {
            Vector3 from = transform.position;
            Quaternion r0 = transform.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(from, to, k);
                transform.rotation = Quaternion.Slerp(r0, rot, k);
                climbCycle += Time.deltaTime * 6f;
                PoseClimbing(climbCycle);
                yield return null;
            }
            transform.position = to;
            transform.rotation = rot;
        }

        /// <summary>Bras levés vers les barreaux, jambes qui montent l'une après l'autre.</summary>
        void PoseClimbing(float cycle)
        {
            float s = Mathf.Sin(cycle);
            Set(leftArm, -150f + s * 20f); Set(rightArm, -150f - s * 20f);
            Set(leftElbow, -30f); Set(rightElbow, -30f);
            Set(leftLeg, -35f - s * 25f); Set(rightLeg, -35f + s * 25f);
            Set(leftKnee, 55f + s * 20f); Set(rightKnee, 55f - s * 20f);
        }

        // ---------------- Parachute ----------------

        void SetParachute(bool open)
        {
            ParachuteOpen = open;
            if (open && parachute == null) parachute = BuildParachute();
            if (parachute != null) parachute.SetActive(open);
            if (open)
            {
                velocity.y = Mathf.Max(velocity.y, -6f);   // la voile freine d'un coup
                chuteSpeed = 2f;
                SoundBank.PlayAt(SoundBank.Door(true), transform.position + Vector3.up * 3f, 0.5f, 0.6f);
            }
        }

        /// <summary>Voile voxel aux couleurs acidulées, avec ses suspentes.</summary>
        GameObject BuildParachute()
        {
            var root = new GameObject("Parachute").transform;
            root.SetParent(transform, false);
            root.localPosition = Vector3.zero;
            string[] colors = { "#FF4FD8", "#FFE14F", "#22E8FF", "#FFE14F", "#FF4FD8" };
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.9f;
                float y = 4.3f - Mathf.Abs(i - 2) * Mathf.Abs(i - 2) * 0.22f;    // voile bombée
                var cell = VoxelKit.Cube("Voile", root, new Vector3(x, y, 0.2f), new Vector3(0.92f, 0.25f, 2.2f),
                                         VoxelKit.Hex(colors[i]), false);
                cell.transform.localRotation = Quaternion.Euler(0, 0, (i - 2) * -9f);
            }
            Color line = VoxelKit.Hex("#E8E8E8");
            foreach (float x in new[] { -1.8f, -0.6f, 0.6f, 1.8f })
            {
                var l = VoxelKit.Cube("Suspente", root, new Vector3(x / 2f, 2.9f, 0.2f), new Vector3(0.03f, 2.6f, 0.03f), line, false);
                l.transform.localRotation = Quaternion.Euler(0, 0, -x * 12f);
            }
            return root.gameObject;
        }

        bool busy;
        float HipHeight => leftLeg != null ? leftLeg.localPosition.y : 0.95f;

        /// <summary>
        /// Monter en voiture : marcher jusqu'à la portière, l'ouvrir,
        /// s'asseoir au volant, refermer.
        /// </summary>
        CarController seatTarget;   // véhicule où l'on est en train de monter

        /// <summary>
        /// Sortie immédiate : on saute d'un avion / hélicoptère en vol (parachute !) ou on est éjecté par une explosion.
        /// </summary>
        public void EjectFromVehicle(bool blast)
        {
            var car = CurrentCar;
            if (car == null) return;
            StopAllCoroutines();
            car.SetDriver(null);
            CurrentCar = null;
            seatTarget = null;
            transform.SetParent(null, true);
            Vector3 side = -car.transform.right * (car.kind == VehicleKind.Plane ? 3.5f : 2.2f);
            Vector3 p = car.transform.position + side + Vector3.up * 0.3f;
            if (car.Altitude < 2f) p = CityTerrain.OnGround(p, 0.1f) + Vector3.up * Mathf.Max(0f, car.transform.position.y - CityTerrain.Height(p));
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, car.transform.eulerAngles.y, 0f);
            velocity = Vector3.zero;
            if (blast) knockback = (side.normalized + Vector3.up * 0.2f) * 7f;
            controller.enabled = true;
            if (cam != null) cam.SetTarget(transform, cam.defaultDistance, cam.defaultHeight);
            ResetVisual();
            AnimateLimbsStanding(1f);
            busy = false;
        }

        IEnumerator EnterRoutine(CarController car)
        {
            busy = true;
            seatTarget = car;
            NearbyCar = null;
            // Voiture conduite par un PNJ : on la vole ! Il freine, puis on le sort de là.
            var ai = car.GetComponent<TrafficDriver>();
            if (ai != null) ai.StopForCarjack();
            if (car.modelId != "police") Wanted.OnCarTheft(car, transform.position, ai != null);

            // 1. Marcher jusqu'à la portière (2 secondes maximum) ; un bateau, on y saute directement
            for (float time = 0f; time < 3f && !car.IsBoat; time += Time.deltaTime)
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
            for (float t = 0f; t < 1f && !car.IsBoat; t += Time.deltaTime / 0.2f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, faceCar, t);
                AnimateLimbs();
                yield return null;
            }

            // 3. Ouvrir la portière
            yield return StartCoroutine(car.SwingDoor(true));
            if (ai != null) ai.EjectDriver(transform.position);
            var police = car.GetComponent<PoliceDriver>();
            if (police != null) police.OnPlayerTakes();

            // 4. Se glisser sur le siège
            controller.enabled = false;
            transform.SetParent(car.SeatParent, true);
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
            seatTarget = null;
            car.SetDriver(this);
            if (cam != null) cam.SetTarget(car.transform, car.cameraDistance, car.cameraHeight);
            yield return StartCoroutine(car.SwingDoor(false));
            busy = false;
        }

        /// <summary>Descendre : la voiture s'arrête, on ouvre, on sort, on referme.</summary>
        IEnumerator ExitRoutine()
        {
            // En plein vol : on saute (et on ouvre le parachute pendant la chute)
            if (CurrentCar.IsAircraft && CurrentCar.Altitude > 3f) { EjectFromVehicle(false); yield break; }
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
            if (car.IsBoat)
            {
                // Bateau : on descend sur le ponton ou le quai s'il y en a un à côté, sinon on saute à l'eau
                standLocal = BoatLanding(car);
                blocked = true;
            }
            else if (blocked) standLocal.x = -standLocal.x; // on sort par l'autre côté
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

        /// <summary>Où poser les pieds en quittant un bateau (en coordonnées du bateau) : un ponton, un quai, la plage, ou l'eau.</summary>
        Vector3 BoatLanding(CarController boat)
        {
            foreach (float sx in new[] { -1f, 1f })
                for (float d = 1.6f; d <= 4.6f; d += 1f)
                    foreach (float z in new[] { 0f, 1.5f, -1.5f })
                    {
                        Vector3 local = new Vector3(sx * (Mathf.Abs(boat.doorStand.x) + d - 1.6f), 0f, z);
                        Vector3 w = boat.transform.TransformPoint(local);
                        if (!Physics.Raycast(new Vector3(w.x, Island.SeaLevel + 6f, w.z), Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (hit.transform.IsChildOf(boat.transform) || hit.point.y < Island.SeaLevel + 0.1f) continue;
                        if (Physics.CheckCapsule(hit.point + Vector3.up * 0.5f, hit.point + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        return boat.transform.InverseTransformPoint(hit.point + Vector3.up * 0.05f);
                    }
            return boat.doorStand;   // personne à côté : on saute à l'eau (et on nage)
        }

        /// <summary>Garé devant son garage : on descend, et la voiture rentre au garage.</summary>
        IEnumerator StoreCarRoutine()
        {
            var car = CurrentCar;
            yield return StartCoroutine(ExitRoutine());
            if (car == null) yield break;
            Inventory.Garage.Add(ShopMenu.CarKey(car));
            SaveGame.Save();
            SoundBank.PlayAt(SoundBank.Door(false), car.transform.position, 0.6f, 0.7f);
            Destroy(car.gameObject);
        }

        // ---------------- Mort, arrestation, réveil ----------------

        /// <summary>Interrompt tout ce qu'on était en train de faire (monter en voiture, coup, échelle…).</summary>
        void CancelEverything()
        {
            StopAllCoroutines();
            if (CurrentCar == null && transform.parent != null) transform.SetParent(null, true);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            seatTarget = null;
            climbing = null;
            hanging = false;
            busy = false;
            attackTime = -1f;
            if (ParachuteOpen) SetParachute(false);
            controller.enabled = true;
            EnsureVisual();
            ResetVisual();
        }

        /// <summary>Hors ligne : on s'effondre au sol.</summary>
        public void Collapse()
        {
            CancelEverything();
            visual.localRotation = Quaternion.Euler(-88f, 0f, 0f);
            visual.localPosition = new Vector3(0f, 0.15f, 0f);
            Set(leftLeg, -10f, 1f); Set(rightLeg, 10f, 1f);
            Set(leftKnee, 10f, 1f); Set(rightKnee, 25f, 1f);
            Set(leftArm, -150f, 1f); Set(rightArm, -150f, 1f);
            Set(leftElbow, -10f, 1f); Set(rightElbow, -20f, 1f);
        }

        /// <summary>Arrêté : à genoux, les mains sur la tête.</summary>
        public void Kneel()
        {
            CancelEverything();
            visual.localPosition = new Vector3(0f, -0.42f, 0f);
            Set(leftLeg, -10f, 1f); Set(rightLeg, -10f, 1f);
            Set(leftKnee, 95f, 1f); Set(rightKnee, 95f, 1f);
            Set(leftArm, -165f, 1f); Set(rightArm, -165f, 1f);
            Set(leftElbow, -120f, 1f); Set(rightElbow, -120f, 1f);
        }

        /// <summary>Change de corps (passage de Dylan à Victor) : on jette l'ancien et on construit le nouveau.</summary>
        public void Rebody(CharacterFactory.Hero hero)
        {
            CancelEverything();
            var kids = new System.Collections.Generic.List<Transform>();
            foreach (Transform c in transform) kids.Add(c);
            foreach (var c in kids) { c.SetParent(null, false); Destroy(c.gameObject); }
            visual = null;
            CharacterFactory.BuildBody(this, hero);
            AnimateLimbsStanding(1f);
            var combat = GetComponent<PlayerCombat>();
            if (combat != null) combat.RefreshHeld();
        }

        /// <summary>On se réveille à l'hôpital (ou on ressort du commissariat).</summary>
        public void Respawn(Vector3 position)
        {
            CancelEverything();
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            velocity = Vector3.zero;
            knockback = Vector3.zero;
            AnimateLimbsStanding(1f);
            if (cam != null) cam.SetTarget(transform, cam.defaultDistance, cam.defaultHeight);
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
