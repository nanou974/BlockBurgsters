using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Armes du joueur : roue des armes (LB maintenu + stick droit, ou Tab + souris), arme en main,
    /// visée (LT / clic droit) par-dessus l'épaule et tir (RT / clic gauche).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        public static bool WheelOpen { get; private set; }
        /// <summary>En visée : le personnage marche au pas, face à la caméra.</summary>
        public static bool AimSlow { get; private set; }
        public static bool HoldingGun { get; private set; }

        PlayerController pc;
        ThirdPersonCamera cam;
        Camera camera_;

        // Roue
        readonly List<WeaponDef> wheelItems = new List<WeaponDef>();
        int wheelHover = -1;
        Vector2 wheelMouse;
        float savedFixedDelta = 0.02f;

        // Arme en main
        GameObject held;
        string heldId;
        float nextShot, lastShot = -99f, recoil, lastAlarm = -99f;
        bool fireWasHeld;
        Vector3 hipAimDir;
        public bool Aiming { get; private set; }

        void Awake()
        {
            pc = GetComponent<PlayerController>();
        }

        void Start()
        {
            cam = FindFirstObjectByType<ThirdPersonCamera>();
            camera_ = cam != null ? cam.GetComponent<Camera>() : Camera.main;
        }

        bool CanUseWeapons => pc.CurrentCar == null && !pc.IsSwimming && !pc.IsClimbing && !pc.ParachuteOpen && !pc.Busy && !ShopMenu.IsOpen && !PlayerHealth.Down;

        void Update()
        {
            bool can = CanUseWeapons;

            // ----- Roue des armes -----
            if (BBInput.WheelHeld && can)
            {
                if (!WheelOpen) OpenWheel();
                UpdateWheel();
            }
            else if (WheelOpen) CloseWheel();

            // ----- Arme en main -----
            string want = pc.CurrentCar == null ? Inventory.Current : null;
            if (want != heldId) RebuildHeld(want);

            var w = Inventory.CurrentDef;
            HoldingGun = w.IsGun && pc.CurrentCar == null;
            Aiming = can && !WheelOpen && w.IsGun && BBInput.AimHeld && !pc.IsAttacking;
            ThirdPersonCamera.Aiming = Aiming;
            ThirdPersonCamera.Scoped = Aiming && w.scoped;
            AimSlow = Aiming;

            if (can && !WheelOpen && w.IsGun) HandleFire(w);
            else fireWasHeld = BBInput.FireHeld;

            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 6f);
        }

        // =============== Roue ===============

        void OpenWheel()
        {
            WheelOpen = true;
            wheelItems.Clear();
            foreach (var w in Weapons.All)
                if (Inventory.Owned.Contains(w.id)) wheelItems.Add(w);
            wheelHover = wheelItems.FindIndex(w => w.id == Inventory.Current);
            wheelMouse = Vector2.zero;
            savedFixedDelta = Time.fixedDeltaTime;
            Time.timeScale = 0.3f;                    // le temps ralentit pendant qu'on choisit
            Time.fixedDeltaTime = savedFixedDelta * 0.3f;
        }

        void CloseWheel()
        {
            WheelOpen = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = savedFixedDelta;
            if (wheelHover >= 0 && wheelHover < wheelItems.Count && wheelItems[wheelHover].id != Inventory.Current)
            {
                Inventory.Current = wheelItems[wheelHover].id;
                SaveGame.MarkDirty();
                if (Inventory.CurrentDef.IsGun)
                {
                    var clip = SoundBank.Rec("arme_recharge");
                    if (clip != null) SoundBank.PlayAt(clip, transform.position + Vector3.up, 0.5f, 1.1f, 0f);
                }
            }
        }

        void OnDisable()
        {
            if (WheelOpen) { WheelOpen = false; Time.timeScale = 1f; Time.fixedDeltaTime = savedFixedDelta; }
            ThirdPersonCamera.Aiming = false;
            ThirdPersonCamera.Scoped = false;
            AimSlow = false;
        }

        /// <summary>Le stick droit (ou la souris) désigne une case de la roue ; elle reste choisie quand on relâche le stick.</summary>
        void UpdateWheel()
        {
            int n = wheelItems.Count;
            if (n == 0) return;
            Vector2 v = BBInput.RightStickRaw;
            if (v.magnitude < 0.5f && Cursor.lockState == CursorLockMode.Locked)
            {
                wheelMouse += BBInput.Look * 0.04f;
                if (wheelMouse.magnitude > 1f) wheelMouse.Normalize();
                if (wheelMouse.magnitude > 0.5f) v = wheelMouse;
            }
            // Touches 1 à 5 du clavier
            int key = BBInput.NumberPressed;
            if (key >= 1 && key <= n) { wheelHover = key - 1; return; }
            if (v.magnitude < 0.5f) return;
            // Angle mesuré depuis le haut, dans le sens des aiguilles d'une montre
            float ang = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
            if (ang < 0f) ang += 360f;
            float slice = 360f / n;
            wheelHover = Mathf.FloorToInt((ang + slice / 2f) / slice) % n;
        }

        // =============== Arme en main ===============

        /// <summary>Le corps a changé : l'arme en main sera reconstruite à l'image suivante.</summary>
        public void RefreshHeld() { held = null; heldId = "~"; }

        void RebuildHeld(string id)
        {
            if (held != null) Destroy(held);
            held = null;
            heldId = id;
            if (id == null || id == "poings" || pc.rightElbow == null) return;
            held = WeaponModels.Build(id, pc.rightElbow);
            held.transform.localPosition = new Vector3(0f, -0.32f, 0.04f);
            // Canon dans le prolongement de l'avant-bras ; la batte un peu inclinée vers l'avant
            held.transform.localRotation = Quaternion.Euler(id == "batte" ? 60f : id == "couteau" ? 75f : 90f, 0f, 0f);
        }

        Vector3 Muzzle
        {
            get
            {
                if (held == null) return transform.position + Vector3.up * 1.4f + transform.forward * 0.6f;
                return held.transform.TransformPoint(new Vector3(0f, 0.045f, WeaponModels.MuzzleZ(heldId)));
            }
        }

        void LateUpdate()
        {
            if (pc.CurrentCar != null || pc.IsClimbing || pc.Busy || PlayerHealth.Down) return;
            var w = Inventory.CurrentDef;
            if (!w.IsGun || pc.IsAttacking) return;

            bool raised = Aiming || Time.time - lastShot < 1.2f;
            if (Aiming && cam != null)
            {
                // Le personnage se tourne vers là où vise la caméra
                Quaternion face = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, face, 20f * Time.deltaTime);
            }
            else if (raised && hipAimDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(hipAimDir), 20f * Time.deltaTime);
            }

            float pitch = Aiming && cam != null ? Mathf.Clamp(cam.Pitch, -60f, 60f) : 0f;
            if (raised)
            {
                // Bras tendu vers la cible (avec le recul), l'autre main en soutien pour les armes à deux mains
                float armX = -90f + pitch - recoil * 14f;
                Pose(pc.rightArm, armX, -6f);
                Pose(pc.rightElbow, -recoil * 10f, 0f);
                if (w.twoHanded)
                {
                    Pose(pc.leftArm, armX + 8f, 38f);
                    Pose(pc.leftElbow, -35f, 0f);
                }
            }
            else
            {
                // Arme basse, canon vers le sol devant soi
                Pose(pc.rightArm, -25f, 0f);
                Pose(pc.rightElbow, -45f, 0f);
                if (w.twoHanded)
                {
                    Pose(pc.leftArm, -45f, 30f);
                    Pose(pc.leftElbow, -60f, 0f);
                }
            }
        }

        static void Pose(Transform t, float pitch, float roll)
        {
            if (t != null) t.localRotation = Quaternion.Euler(pitch, 0f, roll);
        }

        // =============== Tir ===============

        void HandleFire(WeaponDef w)
        {
            bool held_ = BBInput.FireHeld;
            bool pull = w.automatic ? held_ : held_ && !fireWasHeld;
            fireWasHeld = held_;
            if (!pull || Time.time < nextShot) return;
            if (Inventory.AmmoOf(w.id) <= 0)
            {
                nextShot = Time.time + 0.35f;
                var click = SoundBank.Rec("arme_vide");
                if (click != null) SoundBank.PlayAt(click, Muzzle, 0.7f, 1f, 0.3f);
                return;
            }
            nextShot = Time.time + w.fireDelay;
            Inventory.Ammo[w.id] = Inventory.AmmoOf(w.id) - 1;
            SaveGame.MarkDirty();
            Fire(w);
        }

        void Fire(WeaponDef w)
        {
            lastShot = Time.time;
            recoil = 1f;
            Vector3 muzzle = Muzzle;

            // Où vise-t-on ?
            Vector3 aimPoint;
            float spread = w.spread;
            if (Aiming && camera_ != null)
            {
                Ray ray = camera_.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                aimPoint = ray.origin + ray.direction * w.range;
                if (FirstHit(ray.origin, ray.direction, w.range + 5f, out RaycastHit h)) aimPoint = h.point;
            }
            else
            {
                // Tir à la hanche : on vise tout seul le passant le plus proche devant soi
                spread = w.spread * 2f + 1.5f;
                Pedestrian best = null;
                float bestScore = float.MaxValue;
                foreach (var p in Pedestrian.All)
                {
                    Vector3 d = p.transform.position - transform.position;
                    float dist = d.magnitude;
                    if (dist > w.range * 0.6f || dist < 0.3f) continue;
                    Vector3 flat = new Vector3(d.x, 0f, d.z).normalized;
                    float ang = Vector3.Angle(transform.forward, flat);
                    if (ang > 45f) continue;
                    float score = dist + ang * 0.15f;
                    if (score < bestScore) { bestScore = score; best = p; }
                }
                aimPoint = best != null ? best.transform.position + Vector3.up * 1.15f
                                        : muzzle + transform.forward * w.range;
                if (best == null) aimPoint.y = muzzle.y;
            }
            hipAimDir = aimPoint - transform.position; hipAimDir.y = 0f;
            if (hipAimDir.sqrMagnitude > 0.01f) hipAimDir.Normalize();

            Vector3 baseDir = (aimPoint - muzzle).normalized;
            if (w.thrown)
            {
                // Grenade : lancée en cloche vers le point visé (plus fort si c'est loin)
                Vector3 from = transform.position + Vector3.up * 1.7f + transform.forward * 0.4f;
                Vector3 flat = aimPoint - from; float up = flat.y; flat.y = 0f;
                float dist = Mathf.Clamp(flat.magnitude, 4f, w.range);
                Vector3 dirFlat = flat.sqrMagnitude > 0.01f ? flat.normalized : transform.forward;
                float speed = Mathf.Sqrt(dist * 20f) * 0.75f;
                Vector3 vel = dirFlat * speed + Vector3.up * (speed * 0.75f + Mathf.Clamp(up, -3f, 6f) * 0.5f);
                Grenade.Throw(from, vel, transform, w.blast);
                var whoosh = SoundBank.Rec("coup_air");
                if (whoosh != null) SoundBank.PlayAt(whoosh, from, 0.6f, 0.8f, 0.4f);
                return;
            }
            if (w.rocket)
            {
                Rocket.Launch(muzzle + baseDir * 0.2f, baseDir, transform, w.blast);
                MuzzleFlash(muzzle, baseDir);
                var launch = SoundBank.Rec(w.sound);
                if (launch != null) SoundBank.PlayAt(launch, muzzle, 1f, Random.Range(0.95f, 1.05f), 0.25f);
                if (cam != null) cam.Shake(0.35f);
                Pedestrian.Gunshot(muzzle, transform);
                Wanted.OnGunshot(muzzle);
                return;
            }
            for (int k = 0; k < w.pellets; k++)
            {
                Vector3 dir = Quaternion.AngleAxis(Random.Range(0f, spread), Random.onUnitSphere) * baseDir;
                Vector3 end = muzzle + dir * w.range;
                if (FirstHit(muzzle, dir, w.range, out RaycastHit hit))
                {
                    end = hit.point;
                    Impact(hit, dir, w);
                }
                Tracer(muzzle, end);
            }

            MuzzleFlash(muzzle, baseDir);
            var clip = SoundBank.Rec(w.sound);
            if (clip != null) SoundBank.PlayAt(clip, muzzle, 1f, Random.Range(0.95f, 1.05f), 0.25f);
            if (cam != null) cam.Shake(w.pellets > 1 ? 0.22f : w.automatic ? 0.06f : 0.1f);
            if (Time.time - lastAlarm > 0.5f) { lastAlarm = Time.time; Pedestrian.Gunshot(muzzle, transform); Wanted.OnGunshot(muzzle); }
        }

        /// <summary>Premier obstacle sur la trajectoire (on ignore le joueur et les zones invisibles, sauf les passants).</summary>
        bool FirstHit(Vector3 from, Vector3 dir, float range, out RaycastHit result)
        {
            result = default;
            var hits = Physics.RaycastAll(from, dir, range, ~0, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.distance >= best) continue;
                if (h.transform.IsChildOf(transform)) continue;
                if (h.collider.isTrigger && h.collider.GetComponentInParent<Pedestrian>() == null) continue;
                best = h.distance; result = h; found = true;
            }
            return found;
        }

        void Impact(RaycastHit hit, Vector3 dir, WeaponDef w)
        {
            var ped = hit.collider.GetComponentInParent<Pedestrian>();
            if (ped != null)
            {
                ped.TakeShot(w.damage, dir, transform);
                Puff(hit.point, VoxelKit.Hex("#B3122E"), 0.09f);
                return;
            }
            var car = hit.collider.GetComponentInParent<CarController>();
            if (car != null)
            {
                car.TakeDamage(w.damage * 0.25f, transform);
                var rb = car.GetComponent<Rigidbody>();
                if (rb != null) rb.AddForceAtPosition(dir * w.damage * 6f, hit.point, ForceMode.Impulse);
                if (car.ai != null)
                {
                    // Une balle peut atteindre le conducteur
                    if (Random.value < 0.12f) car.ai.Crash(hit.point);
                    else car.ai.Annoy();
                }
                Puff(hit.point, VoxelKit.Hex("#FFE9A8"), 0.06f);
                return;
            }
            Puff(hit.point, VoxelKit.Hex("#C9C2B5"), 0.08f);
        }

        // =============== Effets ===============

        static Material tracerMat;

        public static void Tracer(Vector3 a, Vector3 b)
        {
            var go = new GameObject("Trace");
            var lr = go.AddComponent<LineRenderer>();
            if (tracerMat == null) tracerMat = VoxelKit.Glow(VoxelKit.Hex("#FFE7A0"), 3f);
            lr.sharedMaterial = tracerMat;
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.startWidth = 0.025f; lr.endWidth = 0.012f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(go, 0.05f);
        }

        public static void MuzzleFlash(Vector3 at, Vector3 dir)
        {
            var go = VoxelKit.Cube("Flamme", null, at + dir * 0.08f, Vector3.one * Random.Range(0.1f, 0.16f),
                                   VoxelKit.Glow(VoxelKit.Hex("#FFC94A"), 6f), false);
            go.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, Random.Range(0f, 90f));
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = VoxelKit.Hex("#FFC870");
            l.range = 6f;
            l.intensity = 4f;
            Destroy(go, 0.05f);
        }

        static void Puff(Vector3 at, Color c, float size)
        {
            for (int k = 0; k < 4; k++)
            {
                var go = VoxelKit.Cube("Eclat", null, at + Random.insideUnitSphere * 0.05f, Vector3.one * size, c, false);
                var rb = go.AddComponent<Rigidbody>();
                rb.useGravity = true;
                rb.linearVelocity = Random.insideUnitSphere * 2f + Vector3.up * 1.5f;
                rb.detectCollisions = false;
                Destroy(go, 0.5f);
            }
        }

        // =============== Affichage ===============

        GUIStyle wheelLabel, wheelSmall;
        static Texture2D scopeTex;

        void DrawScope()
        {
            if (scopeTex == null)
            {
                // Disque transparent au centre, noir autour (bord doux)
                const int S = 256;
                scopeTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = new Vector2(x - S / 2f + 0.5f, y - S / 2f + 0.5f).magnitude / (S / 2f);
                    scopeTex.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.Clamp01((d - 0.94f) / 0.04f)));
                }
                scopeTex.Apply();
            }
            float size = Screen.height * 0.95f;
            float cx = Screen.width / 2f, cy = Screen.height / 2f;
            var r = new Rect(cx - size / 2f, cy - size / 2f, size, size);
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, r.x + 1, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - 1, 0, Screen.width - r.xMax + 1, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, r.y + 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, r.yMax - 1, Screen.width, Screen.height - r.yMax + 1), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(r, scopeTex);
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(r.x, cy - 1, size, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1, r.y, 2, size), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.2f, 0.2f, 0.9f);
            GUI.DrawTexture(new Rect(cx - 2, cy - 2, 4, 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            var w = Inventory.CurrentDef;

            // Lunette du fusil de précision : cercle noir autour, croix fine
            if (Aiming && w.scoped)
            {
                DrawScope();
            }
            // Réticule en visée
            else if (Aiming)
            {
                float cx = Screen.width / 2f, cy = Screen.height / 2f;
                GUI.color = new Color(1f, 1f, 1f, 0.9f);
                GUI.DrawTexture(new Rect(cx - 1, cy - 9, 2, 6), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1, cy + 3, 2, 6), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 9, cy - 1, 6, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + 3, cy - 1, 6, 2), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            if (wheelLabel == null)
            {
                wheelLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = true };
                wheelSmall = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            }

            // Arme et munitions, sous l'argent
            if (pc.CurrentCar == null)
            {
                var st = new GUIStyle(wheelLabel) { alignment = TextAnchor.MiddleRight, fontSize = 18 };
                st.normal.textColor = Color.white;
                string txt = w.name + (w.IsGun ? "   " + Inventory.AmmoOf(w.id) : "");
                if (w.IsGun && Inventory.AmmoOf(w.id) == 0) st.normal.textColor = new Color(1f, 0.45f, 0.45f);
                GUI.Label(new Rect(Screen.width - 416, 78, 400, 28), txt, st);
            }

            if (!WheelOpen) return;
            int n = wheelItems.Count;
            Vector2 c = new Vector2(Screen.width / 2f, Screen.height / 2f);
            float radius = Mathf.Min(Screen.height * 0.36f, Mathf.Max(150f, 70f + n * 22f));
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(c.x - radius - 90, c.y - radius - 60, (radius + 90) * 2, (radius + 60) * 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
            for (int k = 0; k < n; k++)
            {
                float ang = k * 360f / n * Mathf.Deg2Rad;
                Vector2 p = c + new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang)) * radius;
                var r = new Rect(p.x - 80, p.y - 38, 160, 76);
                bool hover = k == wheelHover;
                GUI.color = hover ? new Color(1f, 0.85f, 0.25f, 0.95f) : new Color(0.12f, 0.13f, 0.17f, 0.9f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                var wd = wheelItems[k];
                wheelLabel.normal.textColor = hover ? Color.black : Color.white;
                wheelSmall.normal.textColor = hover ? new Color(0.15f, 0.15f, 0.15f) : new Color(0.75f, 0.78f, 0.85f);
                GUI.Label(new Rect(r.x + 4, r.y + 4, r.width - 8, 44), wd.name, wheelLabel);
                GUI.Label(new Rect(r.x, r.y + 48, r.width, 22),
                          wd.IsGun ? Inventory.AmmoOf(wd.id) + " " + wd.ammoName : wd.id == "poings" ? "à mains nues" : "corps à corps", wheelSmall);
            }
            var hint = new GUIStyle(wheelSmall) { fontSize = 15 };
            hint.normal.textColor = Color.white;
            GUI.Label(new Rect(c.x - 200, c.y - 20, 400, 40), "Stick droit : choisir\nRelâche LB pour prendre l'arme", hint);
        }
    }
}
