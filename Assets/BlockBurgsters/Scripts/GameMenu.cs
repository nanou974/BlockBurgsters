using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Le menu du jeu (Échap, ou Start à la manette) : le jeu se met en pause.
    /// - Carte : toute l'île ; on choisit une destination (boutique, ville, quartier, mission, ou n'importe quel point)
    ///   et le GPS trace l'itinéraire par les routes (minicarte et grande carte).
    /// - Visée et caméra : sensibilités séparées pour la souris et la manette (caméra, visée, lunette), inversion, zone morte, champ de vision.
    /// - Vidéo : qualité, résolution, plein écran, synchro verticale, limite d'images, échelle de rendu.
    /// - Touches : chaque action, au clavier et à la manette, se change en appuyant sur la nouvelle touche.
    /// Tout est enregistré sur ce PC.
    /// </summary>
    public class GameMenu : MonoBehaviour
    {
        public static GameMenu I { get; private set; }
        public static bool IsOpen => I != null && I.open;
        public static bool BlocksInput => I != null && (I.open || Time.frameCount <= I.closedFrame + 1);

        enum Tab { Map, Aim, Video, Keys }
        static readonly string[] TabNames = { "Carte", "Visée et caméra", "Vidéo", "Touches" };

        bool open;
        int closedFrame = -10, openedFrame = -10;
        Tab tab;
        int row, keyCol;               // ligne choisie ; colonne (0 clavier, 1 manette) dans « Touches »
        float savedTimeScale = 1f;
        bool shopWasOpen;

        // Carte
        float zoom = 1f;
        Vector2 cursor = new Vector2(-1f, -1f);   // curseur (manette) en coordonnées du menu
        Vector2 focus;                             // le point (monde) au centre de la carte zoomée
        bool cursorActive;                         // le curseur a bougé (souris, stick) depuis le dernier choix dans la liste
        Vector2 lastMouse;
        readonly List<Dest> dests = new List<Dest>();
        int destSel;
        struct Dest { public string name; public Vector3 pos; public Color color; public string icon; public bool clear; }

        // Touches
        bool capturing; bool capturePad; Act captureAct; int captureFrame;

        const float VW = 1920f, VH = 1080f;
        GUIStyle h1, h2, txt, small, btn, btnOn, rowSel;
        Texture2D white;

        public static void OpenMap() { if (I != null) I.Open(Tab.Map); }

        void Awake()
        {
            I = this;
            GameSettings.Load();
        }

        void Update()
        {
            bool shopOpen = ShopMenu.IsOpen;
            if (!open)
            {
                if (BBInput.MenuPressed && !shopOpen && !shopWasOpen && !Phone.BlocksInput && !PlayerCombat.WheelOpen && !PlayerHealth.Down && Time.frameCount > closedFrame + 1)
                    Open(Tab.Map);
                shopWasOpen = shopOpen;
                return;
            }
            shopWasOpen = shopOpen;
            if (Time.frameCount == openedFrame) return;

            if (capturing)
            {
                if (Time.frameCount <= captureFrame + 1) return;
                if (Bindings.Capture(captureAct, capturePad, out _)) { capturing = false; GameSettings.Save(); captureFrame = Time.frameCount; }
                return;
            }
            if (Time.frameCount <= captureFrame + 1) return;
            if (BBInput.MenuPressed || BBInput.MenuBack) { Close(); return; }
            int t = BBInput.MenuTab;
            if (t != 0) { tab = (Tab)(((int)tab + t + 4) % 4); row = 0; }
            switch (tab)
            {
                case Tab.Map: MapInput(); break;
                case Tab.Keys: KeysInput(); break;
                default: RowsInput(); break;
            }
        }

        void Open(Tab which)
        {
            open = true; tab = which; row = 0; openedFrame = Time.frameCount;
            savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            ThirdPersonCamera.LockCursor(false);
            zoom = 1f;
            if (MiniMap.I != null) focus = new Vector2(MiniMap.I.Me.x, MiniMap.I.Me.z);
            cursor = new Vector2(-1f, -1f); cursorActive = false;
            BuildDests();
            destSel = 0;
        }

        void Close()
        {
            open = false; capturing = false;
            closedFrame = Time.frameCount;
            Time.timeScale = savedTimeScale;
            AudioListener.pause = false;
            GameSettings.Save();
            ThirdPersonCamera.LockCursor(true);
        }

        // ---------------- Carte ----------------

        Rect MapArea => new Rect(40f, 140f, 1330f, 840f);

        void BuildDests()
        {
            dests.Clear();
            if (MiniMap.I == null) return;
            Vector3 me = MiniMap.I.Me;
            if (Gps.Active) dests.Add(new Dest { name = "Effacer l'itinéraire (" + Gps.TargetName + ")", clear = true, color = new Color(0.78f, 0.3f, 1f), icon = "" });
            var blips = new List<(Vector3 pos, Color color, string letter, float size)>();
            Career.CollectBlips(blips);
            foreach (var b in blips)
            {
                string n = b.letter == "D" ? "Mission de Dylan" : b.letter == "V" ? "Mission de Victor" : "Objectif de mission";
                dests.Add(new Dest { name = n, pos = b.pos, color = b.color, icon = b.letter });
            }
            void Shop(ShopKind k, string name)
            {
                ShopZone best = null; float bd = float.MaxValue;
                foreach (var z in ShopZone.All)
                {
                    if (z == null || z.kind != k) continue;
                    if (k == ShopKind.Propriete && Properties.Owned.Contains(z.propId)) continue;
                    float d = (z.door - me).sqrMagnitude;
                    if (d < bd) { bd = d; best = z; }
                }
                if (best != null) dests.Add(new Dest { name = name, pos = best.door, color = MiniMap.KindColor(k), icon = MiniMap.KindIcon(k) });
            }
            Shop(ShopKind.Armurerie, "Armurerie Pan! Pan!");
            Shop(ShopKind.Garage, "Garage de Dylan");
            Shop(ShopKind.Planque, "Ta planque");
            Shop(ShopKind.Vetements, "Boutique de vêtements");
            Shop(ShopKind.Hopital, "Clinique Sainte-Bloc");
            Shop(ShopKind.Police, "Commissariat");
            Shop(ShopKind.Superette, "Supérette Bloc-Market (la plus proche)");
            Shop(ShopKind.Banque, "Banque Cubique");
            Shop(ShopKind.Metro, "Station BlocMétro (la plus proche)");
            Shop(ShopKind.ArretBus, "Arrêt de bus (le plus proche)");
            Shop(ShopKind.Propriete, "Propriété à vendre (la plus proche)");
            dests.Add(new Dest { name = "Aéroport", pos = Airfield.Spot, color = VoxelKit.Hex("#22E8FF"), icon = "#avion" });
            foreach (var (name, at) in Districts.Labels)
                dests.Add(new Dest { name = name, pos = new Vector3(at.x, 0f, at.y), color = new Color(1f, 0.93f, 0.7f), icon = "" });
            foreach (var st in Island.Settlements)
                dests.Add(new Dest { name = st.name, pos = new Vector3(st.Center.x, 0f, st.Center.y), color = new Color(0.85f, 0.85f, 0.85f), icon = "" });
        }

        void Choose(Dest d)
        {
            if (d.clear) Gps.Clear();
            else Gps.SetTarget(d.pos, d.name);
            BuildDests();
            destSel = Mathf.Clamp(destSel, 0, Mathf.Max(0, dests.Count - 1));
        }

        Rect MapRect() => MiniMap.I.FitMap(MapArea, zoom, focus);

        void MapInput()
        {
            if (MiniMap.I == null) return;
            var mr = MapRect();
            // Curseur à la manette (le stick gauche le déplace ; il pousse la carte quand on zoome)
            Vector2 st = BBInput.MenuStick;
            if (st.sqrMagnitude > 0f)
            {
                if (cursor.x < 0f) cursor = MapArea.center;
                cursorActive = true;
                cursor += new Vector2(st.x, -st.y) * 650f * Time.unscaledDeltaTime;
                Vector2 c = new Vector2(Mathf.Clamp(cursor.x, MapArea.x + 20f, MapArea.xMax - 20f), Mathf.Clamp(cursor.y, MapArea.y + 20f, MapArea.yMax - 20f));
                if (zoom > 1.01f && c != cursor)
                {
                    Vector3 w = MiniMap.I.MapToWorld(mr, cursor);
                    focus = Vector2.Lerp(focus, new Vector2(w.x, w.z), 2f * Time.unscaledDeltaTime);
                }
                cursor = c;
            }
            // Zoom : gâchettes (ou molette, voir OnGUI)
#if ENABLE_INPUT_SYSTEM
            var gp = UnityEngine.InputSystem.Gamepad.current;
            if (gp != null)
            {
                float z = gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
                if (Mathf.Abs(z) > 0.1f) Zoom(z * 2f * Time.unscaledDeltaTime, cursor.x >= 0f ? cursor : MapArea.center);
            }
#endif
            // La liste des destinations (croix / flèches)
            int mv = st.sqrMagnitude > 0f ? 0 : BBInput.MenuMove;
            if (mv != 0 && dests.Count > 0)
            {
                destSel = (destSel + mv + dests.Count) % dests.Count;
                cursorActive = false;
                if (!dests[destSel].clear) cursor = MiniMap.I.WorldToMap(mr, dests[destSel].pos);
            }
            if (BBInput.MenuClear) { Gps.Clear(); BuildDests(); }
            if (BBInput.MenuConfirm && dests.Count > 0)
            {
                // Le curseur posé sur la carte : on vise ce point (ou la destination toute proche) ; sinon la ligne choisie
                if (cursorActive && cursor.x >= 0f) PickAt(mr, cursor);
                else Choose(dests[destSel]);
            }
        }

        void Zoom(float dz, Vector2 at)
        {
            if (MiniMap.I == null) return;
            var mr = MapRect();
            Vector3 w = MiniMap.I.MapToWorld(mr, at);
            zoom = Mathf.Clamp(zoom * (1f + dz), 1f, 6f);
            // Le point sous le curseur reste sous le curseur
            var nr = MiniMap.I.FitMap(MapArea, zoom, focus);
            Vector2 p = MiniMap.I.WorldToMap(nr, w);
            Vector3 c0 = MiniMap.I.MapToWorld(nr, MapArea.center), c1 = MiniMap.I.MapToWorld(nr, MapArea.center + (p - at));
            focus += new Vector2(c1.x - c0.x, c1.z - c0.z);
        }

        void PickAt(Rect mr, Vector2 p)
        {
            for (int i = 0; i < dests.Count; i++)
                if (!dests[i].clear && (MiniMap.I.WorldToMap(mr, dests[i].pos) - p).magnitude < 16f) { destSel = i; Choose(dests[i]); return; }
            Gps.SetTarget(MiniMap.I.MapToWorld(mr, p), "Point choisi sur la carte");
            BuildDests();
        }

        // ---------------- Réglages (lignes) ----------------

        class Row
        {
            public string label;
            public System.Func<string> value;
            public System.Action<int> adjust;          // -1 / +1
            public System.Action activate;
            public float min, max; public System.Func<float> get; public System.Action<float> set;   // curseur (souris)
            public bool IsSlider => get != null;
        }

        List<Row> Rows()
        {
            var rows = new List<Row>();
            Row Slider(string label, float min, float max, float step, System.Func<float> get, System.Action<float> set, string fmt = "0.00", string unit = "×")
            {
                var r = new Row
                {
                    label = label, min = min, max = max, get = get, set = v => set(Mathf.Clamp(v, min, max)),
                    value = () => get().ToString(fmt) + unit,
                };
                r.adjust = d => r.set(Mathf.Round((get() + d * step) / step) * step);
                rows.Add(r);
                return r;
            }
            void Toggle(string label, System.Func<bool> get, System.Action<bool> set)
                => rows.Add(new Row { label = label, value = () => get() ? "Oui" : "Non", adjust = _ => set(!get()), activate = () => set(!get()) });
            void Choice(string label, System.Func<int> get, System.Action<int> set, System.Func<int, string> name, int count)
                => rows.Add(new Row { label = label, value = () => name(get()), adjust = d => set((get() + d + count) % count) });
            void Button(string label, System.Action act) => rows.Add(new Row { label = label, value = () => "", activate = act, adjust = _ => { } });

            if (tab == Tab.Aim)
            {
                Slider("Souris : caméra", 0.1f, 4f, 0.05f, () => GameSettings.MouseLook, v => GameSettings.MouseLook = v);
                Slider("Souris : visée (clic droit)", 0.1f, 4f, 0.05f, () => GameSettings.MouseAim, v => GameSettings.MouseAim = v);
                Slider("Souris : visée à la lunette", 0.05f, 2f, 0.05f, () => GameSettings.MouseScope, v => GameSettings.MouseScope = v);
                Toggle("Souris : inverser l'axe vertical", () => GameSettings.InvertMouseY, v => GameSettings.InvertMouseY = v);
                Slider("Manette : caméra", 0.1f, 4f, 0.05f, () => GameSettings.PadLook, v => GameSettings.PadLook = v);
                Slider("Manette : visée (LT)", 0.05f, 3f, 0.05f, () => GameSettings.PadAim, v => GameSettings.PadAim = v);
                Slider("Manette : visée à la lunette", 0.05f, 2f, 0.05f, () => GameSettings.PadScope, v => GameSettings.PadScope = v);
                Toggle("Manette : inverser l'axe vertical", () => GameSettings.InvertPadY, v => GameSettings.InvertPadY = v);
                Slider("Manette : zone morte des sticks", 0.05f, 0.4f, 0.01f, () => GameSettings.PadDeadzone, v => GameSettings.PadDeadzone = v);
                Slider("Champ de vision", 50f, 95f, 1f, () => GameSettings.Fov, v => GameSettings.Fov = v, "0", "°");
                Button("Rétablir les réglages d'origine", () => { GameSettings.ResetAim(); GameSettings.Fov = 65f; });
            }
            else if (tab == Tab.Video)
            {
                var q = GameSettings.QualityNames;
                if (q.Length > 0)
                    Choice("Qualité graphique", () => GameSettings.Quality < 0 ? QualitySettings.GetQualityLevel() : GameSettings.Quality,
                           v => { GameSettings.Quality = v; GameSettings.ApplyVideo(); }, i => q[Mathf.Clamp(i, 0, q.Length - 1)], q.Length);
                var res = GameSettings.Resolutions();
                if (res.Count > 0)
                    Choice("Résolution", () => GameSettings.ResolutionIndex < 0 ? res.Count - 1 : Mathf.Min(GameSettings.ResolutionIndex, res.Count - 1),
                           v => { GameSettings.ResolutionIndex = v; GameSettings.ApplyVideo(); }, i => res[i].width + " × " + res[i].height, res.Count);
                Toggle("Plein écran", () => GameSettings.Fullscreen, v => { GameSettings.Fullscreen = v; GameSettings.ApplyVideo(); });
                Toggle("Synchro verticale", () => GameSettings.VSync, v => { GameSettings.VSync = v; GameSettings.ApplyVideo(); });
                var fps = GameSettings.FpsChoices;
                Choice("Limite d'images par seconde", () => Mathf.Max(0, System.Array.IndexOf(fps, GameSettings.FpsLimit)),
                       v => { GameSettings.FpsLimit = fps[v]; GameSettings.ApplyVideo(); }, i => fps[i] == 0 ? "Aucune" : fps[i].ToString(), fps.Length);
                Slider("Échelle de rendu", 0.5f, 1.5f, 0.1f, () => GameSettings.RenderScale, v => { GameSettings.RenderScale = v; GameSettings.ApplyVideo(); }, "0%", "");
                Slider("Champ de vision", 50f, 95f, 1f, () => GameSettings.Fov, v => GameSettings.Fov = v, "0", "°");
            }
            return rows;
        }

        void RowsInput()
        {
            var rows = Rows();
            if (rows.Count == 0) return;
            row = Mathf.Clamp(row + BBInput.MenuMove, 0, rows.Count - 1);
            int side = BBInput.MenuSide;
            if (side != 0) rows[row].adjust?.Invoke(side);
            if (BBInput.MenuConfirm) { if (rows[row].activate != null) rows[row].activate(); else rows[row].adjust?.Invoke(1); }
        }

        void KeysInput()
        {
            int n = Bindings.All.Length + 1;
            row = Mathf.Clamp(row + BBInput.MenuMove, 0, n - 1);
            int side = BBInput.MenuSide;
            if (side != 0) keyCol = side > 0 ? 1 : 0;
            if (BBInput.MenuConfirm)
            {
                if (row == n - 1) { Bindings.ResetAll(); GameSettings.Save(); return; }
#if ENABLE_INPUT_SYSTEM
                var gp = UnityEngine.InputSystem.Gamepad.current;
                bool byPad = gp != null && gp.buttonSouth.wasPressedThisFrame;
#else
                bool byPad = false;
#endif
                StartCapture(Bindings.All[row], byPad || keyCol == 1);
            }
        }

        void StartCapture(Act a, bool pad)
        {
            capturing = true; capturePad = pad; captureAct = a; captureFrame = Time.frameCount;
        }

        // ---------------- Dessin ----------------

        void Styles()
        {
            if (h1 != null) return;
            white = Texture2D.whiteTexture;
            h1 = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            h1.normal.textColor = Color.white;
            h2 = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            h2.normal.textColor = Color.white;
            txt = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
            txt.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            small.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            btn = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            btnOn = new GUIStyle(btn); btnOn.normal.textColor = new Color(1f, 0.85f, 0.3f);
            rowSel = new GUIStyle(txt);
        }

        static readonly Color Accent = new Color(1f, 0.31f, 0.64f);

        void Fill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white; }

        void OnGUI()
        {
            if (!open) return;
            Styles();
            GUI.depth = -1000;
            float u = Mathf.Min(Screen.width / VW, Screen.height / VH);
            Vector2 off = new Vector2((Screen.width - VW * u) / 2f, (Screen.height - VH * u) / 2f);
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.03f, 0.03f, 0.07f, 0.92f));
            var keep = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(off, Quaternion.identity, new Vector3(u, u, 1f));

            GUI.Label(new Rect(40f, 24f, 700f, 60f), "BLOCKBURGSTERS", h1);
            // Onglets
            float tx = 640f;
            for (int i = 0; i < TabNames.Length; i++)
            {
                var r = new Rect(tx, 30f, 280f, 56f);
                Fill(r, (int)tab == i ? Accent : new Color(1f, 1f, 1f, 0.08f));
                if (GUI.Button(r, TabNames[i], h2)) { tab = (Tab)i; row = 0; capturing = false; }
                tx += 296f;
            }
            GUI.Label(new Rect(640f, 90f, 1200f, 30f), "LB / RB (Page préc. / suiv.) : changer d'onglet     Échap / Start : reprendre", small);

            switch (tab)
            {
                case Tab.Map: DrawMap(); break;
                case Tab.Keys: DrawKeys(); break;
                default: DrawRows(); break;
            }

            // En bas : reprendre, quitter
            if (GUI.Button(new Rect(1400f, 1010f, 230f, 50f), "Reprendre", btn)) Close();
            if (GUI.Button(new Rect(1650f, 1010f, 230f, 50f), "Quitter le jeu", btn)) { GameSettings.Save(); SaveGame.Save(); Application.Quit(); }
            GUI.matrix = keep;
        }

        void DrawMap()
        {
            if (MiniMap.I == null) return;
            var area = MapArea;
            Fill(area, new Color(0f, 0f, 0f, 0.5f));
            var mr = MapRect();
            // Souris : survol, clic (destination), molette (zoom), clic droit (effacer)
            var e = Event.current;
            if (area.Contains(e.mousePosition))
            {
                if ((e.mousePosition - lastMouse).sqrMagnitude > 4f) { cursor = e.mousePosition; cursorActive = true; }
                if (e.type == EventType.ScrollWheel) { Zoom(-e.delta.y * 0.08f, e.mousePosition); e.Use(); }
                if (e.type == EventType.MouseDown && e.button == 0) { cursor = e.mousePosition; PickAt(mr, e.mousePosition); e.Use(); }
                if (e.type == EventType.MouseDown && e.button == 1) { Gps.Clear(); BuildDests(); e.Use(); }
            }
            lastMouse = e.mousePosition;
            mr = MapRect();
            MiniMap.I.DrawMapContents(mr, area);
            // Le curseur
            if (cursor.x >= 0f && area.Contains(cursor))
            {
                Fill(new Rect(cursor.x - 14f, cursor.y - 1.5f, 28f, 3f), Accent);
                Fill(new Rect(cursor.x - 1.5f, cursor.y - 14f, 3f, 28f), Accent);
            }
            GUI.Label(new Rect(area.x, area.yMax + 6f, area.width, 30f),
                "Clic / A : aller ici (GPS)   ·   Molette / gâchettes : zoom   ·   Clic droit / X / Suppr : effacer l'itinéraire", small);

            // Les destinations
            float x = 1400f, y = 140f;
            GUI.Label(new Rect(x, y, 480f, 36f), "Destinations", txt); y += 44f;
            int perPage = 19, first = Mathf.Clamp(destSel - perPage / 2, 0, Mathf.Max(0, dests.Count - perPage));
            for (int i = first; i < Mathf.Min(dests.Count, first + perPage); i++)
            {
                var d = dests[i];
                var r = new Rect(x, y, 480f, 40f);
                Fill(r, i == destSel ? new Color(Accent.r, Accent.g, Accent.b, 0.45f) : new Color(1f, 1f, 1f, 0.05f));
                if (d.icon != null && (d.icon.Length > 0 || !d.clear)) MiniMap.I.DrawBlip(new Vector2(x + 22f, y + 20f), d.color, d.icon ?? "", 26f);
                GUI.Label(new Rect(x + 44f, y, 430f, 40f), d.name, small);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { destSel = i; Choose(d); }
                y += 43f;
            }
            if (Gps.Active)
                GUI.Label(new Rect(x, 980f, 480f, 28f), "GPS : " + Gps.TargetName, small);
        }

        void DrawRows()
        {
            var rows = Rows();
            float x = 300f, y = 160f;
            GUI.Label(new Rect(x, y - 10f, 1300f, 40f), tab == Tab.Aim
                ? "Sensibilité : 1,00× = réglage d'origine. Elle s'applique tout de suite (essaie, puis reprends la partie)."
                : "Les changements s'appliquent tout de suite.", small);
            y += 50f;
            for (int i = 0; i < rows.Count; i++)
            {
                var rw = rows[i];
                var r = new Rect(x, y, 1320f, 58f);
                Fill(r, i == row ? new Color(Accent.r, Accent.g, Accent.b, 0.4f) : new Color(1f, 1f, 1f, 0.05f));
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) row = i;
                GUI.Label(new Rect(x + 20f, y, 560f, 58f), rw.label, txt);
                if (rw.IsSlider)
                {
                    float v = GUI.HorizontalSlider(new Rect(x + 600f, y + 22f, 460f, 20f), rw.get(), rw.min, rw.max);
                    if (!Mathf.Approximately(v, rw.get())) rw.set(v);
                    GUI.Label(new Rect(x + 1080f, y, 130f, 58f), rw.value(), txt);
                    if (GUI.Button(new Rect(x + 1210f, y + 9f, 44f, 40f), "–", btn)) rw.adjust(-1);
                    if (GUI.Button(new Rect(x + 1262f, y + 9f, 44f, 40f), "+", btn)) rw.adjust(1);
                }
                else if (rw.activate != null && rw.value() == "")
                {
                    if (GUI.Button(new Rect(x + 600f, y + 7f, 460f, 44f), "Valider", btn)) rw.activate();
                }
                else
                {
                    if (GUI.Button(new Rect(x + 600f, y + 9f, 44f, 40f), "<", btn)) rw.adjust(-1);
                    GUI.Label(new Rect(x + 660f, y, 540f, 58f), rw.value(), txt);
                    if (GUI.Button(new Rect(x + 1210f, y + 9f, 44f, 40f), ">", btn)) rw.adjust(1);
                }
                y += 64f;
            }
            GUI.Label(new Rect(x, y + 10f, 1300f, 60f), "Croix / flèches : choisir et régler   ·   A / Entrée : valider", small);
        }

        void DrawKeys()
        {
            float x = 200f, y = 140f;
            GUI.Label(new Rect(x + 20f, y, 600f, 36f), "Action", txt);
            GUI.Label(new Rect(x + 700f, y, 400f, 36f), "Clavier / souris", txt);
            GUI.Label(new Rect(x + 1120f, y, 400f, 36f), "Manette", txt);
            y += 40f;
            var acts = Bindings.All;
            for (int i = 0; i <= acts.Length; i++)
            {
                var r = new Rect(x, y, 1500f, 42f);
                Fill(r, i == row ? new Color(Accent.r, Accent.g, Accent.b, 0.4f) : new Color(1f, 1f, 1f, 0.05f));
                if (i == acts.Length)
                {
                    if (GUI.Button(new Rect(x + 700f, y + 2f, 800f, 38f), "Rétablir toutes les touches d'origine", btn)) { Bindings.ResetAll(); GameSettings.Save(); }
                    break;
                }
                var a = acts[i];
                GUI.Label(new Rect(x + 20f, y, 660f, 42f), Bindings.Label(a), small);
                bool capK = capturing && captureAct == a && !capturePad, capP = capturing && captureAct == a && capturePad;
                string ks = capK ? "Appuie sur une touche… (Échap : annuler)" : Bindings.KeyName(a);
                string ps = capP ? "Appuie sur un bouton… (Start : annuler)" : Bindings.PadName(a);
                if (GUI.Button(new Rect(x + 700f, y + 2f, 400f, 38f), ks, i == row && keyCol == 0 ? btnOn : btn)) { row = i; keyCol = 0; StartCapture(a, false); }
                if (GUI.Button(new Rect(x + 1110f, y + 2f, 390f, 38f), ps, i == row && keyCol == 1 ? btnOn : btn)) { row = i; keyCol = 1; StartCapture(a, true); }
                y += 46f;
            }
            GUI.Label(new Rect(x, 925f, 1500f, 70f),
                "Se déplacer : ZQSD (ou flèches) et stick gauche · Caméra : souris et stick droit · Conduite : Z/S ou gâchettes RT/LT (non modifiables).\n" +
                "A / Entrée ou clic sur une case, puis appuie sur la nouvelle touche. À la manette, la case « Manette » se règle avec le bouton A.", small);
        }
    }
}
