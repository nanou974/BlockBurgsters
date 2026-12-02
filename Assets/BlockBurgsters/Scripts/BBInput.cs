using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BlockBurgsters
{
    /// <summary>
    /// Petite couche qui lit le clavier et la souris, que le projet utilise
    /// l'ancien ou le nouveau système d'entrées d'Unity.
    /// Les touches marchent en AZERTY (ZQSD) comme en QWERTY (WASD).
    /// </summary>
    public static class BBInput
    {
        /// <summary>Téléphone ouvert (ou tout juste refermé) : les commandes de jeu sont coupées.</summary>
        public static bool Blocked => Phone.BlocksInput || GameMenu.BlocksInput;

        /// <summary>Téléphone : touche P, ou croix droite de la manette.</summary>
        public static bool PhonePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return Bindings.Down(Act.Phone);
#else
                return Input.GetKeyDown(KeyCode.P);
#endif
            }
        }

        /// <summary>Déplacement : x = gauche/droite, y = avant/arrière (de -1 à 1).</summary>
        public static Vector2 Move
        {
            get
            {
                if (Blocked) return default;
                float x = 0f, y = 0f;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null)
                {
                    // Le nouveau système lit la position physique des touches :
                    // "wKey" est la touche Z sur un clavier AZERTY.
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
                }
                var g = Gamepad.current;
                if (g != null)
                {
                    Vector2 stick = g.leftStick.ReadValue();
                    if (stick.magnitude > GameSettings.PadDeadzone) { x += stick.x; y += stick.y; } // petite zone morte (réglable)
                }
                x = Mathf.Clamp(x, -1f, 1f); y = Mathf.Clamp(y, -1f, 1f);
#else
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
#endif
                return new Vector2(x, y);
            }
        }

        /// <summary>Joystick droit de la manette, déjà converti pour cette image.</summary>
        public static Vector2 StickLook
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var g = Gamepad.current;
                if (g == null) return Vector2.zero;
                Vector2 v = g.rightStick.ReadValue();
                if (v.magnitude < GameSettings.PadDeadzone) return Vector2.zero;
                return v * 55f * Time.deltaTime;
#else
                return Vector2.zero;
#endif
            }
        }

        /// <summary>Accélérateur en voiture : clavier/joystick (haut/bas) + gâchettes RT/LT.</summary>
        public static float Drive
        {
            get
            {
                if (Blocked) return default;
                float y = Move.y;
#if ENABLE_INPUT_SYSTEM
                var g = Gamepad.current;
                if (g != null) y += g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue();
#endif
                return Mathf.Clamp(y, -1f, 1f);
            }
        }

        /// <summary>
        /// Accélérateur ET frein enfoncés en même temps (burn) : RT + LT à la manette,
        /// ou avancer + reculer au clavier.
        /// </summary>
        public static bool Burnout
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null && (k.wKey.isPressed || k.upArrowKey.isPressed) && (k.sKey.isPressed || k.downArrowKey.isPressed))
                    return true;
                var g = Gamepad.current;
                return g != null && g.rightTrigger.ReadValue() > 0.4f && g.leftTrigger.ReadValue() > 0.4f;
#else
                return (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow))
                    && (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow));
#endif
            }
        }

        /// <summary>Mouvement de la souris depuis la dernière image.</summary>
        public static Vector2 Look
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                return m != null ? m.delta.ReadValue() * 0.1f : Vector2.zero;
#else
                return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
            }
        }

        public static float Scroll
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                var gp = Gamepad.current;
                float pad = gp == null ? 0f : (gp.dpad.up.isPressed ? 1f : 0f) - (gp.dpad.down.isPressed ? 1f : 0f);
                return (m != null ? m.scroll.ReadValue().y / 120f : 0f) + pad * 8f * Time.deltaTime;
#else
                return Input.mouseScrollDelta.y;
#endif
            }
        }

        public static bool Run
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return Bindings.Held(Act.Run) || (gp != null && gp.buttonEast.isPressed);
#else
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            }
        }

        public static bool JumpPressed
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return Bindings.Down(Act.Jump);
#else
                return Input.GetKeyDown(KeyCode.Space);
