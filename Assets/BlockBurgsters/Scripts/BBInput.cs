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
        /// <summary>Déplacement : x = gauche/droite, y = avant/arrière (de -1 à 1).</summary>
        public static Vector2 Move
        {
            get
            {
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
                    if (stick.magnitude > 0.15f) { x += stick.x; y += stick.y; } // petite zone morte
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
                if (v.magnitude < 0.15f) return Vector2.zero;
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
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return (k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed)) || (gp != null && (gp.leftStickButton.isPressed || gp.buttonEast.isPressed));
#else
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            }
        }

        public static bool JumpPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return (k != null && k.spaceKey.wasPressedThisFrame) || (gp != null && (gp.buttonSouth.wasPressedThisFrame));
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
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return (k != null && k.spaceKey.isPressed) || (gp != null && (gp.buttonSouth.isPressed || gp.rightShoulder.isPressed));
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
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return (k != null && (k.eKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame)) || (gp != null && (gp.buttonNorth.wasPressedThisFrame));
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
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                var gp = Gamepad.current;
                return (gp != null && gp.buttonWest.wasPressedThisFrame)
                    || (m != null && Cursor.lockState == CursorLockMode.Locked && m.leftButton.wasPressedThisFrame);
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
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                var gp = Gamepad.current;
                return (gp != null && gp.rightTrigger.wasPressedThisFrame)
                    || (m != null && Cursor.lockState == CursorLockMode.Locked && m.rightButton.wasPressedThisFrame);
#else
                return Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButtonDown(1);
#endif
            }
        }

        /// <summary>Klaxon : touche K, ou clic du stick droit.</summary>
        public static bool Horn
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && k.kKey.isPressed) || (g != null && g.rightStickButton.isPressed);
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
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return (k != null && k.rKey.wasPressedThisFrame) || (gp != null && (gp.buttonWest.wasPressedThisFrame));
#else
                return Input.GetKeyDown(KeyCode.R);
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

        public static bool HelpPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var gp = Gamepad.current;
                return (k != null && k.hKey.wasPressedThisFrame) || (gp != null && (gp.selectButton.wasPressedThisFrame));
#else
                return Input.GetKeyDown(KeyCode.H);
#endif
            }
        }
    }
}
