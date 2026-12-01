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
        bool bigMap;
        GUIStyle icon, title, legend, clock;

        static readonly Color Grass = VoxelKit.Hex("#6FB55E"), Road = VoxelKit.Hex("#4C5260"), Walk = VoxelKit.Hex("#A7ACB8"),
                              Build = VoxelKit.Hex("#D9CBE6"), Park = VoxelKit.Hex("#8FD67A"), Runway = VoxelKit.Hex("#2E3138"),
                              Concrete = VoxelKit.Hex("#9EA3AD");

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            cam = Camera.main;
            BuildMap();
            var shader = Shader.Find("UI/Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            glMat = new Material(shader) { mainTexture = map };
        }

        void Update()
        {
            if (BBInput.MapPressed && !ShopMenu.IsOpen) bigMap = !bigMap;
            if (cam == null) cam = Camera.main;
        }

        // ---------- Dessin du plan ----------

        void BuildMap()
        {
            var ts = TrafficSystem.I;
            int n = ts != null ? ts.n : 3;
            float road = ts != null ? ts.road : 10f, block = ts != null ? ts.block : 32f;
            float pitch = block + road, total = n * pitch + road;
            xMin = -40f; zMin = -80f;
            width = total + 130f; height = total + 160f;
            int W = Mathf.CeilToInt(width), H = Mathf.CeilToInt(height);
            var px = new Color[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = Grass;

            void Fill(float x0, float z0, float x1, float z1, Color c)
            {
                int a0 = Mathf.Clamp(Mathf.FloorToInt(x0 - xMin), 0, W), a1 = Mathf.Clamp(Mathf.CeilToInt(x1 - xMin), 0, W);
                int b0 = Mathf.Clamp(Mathf.FloorToInt(z0 - zMin), 0, H), b1 = Mathf.Clamp(Mathf.CeilToInt(z1 - zMin), 0, H);
                for (int y = b0; y < b1; y++)
                for (int x = a0; x < a1; x++) px[y * W + x] = c;
            }

            // La ville : bitume, puis les pâtés (trottoir + bâtiments, ou parc)
            Fill(0f, 0f, total, total, Road);
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                float x0 = road + i * pitch, z0 = road + j * pitch;
                Fill(x0, z0, x0 + block, z0 + block, Walk);
                bool park = i == n / 2 && j == n / 2;
                // Les bâtiments : un peu plus foncés au centre-ville
                float center = 1f - Mathf.Clamp01(new Vector2(i - (n - 1) / 2f, j - (n - 1) / 2f).magnitude / (n * 0.6f));
                Color b = park ? Park : Color.Lerp(Build, VoxelKit.Hex("#B7A6CC"), center);
                Fill(x0 + 3f, z0 + 3f, x0 + block - 3f, z0 + block - 3f, b);
            }
            // Ligne pointillée au milieu des rues (pour la lisibilité)
            for (int k = 0; k <= n; k++)
            {
                float c = k * pitch + road / 2f;
                for (float t = 0f; t < total; t += 6f)
                {
                    Fill(c - 0.4f, t, c + 0.4f, t + 3f, VoxelKit.Hex("#7C8394"));
                    Fill(t, c - 0.4f, t + 3f, c + 0.4f, VoxelKit.Hex("#7C8394"));
                }
            }
            // L'aérodrome (voir Airfield.Build)
            float rx = total + 36f, za = pitch + road / 2f;
            Fill(total - 2f, za - road / 2f, rx - 8f, za + road / 2f, Road);
            Fill(rx + 8f, za - 24f, rx + 38f, za + 24f, Concrete);
            Fill(rx - 8f, -50f, rx + 8f, total + 50f, Runway);
            for (float z = -32f; z < total + 32f; z += 14f) Fill(rx - 0.4f, z, rx + 0.4f, z + 6f, Color.white);
            Fill(rx + 22.5f, za + 3f, rx + 37.5f, za + 21f, VoxelKit.Hex("#7E8EA0"));   // hangar
            // Bord de carte plus sombre
            for (int x = 0; x < W; x++) { px[x] = px[x] * 0.8f; px[(H - 1) * W + x] *= 0.8f; }

            map = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            map.SetPixels(px);
            map.Apply();
        }

        Vector2 UV(Vector3 world) => new Vector2((world.x - xMin) / width, (world.z - zMin) / height);

        // ---------- Affichage ----------

        void OnGUI()
        {
            if (map == null || player == null) return;
            if (icon == null)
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
            if (bigMap) { DrawBigMap(); return; }
            if (ShopMenu.IsOpen || PlayerHealth.Down) return;
            DrawMiniMap();
        }

        void DrawMiniMap()
        {
            var area = new Rect(20f, Screen.height - 60f - 180f, 230f, 180f);
            Vector3 me = player.CurrentCar != null ? player.CurrentCar.transform.position : player.transform.position;
            float yaw = cam != null ? cam.transform.eulerAngles.y : 0f;
            float speed = player.CurrentCar != null ? player.CurrentCar.SpeedKmh : 0f;
            float scale = Mathf.Lerp(1.7f, 0.9f, Mathf.Clamp01(speed / 120f));   // pixels par mètre (on dézoome en roulant vite)
            if (player.CurrentCar != null && player.CurrentCar.IsAircraft) scale = 0.6f;

            // Cadre
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(area.x - 3, area.y - 3, area.width + 6, area.height + 6), Texture2D.whiteTexture);
            GUI.color = Color.white;

            Vector2 center = area.center;
            float a = yaw * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            if (Event.current.type == EventType.Repaint)
            {
                // Quadrilatère dont les coins vont chercher le plan tourné autour du joueur
                Vector2[] corners = { new Vector2(area.xMin, area.yMin), new Vector2(area.xMax, area.yMin), new Vector2(area.xMax, area.yMax), new Vector2(area.xMin, area.yMax) };
                GL.PushMatrix();
                GL.LoadPixelMatrix();
                glMat.SetPass(0);
                GL.Begin(GL.QUADS);
                GL.Color(Color.white);
                foreach (var c in corners)
                {
                    Vector2 s = c - center;
                    float mx = cs * s.x - sn * s.y, my = sn * s.x + cs * s.y;
                    Vector3 w = me + new Vector3(mx / scale, 0f, -my / scale);
                    Vector2 uv = UV(w);
                    GL.TexCoord2(uv.x, uv.y);
                    GL.Vertex3(c.x, Screen.height - c.y, 0f);
                }
                GL.End();
                GL.PopMatrix();
            }

            // Points d'intérêt (collés au bord s'ils sont hors de la minicarte)
            Vector2 ToScreen(Vector3 world, out bool inside)
            {
                float wx = (world.x - me.x) * scale, wz = (world.z - me.z) * scale;
                float mx = wx, my = -wz;
                Vector2 s = new Vector2(cs * mx + sn * my, -sn * mx + cs * my);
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
            foreach (var z in ShopZone.All) { Vector2 p = ToScreen(z.door, out _); Blip(p, ZoneColor(z), ShopLetter(z.kind), 16f); }
            Career.CollectBlips(missionBlips);
            foreach (var b in missionBlips) Blip(ToScreen(b.pos, out _), b.color, b.letter, 16f * b.size + MissionPulse(b));
            Vector2 air = ToScreen(new Vector3(TotalCity() + 36f, 0f, TotalCity() / 2f), out _);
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

            // Le joueur : une flèche blanche dans le sens où il regarde
            float heading = (player.CurrentCar != null ? player.CurrentCar.transform.eulerAngles.y : player.transform.eulerAngles.y) - yaw;
            Arrow(center, heading, 16f);

            // Heure et météo
            if (DayNight.I != null)
            {
                string w = DayNight.I.Current switch { Weather.Nuageux => "nuageux", Weather.Pluie => "pluie", Weather.Orage => "orage", _ => "" };
                GUI.color = Color.white;
                GUI.Label(new Rect(area.x, area.y + 2f, area.width - 6f, 20f), DayNight.I.Clock + (w.Length > 0 ? "  " + w : ""), clock);
            }
        }

        void DrawBigMap()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float s = Mathf.Min((Screen.height - 140f) / height, (Screen.width - 360f) / width);
            var r = new Rect((Screen.width - width * s) / 2f, 80f, width * s, height * s);
            GUI.DrawTexture(r, map);
            GUI.Label(new Rect(0, 20, Screen.width, 44), "BLOCKBURG", title);

            Vector2 ToMap(Vector3 w) => new Vector2(r.x + (w.x - xMin) * s, r.y + (zMin + height - w.z) * s);

            if (Wanted.Stars > 0)
            {
                Vector2 c = ToMap(Wanted.LastSeenPos);
                float rr = Wanted.SearchRadius * s;
                GUI.color = new Color(1f, 0.2f, 0.25f, 0.3f);
                GUI.DrawTexture(new Rect(c.x - rr, c.y - rr, 2 * rr, 2 * rr), Disc());
            }
            foreach (var z in ShopZone.All) Blip(ToMap(z.door), ZoneColor(z), ShopLetter(z.kind), 20f);
            Career.CollectBlips(missionBlips);
            foreach (var b in missionBlips) Blip(ToMap(b.pos), b.color, b.letter, 20f * b.size + MissionPulse(b));
            Blip(ToMap(new Vector3(TotalCity() + 36f, 0f, TotalCity() / 2f)), VoxelKit.Hex("#22E8FF"), "Av", 20f);
            foreach (var d in PoliceDriver.All) if (d != null) Blip(ToMap(d.transform.position), new Color(0.25f, 0.5f, 1f), "", 10f);
            Vector3 me = player.CurrentCar != null ? player.CurrentCar.transform.position : player.transform.position;
            float heading = player.CurrentCar != null ? player.CurrentCar.transform.eulerAngles.y : player.transform.eulerAngles.y;
            Arrow(ToMap(me), heading, 20f);

            // Légende
            float lx = r.xMax + 24f, ly = r.y + 10f;
            void Line(Color c, string letter, string text)
            {
                Blip(new Vector2(lx + 10f, ly + 10f), c, letter, 20f);
                GUI.color = Color.white;
                GUI.Label(new Rect(lx + 28f, ly, 260f, 22f), text, legend);
                ly += 28f;
            }
            Line(Color.white, "", "Toi");
            Line(ShopColor(ShopKind.Garage), "G", "Garage de Dylan");
            Line(ShopColor(ShopKind.Armurerie), "A", "Armurerie Pan! Pan!");
            Line(ShopColor(ShopKind.Hopital), "H", "Clinique Sainte-Bloc");
            Line(ShopColor(ShopKind.Police), "P", "Commissariat");
            Line(ShopColor(ShopKind.Planque), "Q", "Ta planque (dormir, sauvegarder)");
            Line(ShopColor(ShopKind.Superette), "S", "Supérette Bloc-Market");
            Line(ShopColor(ShopKind.Banque), "B", "Banque Cubique");
            Line(ShopColor(ShopKind.Propriete), "$", "Propriété à vendre (verte : à toi)");
            Line(VoxelKit.Hex("#22E8FF"), "Av", "Aérodrome");
            Line(Career.HeroColor(CharacterFactory.Hero.Dylan), "D", "Mission de Dylan");
            Line(Career.HeroColor(CharacterFactory.Hero.Victor), "V", "Mission de Victor");
            Line(new Color(1f, 0.85f, 0.2f), "", "Objectif de mission");
            Line(new Color(0.25f, 0.5f, 1f), "", "Police");
            if (DayNight.I != null) { ly += 10f; GUI.Label(new Rect(lx, ly, 260f, 22f), "Heure : " + DayNight.I.Clock, legend); ly += 24f; }
            GUI.Label(new Rect(lx, ly, 300f, 66f), "M / Start : fermer la carte\nF6 : +3 heures   F7 : météo", legend);
            GUI.color = Color.white;
        }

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
            _ => VoxelKit.Hex("#3F6FFF"),
        };

        static string ShopLetter(ShopKind k) => k switch
        {
            ShopKind.Garage => "G", ShopKind.Armurerie => "A", ShopKind.Hopital => "H", ShopKind.Planque => "Q",
            ShopKind.Superette => "S", ShopKind.Banque => "B", ShopKind.Propriete => "$", _ => "P",
        };

        static Color ZoneColor(ShopZone z) => z.kind == ShopKind.Propriete && Properties.Owned.Contains(z.propId) ? VoxelKit.Hex("#4CFF7A") : ShopColor(z.kind);

        void Blip(Vector2 p, Color c, string letter, float size)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(p.x - size / 2f - 1.5f, p.y - size / 2f - 1.5f, size + 3f, size + 3f), Disc());
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), Disc());
            GUI.color = Color.white;
            if (letter.Length > 0) GUI.Label(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), letter, icon);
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
