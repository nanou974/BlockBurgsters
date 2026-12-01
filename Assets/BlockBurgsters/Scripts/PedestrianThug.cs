using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les voyous des missions (le gang des « Cubards ») : ils gardent leur coin de rue,
    /// et dès qu'ils repèrent le joueur (ou qu'on les attaque), ils sortent le pistolet et tirent.
    /// </summary>
    public partial class Pedestrian
    {
        public static readonly List<Pedestrian> Thugs = new List<Pedestrian>();
        [HideInInspector] public bool IsThug;
        /// <summary>Policier ou voyou : ne s'enfuit pas au premier coup de feu.</summary>
        public bool Tough => IsCop || IsThug;
        Vector3 thugPost;
        float thugSpotRange = 26f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetThugs() { Thugs.Clear(); }

        /// <summary>Fait de ce passant un voyou armé posté ici.</summary>
        public void MakeThug(Vector3 post, float health = 90f)
        {
            IsThug = true;
            if (!Thugs.Contains(this)) Thugs.Add(this);
            ts = TrafficSystem.I;
            if (trigger == null) trigger = GetComponent<Collider>();
            this.health = health;
            thugPost = post;
            walkSpeed = 3.2f;
            copSide = Random.value < 0.5f ? Vector3.left : Vector3.right;
            if (phone != null) phone.SetActive(false);
            SetState(State.Thug);
        }

        /// <summary>Le voyou a-t-il repéré le joueur ?</summary>
        public bool Engaged => copAggro;

        /// <summary>Le voyou est-il encore debout ?</summary>
        public bool Alive => this != null && state != State.Dead && !dying;

        void ThugUpdate(float dt)
        {
            copAiming = false;
            speedNow = 0f;
            if (player == null) return;
            if (copGun != null) copGun.SetActive(copAggro);
            if (PlayerHealth.Down)
            {
                copAggro = false;
                return;
            }
            Vector3 target = player.CurrentCar != null ? player.CurrentCar.transform.position : player.transform.position;
            Vector3 to = Flat(target - transform.position);
            float dist = to.magnitude;
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            bool sees = dist < 45f && Wanted.Visible(eye, target + Vector3.up * 1.1f, 45f);
            if (!copAggro && sees && dist < thugSpotRange) copAggro = true;   // repéré !

            if (!copAggro)
            {
                // Il garde son coin : il y retourne s'il s'en est éloigné, et surveille la rue
                Vector3 back = Flat(thugPost - transform.position);
                if (back.magnitude > 1.5f) RunTowards(back, back.magnitude, 1.4f, dt);
                else if (dist < 40f) FaceTowards(target, dt * 2f);
                return;
            }

            if (sees && dist < 24f)
            {
                copAiming = true;
                FaceTowards(target, dt * 10f);
                if (dist < 5f) { MoveSafe(-to.normalized * 2f * dt); speedNow = 2f; }
                else if (Time.time > copRepath)
                {
                    if (Random.value < 0.35f) copSide = -copSide;
                    copRepath = Time.time + Random.Range(0.8f, 2f);
                }
                else if (Random.value < 0.6f) { MoveSafe(transform.TransformDirection(copSide) * 1.6f * dt); speedNow = 1.6f; }
                if (Time.time >= nextCopShot)
                {
                    nextCopShot = Time.time + Random.Range(0.8f, 1.6f);
                    Vector3 muzzle = rightElbow != null ? rightElbow.position + transform.forward * 0.35f : eye;
                    PoliceShot(muzzle, transform, dist < 10f ? 0.4f : 0.25f, 6f);
                }
                return;
            }
            // Hors de vue : il fonce vers le joueur (sans trop s'éloigner de son coin)
            if (Flat(thugPost - transform.position).magnitude < 60f) RunTowards(to, dist - 3f, 3.4f, dt);
        }
    }
}