#endif
            }
        }

        /// <summary>Espace maintenu (frein à main en voiture).</summary>
        public static bool Brake
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return Bindings.Held(Act.Brake) || (gp != null && gp.rightShoulder.isPressed);
#else
                return Input.GetKey(KeyCode.Space);
#endif
            }
        }

        /// <summary>Touche E (ou F) : monter dans une voiture ou en descendre.</summary>
        public static bool InteractPressed
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return Bindings.Down(Act.Interact) || (k != null && k.fKey.wasPressedThisFrame && Bindings.Key[Act.Interact] == "e");
#else
                return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F);
#endif
            }
        }

        /// <summary>Coup de poing : X à la manette, clic gauche à la souris (quand elle est capturée).</summary>
        public static bool PunchPressed
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                var gp = Gamepad.current;
                return Bindings.Down(Act.Punch);
#else
                return Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButtonDown(0);
#endif
            }
        }

        /// <summary>Coup de pied : RT à la manette (à pied), clic droit à la souris.</summary>
        public static bool KickPressed
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                var gp = Gamepad.current;
                return Bindings.Down(Act.Kick);
#else
                return Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButtonDown(1);
#endif
            }
        }

        /// <summary>Roue des armes : LB maintenu (clavier : Tab).</summary>
        public static bool WheelHeld
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                return Bindings.Held(Act.Wheel);
#else
                return Input.GetKey(KeyCode.Tab);
#endif
            }
        }

        /// <summary>
        /// Monter / descendre (hélicoptère) ou gaz (avion) : RT - LT à la manette, Espace / Ctrl (ou C) au clavier.
        /// </summary>
        /// <summary>Plonger sous l'eau : RB (manette), Ctrl ou C (clavier).</summary>
        public static bool DiveHeld
        {
            get
            {
                if (Blocked) return false;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                return Bindings.Held(Act.Dive) || (k != null && k.cKey.isPressed);
#else
                return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
#endif
            }
        }

        public static float Lift
        {
            get
            {
                if (Blocked) return default;
                float v = 0f;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                if (k != null)
                {
                    if (k.spaceKey.isPressed) v += 1f;
                    if (k.leftCtrlKey.isPressed || k.cKey.isPressed) v -= 1f;
                }
                if (gp != null) v += gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
#else
                if (Input.GetKey(KeyCode.Space)) v += 1f;
                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C)) v -= 1f;
#endif
                return Mathf.Clamp(v, -1f, 1f);
            }
        }

        // ---------------- Avion (façon GTA V) ----------------

        /// <summary>Avion, roulis et tangage : stick gauche, ou Q/D (A/D en QWERTY) et Z/S (W/S). y > 0 = piquer.</summary>
        public static Vector2 PlaneStick
        {
            get
            {
                if (Blocked) return default;
                float x = 0f, y = 0f;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var g = Gamepad.current;
                if (k != null)
                {
                    if (k.wKey.isPressed) y += 1f;
                    if (k.sKey.isPressed) y -= 1f;
                    if (k.dKey.isPressed) x += 1f;
                    if (k.aKey.isPressed) x -= 1f;
                }
                if (g != null) { Vector2 st = g.leftStick.ReadValue(); if (st.magnitude > 0.12f) { x += st.x; y += st.y; } }
#else
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z)) y += 1f;
                if (Input.GetKey(KeyCode.S)) y -= 1f;
                if (Input.GetKey(KeyCode.D)) x += 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q)) x -= 1f;
