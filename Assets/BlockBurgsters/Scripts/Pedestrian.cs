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
    public class Pedestrian : MonoBehaviour
    {
        public enum Mood { Calme, Presse, Peureux, Raleur, Influenceur }
        enum State { Walk, WaitLight, Phone, Look, Flee, Angry, Knocked, Lying, GetUp, Seated }

        public Mood mood;
        [HideInInspector] public Transform body, head, leftLeg, rightLeg, leftKnee, rightKnee, leftArm, rightArm, leftElbow, rightElbow;
        [HideInInspector] public GameObject phone, angryMark;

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
        Collider trigger;

        // ---------------- Démarrage ----------------

        public void StartWalking(TrafficSystem system, int node, TrafficSystem.WalkEdge e)
        {
            ts = system;
            fromNode = node; edge = e; pointIdx = 0;
            walkSpeed = mood == Mood.Presse ? Random.Range(1.8f, 2.1f) : Random.Range(1.15f, 1.5f);
            nextPhone = Time.time + Random.Range(5f, 25f);
            SetState(State.Walk);
        }

        void Awake() { trigger = GetComponent<Collider>(); }

        void SetState(State s, float duration = 0f)
        {
            if (s == State.Knocked) fallYaw = transform.eulerAngles.y;
            state = s; stateTime = 0f; stateEnd = duration;
            if (phone != null) phone.SetActive(s == State.Phone || (s == State.WaitLight && mood == Mood.Influenceur));
            if (angryMark != null) angryMark.SetActive(s == State.Angry);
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
            Set(leftLeg, -85f, 1f); Set(rightLeg, -85f, 1f);
            Set(leftKnee, 85f, 1f); Set(rightKnee, 85f, 1f);
            Set(leftArm, -55f, 1f); Set(rightArm, -55f, 1f);
            Set(leftElbow, -35f, 1f); Set(rightElbow, -35f, 1f);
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

            if (state != State.Knocked && state != State.Lying && state != State.GetUp && Time.time >= nextScan)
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
                    speedNow = 0f;
                    if (threat != null) FaceTowards(threat.position, dt * 8f);
                    if (stateTime > stateEnd) Resume();
                    break;
                case State.Flee: FleeUpdate(dt); break;
                case State.Knocked: FlyUpdate(dt); break;
                case State.Lying:
                    if (stateTime > stateEnd) SetState(State.GetUp, 0.7f);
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
            transform.position += step;
            StickToGround();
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
            int k = ts.NearestWalkNode(transform.position);
            edge = new TrafficSystem.WalkEdge { to = k, points = { ts.walkNodes[k] } };
            pointIdx = 0;
            SetState(State.Walk);
        }

        // ---------------- Réactions ----------------

        /// <summary>Regarde autour : voiture qui fonce, klaxon, joueur qui bouscule.</summary>
        void Senses()
        {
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
                    if (ahead > 0f && ahead < 2.5f + speed * 1.3f && side < 2f)
                    {
                        threat = car.transform;
                        // On saute sur le côté, loin de la trajectoire
                        Vector3 away = rel - vdir * ahead;
                        if (away.sqrMagnitude < 0.01f) away = Vector3.Cross(Vector3.up, vdir);
                        Flee(me + away.normalized, mood == Mood.Raleur ? 1.5f : 2.5f, true);
                        return;
                    }
                }
                if (car.HornOn && dist < 15f)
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
            if (player != null && player.CurrentCar == null && (state == State.Walk || state == State.Phone || state == State.WaitLight))
            {
                Vector3 rel = Flat(me - player.transform.position);
                if (rel.magnitude < 0.75f && Mathf.Abs(me.y - player.transform.position.y) < 1.5f)
                {
                    threat = player.transform;
                    transform.position += rel.normalized * 0.25f;   // petit recul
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
            float speed = 4.5f;
            transform.position += fleeDir * speed * dt;
            StickToGround();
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

        void OnTriggerEnter(Collider other)
        {
            if (state == State.Seated || state == State.Knocked || state == State.Lying) return;
            var car = other.GetComponentInParent<CarController>();
            if (car == null) return;
            Vector3 v = car.Velocity;
            if (v.magnitude < 3f) return;
            threat = car.transform;
            Vector3 horiz = Vector3.ClampMagnitude(Flat(v) * 0.6f, 7f);
            flyVelocity = horiz + Vector3.up * Mathf.Clamp(v.magnitude * 0.25f, 2f, 5f);
            SoundBank.PlayAt(SoundBank.Thud(), transform.position + Vector3.up, Mathf.Clamp01(v.magnitude / 12f), 1.2f);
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
                SetState(State.Lying, Random.Range(1.8f, 3f));
            }
            speedNow = 0f;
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
            if (state == State.Knocked || state == State.Lying)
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
