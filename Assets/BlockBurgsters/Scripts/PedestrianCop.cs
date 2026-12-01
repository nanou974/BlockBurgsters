using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les policiers de Blockburg (des passants en uniforme) :
    /// - 1 étoile : ils courent arrêter le joueur (rester collé à lui un instant = « ARRÊTÉ ») ;
    /// - 2 étoiles et plus, ou s'ils ont été attaqués : ils dégainent et tirent.
    /// </summary>
    public partial class Pedestrian
    {
        public static readonly List<Pedestrian> Cops = new List<Pedestrian>();
        public bool IsCop => mood == Mood.Policier;
        [HideInInspector] public GameObject copGun;
        bool copAggro, copAiming;
        float nextCopShot, arrestTime, copRepath;
        Vector3 copSide;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCops() { Cops.Clear(); }

        public void RegisterCop()
        {
            if (!Cops.Contains(this)) Cops.Add(this);
            health = 120f;
            copSide = Random.value < 0.5f ? Vector3.left : Vector3.right;
        }

        /// <summary>Le policier descend de sa voiture, prêt à intervenir.</summary>
        public void LeaveCarAsCop(Vector3 at)
        {
            if (trigger == null) trigger = GetComponent<Collider>();
            transform.SetParent(null, true);
            if (ts == null) ts = TrafficSystem.I;
            Vector3 p = at;
            p.y = ts.FootHeight(p.x, p.z);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(player != null ? Flat(player.transform.position - p) + Vector3.forward * 0.001f : Vector3.forward);
            trigger.enabled = true;
            walkSpeed = 3.4f;
            SetState(State.Cop);
        }

        /// <summary>Le joueur est-il la cause (lui-même, ou la voiture qu'il conduit) ?</summary>
        bool ByPlayer(Transform t)
        {
            if (t == null) return false;
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player == null) return false;
            if (t == player.transform) return true;
            return player.CurrentCar != null && t == player.CurrentCar.transform;
        }

        void CopUpdate(float dt)
        {
            copAiming = false;
            speedNow = 0f;
            if (player == null) return;
            int stars = Wanted.Stars;
            bool aggressive = stars >= 2 || (copAggro && stars > 0);
            if (copGun != null) copGun.SetActive(aggressive);
            if (stars == 0 || PlayerHealth.Down)
            {
                copAggro = false;
                arrestTime = 0f;
                // Plus de poursuite : il reste là et surveille le coin
                if (player != null && Flat(player.transform.position - transform.position).magnitude < 12f)
                    FaceTowards(player.transform.position, dt * 3f);
                return;
            }

            Vector3 target = Wanted.SeenNow ? player.transform.position : Wanted.LastSeenPos;
            Vector3 to = Flat(target - transform.position);
            float dist = to.magnitude;
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            bool sees = Wanted.SeenNow && Wanted.Visible(eye, player.transform.position + Vector3.up * 1.2f, 45f);

            if (aggressive)
            {
                // Il se rapproche à portée de tir, puis tire (en se décalant un peu sur le côté)
                if (sees && dist < 20f)
                {
                    copAiming = true;
                    FaceTowards(player.transform.position, dt * 10f);
                    if (dist < 7f) { MoveSafe(-to.normalized * 2f * dt); speedNow = 2f; }
                    else if (Time.time > copRepath)
                    {
                        // Petit pas de côté de temps en temps
                        if (Random.value < 0.3f) copSide = -copSide;
                        copRepath = Time.time + Random.Range(1f, 2.5f);
                    }
                    else if (Random.value < 0.5f) { MoveSafe(transform.TransformDirection(copSide) * 1.2f * dt); speedNow = 1.2f; }
                    if (Time.time >= nextCopShot)
                    {
                        nextCopShot = Time.time + Random.Range(0.7f, 1.4f);
                        Vector3 muzzle = rightElbow != null ? rightElbow.position + transform.forward * 0.35f : eye;
                        PoliceShot(muzzle, transform, dist < 10f ? 0.45f : 0.3f);
                    }
                    return;
                }
                RunTowards(to, dist, 3.6f, dt);
                return;
            }

            // 1 étoile : on court l'arrêter
            if (dist > 1.1f)
            {
                RunTowards(to, dist - 0.9f, 3.5f, dt);
                arrestTime = Mathf.Max(0f, arrestTime - dt);
                return;
            }
            FaceTowards(player.transform.position, dt * 10f);
            bool catchable = player.CurrentCar == null || player.CurrentCar.SpeedKmh < 5f;
            if (catchable && Wanted.SeenNow)
            {
                arrestTime += dt;
                copAiming = true;
                if (arrestTime > 1.3f && PlayerHealth.I != null) { PlayerHealth.I.Arrest(); arrestTime = 0f; }
            }
        }

        /// <summary>Le joueur est en train d'être menotté (0..1), pour l'afficher.</summary>
        public static float ArrestProgress
        {
            get
            {
                float best = 0f;
                foreach (var c in Cops) if (c != null) best = Mathf.Max(best, c.arrestTime / 1.3f);
                return Mathf.Clamp01(best);
            }
        }

        void RunTowards(Vector3 to, float dist, float speed, float dt)
        {
            if (dist < 0.05f) return;
            Vector3 dir = to.normalized;
            // Un mur devant : on le contourne par le côté
            Vector3 eye = transform.position + Vector3.up * 0.8f;
            if (Physics.Raycast(eye, dir, out RaycastHit hit, 1.2f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y < 0.5f
                && hit.collider.GetComponentInParent<CarController>() == null)
                dir = Vector3.Cross(Vector3.up, Flat(hit.normal).normalized) * (copSide.x > 0f ? 1f : -1f);
            if (!MoveSafe(dir * Mathf.Min(speed * dt, dist))) copSide = -copSide;
            FaceTowards(transform.position + dir, dt * 10f);
            speedNow = speed;
        }

        /// <summary>
        /// Un tir de policier sur le joueur : touché selon la chance (moins si on court ou si on roule vite),
        /// traçante, éclair, bruit ; les passants autour s'enfuient.
        /// </summary>
        public static void PoliceShot(Vector3 muzzle, Transform shooter, float hitChance, float damage = 8f, string sound = "arme_pistolet")
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;
            Vector3 target = player.CurrentCar != null ? player.CurrentCar.transform.position + Vector3.up * 0.9f
                                                      : player.transform.position + Vector3.up * 1.2f;
            float speed = player.CurrentCar != null ? player.CurrentCar.Velocity.magnitude : 0f;
            float chance = hitChance * (speed > 15f ? 0.5f : 1f);
            bool hit = Random.value < chance && Wanted.Visible(muzzle, target, 120f);
            Vector3 end = target;
            if (!hit)
            {
                end = target + Random.insideUnitSphere * 1.6f;
                Vector3 d = (end - muzzle).normalized;
                end = muzzle + d * ((end - muzzle).magnitude + 6f);
                if (Physics.Raycast(muzzle, d, out RaycastHit h, (end - muzzle).magnitude, ~0, QueryTriggerInteraction.Ignore)) end = h.point;
            }
            else if (PlayerHealth.I != null)
            {
                PlayerHealth.I.Damage(player.CurrentCar != null ? damage * 0.5f : damage, muzzle);
                if (player.CurrentCar != null) player.CurrentCar.TakeDamage(damage * 0.6f, shooter);
            }
            PlayerCombat.Tracer(muzzle, end);
            PlayerCombat.MuzzleFlash(muzzle, (end - muzzle).normalized);
            var clip = SoundBank.Rec(sound);
            if (clip != null) SoundBank.PlayAt(clip, muzzle, 0.85f, Random.Range(0.95f, 1.08f), 0.8f);
            Gunshot(muzzle, shooter);
        }
    }
}