#endif
                return new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
            }
        }

        /// <summary>Gouverne de direction : LB / RB, ou flèches gauche / droite.</summary>
        public static float Rudder
        {
            get
            {
                if (Blocked) return default;
                float v = 0f;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var g = Gamepad.current;
                if (k != null) { if (k.rightArrowKey.isPressed) v += 1f; if (k.leftArrowKey.isPressed) v -= 1f; }
                if (g != null) { if (g.rightShoulder.isPressed) v += 1f; if (g.leftShoulder.isPressed) v -= 1f; }
#else
                if (Input.GetKey(KeyCode.RightArrow)) v += 1f;
                if (Input.GetKey(KeyCode.LeftArrow)) v -= 1f;
#endif
                return Mathf.Clamp(v, -1f, 1f);
            }
        }

        /// <summary>Gaz (0..1) : RT, ou Espace / flèche haut.</summary>
        public static float PlaneThrottle
        {
            get
            {
                if (Blocked) return default;
                float v = 0f;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var g = Gamepad.current;
                if (k != null && (k.spaceKey.isPressed || k.upArrowKey.isPressed)) v = 1f;
                if (g != null) v = Mathf.Max(v, g.rightTrigger.ReadValue());
#else
                if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow)) v = 1f;
#endif
                return v;
            }
        }

        /// <summary>Freins / réduire les gaz (0..1) : LT, ou Ctrl / flèche bas.</summary>
        public static float PlaneBrake
        {
            get
            {
                if (Blocked) return default;
                float v = 0f;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var g = Gamepad.current;
                if (k != null && (k.leftCtrlKey.isPressed || k.cKey.isPressed || k.downArrowKey.isPressed)) v = 1f;
                if (g != null) v = Mathf.Max(v, g.leftTrigger.ReadValue());
#else
                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.DownArrow)) v = 1f;
#endif
                return v;
            }
        }

        /// <summary>F9 : effacer la sauvegarde.</summary>
        public static bool ErasePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.f9Key.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F9);
#endif
            }
        }

        /// <summary>Touche 1 à 9 appuyée à cette image (0 : aucune).</summary>
        public static int NumberPressed
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k == null) return 0;
                var keys = new[] { k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key, k.digit5Key, k.digit6Key, k.digit7Key, k.digit8Key, k.digit9Key };
                for (int i = 0; i < keys.Length; i++) if (keys[i].wasPressedThisFrame) return i + 1;
                return 0;
#else
                for (int i = 1; i <= 9; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i)) return i;
                return 0;
#endif
            }
        }

        /// <summary>Joystick droit brut (-1..1), pour choisir dans la roue.</summary>
        public static Vector2 RightStickRaw
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var gp = Gamepad.current;
                return gp != null ? gp.rightStick.ReadValue() : Vector2.zero;
#else
                return Vector2.zero;
#endif
            }
        }

        /// <summary>Viser : LT maintenu (souris : clic droit maintenu).</summary>
        public static bool AimHeld
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current; var gp = Gamepad.current;
                return Bindings.Held(Act.Aim) || (gp != null && Bindings.Pad[Act.Aim] == "leftTrigger" && gp.leftTrigger.ReadValue() > 0.3f);
#else
                return Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButton(1);
#endif
            }
        }

        /// <summary>Tirer : RT maintenu (souris : clic gauche maintenu).</summary>
        public static bool FireHeld
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current; var gp = Gamepad.current;
                return Bindings.Held(Act.Fire) || (gp != null && Bindings.Pad[Act.Fire] == "rightTrigger" && gp.rightTrigger.ReadValue() > 0.3f);
#else
                return Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButton(0);
#endif
            }
        }

        // ---------- Menus (armurerie, garage) ----------
#if ENABLE_INPUT_SYSTEM
        static float menuStickY;
#endif
        /// <summary>-1 : monter dans la liste, +1 : descendre, 0 : rien (croix, stick gauche, flèches, Z/S).</summary>
        public static int MenuMove
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                int v = 0;
                if (k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)) v = -1;
                if (k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame)) v = 1;
                if (gp != null)
                {
                    if (gp.dpad.up.wasPressedThisFrame) v = -1;
                    if (gp.dpad.down.wasPressedThisFrame) v = 1;
                    float y = gp.leftStick.ReadValue().y;
                    if (y > 0.6f && menuStickY <= 0.6f) v = -1;
                    if (y < -0.6f && menuStickY >= -0.6f) v = 1;
                    menuStickY = y;
                }
                return v;
#else
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) return -1;
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return 1;
                return 0;
#endif
            }
        }

#if ENABLE_INPUT_SYSTEM
        static float menuStickX;
