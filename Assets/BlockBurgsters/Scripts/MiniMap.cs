using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Minicarte (en bas à gauche, elle tourne avec la caméra) et grande carte de la ville (M / Start) :
    /// routes, pâtés, parc, aérodrome, boutiques, clinique, commissariat, policiers, et la zone de recherche.
    /// La carte est dessinée une fois au lancement à partir du plan de la ville (1 pixel = 1 mètre).
    /// </summary>
    public class MiniMap : MonoBehaviour
    {
        Texture2D map;
        Material glMat;
        float xMin, zMin, width, height;
        PlayerController player;
        Camera cam;
        GUIStyle icon, title, legend, clock;

        static readonly Color Grass = VoxelKit.Hex("#6FB55E"), Road = VoxelKit.Hex("#4C5260"), Walk = VoxelKit.Hex("#A7ACB8"),
                              Build = VoxelKit.Hex("#D9CBE6"), Park = VoxelKit.Hex("#8FD67A"), Runway = VoxelKit.Hex("#2E3138"),
                              Concrete = VoxelKit.Hex("#9EA3AD"), Sea = VoxelKit.Hex("#2FA9D0"), Sand = VoxelKit.Hex("#EED69A");

        // Minicarte tournante (comme dans GTA V) : la flèche du joueur pointe toujours vers le haut,
        // c'est la carte qui tourne. Elle est recalculée pixel par pixel (fiable, sans shader).
        Color32[] src; int srcW, srcH;
        Texture2D mini; Color32[] miniPx;
        float camYaw;

        public static MiniMap I { get; private set; }

        void Start()
        {
            I = this;
            player = FindFirstObjectByType<PlayerController>();
            cam = Camera.main;
            BuildMap();
            var shader = Shader.Find("UI/Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            glMat = new Material(shader) { mainTexture = map };
        }

        void Update()
        {
            if (BBInput.MapPressed && !ShopMenu.IsOpen && !GameMenu.IsOpen) GameMenu.OpenMap();   // M : la carte du menu
            if (cam == null) cam = Camera.main;
            if (player != null) Gps.Tick(Me);
        }

        // ---------- Dessin du plan ----------

        void BuildMap()
        {
            var ts = TrafficSystem.I;
            int n = ts != null ? ts.n : 3;
            float road = ts != null ? ts.road : 10f, total = CityGrid.Total;
            // Toute l'île : la mer, la plage, l'herbe et les montagnes (plus foncées en altitude), puis la ville
            // Toute l'île, et l'île de l'aéroport au nord-est
            float ext = Island.MaxR + 80f;
            xMin = Island.C.x - ext; zMin = Island.C.y - ext;
            float xMax = Mathf.Max(Island.C.x + ext, Island.AirC.x + Island.AirA + 80f), zMax = Mathf.Max(Island.C.y + ext, Island.AirC.y + Island.AirB + 80f);
            width = xMax - xMin; height = zMax - zMin;
            int W = Mathf.CeilToInt(width), H = Mathf.CeilToInt(height);
            var px = new Color[W * H];
            Color high = VoxelKit.Hex("#3E7A44"), rocky = VoxelKit.Hex("#8C8A80");
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float wx = xMin + x + 0.5f, wz = zMin + y + 0.5f;
                float s = Island.InlandAny(wx, wz);
                Color c;
                if (s < 0f) c = Color.Lerp(Sea, Sea * 0.75f, Mathf.Clamp01(-s / 80f));
                else if (s < Island.Beach * 0.75f) c = Sand;
                else
                {
                    float m = Island.Mountain(wx, wz);
                    c = m > 70f ? Color.Lerp(high, rocky, (m - 70f) / 40f) : Color.Lerp(Grass, high, m / 70f);
                    if (CityTerrain.Height(wx, wz) > Island.SnowLine) c = VoxelKit.Hex("#F2F6FF");   // neige
                    if (Island.RavineAxis.Length > 1 && wx > 200f)
                    {
                        float rd = Island.RavineDist(wx, wz, out _);
                        float str = Island.RavineStrength(wx, wz);
                        if (rd < 3.5f && str > 0.3f) c = VoxelKit.Hex("#2FB6D6");                       // la rivière
                        else if (rd < Island.RavineHalf) c = Color.Lerp(c, VoxelKit.Hex("#5E6B4A"), 0.55f * str * (1f - rd / Island.RavineHalf));
                    }
                }
                if (Island.InPort(wx, wz)) c = Concrete;   // les quais du port
                c.a = 1f;
                px[y * W + x] = c;
            }

            void Fill(float x0, float z0, float x1, float z1, Color c)
            {
                int a0 = Mathf.Clamp(Mathf.FloorToInt(x0 - xMin), 0, W), a1 = Mathf.Clamp(Mathf.CeilToInt(x1 - xMin), 0, W);
                int b0 = Mathf.Clamp(Mathf.FloorToInt(z0 - zMin), 0, H), b1 = Mathf.Clamp(Mathf.CeilToInt(z1 - zMin), 0, H);
                for (int y = b0; y < b1; y++)
                for (int x = a0; x < a1; x++) px[y * W + x] = c;
            }

            // La ville : bitume, puis les pâtés (trottoir + bâtiments, ou parc), de tailles variées
            Fill(0f, 0f, total, total, Road);
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                Vector3 c0 = CityGrid.Corner(i, j);
                float x0 = c0.x, z0 = c0.z, bw = CityGrid.BlockW(i), bd = CityGrid.BlockD(j);
                Fill(x0, z0, x0 + bw, z0 + bd, Walk);
                bool park = i == n / 2 && j == n / 2;
                // Les bâtiments : un peu plus foncés au centre-ville
                float center = 1f - Mathf.Clamp01(new Vector2(i - (n - 1) / 2f, j - (n - 1) / 2f).magnitude / (n * 0.6f));
                Color b = park ? Park : Color.Lerp(Build, VoxelKit.Hex("#B7A6CC"), center);
                Fill(x0 + 3f, z0 + 3f, x0 + bw - 3f, z0 + bd - 3f, b);
            }
            // Les chemins de terre (pointillés marron)
            foreach (var pts in CoastRoads.Paths)
                for (int k = 0; k < pts.Length - 1; k++)
                {
                    float len = (pts[k + 1] - pts[k]).magnitude;
                    for (float t = 0f; t <= len; t += 1f)
                    {
                        Vector2 q = Vector2.Lerp(pts[k], pts[k + 1], t / Mathf.Max(0.01f, len));
                        if (Mathf.Repeat(k * 4f + t, 6f) < 3.5f) Fill(q.x - 0.9f, q.y - 0.9f, q.x + 0.9f, q.y + 0.9f, VoxelKit.Hex("#9A7446"));
                    }
                }
            // La Corniche, les routes vers la côte, le rond-point et les impasses
            foreach (var (pts, half) in CoastRoads.Roads)
                for (int k = 0; k < pts.Length - 1; k++)
                {
                    float len = (pts[k + 1] - pts[k]).magnitude;
                    for (float t = 0f; t <= len; t += 1f)
                    {
                        Vector2 q = Vector2.Lerp(pts[k], pts[k + 1], t / Mathf.Max(0.01f, len));
                        Fill(q.x - half * 0.8f, q.y - half * 0.8f, q.x + half * 0.8f, q.y + half * 0.8f, Road);
                    }
                }
            // Les maisons et immeubles des quartiers
            foreach (var lot in Districts.Lots)
            {
                float r = Mathf.Min(lot.w, lot.d) * 0.5f;
                Fill(lot.c.x - r, lot.c.y - r, lot.c.x + r, lot.c.y + r, lot.kind == Districts.Kind.Immeuble ? VoxelKit.Hex("#B7A6CC") : VoxelKit.Hex("#D9C7A8"));
            }
            // Les autoroutes (orange, bordées de foncé) et leurs bretelles
            void Trace(Highways.Way w, float r, Color col)
            {
                int segs = w.loop ? w.N : w.N - 1;
                for (int k = 0; k < segs; k++)
                {
                    Vector2 a = w.p[k], b = w.p[(k + 1) % w.N];
                    float len = (b - a).magnitude;
                    for (float t = 0f; t <= len; t += 1f)
                    {
                        Vector2 q = Vector2.Lerp(a, b, t / Mathf.Max(0.01f, len));
                        Fill(q.x - r, q.y - r, q.x + r, q.y + r, col);
                    }
                }
            }
            foreach (var w in Highways.Ways) Trace(w, w.half * 0.75f + 1.5f, VoxelKit.Hex("#7A5418"));
            foreach (var w in Highways.Ways) Trace(w, w.half * 0.75f, w.ramp ? VoxelKit.Hex("#E8B860") : VoxelKit.Hex("#F2A33A"));
            foreach (var (cc, rr) in CoastRoads.Circles)
                for (float x = -rr; x <= rr; x += 1f)
                for (float z = -rr; z <= rr; z += 1f)
                    if (x * x + z * z <= rr * rr) Fill(cc.x + x, cc.y + z, cc.x + x + 1f, cc.y + z + 1f, Road);
            // L'avenue en diagonale (Bloc-Broadway)
            var av = CityGrid.Avenue;
            for (int k = 0; k < av.Length - 1; k++)
            {
                float len = (av[k + 1] - av[k]).magnitude;
                for (float t = 0f; t <= len; t += 1f)
                {
                    Vector2 q = Vector2.Lerp(av[k], av[k + 1], t / len);
                    Fill(q.x - 4f, q.y - 4f, q.x + 4f, q.y + 4f, Road);
                }
            }
            // Ligne pointillée au milieu des rues (pour la lisibilité)
            for (int k = 0; k <= n; k++)
            {
                float cx = CityGrid.X[k], cz = CityGrid.Z[k];
                for (float t = 0f; t < total; t += 6f)
                {
                    Fill(cx - 0.4f, t, cx + 0.4f, t + 3f, VoxelKit.Hex("#7C8394"));
                    Fill(t, cz - 0.4f, t + 3f, cz + 0.4f, VoxelKit.Hex("#7C8394"));
                }
            }
            // L'aéroport (voir Airfield.Build)
            void FillR(Rect q, Color c) => Fill(q.xMin, q.yMin, q.xMax, q.yMax, c);
            FillR(Airfield.Apron, Concrete); FillR(Airfield.Forecourt, Concrete); FillR(Airfield.Taxiway, Runway);
            FillR(Airfield.Runway, Runway);
            Rect rwy = Airfield.Runway;
            for (float x = rwy.xMin + 20f; x < rwy.xMax - 20f; x += 16f) Fill(x, rwy.center.y - 0.5f, x + 7f, rwy.center.y + 0.5f, Color.white);
            FillR(Airfield.Terminal, VoxelKit.Hex("#7FC8D8"));
            FillR(Airfield.Hangar, VoxelKit.Hex("#7E8EA0"));
            // Bord de carte plus sombre
            for (int x = 0; x < W; x++) { px[x] = px[x] * 0.8f; px[(H - 1) * W + x] *= 0.8f; }

            map = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            map.SetPixels(px);
            map.Apply();
            src = map.GetPixels32();
            srcW = W; srcH = H;
        }

        Vector2 UV(Vector3 world) => new Vector2((world.x - xMin) / width, (world.z - zMin) / height);

        // ---------- Affichage ----------

        void OnGUI()
        {
            if (map == null || player == null) return;
            if (icon == null) OnGUIStyles();
            if (GameMenu.IsOpen || ShopMenu.IsOpen || PlayerHealth.Down) return;
            DrawMiniMap();
        }

        void OnGUIStyles()
        {
            {
                icon = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold };
                icon.normal.textColor = Color.white;
                title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 30, fontStyle = FontStyle.Bold };
                title.normal.textColor = Color.white;
                legend = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                legend.normal.textColor = Color.white;
                clock = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = 15, fontStyle = FontStyle.Bold };
                clock.normal.textColor = Color.white;
            }
        }

        void DrawMiniMap()
        {
            var area = new Rect(20f, Screen.height - 60f - 180f, 230f, 180f);
            Vector3 me = player.CurrentCar != null ? player.CurrentCar.transform.position : player.transform.position;
            float speed = player.CurrentCar != null ? player.CurrentCar.SpeedKmh : 0f;
            float scale = Mathf.Lerp(1.7f, 0.9f, Mathf.Clamp01(speed / 120f));   // pixels par mètre (on dézoome en roulant vite)
            if (player.CurrentCar != null && player.CurrentCar.IsAircraft)
                scale = Mathf.Lerp(0.6f, 0.2f, Mathf.Clamp01(player.CurrentCar.Altitude / 250f));   // en vol on voit loin

            // Cadre
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(area.x - 3, area.y - 3, area.width + 6, area.height + 6), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // La carte tourne avec la caméra : ce qui est devant toi est toujours en haut
            if (Event.current.type == EventType.Repaint)
            {
                camYaw = cam != null ? cam.transform.eulerAngles.y : player.transform.eulerAngles.y;
                RenderMini(area, me, scale, camYaw);
            }
            Vector2 center = area.center;
            float cs = Mathf.Cos(camYaw * Mathf.Deg2Rad), sn = Mathf.Sin(camYaw * Mathf.Deg2Rad);
            if (mini != null) GUI.DrawTexture(area, mini);

            // Points d'intérêt (collés au bord s'ils sont hors de la minicarte)
            Vector2 ToScreen(Vector3 world, out bool inside)
            {
                float dx = (world.x - me.x) * scale, dz = (world.z - me.z) * scale;
                // devant la caméra = vers le haut de l'écran
                Vector2 s = new Vector2(dx * cs - dz * sn, -(dx * sn + dz * cs));
                Vector2 half = area.size / 2f - new Vector2(8f, 8f);
                inside = Mathf.Abs(s.x) <= half.x && Mathf.Abs(s.y) <= half.y;
                if (!inside)
                {
                    float k = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(s.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(s.y)));
                    s *= k;
                }
                return center + s;
            }

            // Zone de recherche de la police
            if (Wanted.Stars > 0 && !Wanted.SeenNow)
            {
                Vector2 p = ToScreen(Wanted.LastSeenPos, out bool ins);
                if (ins)
                {
                    float r = Wanted.SearchRadius * scale;
                    GUI.color = new Color(1f, 0.2f, 0.25f, 0.25f + 0.1f * Mathf.Sin(Time.time * 4f));
                    GUI.DrawTexture(new Rect(p.x - r, p.y - r, 2 * r, 2 * r), Disc());
                }
            }
            foreach (var z in ShopZone.All) { Vector2 p = ToScreen(z.door, out _); Blip(p, ZoneColor(z), ShopIcon(z.kind), 16f); }
            Career.CollectBlips(missionBlips);
            foreach (var b in missionBlips) Blip(ToScreen(b.pos, out _), b.color, b.letter, 16f * b.size + MissionPulse(b));
            Vector2 air = ToScreen(Airfield.Spot, out _);
            Blip(air, VoxelKit.Hex("#22E8FF"), "Av", 16f);
            bool blink = Mathf.Repeat(Time.time * 3f, 1f) < 0.5f;
            foreach (var c in Pedestrian.Cops)
            {
                if (c == null || c.IsDead) continue;
                Vector2 p = ToScreen(c.transform.position, out bool ins);
                if (ins) Blip(p, blink ? new Color(1f, 0.2f, 0.25f) : new Color(0.25f, 0.5f, 1f), "", 7f);
            }
            foreach (var d in PoliceDriver.All)
            {
                if (d == null) continue;
                Vector2 p = ToScreen(d.transform.position, out bool ins);
                if (ins) Blip(p, blink ? new Color(0.25f, 0.5f, 1f) : new Color(1f, 0.2f, 0.25f), "", 10f);
            }

            // L'itinéraire du GPS (violet), et la destination
            if (Gps.Active)
            {
                GUI.color = new Color(0.78f, 0.3f, 1f, 0.95f);
                for (int i = 0; i < Gps.Route.Count - 1; i++)
                {
                    Vector3 a = Gps.Route[i], b = Gps.Route[i + 1];
                    float len = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                    for (float t = 0f; t < len; t += 3f)
                    {
                        Vector2 p = ToScreen(Vector3.Lerp(a, b, t / Mathf.Max(0.01f, len)), out bool ins);
                        if (ins) GUI.DrawTexture(new Rect(p.x - 2.5f, p.y - 2.5f, 5f, 5f), Disc());
                    }
                }
                GUI.color = Color.white;
                Blip(ToScreen(Gps.Target, out _), new Color(0.78f, 0.3f, 1f), "#etoile", 18f);
                GUI.Label(new Rect(area.x, area.yMax + 4f, area.width, 20f), Gps.TargetName + "  ·  " + (Gps.Remaining >= 1000f ? (Gps.Remaining / 1000f).ToString("0.0") + " km" : Mathf.RoundToInt(Gps.Remaining / 10f) * 10 + " m"), legend);
            }
            else if (Time.time - Gps.ArrivedAt < 4f)
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(area.x, area.yMax + 4f, area.width + 80f, 20f), "Tu es arrivé à destination", legend);
            }

            // Le nord, collé au bord de la minicarte
            Vector2 north = ToScreen(me + new Vector3(0f, 0f, 5000f), out _);
            Blip(north, new Color(0.15f, 0.15f, 0.2f), "N", 18f);

            // Le joueur : une flèche blanche, presque toujours vers le haut (la carte tourne autour)
            float heading = player.CurrentCar != null ? player.CurrentCar.transform.eulerAngles.y : player.transform.eulerAngles.y;
            Arrow(center, heading - camYaw, 16f);

            // Heure et météo
            if (DayNight.I != null)
            {
                string w = DayNight.I.Current switch { Weather.Nuageux => "nuageux", Weather.Pluie => "pluie", Weather.Orage => "orage", _ => "" };
                GUI.color = Color.white;
                GUI.Label(new Rect(area.x, area.y + 2f, area.width - 6f, 20f), DayNight.I.Clock + (w.Length > 0 ? "  " + w : ""), clock);
            }
        }

        /// <summary>Recalcule l'image de la minicarte, tournée de « yaw » degrés autour du joueur.</summary>
        void RenderMini(Rect area, Vector3 me, float scale, float yaw)
        {
            if (src == null) return;
            int w = Mathf.RoundToInt(area.width), h = Mathf.RoundToInt(area.height);
            if (mini == null || mini.width != w || mini.height != h)
            {
                mini = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                miniPx = new Color32[w * h];
            }
            float cs = Mathf.Cos(yaw * Mathf.Deg2Rad) / scale, sn = Mathf.Sin(yaw * Mathf.Deg2Rad) / scale;
            float ox = me.x - xMin, oz = me.z - zMin;
            Color32 sea = Sea;
            for (int y = 0; y < h; y++)
            {
                float up = y - h / 2f + 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float right = x - w / 2f + 0.5f;
                    // écran → monde (inverse de la rotation de ToScreen)
                    int sx = (int)(ox + right * cs + up * sn), sz = (int)(oz - right * sn + up * cs);
                    miniPx[y * w + x] = sx >= 0 && sz >= 0 && sx < srcW && sz < srcH ? src[sz * srcW + sx] : sea;
                }
            }
            mini.SetPixels32(miniPx);
            mini.Apply(false);
        }

        GUIStyle townStyle;

        public Vector3 Me => player == null ? Vector3.zero : player.CurrentCar != null ? player.CurrentCar.transform.position : player.transform.position;

        /// <summary>Le cadre de la carte entière, centré dans « area » (zoom : 1 = toute l'île ; centre en coordonnées monde).</summary>
        public Rect FitMap(Rect area, float zoom, Vector2 focus)
        {
            float s = Mathf.Min(area.height / height, area.width / width) * zoom;
            // On place le point « focus » au centre de la zone, sans montrer de vide au bord
            float w = width * s, h = height * s;
            float x = area.center.x - (focus.x - xMin) * s, y = area.center.y - (zMin + height - focus.y) * s;
            if (w <= area.width) x = area.x + (area.width - w) / 2f; else x = Mathf.Clamp(x, area.xMax - w, area.x);
            if (h <= area.height) y = area.y + (area.height - h) / 2f; else y = Mathf.Clamp(y, area.yMax - h, area.y);
            return new Rect(x, y, w, h);
        }

        public Vector2 WorldToMap(Rect r, Vector3 w) => new Vector2(r.x + (w.x - xMin) / width * r.width, r.y + (zMin + height - w.z) / height * r.height);
        public Vector3 MapToWorld(Rect r, Vector2 p) => new Vector3(xMin + (p.x - r.x) / r.width * width, 0f, zMin + height - (p.y - r.y) / r.height * height);

        /// <summary>Dessine la carte de l'île (et tout ce qu'il y a dessus) dans le cadre r, sans déborder de « clip ».</summary>
        public void DrawMapContents(Rect r, Rect clip)
        {
            if (map == null || player == null) return;
            if (icon == null) OnGUIStyles();
            GUI.BeginGroup(clip);
            r.position -= clip.position;
            float s = r.width / width;
            GUI.color = Color.white;
            GUI.DrawTexture(r, map);
            Vector2 ToMap(Vector3 w) => new Vector2(r.x + (w.x - xMin) * s, r.y + (zMin + height - w.z) * s);

            if (Wanted.Stars > 0)
            {
                Vector2 c = ToMap(Wanted.LastSeenPos);
                float rr = Wanted.SearchRadius * s;
                GUI.color = new Color(1f, 0.2f, 0.25f, 0.3f);
                GUI.DrawTexture(new Rect(c.x - rr, c.y - rr, 2 * rr, 2 * rr), Disc());
            }
            // Les noms des villes et des villages
            if (townStyle == null)
            {
                townStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, fontStyle = FontStyle.Bold };
                townStyle.normal.textColor = Color.white;
            }
            foreach (var st in Island.Settlements)
            {
                Vector2 c = ToMap(new Vector3(st.Center.x, 0f, st.rect.yMax + 14f));
                townStyle.fontSize = st.town ? 16 : 12;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.Label(new Rect(c.x - 119f, c.y - 11f, 240f, 24f), st.name, townStyle);
                GUI.color = Color.white;
                GUI.Label(new Rect(c.x - 120f, c.y - 12f, 240f, 24f), st.name, townStyle);
            }
            // Les noms des quartiers (en italique, plus discrets)
            townStyle.fontSize = 12; townStyle.fontStyle = FontStyle.BoldAndItalic;
            foreach (var (name, at) in Districts.Labels)
            {
                Vector2 c = ToMap(new Vector3(at.x, 0f, at.y));
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.Label(new Rect(c.x - 119f, c.y - 11f, 240f, 24f), name, townStyle);
                GUI.color = new Color(1f, 0.93f, 0.7f);
                GUI.Label(new Rect(c.x - 120f, c.y - 12f, 240f, 24f), name, townStyle);
            }
            GUI.color = Color.white; townStyle.fontStyle = FontStyle.Bold;
            foreach (var z in ShopZone.All) Blip(ToMap(z.door), ZoneColor(z), ShopIcon(z.kind), 20f);
            Career.CollectBlips(missionBlips);
            foreach (var b in missionBlips) Blip(ToMap(b.pos), b.color, b.letter, 20f * b.size + MissionPulse(b));
            Blip(ToMap(Airfield.Spot), VoxelKit.Hex("#22E8FF"), "#avion", 20f);
            foreach (var d in PoliceDriver.All) if (d != null) Blip(ToMap(d.transform.position), new Color(0.25f, 0.5f, 1f), "", 10f);
            // L'itinéraire du GPS
            if (Gps.Active)
            {
                GUI.color = new Color(0.78f, 0.3f, 1f, 0.95f);
                float step = Mathf.Max(2f, 4f / s);
                for (int i = 0; i < Gps.Route.Count - 1; i++)
                {
                    Vector3 a = Gps.Route[i], b = Gps.Route[i + 1];
                    float len = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                    for (float t = 0f; t < len; t += step)
                    {
                        Vector2 p = ToMap(Vector3.Lerp(a, b, t / Mathf.Max(0.01f, len)));
                        GUI.DrawTexture(new Rect(p.x - 2.5f, p.y - 2.5f, 5f, 5f), Disc());
                    }
                }
                Blip(ToMap(Gps.Target), new Color(0.78f, 0.3f, 1f), "#etoile", 22f);
            }
            Vector3 me = Me;
            float heading = player.CurrentCar != null ? player.CurrentCar.transform.eulerAngles.y : player.transform.eulerAngles.y;
            Arrow(ToMap(me), heading, 20f);
            GUI.color = Color.white;
            GUI.EndGroup();
        }

        /// <summary>La légende des pictogrammes (à droite de la carte).</summary>
        public void DrawLegend(float lx, float ly)
        {
            if (icon == null) OnGUIStyles();
            void Line(Color c, string letter, string text)
            {
                Blip(new Vector2(lx + 10f, ly + 10f), c, letter, 20f);
                GUI.color = Color.white;
                GUI.Label(new Rect(lx + 28f, ly, 260f, 22f), text, legend);
                ly += 28f;
            }
            Line(Color.white, "", "Toi");
            Line(ShopColor(ShopKind.Garage), ShopIcon(ShopKind.Garage), "Garage de Dylan");
            Line(ShopColor(ShopKind.Armurerie), ShopIcon(ShopKind.Armurerie), "Armurerie Pan! Pan!");
            Line(ShopColor(ShopKind.Vetements), ShopIcon(ShopKind.Vetements), "Boutique de vêtements");
            Line(ShopColor(ShopKind.Hopital), ShopIcon(ShopKind.Hopital), "Clinique Sainte-Bloc");
            Line(ShopColor(ShopKind.Police), ShopIcon(ShopKind.Police), "Commissariat");
            Line(ShopColor(ShopKind.Planque), ShopIcon(ShopKind.Planque), "Ta planque (dormir, sauvegarder)");
            Line(ShopColor(ShopKind.Superette), ShopIcon(ShopKind.Superette), "Supérette Bloc-Market");
            Line(ShopColor(ShopKind.Banque), ShopIcon(ShopKind.Banque), "Banque Cubique");
            Line(ShopColor(ShopKind.Propriete), ShopIcon(ShopKind.Propriete), "Propriété à vendre (verte : à toi)");
            Line(VoxelKit.Hex("#22E8FF"), "#avion", "Aérodrome");
            Line(ShopColor(ShopKind.ArretBus), ShopIcon(ShopKind.ArretBus), "Arrêt de bus Cubobus");
            Line(ShopColor(ShopKind.Metro), ShopIcon(ShopKind.Metro), "Station BlocMétro");
            Line(Career.HeroColor(CharacterFactory.Hero.Dylan), "D", "Mission de Dylan");
            Line(Career.HeroColor(CharacterFactory.Hero.Victor), "V", "Mission de Victor");
            Line(new Color(1f, 0.85f, 0.2f), "", "Objectif de mission");
            Line(new Color(0.25f, 0.5f, 1f), "", "Police");
            if (DayNight.I != null) { ly += 10f; GUI.Label(new Rect(lx, ly, 260f, 22f), "Heure : " + DayNight.I.Clock, legend); ly += 24f; }
            GUI.Label(new Rect(lx, ly, 300f, 66f), "F6 : +3 heures   F7 : météo", legend);
            GUI.color = Color.white;
        }

        /// <summary>Une pastille (pour le menu).</summary>
        public void DrawBlip(Vector2 p, Color c, string letter, float size) { if (icon == null) OnGUIStyles(); Blip(p, c, letter, size); }
        public static Color KindColor(ShopKind k) => ShopColor(k);
        public static string KindIcon(ShopKind k) => ShopIcon(k);

        // ---------- Outils de dessin ----------

        static readonly List<(Vector3 pos, Color color, string letter, float size)> missionBlips = new List<(Vector3, Color, string, float)>();
        /// <summary>L'objectif de mission (point jaune) bat comme un cœur.</summary>
        static float MissionPulse((Vector3 pos, Color color, string letter, float size) b) => b.letter.Length == 0 && b.size >= 1f ? 3f * Mathf.Sin(Time.time * 6f) : 0f;


        float TotalCity()
        {
            var ts = TrafficSystem.I;
            return ts != null ? ts.Total : 136f;
        }

        static Color ShopColor(ShopKind k) => k switch
        {
            ShopKind.Garage => VoxelKit.Hex("#22C8E8"),
            ShopKind.Armurerie => VoxelKit.Hex("#FF4F5E"),
            ShopKind.Hopital => VoxelKit.Hex("#FF8FA0"),
            ShopKind.Planque => VoxelKit.Hex("#4CFF7A"),
            ShopKind.Superette => VoxelKit.Hex("#2FB050"),
            ShopKind.Banque => VoxelKit.Hex("#E8B020"),
            ShopKind.Propriete => VoxelKit.Hex("#FF5CD6"),
            ShopKind.ArretBus => VoxelKit.Hex("#1FB5A8"),
            ShopKind.Metro => VoxelKit.Hex("#FFD23A"),
            ShopKind.Vetements => VoxelKit.Hex("#B46CFF"),
            _ => VoxelKit.Hex("#3F6FFF"),
        };

        /// <summary>Logo du lieu sur la carte (« #nom » = petit dessin en pixels, voir Icons).</summary>
        static string ShopIcon(ShopKind k) => k switch
        {
            ShopKind.Garage => "#voiture", ShopKind.Armurerie => "#pistolet", ShopKind.Hopital => "#croix", ShopKind.Planque => "#lit",
            ShopKind.Superette => "#panier", ShopKind.Banque => "#banque", ShopKind.Propriete => "#maison",
            ShopKind.ArretBus => "#bus", ShopKind.Metro => "#metro", ShopKind.Vetements => "#tshirt", _ => "#etoile",
        };

        // Les logos, dessinés en pixels (12 x 12, # = plein). Blanc sur la pastille de couleur.
        static readonly Dictionary<string, string[]> IconArt = new Dictionary<string, string[]>
        {
            ["pistolet"] = new[] { "............", "............", "..#########.", "..##########", "..#########.", "..###.#.#...", "..######....", "..###.......", ".####.......", ".####.......", ".####.......", "............" },
            ["voiture"] = new[] { "............", "............", "...######...", "..#.#..#.#..", ".##########.", "############", "############", "############", ".##......##.", ".##......##.", "............", "............" },
            ["lit"] = new[] { "............", "#...........", "#.##........", "#.##........", "#.##########", "############", "############", "############", "#..........#", "#..........#", "............", "............" },
            ["croix"] = new[] { "....####....", "....####....", "....####....", "....####....", "############", "############", "############", "############", "....####....", "....####....", "....####....", "....####...." },
            ["etoile"] = new[] { ".....##.....", ".....##.....", "....####....", "....####....", "############", ".##########.", "..########..", "...######...", "..###..###..", ".###....###.", ".##......##.", "............" },
            ["panier"] = new[] { "............", "....#..#....", "...#....#...", "..#......#..", "############", "############", ".#.#.#.#.#..", ".##########.", ".#.#.#.#.##.", "..########..", "..########..", "............" },
            ["banque"] = new[] { ".....##.....", "...######...", ".##########.", "############", "............", ".##.##.##.##", ".##.##.##.##", ".##.##.##.##", ".##.##.##.##", "............", "############", "############" },
            ["maison"] = new[] { ".....##.....", "....####....", "...######...", "..########..", ".##########.", "############", "..########..", "..##.##..#..", "..##.##..#..", "..##.######.", "..#########.", "............" },
            ["bus"] = new[] { "............", ".##########.", "############", "#..#..#..#.#", "#..#..#..#.#", "############", "############", "############", "############", ".##......##.", ".##......##.", "............" },
            ["metro"] = new[] { "..########..", ".##########.", ".#........#.", ".#........#.", ".#........#.", ".##########.", ".###.##.###.", ".##########.", "..########..", "..#......#..", ".#........#.", "#..........#" },
            ["tshirt"] = new[] { "............", "...##..##...", ".####..####.", "############", "###.####.###", "##..####..##", "....####....", "....####....", "....####....", "....####....", "....####....", "............" },
            ["avion"] = new[] { ".....##.....", ".....##.....", ".....##.....", "....####....", ".##########.", "############", "....####....", ".....##.....", ".....##.....", "....####....", "...######...", "............" },
        };
        static readonly Dictionary<string, Texture2D> iconTex = new Dictionary<string, Texture2D>();

        static Texture2D Icon(string name)
        {
            if (iconTex.TryGetValue(name, out var t) && t != null) return t;
            if (!IconArt.TryGetValue(name, out var rows)) return null;
            t = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 12; y++)
            for (int x = 0; x < 12; x++)
            {
                string row = y < rows.Length ? rows[y] : "";
                bool on = x < row.Length && row[x] == '#';
                t.SetPixel(x, 11 - y, on ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
            t.Apply();
            iconTex[name] = t;
            return t;
        }

        static Color ZoneColor(ShopZone z) => z.kind == ShopKind.Propriete && Properties.Owned.Contains(z.propId) ? VoxelKit.Hex("#4CFF7A") : ShopColor(z.kind);

        void Blip(Vector2 p, Color c, string letter, float size)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(p.x - size / 2f - 1.5f, p.y - size / 2f - 1.5f, size + 3f, size + 3f), Disc());
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), Disc());
            GUI.color = Color.white;
            if (letter.StartsWith("#"))
            {
                var tex = Icon(letter.Substring(1));
                float s = size * 0.68f;
                if (tex != null) GUI.DrawTexture(new Rect(p.x - s / 2f, p.y - s / 2f, s, s), tex);
            }
            else if (letter.Length > 0) GUI.Label(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), letter, icon);
        }

        static Texture2D disc, arrow;

        static Texture2D Disc()
        {
            if (disc != null) return disc;
            const int S = 32;
            disc = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = new Vector2(x - S / 2f + 0.5f, y - S / 2f + 0.5f).magnitude;
                disc.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(S / 2f - d)));
            }
            disc.Apply();
            return disc;
        }

        static void Arrow(Vector2 at, float angle, float size)
        {
            if (arrow == null)
            {
                // Triangle pointant vers le haut, contour noir
                const int S = 32;
                arrow = new Texture2D(S, S, TextureFormat.RGBA32, false);
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float t = y / (float)(S - 1);              // 0 en bas, 1 en haut
                    float halfW = (1f - t) * 13f;
                    float dx = Mathf.Abs(x - S / 2f + 0.5f);
                    bool inTri = dx < halfW && y > 2 && y < S - 1 && !(y < 10 && dx < (10 - y) * 0.9f);
                    bool inner = dx < halfW - 2.5f && y > 5 && y < S - 5 && !(y < 13 && dx < (13 - y) * 0.9f);
                    arrow.SetPixel(x, y, inner ? Color.white : inTri ? Color.black : Color.clear);
                }
                arrow.Apply();
            }
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, at);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), arrow);
            GUI.matrix = m;
        }
    }
}
