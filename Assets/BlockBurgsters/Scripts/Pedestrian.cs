using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Un passant de Blockburg. Il fait le tour des pâtés de maisons, traverse aux passages piétons
    /// quand son feu le permet, s'arrête pour regarder son téléphone… et réagit selon son caractère :
    /// - Calme : se retourne quand on klaxonne, s'écarte si on le bouscule ;
    /// - Pressé : marche vite, s'énerve quand on le bouscule ;
    /// - Peureux : s'enfuit au moindre coup de klaxon ;
    /// - Râleur : montre le poing pour un rien ;
    /// - Influenceur : s'arrête souvent pour un selfie.
    /// Tout le monde fuit une voiture qui fonce sur lui. Renversé par une voiture,
    /// on vole, on tombe, on se relève… et on est furieux (ou terrifié).
    /// </summary>
    public partial class Pedestrian : MonoBehaviour
    {
        public enum Mood { Calme, Presse, Peureux, Raleur, Influenceur, Policier }
        enum State { Walk, WaitLight, Phone, Look, Flee, Angry, Knocked, Lying, GetUp, Seated, Hurt, Fight, Film, Dead, Cop, Thug }

        public static readonly List<Pedestrian> All = new List<Pedestrian>();
        public static readonly List<Pedestrian> Bodies = new List<Pedestrian>();   // passants morts, encore au sol
        void OnDestroy() { Bodies.Remove(this); Cops.Remove(this); Thugs.Remove(this); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public Mood mood;
        [HideInInspector] public Transform body, head, leftLeg, rightLeg, leftKnee, rightKnee, leftArm, rightArm, leftElbow, rightElbow;
        [HideInInspector] public GameObject phone, angryMark, liveMark;
        bool streaming;               // en train de filmer : en direct (selfie, dos à la scène) ou simple vidéo
        Vector3 filmPoint;            // ce qu'il filme

        TrafficSystem ts;
        State state = State.Walk;
        float stateTime, stateEnd;
        float walkSpeed = 1.4f;
        float walkCycle, speedNow;
        int fromNode;
        TrafficSystem.WalkEdge edge;
        int pointIdx;
        Vector3 fleeDir;
        Transform threat;
        Vector3 flyVelocity;
        float fallYaw;            // direction du corps au moment de la chute
        float nextPhone, nextScan;
        bool hornHeard;
        static PlayerController player;
        int hitsTaken;                // coups encaissés d'affilée
        public float health = 100f;   // à 0, le passant meurt et lâche son argent
        bool dying;                   // mort en plein vol : il ne se relèvera pas
        float ghostUntil, blockedTime;
        public bool IsDead => state == State.Dead;
        /// <summary>Au sol (renversé, allongé, en train de se relever, ou mort).</summary>
        public bool IsDown => state == State.Knocked || state == State.Lying || state == State.GetUp || state == State.Dead;
        float reactAt = -1f;          // réflexe : on ne réagit pas instantanément à une voiture
        Vector3 dodgeDir;
        float bodyBounce;             // le corps tressaute quand on le frappe
        float punchT = -1f;           // animation du coup de poing d'un passant qui se défend
        bool punchLanded;
        Collider trigger;

        // ---------------- Démarrage ----------------

        public void StartWalking(TrafficSystem system, int node, TrafficSystem.WalkEdge e)
        {
            ts = system;
            fromNode = node; edge = e; pointIdx = 0;
            walkSpeed = mood == Mood.Presse ? Random.Range(1.5f, 1.7f) : Random.Range(1.0f, 1.3f);
            nextPhone = Time.time + Random.Range(5f, 25f);
            SetState(State.Walk);
        }

        void Awake() { trigger = GetComponent<Collider>(); }

        void SetState(State s, float duration = 0f)
        {
            if (IsCop && s == State.Walk) s = State.Cop;   // un policier ne flâne pas : il reprend son travail
            if (IsThug && s == State.Walk) s = State.Thug; // un voyou garde son coin
            if (s == State.Knocked) fallYaw = transform.eulerAngles.y;
            state = s; stateTime = 0f; stateEnd = duration;
            if (phone != null) phone.SetActive(s == State.Phone || s == State.Film || (s == State.WaitLight && mood == Mood.Influenceur));
            if (angryMark != null) angryMark.SetActive(s == State.Angry || s == State.Fight);
            if (s != State.Film) streaming = false;
            if (liveMark != null) liveMark.SetActive(s == State.Film && streaming);
            if (s == State.Walk) hitsTaken = 0;
        }

        // ---------------- Au volant (chauffeur de voiture PNJ) ----------------

        /// <summary>S'assoit au volant d'une voiture PNJ.</summary>
        public void SitIn(CarController car)
        {
            ts = TrafficSystem.I;
            if (trigger == null) trigger = GetComponent<Collider>();
            trigger.enabled = false;
            transform.SetParent(car.transform, false);
            float hip = leftLeg != null ? leftLeg.localPosition.y * body.localScale.y : 0.92f;
            Quaternion seatRot = Quaternion.Euler(-car.seatRecline, 0f, 0f);
            transform.localPosition = car.seatHip - seatRot * new Vector3(0f, hip, 0f);
            transform.localRotation = seatRot;
            state = State.Seated;
            Set(leftLeg, -100f + car.seatRecline, 1f); Set(rightLeg, -100f + car.seatRecline, 1f);
            Set(leftKnee, 15f, 1f); Set(rightKnee, 15f, 1f);
            Set(leftArm, -55f, 1f); Set(rightArm, -55f, 1f);
            Set(leftElbow, -35f, 1f); Set(rightElbow, -35f, 1f);
        }

        /// <summary>Vendeur derrière son comptoir : il ne bouge pas, les mains posées sur le comptoir.</summary>
        public void Shopkeeper()
        {
            ts = null;
            state = State.Seated;   // immobile et intouchable, comme un chauffeur au volant
            Set(leftArm, -35f, 1f); Set(rightArm, -35f, 1f);
            Set(leftElbow, -45f, 1f); Set(rightElbow, -45f, 1f);
        }

        /// <summary>Éjecté de sa voiture par le joueur : il tombe sur la chaussée, puis réagit.</summary>
        public void LeaveCar(Vector3 at, Vector3 thief)
        {
            transform.SetParent(null, true);
            transform.position = at + Vector3.up * 0.4f;
            transform.rotation = Quaternion.LookRotation(Flat(thief - at).sqrMagnitude > 0.01f ? Flat(thief - at) : Vector3.forward);
            trigger.enabled = true;
            if (ts == null) ts = TrafficSystem.I;
            walkSpeed = Random.Range(1.2f, 1.5f);
            fromNode = ts.NearestWalkNode(at);
            edge = null;
            threat = player != null ? player.transform : null;
            flyVelocity = Flat(at - thief).normalized * 2.5f + Vector3.up * 2.5f;
            SetState(State.Knocked);
        }

        // ---------------- Boucle principale ----------------

        void Update()
        {
            if (state == State.Seated || ts == null) return;
            float dt = Time.deltaTime;
            stateTime += dt;
            if (player == null) player = FindFirstObjectByType<PlayerController>();

            if (state != State.Knocked && state != State.Lying && state != State.GetUp && state != State.Dead && Time.time >= nextScan)
            {
                nextScan = Time.time + 0.12f;
                Senses();
            }

            switch (state)
            {
                case State.Walk: WalkUpdate(dt); break;
                case State.WaitLight:
                    speedNow = 0f;
                    if (TrafficSystem.PedestrianMayCross(edge.alongX)) SetState(State.Walk);
                    break;
                case State.Phone:
                    speedNow = 0f;
                    if (stateTime > stateEnd) SetState(State.Walk);
                    break;
                case State.Look:
                    speedNow = 0f;
                    FaceTowards(threat != null ? threat.position : transform.position + transform.forward, dt * 6f);
                    if (stateTime > stateEnd) SetState(State.Walk);
                    break;
                case State.Angry:
                case State.Film:
                    speedNow = 0f;
                    // En direct : on se met dos à la scène pour être dans le cadre avec elle (selfie)
                    if (streaming) FaceTowards(transform.position * 2f - filmPoint, dt * 6f);
                    else FaceTowards(filmPoint, dt * 8f);
                    if (liveMark != null && streaming && Camera.main != null)
                        liveMark.transform.rotation = Quaternion.LookRotation(liveMark.transform.position - Camera.main.transform.position);
                    if (stateTime > stateEnd) Resume();
                    break;
                case State.Hurt:
                    speedNow = 0f;
                    if (stateTime > stateEnd) AfterHit();
                    break;
                case State.Fight: FightUpdate(dt); break;
                case State.Cop: CopUpdate(dt); break;
                case State.Thug: ThugUpdate(dt); break;
                case State.Flee: FleeUpdate(dt); break;
                case State.Knocked: FlyUpdate(dt); break;
                case State.Lying:
                    ApplyBounce(dt);
                    if (stateTime > stateEnd) SetState(State.GetUp, 0.7f);
                    break;
                case State.Dead:
                    ApplyBounce(dt);
                    // Le corps disparaît au bout d'un moment, quand le joueur ne regarde plus ; un autre passant le remplace
                    if (stateTime > 30f && (player == null || (player.transform.position - transform.position).sqrMagnitude > 30f * 30f))
                    {
                        if (!Tough) ts.SpawnPedestrians(1, player != null ? player.transform.position : transform.position, 45f);
                        Destroy(gameObject);
                    }
                    break;
                case State.GetUp:
                    {
                        float yaw = fallYaw;
                        transform.rotation = Quaternion.Slerp(Quaternion.Euler(-88f, yaw, 0), Quaternion.Euler(0, yaw, 0), stateTime / stateEnd);
                        if (stateTime >= stateEnd)
                        {
                            transform.rotation = Quaternion.Euler(0, yaw, 0);
                            StickToGround();
                            // Une fois debout : le peureux s'enfuit, les autres sont furieux
                            if (mood == Mood.Peureux) Flee(threat != null ? threat.position : transform.position - transform.forward, 4f);
                            else if (threat != null && player != null && threat == player.transform) AfterHit();
                            else SetState(State.Angry, mood == Mood.Raleur ? 5f : 3f);
                        }
                    }
                    break;
            }
            Animate(dt);
        }

        // ---------------- Marche ----------------

        void WalkUpdate(float dt)
        {
            if (edge == null) { Resume(); return; }
            Vector3 target = edge.points[pointIdx];
            Vector3 to = Flat(target - transform.position);
            float speed = edge.crossing ? Mathf.Max(walkSpeed, 1.7f) : walkSpeed;
            if (to.magnitude < 0.15f)
            {
                pointIdx++;
                if (pointIdx >= edge.points.Count) { ArriveAtNode(); return; }
                return;
            }
            Vector3 step = to.normalized * Mathf.Min(speed * dt, to.magnitude);
            // Bloqué (voiture garée sur le trottoir…) : au bout de 2 s on se faufile quand même
            if (!MoveSafe(step)) { if ((blockedTime += dt) > 2f) { ghostUntil = Time.time + 1.5f; blockedTime = 0f; } }
            else blockedTime = 0f;
            FaceTowards(transform.position + to, dt * 8f);
            speedNow = speed;

            // Une pause téléphone (ou selfie) de temps en temps, pas au milieu de la route
            if (!edge.crossing && Time.time > nextPhone)
            {
                bool loves = mood == Mood.Influenceur;
                nextPhone = Time.time + (loves ? Random.Range(6f, 14f) : Random.Range(20f, 50f));
                if (mood != Mood.Presse) SetState(State.Phone, loves ? Random.Range(3f, 6f) : Random.Range(2f, 4f));
            }
        }

        void ArriveAtNode()
        {
            int prev = fromNode;
            fromNode = edge.to;
            var options = ts.walkEdges[fromNode];
            // On évite de revenir tout de suite sur ses pas
            var choices = options.FindAll(e => e.to != prev);
            if (choices.Count == 0) choices = options;
            edge = choices[Random.Range(0, choices.Count)];
            pointIdx = 0;
            if (edge.crossing && !TrafficSystem.PedestrianMayCross(edge.alongX))
            {
                FaceTowards(transform.position + Flat(edge.points[0] - transform.position), 1f);
                SetState(State.WaitLight);
            }
        }

        /// <summary>Reprendre sa promenade : retourner au coin de trottoir le plus proche.</summary>
        void Resume()
        {
            int k = NearestReachableNode();
            edge = new TrafficSystem.WalkEdge { to = k, points = { ts.walkNodes[k] } };
            pointIdx = 0;
            SetState(State.Walk);
        }

        // ---------------- Réactions ----------------

        /// <summary>Regarde autour : voiture qui fonce, klaxon, joueur qui bouscule.</summary>
        void Senses()
        {
            if (reactAt >= 0f && Time.time >= reactAt)
            {
                reactAt = -1f;
                if (!IsDown) Flee(transform.position + dodgeDir, mood == Mood.Raleur ? 0.8f : 1.1f, true);
                return;
            }
            Vector3 me = transform.position;
            bool anyHorn = false;
            foreach (var car in CarController.All)
            {
                Vector3 rel = Flat(me - car.transform.position);
                float dist = rel.magnitude;
                if (dist > 30f) continue;
                Vector3 vel = Flat(car.Velocity);
                float speed = vel.magnitude;
                if (speed > 3f && state != State.Flee)
                {
                    // Sur sa trajectoire, et bientôt là ?
                    Vector3 vdir = vel / speed;
                    float ahead = Vector3.Dot(rel, vdir);
                    float side = (rel - vdir * ahead).magnitude;
                    if (ahead > 0f && ahead < 2f + speed * 0.6f && side < 2f && reactAt < 0f)
                    {
                        threat = car.transform;
                        // On saute sur le côté, loin de la trajectoire… après un temps de réaction humain
                        Vector3 away = rel - vdir * ahead;
                        if (away.sqrMagnitude < 0.01f) away = Vector3.Cross(Vector3.up, vdir);
                        dodgeDir = away.normalized;
                        // Les rêveurs (téléphone en main) et les peureux paralysés réagissent plus tard
                        float delay = Random.Range(0.35f, 0.6f);
                        if (state == State.Phone || state == State.Film) delay += 0.4f;
                        if (mood == Mood.Peureux && Random.value < 0.4f) delay += 1f;   // tétanisé
                        reactAt = Time.time + delay;
                        return;
                    }
                }
                if (car.HornOn && dist < 15f && !Tough)
                {
                    anyHorn = true;
                    if (!hornHeard && (state == State.Walk || state == State.Phone || state == State.WaitLight))
                    {
                        threat = car.transform;
                        if (mood == Mood.Peureux) Flee(car.transform.position, 2f);
                        else if (mood == Mood.Raleur || mood == Mood.Presse) SetState(State.Angry, 2.5f);
                        else SetState(State.Look, 1.2f);
                    }
                }
            }
            hornHeard = anyHorn;

            // Le joueur (à pied) nous bouscule
            if (!Tough && player != null && player.CurrentCar == null && (state == State.Walk || state == State.Phone || state == State.WaitLight))
            {
                Vector3 rel = Flat(me - player.transform.position);
                if (rel.magnitude < 0.75f && Mathf.Abs(me.y - player.transform.position.y) < 1.5f)
                {
                    threat = player.transform;
                    MoveSafe(rel.normalized * 0.25f);   // petit recul
                    if (mood == Mood.Raleur || mood == Mood.Presse) SetState(State.Angry, 2.5f);
                    else if (mood == Mood.Peureux) Flee(player.transform.position, 1.5f);
                    else SetState(State.Look, 1f);
                }
            }
        }

        /// <summary>S'enfuir loin d'un point (ou, si sideways, vers ce point qui est déjà « l'écart »).</summary>
        void Flee(Vector3 point, float duration, bool sideways = false)
        {
            fleeDir = Flat(sideways ? point - transform.position : transform.position - point);
            if (fleeDir.sqrMagnitude < 0.01f) fleeDir = -transform.forward;
            fleeDir.Normalize();
            SetState(State.Flee, duration);
        }

        void FleeUpdate(float dt)
        {
            // On contourne les murs : si quelque chose bloque devant, on tourne
            Vector3 eye = transform.position + Vector3.up * 0.8f;
            if (Physics.Raycast(eye, fleeDir, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y < 0.5f)
                fleeDir = Vector3.Reflect(fleeDir, Flat(hit.normal).normalized);
            float speed = stateTime < 1.2f ? 3f : 3.6f;   // un saut de côté, puis on court
            if (!MoveSafe(fleeDir * speed * dt))
                fleeDir = Quaternion.Euler(0, Random.value < 0.5f ? 90f : -90f, 0) * fleeDir;   // coincé : on part sur le côté
            FaceTowards(transform.position + fleeDir, dt * 12f);
            speedNow = speed;
            if (stateTime > stateEnd)
            {
                // Le râleur, une fois à l'abri, se retourne pour montrer le poing
                if (mood == Mood.Raleur && threat != null) SetState(State.Angry, 2.5f);
                else Resume();
            }
        }

        // ---------------- Renversé par une voiture ----------------

        // ---------------- Bagarre ----------------

        /// <summary>Frappé par le joueur. Un coup de pied (strong) ou trois coups de poing : au tapis.</summary>
        public void TakeHit(Vector3 dir, bool strong, Transform attacker, float damageOverride = -1f)
        {
            if (state == State.Seated) return;
            dir = Flat(dir).normalized;
            if (state == State.Dead) { bodyBounce = strong ? 0.25f : 0.15f; MoveSafe(dir * (strong ? 0.3f : 0.12f)); return; }
            threat = attacker;
            if (ByPlayer(attacker)) { Wanted.OnAssault(this); if (Tough) copAggro = true; }
            // Frappé à terre : ça fait mal, mais il ne revole pas
            if (state == State.Knocked || state == State.Lying || state == State.GetUp)
            {
                bool killed = Damage(damageOverride > 0f ? damageOverride : strong ? 35f : 20f);
                if (state == State.Lying)
                {
                    // Le corps tressaute sous le coup et reste au sol plus longtemps
                    bodyBounce = strong ? 0.25f : 0.15f;
                    MoveSafe(dir * (strong ? 0.3f : 0.12f));
                    stateEnd = Mathf.Max(stateEnd, stateTime + 1.5f);
                }
                if (killed && state != State.Knocked) Die();
                return;
            }
            if (Damage(damageOverride > 0f ? damageOverride : strong ? 35f : 20f))
            {
                flyVelocity = dir * 4f + Vector3.up * 2.5f;
                SetState(State.Knocked);
                return;
            }
            hitsTaken++;
            Witnessed(attacker);
            if (strong || hitsTaken >= 3)
            {
                hitsTaken = 0;
                flyVelocity = dir * (strong ? 5f : 3.5f) + Vector3.up * (strong ? 3.5f : 2.5f);
                SetState(State.Knocked);
                return;
            }
            MoveSafe(dir * 0.35f);
            FaceTowards(attacker.position, 1f);
            SetState(State.Hurt, 0.45f);
        }

        /// <summary>Touché par une balle (ou un plomb).</summary>
        public void TakeShot(float damage, Vector3 dir, Transform attacker)
        {
            if (state == State.Seated) return;
            dir = Flat(dir).normalized;
            if (state == State.Dead) { bodyBounce = 0.2f; return; }
            threat = attacker;
            bool killed = Damage(damage);
            if (!killed && ByPlayer(attacker)) { Wanted.OnAssault(this); if (Tough) copAggro = true; }
            if (state == State.Knocked || state == State.Lying || state == State.GetUp)
            {
                bodyBounce = 0.2f;
                if (state == State.Lying) stateEnd = Mathf.Max(stateEnd, stateTime + 1.5f);
                if (killed && state != State.Knocked) Die();
                return;
            }
            if (killed)
            {
                flyVelocity = dir * 2.5f + Vector3.up * 1.5f;
                SetState(State.Knocked);
                return;
            }
            // Blessé : il détale (même le râleur) ; le policier, lui, riposte
            if (IsCop) { SetState(State.Cop); return; }
            if (IsThug) { copAggro = true; SetState(State.Thug); return; }
            if (attacker != null) Flee(attacker.position, Random.Range(5f, 8f));
        }

        /// <summary>Un coup de feu : les passants autour s'enfuient (et quelques influenceurs filment de loin).</summary>
        public static void Gunshot(Vector3 where, Transform shooter)
        {
            foreach (var p in All.ToArray())
            {
                if (p.ts == null || p.Tough) continue;
                if (p.state == State.Dead || p.state == State.Seated || p.state == State.Knocked
                    || p.state == State.Lying || p.state == State.GetUp) continue;
                float d = (p.transform.position - where).magnitude;
                if (d > 35f) continue;
                p.threat = shooter;
                if (p.mood == Mood.Influenceur && d > 12f && Random.value < 0.6f)
                {
                    if (p.state == State.Film) continue;
                    p.filmPoint = where;
                    p.SetState(State.Film, Random.Range(4f, 8f));
                    p.streaming = true;
                    if (p.liveMark != null) p.liveMark.SetActive(true);
                    continue;
                }
                if (p.state == State.Flee && p.stateEnd - p.stateTime > 2f) continue;
                p.Flee(where, Random.Range(5f, 9f));
            }
        }

        /// <summary>Après un coup : chacun réagit selon son caractère.</summary>
        void AfterHit()
        {
            if (IsCop) { copAggro = true; SetState(State.Cop); return; }
            if (IsThug) { copAggro = true; SetState(State.Thug); return; }
            bool fights = mood == Mood.Raleur || (mood == Mood.Presse && Random.value < 0.5f) || (mood == Mood.Calme && Random.value < 0.2f);
            if (fights && player != null && player.CurrentCar == null) { threat = player.transform; SetState(State.Fight, Random.Range(5f, 8f)); }
            else if (mood == Mood.Presse || mood == Mood.Raleur) SetState(State.Angry, 2.5f);
            else Flee(threat != null ? threat.position : transform.position - transform.forward, 3.5f);
        }

        /// <summary>Les passants autour ont vu la bagarre.</summary>
        void Witnessed(Transform attacker)
        {
            foreach (var p in All)
            {
                if (p == this || p.ts == null || p.Tough) continue;
                if (p.state != State.Walk && p.state != State.Phone && p.state != State.WaitLight) continue;
                if ((p.transform.position - transform.position).sqrMagnitude > 12f * 12f) continue;
                p.threat = attacker;
                switch (p.mood)
                {
                    case Mood.Peureux: p.Flee(attacker.position, 3f); break;
                    case Mood.Raleur: p.SetState(State.Angry, 2.5f); break;
                    default: p.SetState(State.Look, 1.5f); break;
                }
            }
            Spectacle(transform.position, 14f);
        }

        /// <summary>
        /// Il se passe quelque chose d'extraordinaire (bagarre, accident, mort…) : les passants autour
        /// sortent leur smartphone pour filmer, et les influenceurs lancent un direct sur BlockTok.
        /// </summary>
        public static void Spectacle(Vector3 where, float radius)
        {
            foreach (var p in All)
            {
                if (p.ts == null || p.Tough) continue;
                bool idle = p.state == State.Walk || p.state == State.Phone || p.state == State.WaitLight || p.state == State.Look;
                if (!idle) continue;
                float d = (p.transform.position - where).magnitude;
                if (d > radius || d < 2.5f) continue;
                float chance = p.mood switch
                {
                    Mood.Influenceur => 1f,
                    Mood.Peureux => 0.15f,
                    Mood.Presse => 0.35f,
                    _ => 0.55f,
                };
                if (Random.value > chance) continue;
                p.filmPoint = where;
                p.SetState(State.Film, p.mood == Mood.Influenceur ? Random.Range(6f, 12f) : Random.Range(3f, 7f));
                p.streaming = p.mood == Mood.Influenceur || Random.value < 0.25f;
                if (p.liveMark != null) p.liveMark.SetActive(p.streaming);
            }
        }

        /// <summary>Tué au volant dans un accident : il s'affaisse sur le volant.</summary>
        public void DieSeated()
        {
            if (state != State.Seated || dying) return;
            health = 0f;
            dying = true;
            transform.localRotation *= Quaternion.Euler(22f, 0f, 0f);
            Set(leftArm, 5f, 1f); Set(rightArm, 5f, 1f);
            Set(leftElbow, -5f, 1f); Set(rightElbow, -5f, 1f);
            if (head != null) head.localRotation = Quaternion.Euler(40f, 15f, 0f);
        }

        /// <summary>Le passant se défend : il fonce sur le joueur et lui rend ses coups.</summary>
        void FightUpdate(float dt)
        {
            if (player == null || player.CurrentCar != null || stateTime > stateEnd) { punchT = -1f; SetState(State.Angry, 1.5f); return; }
            Vector3 to = Flat(player.transform.position - transform.position);
            float dist = to.magnitude;
            FaceTowards(player.transform.position, dt * 10f);
            if (punchT >= 0f)
            {
                speedNow = 0f;
                punchT += dt;
                if (!punchLanded && punchT > 0.15f)
                {
                    punchLanded = true;
                    if (dist < 1.2f && Mathf.Abs(player.transform.position.y - transform.position.y) < 1.2f) player.TakeHit(to);
                }
                if (punchT > 0.4f) punchT = -1f;
                return;
            }
            if (dist > 0.9f)
            {
                float speed = 3f;
                MoveSafe(to.normalized * Mathf.Min(speed * dt, dist - 0.85f));
                speedNow = speed;
                if (dist > 15f) SetState(State.Angry, 2f);   // il a fui : on abandonne
            }
            else
            {
                speedNow = 0f;
                if (stateTime > 0.6f && Random.value < dt * 2.5f) { punchT = 0f; punchLanded = false; }
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (state == State.Seated || state == State.Knocked || state == State.Dead) return;
            var car = other.GetComponentInParent<CarController>();
            if (car == null) return;
            Vector3 v = car.Velocity;
            if (v.magnitude < 3f) return;
            Damage(v.magnitude * 6f);   // ~60 km/h : mortel
            if (car.PlayerDriving && !dying) Wanted.OnAssault(this);
            if (state == State.Lying) { if (dying) Die(); return; }   // écrasé au sol
            threat = car.transform;
            Vector3 horiz = Vector3.ClampMagnitude(Flat(v) * 0.6f, 7f);
            flyVelocity = horiz + Vector3.up * Mathf.Clamp(v.magnitude * 0.25f, 2f, 5f);
            SoundBank.PlayAt(SoundBank.Thud(), transform.position + Vector3.up, Mathf.Clamp01(v.magnitude / 12f), 1.2f);
            Spectacle(transform.position, 18f);
            if (transform.parent != null) transform.SetParent(null, true);
            SetState(State.Knocked);
        }

        void FlyUpdate(float dt)
        {
            Vector3 h = Flat(flyVelocity);
            if (h.sqrMagnitude > 0.01f &&
                Physics.Raycast(transform.position + Vector3.up * 0.8f, h.normalized, h.magnitude * dt + 0.3f, ~0, QueryTriggerInteraction.Ignore))
                flyVelocity = new Vector3(0, flyVelocity.y, 0);   // contre un mur : on glisse le long
            flyVelocity.y -= 20f * dt;
            transform.position += flyVelocity * dt;
            // On bascule en arrière pendant le vol
            float yaw = fallYaw;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-88f, yaw, 0), dt * 6f);
            float ground = ts.FootHeight(transform.position.x, transform.position.z);
            if (transform.position.y <= ground + 0.12f && flyVelocity.y < 0f)
            {
                transform.position = new Vector3(transform.position.x, ground + 0.12f, transform.position.z);
                transform.rotation = Quaternion.Euler(-88f, yaw, 0);
                if (dying) Die();
                else SetState(State.Lying, Random.Range(1.8f, 3f));
            }
            speedNow = 0f;
        }

        // ---------------- Santé, mort et argent ----------------

        /// <summary>Retire de la santé. Renvoie true si le passant n'a plus de vie (il mourra en touchant le sol).</summary>
        bool Damage(float amount)
        {
            health -= amount;
            if (health > 0f) return false;
            dying = true;
            return true;
        }

        /// <summary>Mort : il reste au sol et sème son argent, que le joueur peut ramasser.</summary>
        void Die()
        {
            if (state == State.Dead) return;
            SetState(State.Dead);
            if (ByPlayer(threat)) Wanted.OnKill(this);
            if (copGun != null) copGun.SetActive(false);
            transform.rotation = Quaternion.Euler(-88f, fallYaw, 0);
            if (trigger != null) trigger.enabled = false;   // les voitures ne s'arrêtent plus pour lui
            All.Remove(this);
            Bodies.Add(this);
            Spectacle(transform.position, 20f);
            int cash = mood == Mood.Presse ? Random.Range(40, 151) : mood == Mood.Influenceur ? Random.Range(20, 121) : Random.Range(5, 61);
            int bundles = cash > 60 ? 3 : cash > 20 ? 2 : 1;
            Vector3 body = transform.position + Vector3.up * 0.3f;
            for (int b = 0; b < bundles; b++)
            {
                int part = b == bundles - 1 ? cash : cash / bundles;
                cash -= part;
                Vector3 off = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(0.6f, 1.4f);
                // Pas de billets dans un mur
                if (Physics.Raycast(body, off.normalized, off.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore)) off = Vector3.zero;
                Vector3 p = transform.position + off;
                p.y = ts.FootHeight(p.x, p.z);
                MoneyPickup.Spawn(p, part);
            }
        }

        // ---------------- Déplacements (sans traverser les murs) ----------------

        /// <summary>
        /// Avance de delta en glissant le long des murs, voitures, bancs… Renvoie false si on n'a pas pu avancer tout droit.
        /// </summary>
        bool MoveSafe(Vector3 delta)
        {
            delta.y = 0f;
            float len = delta.magnitude;
            if (len < 1e-5f) return true;
            if (Time.time < ghostUntil) { transform.position += delta; StickToGround(); return true; }
            Vector3 dir = delta / len;
            for (int i = 0; i < 2; i++)
            {
                if (!Blocked(dir, len, out RaycastHit hit))
                {
                    transform.position += dir * len;
                    StickToGround();
                    return i == 0;
                }
                // On glisse le long de l'obstacle
                Vector3 slide = Vector3.ProjectOnPlane(dir * len, Flat(hit.normal).normalized);
                slide.y = 0f;
                len = slide.magnitude;
                if (len < 1e-4f) return false;
                dir = slide / len;
            }
            return false;
        }

        bool Blocked(Vector3 dir, float len, out RaycastHit best)
        {
            best = default;
            bool found = false;
            Vector3 p = transform.position;
            var hits = Physics.CapsuleCastAll(p + Vector3.up * 0.55f, p + Vector3.up * 1.5f, 0.25f, dir, len + 0.05f, ~0,
                                              QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.normal.y > 0.5f) continue;      // sol, rampe, pente
                if (h.distance <= 0f) continue;       // déjà dedans : on le laisse sortir
                if (!found || h.distance < best.distance) { best = h; found = true; }
            }
            return found;
        }

        /// <summary>Coin de trottoir le plus proche qu'on peut rejoindre sans traverser un bâtiment.</summary>
        int NearestReachableNode()
        {
            Vector3 me = transform.position;
            Vector3 eye = me + Vector3.up * 1f;
            int best = -1; float bd = float.MaxValue;
            for (int k = 0; k < ts.walkNodes.Count; k++)
            {
                Vector3 n = ts.walkNodes[k];
                float d = (Flat(n) - Flat(me)).sqrMagnitude;
                if (d >= bd || d > 60f * 60f) continue;
                Vector3 target = new Vector3(n.x, ts.FootHeight(n.x, n.z) + 1f, n.z);
                if (Physics.Linecast(eye, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                    && hit.normal.y < 0.5f && hit.collider.GetComponentInParent<CarController>() == null) continue;
                bd = d; best = k;
            }
            return best >= 0 ? best : ts.NearestWalkNode(me);
        }

        /// <summary>Tressautement du corps au sol quand on le frappe.</summary>
        void ApplyBounce(float dt)
        {
            if (bodyBounce <= 0f) return;
            bodyBounce = Mathf.MoveTowards(bodyBounce, 0f, dt * 1.2f);
            Vector3 p = transform.position;
            p.y = ts.FootHeight(p.x, p.z) + 0.12f + Mathf.Abs(Mathf.Sin(bodyBounce * 40f)) * bodyBounce * 0.6f;
            transform.position = p;
        }

        // ---------------- Outils ----------------

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void StickToGround()
        {
            Vector3 p = transform.position;
            p.y = ts.FootHeight(p.x, p.z);
            transform.position = p;
        }

        void FaceTowards(Vector3 point, float t)
        {
            Vector3 d = Flat(point - transform.position);
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Mathf.Clamp01(t));
        }

        // ---------------- Animation ----------------

        void Animate(float dt)
        {
            float blend = Mathf.Clamp01(dt * 12f);
            if (state == State.Knocked || state == State.Lying || state == State.Dead)
            {
                // Bras et jambes écartés, à plat
                Set(leftLeg, -10f, blend, 12f); Set(rightLeg, 10f, blend, -12f);
                Set(leftKnee, 10f, blend); Set(rightKnee, 25f, blend);
                Set(leftArm, -150f, blend, 30f); Set(rightArm, -150f, blend, -30f);
                Set(leftElbow, -10f, blend); Set(rightElbow, -20f, blend);
                return;
            }
            if (state == State.GetUp)
            {
                Set(leftLeg, -40f, blend); Set(rightLeg, -10f, blend);
                Set(leftKnee, 60f, blend); Set(rightKnee, 20f, blend);
                Set(leftArm, -20f, blend); Set(rightArm, -20f, blend);
                Set(leftElbow, -20f, blend); Set(rightElbow, -20f, blend);
                return;
            }

            walkCycle += speedNow * dt * (state == State.Flee ? 2.4f : 3.2f);
            float s = Mathf.Sin(walkCycle);
            float amp = Mathf.Clamp(speedNow * 14f, 0f, state == State.Flee ? 55f : 28f);
            Set(leftLeg, s * amp, blend); Set(rightLeg, -s * amp, blend);
            Set(leftKnee, Mathf.Max(0f, -s) * amp * 1.3f + 3f, blend);
            Set(rightKnee, Mathf.Max(0f, s) * amp * 1.3f + 3f, blend);

            switch (state)
            {
                case State.Flee:
                    // Panique : les bras en l'air
                    Set(leftArm, -160f + s * 15f, blend, 15f); Set(rightArm, -160f - s * 15f, blend, -15f);
                    Set(leftElbow, -20f, blend); Set(rightElbow, -20f, blend);
                    break;
                case State.Angry:
                    {
                        // Poing levé qui s'agite, l'autre main sur la hanche
                        float shake = Mathf.Sin(stateTime * 18f) * 20f;
                        Set(rightArm, -150f, blend, -10f); Set(rightElbow, -50f + shake, blend);
                        Set(leftArm, 10f, blend, 35f); Set(leftElbow, -80f, blend);
                        if (head != null) head.localRotation = Quaternion.Euler(-8f, Mathf.Sin(stateTime * 9f) * 12f, 0);
                    }
                    break;
                case State.Hurt:
                    // Sonné : on recule la tête, les mains devant le visage
                    Set(leftArm, -70f, blend); Set(rightArm, -70f, blend);
                    Set(leftElbow, -120f, blend); Set(rightElbow, -120f, blend);
                    if (head != null) head.localRotation = Quaternion.Euler(-20f, 0, Mathf.Sin(stateTime * 20f) * 8f);
                    break;
                case State.Cop when copAiming:
                case State.Thug when copAiming:
                    // Arme pointée à deux mains vers le joueur
                    Set(rightArm, -88f, Mathf.Max(blend, 0.5f), -8f); Set(rightElbow, -4f, Mathf.Max(blend, 0.5f));
                    Set(leftArm, -80f, Mathf.Max(blend, 0.5f), 28f); Set(leftElbow, -30f, Mathf.Max(blend, 0.5f));
                    break;
                case State.Fight:
                    {
                        // Garde de boxeur, et le bras droit qui part quand il frappe
                        float e = punchT >= 0f ? Mathf.Sin(Mathf.Clamp01(punchT / 0.4f) * Mathf.PI) : 0f;
                        Set(rightArm, Mathf.Lerp(-55f, -92f, e), Mathf.Max(blend, 0.6f)); Set(rightElbow, Mathf.Lerp(-115f, -5f, e), Mathf.Max(blend, 0.6f));
                        Set(leftArm, -55f, blend); Set(leftElbow, -115f, blend);
                        if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(8f, 0, 0), blend);
                    }
                    break;
                case State.Film:
                    if (streaming)
                    {
                        // Direct en selfie : bras tendu devant et en haut, il parle à son public
                        Set(rightArm, -130f, blend, -25f); Set(rightElbow, -10f, blend);
                        Set(leftArm, -40f + Mathf.Sin(stateTime * 6f) * 25f, blend, 20f); Set(leftElbow, -70f, blend);
                    }
                    else
                    {
                        // Filme la scène, téléphone à bout de bras
                        Set(rightArm, -95f, blend); Set(rightElbow, -15f, blend);
                        Set(leftArm, -20f, blend); Set(leftElbow, -30f, blend);
                    }
                    break;
                case State.Phone:
                case State.WaitLight when mood == Mood.Influenceur:
                    if (mood == Mood.Influenceur)
                    {
                        // Selfie : bras tendu devant et en haut
                        Set(rightArm, -130f, blend, -25f); Set(rightElbow, -10f, blend);
                    }
                    else
                    {
                        Set(rightArm, -45f, blend); Set(rightElbow, -70f, blend);
                    }
                    Set(leftArm, 0f, blend); Set(leftElbow, -10f, blend);
                    if (head != null) head.localRotation = Quaternion.Euler(mood == Mood.Influenceur ? -10f : 18f, 0, 0);
                    break;
                default:
                    Set(leftArm, -s * amp * 0.8f, blend); Set(rightArm, s * amp * 0.8f, blend);
                    Set(leftElbow, -10f - amp * 0.3f, blend); Set(rightElbow, -10f - amp * 0.3f, blend);
                    if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.identity, blend);
                    break;
            }
        }

        static void Set(Transform t, float pitch, float blend, float roll = 0f)
        {
            if (t == null) return;
            t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(pitch, 0, roll), blend);
        }
    }
}
