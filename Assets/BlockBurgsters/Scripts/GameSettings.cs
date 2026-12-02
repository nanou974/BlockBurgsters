using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace BlockBurgsters
{
    /// <summary>
    /// Les réglages du joueur (enregistrés sur ce PC) : sensibilité de la caméra et de la visée (souris et manette,
    /// séparément), inversion des axes, zone morte, vidéo (qualité, résolution, plein écran, synchro, limite d'images,
    /// champ de vision, échelle de rendu) et touches du clavier et de la manette.
    /// </summary>
    public static class GameSettings
    {
        // ---------------- Visée et caméra ----------------
        public static float MouseLook = 1f, MouseAim = 0.6f, MouseScope = 0.35f;   // multiplicateurs
        public static float PadLook = 1f, PadAim = 0.6f, PadScope = 0.25f;
        public static bool InvertMouseY, InvertPadY;
        public static float PadDeadzone = 0.15f;

        // ---------------- Vidéo ----------------
        public static int Quality = -1;          // -1 : celle du projet
        public static int ResolutionIndex = -1;  // -1 : celle de l'écran
        public static bool Fullscreen = true;
        public static bool VSync = true;
        public static int FpsLimit = 0;          // 0 : sans limite
        public static float Fov = 60f;
        public static float RenderScale = 1f;

        public static readonly int[] FpsChoices = { 0, 30, 60, 120, 144 };

        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            MouseLook = PlayerPrefs.GetFloat("bb.mouseLook", MouseLook);
            MouseAim = PlayerPrefs.GetFloat("bb.mouseAim", MouseAim);
            MouseScope = PlayerPrefs.GetFloat("bb.mouseScope", MouseScope);
            PadLook = PlayerPrefs.GetFloat("bb.padLook", PadLook);
            PadAim = PlayerPrefs.GetFloat("bb.padAim", PadAim);
            PadScope = PlayerPrefs.GetFloat("bb.padScope", PadScope);
            InvertMouseY = PlayerPrefs.GetInt("bb.invMouseY", 0) == 1;
            InvertPadY = PlayerPrefs.GetInt("bb.invPadY", 0) == 1;
            PadDeadzone = PlayerPrefs.GetFloat("bb.deadzone", PadDeadzone);
            Quality = PlayerPrefs.GetInt("bb.quality", -1);
            ResolutionIndex = PlayerPrefs.GetInt("bb.res", -1);
            Fullscreen = PlayerPrefs.GetInt("bb.fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            VSync = PlayerPrefs.GetInt("bb.vsync", 1) == 1;
            FpsLimit = PlayerPrefs.GetInt("bb.fps", 0);
            Fov = PlayerPrefs.GetFloat("bb.fov", Fov);
            RenderScale = PlayerPrefs.GetFloat("bb.renderScale", RenderScale);
            Bindings.Load();
            ApplyVideo();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("bb.mouseLook", MouseLook);
            PlayerPrefs.SetFloat("bb.mouseAim", MouseAim);
            PlayerPrefs.SetFloat("bb.mouseScope", MouseScope);
            PlayerPrefs.SetFloat("bb.padLook", PadLook);
            PlayerPrefs.SetFloat("bb.padAim", PadAim);
            PlayerPrefs.SetFloat("bb.padScope", PadScope);
            PlayerPrefs.SetInt("bb.invMouseY", InvertMouseY ? 1 : 0);
            PlayerPrefs.SetInt("bb.invPadY", InvertPadY ? 1 : 0);
            PlayerPrefs.SetFloat("bb.deadzone", PadDeadzone);
            PlayerPrefs.SetInt("bb.quality", Quality);
            PlayerPrefs.SetInt("bb.res", ResolutionIndex);
            PlayerPrefs.SetInt("bb.fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("bb.vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("bb.fps", FpsLimit);
            PlayerPrefs.SetFloat("bb.fov", Fov);
            PlayerPrefs.SetFloat("bb.renderScale", RenderScale);
            Bindings.Save();
            PlayerPrefs.Save();
        }

        public static void ResetAim()
        {
            MouseLook = 1f; MouseAim = 0.6f; MouseScope = 0.35f;
            PadLook = 1f; PadAim = 0.6f; PadScope = 0.25f;
            InvertMouseY = InvertPadY = false; PadDeadzone = 0.15f;
        }

        public static string[] QualityNames => QualitySettings.names;

        public static List<Resolution> Resolutions()
        {
            var list = new List<Resolution>();
            foreach (var r in Screen.resolutions)
            {
                bool dup = false;
                foreach (var o in list) if (o.width == r.width && o.height == r.height) { dup = true; break; }
                if (!dup) list.Add(r);
            }
            return list;
        }

        public static void ApplyVideo()
        {
            if (Quality >= 0 && Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != Quality)
                QualitySettings.SetQualityLevel(Quality, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FpsLimit > 0 ? FpsLimit : -1;
            var res = Resolutions();
            if (!Application.isEditor)
            {
                if (ResolutionIndex >= 0 && ResolutionIndex < res.Count)
                    Screen.SetResolution(res[ResolutionIndex].width, res[ResolutionIndex].height, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
                else Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            }
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.renderScale = Mathf.Clamp(RenderScale, 0.5f, 1.5f);
        }
    }

    /// <summary>Les actions dont on peut changer la touche (clavier) et le bouton (manette).</summary>
    public enum Act { Jump, Run, Interact, Punch, Kick, Brake, Wheel, Dive, Phone, Map, Horn, Reset, Help, Aim, Fire }

    public static class Bindings
    {
        public static readonly Act[] All = (Act[])System.Enum.GetValues(typeof(Act));

        public static string Label(Act a) => a switch
        {
            Act.Jump => "Sauter",
            Act.Run => "Courir",
            Act.Interact => "Monter / descendre, utiliser",
            Act.Punch => "Coup de poing",
            Act.Kick => "Coup de pied",
            Act.Brake => "Frein à main",
            Act.Wheel => "Roue des armes",
            Act.Dive => "S'accroupir / descendre (vol)",
            Act.Phone => "Téléphone",
            Act.Map => "Carte",
            Act.Horn => "Klaxon",
            Act.Reset => "Remettre la voiture sur ses roues",
            Act.Help => "Aide",
            Act.Aim => "Viser",
            Act.Fire => "Tirer",
            _ => a.ToString(),
        };

        // Clavier : un nom de touche du nouveau système d'entrées (« space », « e »…), ou « <souris>gauche/droit »
        static readonly Dictionary<Act, string> DefKey = new Dictionary<Act, string>
        {
            [Act.Jump] = "space", [Act.Run] = "leftShift", [Act.Interact] = "e", [Act.Punch] = "mouse:leftButton",
            [Act.Kick] = "mouse:rightButton", [Act.Brake] = "space", [Act.Wheel] = "tab", [Act.Dive] = "leftCtrl",
            [Act.Phone] = "p", [Act.Map] = "m", [Act.Horn] = "k", [Act.Reset] = "r", [Act.Help] = "h",
            [Act.Aim] = "mouse:rightButton", [Act.Fire] = "mouse:leftButton",
        };
        // Manette : le nom du bouton (chemin du nouveau système d'entrées)
        static readonly Dictionary<Act, string> DefPad = new Dictionary<Act, string>
        {
            [Act.Jump] = "buttonSouth", [Act.Run] = "leftStickPress", [Act.Interact] = "buttonNorth", [Act.Punch] = "buttonWest",
            [Act.Kick] = "rightTrigger", [Act.Brake] = "buttonSouth", [Act.Wheel] = "leftShoulder", [Act.Dive] = "rightShoulder",
            [Act.Phone] = "dpad/right", [Act.Map] = "select", [Act.Horn] = "rightStickPress", [Act.Reset] = "buttonWest",
            [Act.Help] = "dpad/left", [Act.Aim] = "leftTrigger", [Act.Fire] = "rightTrigger",
        };

        public static readonly Dictionary<Act, string> Key = new Dictionary<Act, string>(DefKey);
        public static readonly Dictionary<Act, string> Pad = new Dictionary<Act, string>(DefPad);

        public static void Load()
        {
            foreach (var a in All)
            {
                Key[a] = PlayerPrefs.GetString("bb.key." + a, DefKey[a]);
                Pad[a] = PlayerPrefs.GetString("bb.pad." + a, DefPad[a]);
            }
        }

        public static void Save()
        {
            foreach (var a in All) { PlayerPrefs.SetString("bb.key." + a, Key[a]); PlayerPrefs.SetString("bb.pad." + a, Pad[a]); }
        }

        public static void ResetAll()
        {
            foreach (var a in All) { Key[a] = DefKey[a]; Pad[a] = DefPad[a]; }
        }

        public static string KeyName(Act a)
        {
            string k = Key[a];
            if (k == "mouse:leftButton") return "Clic gauche";
            if (k == "mouse:rightButton") return "Clic droit";
            if (k == "mouse:middleButton") return "Clic molette";
            return k switch
            {
                "space" => "Espace", "leftShift" => "Maj gauche", "rightShift" => "Maj droite", "leftCtrl" => "Ctrl gauche",
                "rightCtrl" => "Ctrl droit", "tab" => "Tab", "enter" => "Entrée", "leftAlt" => "Alt", "backspace" => "Retour",
                _ => k.ToUpperInvariant(),
            };
        }

        public static string PadName(Act a) => Pad[a] switch
        {
            "buttonSouth" => "A (croix)", "buttonEast" => "B (rond)", "buttonWest" => "X (carré)", "buttonNorth" => "Y (triangle)",
            "leftShoulder" => "LB / L1", "rightShoulder" => "RB / R1", "leftTrigger" => "LT / L2", "rightTrigger" => "RT / R2",
            "leftStickPress" => "Clic stick gauche", "rightStickPress" => "Clic stick droit", "select" => "Back / Share",
            "start" => "Start / Options", "dpad/up" => "Croix haut", "dpad/down" => "Croix bas", "dpad/left" => "Croix gauche",
            "dpad/right" => "Croix droite", _ => Pad[a],
        };

#if ENABLE_INPUT_SYSTEM
        static ButtonControl KeyCtl(Act a)
        {
            string k = Key[a];
            if (k.StartsWith("mouse:"))
            {
                var m = Mouse.current;
                if (m == null || Cursor.lockState != CursorLockMode.Locked) return null;
                return m.TryGetChildControl<ButtonControl>(k.Substring(6));
            }
            var kb = Keyboard.current;
            return kb != null ? kb.TryGetChildControl<ButtonControl>(k) : null;
        }

        static ButtonControl PadCtl(Act a)
        {
            var gp = Gamepad.current;
            return gp != null ? gp.TryGetChildControl<ButtonControl>(Pad[a]) : null;
        }

        public static bool Held(Act a)
        {
            var k = KeyCtl(a); var p = PadCtl(a);
            return (k != null && k.isPressed) || (p != null && p.isPressed);
        }

        public static bool Down(Act a)
        {
            var k = KeyCtl(a); var p = PadCtl(a);
            return (k != null && k.wasPressedThisFrame) || (p != null && p.wasPressedThisFrame);
        }

        public static bool KeyHeld(Act a) { var k = KeyCtl(a); return k != null && k.isPressed; }
        public static bool PadHeld(Act a) { var p = PadCtl(a); return p != null && p.isPressed; }
        public static bool PadDown(Act a) { var p = PadCtl(a); return p != null && p.wasPressedThisFrame; }

        /// <summary>Attente d'une nouvelle touche : renvoie vrai quand une touche (ou un bouton) a été appuyée.</summary>
        public static bool Capture(Act a, bool pad, out bool cancelled)
        {
            cancelled = false;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { cancelled = true; return true; }
            if (!pad)
            {
                var m = Mouse.current;
                if (m != null)
                {
                    if (m.middleButton.wasPressedThisFrame) { Key[a] = "mouse:middleButton"; return true; }
                    if (m.rightButton.wasPressedThisFrame) { Key[a] = "mouse:rightButton"; return true; }
                }
                if (kb == null) return false;
                foreach (var k in kb.allKeys)
                    if (k != null && k.wasPressedThisFrame && k.keyCode != UnityEngine.InputSystem.Key.Escape)
                    {
                        Key[a] = k.name;
                        return true;
                    }
                return false;
            }
            var gp = Gamepad.current;
            if (gp == null) return false;
            if (gp.startButton.wasPressedThisFrame) { cancelled = true; return true; }
            string[] names = { "buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "leftShoulder", "rightShoulder", "leftTrigger",
                               "rightTrigger", "leftStickPress", "rightStickPress", "select", "dpad/up", "dpad/down", "dpad/left", "dpad/right" };
            foreach (var n in names)
            {
                var c = gp.TryGetChildControl<ButtonControl>(n);
                if (c != null && c.wasPressedThisFrame) { Pad[a] = n; return true; }
            }
            return false;
        }
#else
        public static bool Held(Act a) => false;
        public static bool Down(Act a) => false;
        public static bool KeyHeld(Act a) => false;
        public static bool PadHeld(Act a) => false;
        public static bool PadDown(Act a) => false;
        public static bool Capture(Act a, bool pad, out bool cancelled) { cancelled = true; return true; }
#endif
    }
}