#endif
        /// <summary>-1 : gauche (diminuer), +1 : droite (augmenter) — flèches, croix, stick gauche.</summary>
        public static int MenuSide
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                int v = 0;
                if (k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) v = -1;
                if (k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) v = 1;
                if (gp != null)
                {
                    if (gp.dpad.left.wasPressedThisFrame) v = -1;
                    if (gp.dpad.right.wasPressedThisFrame) v = 1;
                    float x = gp.leftStick.ReadValue().x;
                    if (x > 0.6f && menuStickX <= 0.6f) v = 1;
                    if (x < -0.6f && menuStickX >= -0.6f) v = -1;
                    menuStickX = x;
                }
                return v;
#else
                if (Input.GetKeyDown(KeyCode.LeftArrow)) return -1;
                if (Input.GetKeyDown(KeyCode.RightArrow)) return 1;
                return 0;
#endif
            }
        }

        /// <summary>Onglet précédent / suivant : LB / RB, ou Page préc. / Page suiv.</summary>
        public static int MenuTab
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                if ((k != null && k.pageUpKey.wasPressedThisFrame) || (gp != null && gp.leftShoulder.wasPressedThisFrame)) return -1;
                if ((k != null && k.pageDownKey.wasPressedThisFrame) || (gp != null && gp.rightShoulder.wasPressedThisFrame)) return 1;
#endif
                return 0;
            }
        }

        /// <summary>Le stick gauche de la manette (pour déplacer le curseur sur la carte).</summary>
        public static Vector2 MenuStick
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var gp = Gamepad.current;
                if (gp == null) return Vector2.zero;
                Vector2 v = gp.leftStick.ReadValue();
                return v.magnitude < 0.2f ? Vector2.zero : v;
#else
                return Vector2.zero;
#endif
            }
        }

        /// <summary>Le bouton X de la manette (ou Suppr) : effacer l'itinéraire.</summary>
        public static bool MenuClear
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                return (k != null && (k.deleteKey.wasPressedThisFrame)) || (gp != null && gp.buttonWest.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Delete);
#endif
            }
        }

        /// <summary>Valider : A / Entrée / Espace.</summary>
        public static bool MenuConfirm
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                return (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
                    || (gp != null && gp.buttonSouth.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif
            }
        }

        /// <summary>Quitter : B / Échap / Retour arrière / E.</summary>
        public static bool MenuBack
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                return (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame))
                    || (gp != null && (gp.buttonEast.wasPressedThisFrame || gp.buttonNorth.wasPressedThisFrame));
#else
                return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
#endif
            }
        }

        /// <summary>Klaxon : touche K, ou clic du stick droit.</summary>
        public static bool Horn
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return Bindings.Held(Act.Horn);
#else
                return Input.GetKey(KeyCode.K);
#endif
            }
        }

        /// <summary>Touche R : remettre la voiture sur ses roues.</summary>
        public static bool ResetPressed
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return Bindings.Down(Act.Reset);
#else
                return Input.GetKeyDown(KeyCode.R);
#endif
            }
        }

        /// <summary>Ouvrir / fermer le menu : Échap, ou Start / Options à la manette.</summary>
        public static bool MenuPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current; var gp = Gamepad.current;
                return (k != null && k.escapeKey.wasPressedThisFrame) || (gp != null && gp.startButton.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        public static bool EscapePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        public static bool ClickPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                return m != null && m.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        /// <summary>F6 : avancer l'heure de 3 heures.</summary>
        public static bool TimeSkipPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.f6Key.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F6);
#endif
            }
        }

        /// <summary>F7 : changer la météo.</summary>
        public static bool WeatherPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.f7Key.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F7);
#endif
            }
        }

        /// <summary>Carte de la ville : M, ou bouton Start / Options de la manette.</summary>
        public static bool MapPressed
        {
            get
            {
                if (Blocked) return default;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return Bindings.Down(Act.Map);
#else
                return Input.GetKeyDown(KeyCode.M);
#endif
            }
        }

        public static bool HelpPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return Bindings.Down(Act.Help);
#else
                return Input.GetKeyDown(KeyCode.H);
#endif
            }
        }
    }
}
