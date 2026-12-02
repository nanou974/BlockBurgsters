using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Le guidage par satellite : on choisit une destination sur la carte du menu, et l'itinéraire le plus rapide
    /// par les routes s'affiche (en violet) sur la minicarte et sur la grande carte. Il se recalcule tout seul
    /// quand on change de chemin. Les autoroutes ne se prennent et ne se quittent que par leurs bretelles
    /// (on ne « saute » pas d'un pont sur la route en dessous).
    /// </summary>
    public static class Gps
    {
        public static bool Active { get; private set; }
        public static Vector3 Target { get; private set; }
        public static string TargetName { get; private set; } = "";
        public static readonly List<Vector3> Route = new List<Vector3>();
        /// <summary>Longueur restante de l'itinéraire (m).</summary>
        public static float Remaining { get; private set; }
        public static float ArrivedAt = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Active = false; Route.Clear(); ground = null; gBuf = null; fromBuf = null; ArrivedAt = -99f; }

        public static void SetTarget(Vector3 p, string name)
        {
            Target = p; TargetName = name; Active = true; nextSolve = 0f;
            Route.Clear();
        }

        public static void Clear() { Active = false; Route.Clear(); TargetName = ""; }

        // ---------------- La grille des routes ----------------

        const float Cell = 4f;
        static byte[] ground;                   // 1 : route au sol, 2 : autoroute, 4 : passage entre les deux (bretelle)
        static float gx0, gz0;
        static int gw, gh;

        static void Build()
        {
            float ext = Island.MaxR + 80f;
            gx0 = Island.C.x - ext; gz0 = Island.C.y - ext;
            float xMax = Mathf.Max(Island.C.x + ext, Island.AirC.x + Island.AirA + 80f), zMax = Mathf.Max(Island.C.y + ext, Island.AirC.y + Island.AirB + 80f);
            gw = Mathf.CeilToInt((xMax - gx0) / Cell) + 1; gh = Mathf.CeilToInt((zMax - gz0) / Cell) + 1;
            ground = new byte[gw * gh];
            // La ville : les rues de la grille et l'avenue
            float total = CityGrid.Total, road = CityGrid.Road;
            for (int i = 0; i < CityGrid.X.Length; i++) Rect(CityGrid.X[i] - road / 2f, 0f, CityGrid.X[i] + road / 2f, total, 1);
            for (int j = 0; j < CityGrid.Z.Length; j++) Rect(0f, CityGrid.Z[j] - road / 2f, total, CityGrid.Z[j] + road / 2f, 1);
            Line(CityGrid.Avenue, CityGrid.AvenueHalf, 1);
            // Les routes de l'île, ronds-points et carrefours
            foreach (var (pts, half) in CoastRoads.Roads) Line(pts, half + 1f, 1);
            foreach (var (c, r) in CoastRoads.Circles) Disc(c, r + 1f, 1);
            foreach (var (c, r) in CoastRoads.Junctions) Disc(c, r + 1f, 1);
            // Les autoroutes et leurs bretelles
            foreach (var w in Highways.Ways) Line(w.p, w.half, 2, w.loop);
            // Les passages : le bout de chaque bretelle (sur la route), les bouts des ponts et de l'A1
            foreach (var w in Highways.Ways)
            {
                if (w.exit) Disc(w.p[w.N - 1], 9f, 4);
                else if (!w.loop && !w.ramp) { Disc(w.p[0], 12f, 4); Disc(w.p[w.N - 1], 12f, 4); }
            }
        }

        static void Mark(int cx, int cz, byte bit) { if (cx >= 0 && cz >= 0 && cx < gw && cz < gh) ground[cz * gw + cx] |= bit; }

        static void Rect(float x0, float z0, float x1, float z1, byte bit)
        {
            for (int cz = Mathf.FloorToInt((z0 - gz0) / Cell); cz <= Mathf.FloorToInt((z1 - gz0) / Cell); cz++)
                for (int cx = Mathf.FloorToInt((x0 - gx0) / Cell); cx <= Mathf.FloorToInt((x1 - gx0) / Cell); cx++) Mark(cx, cz, bit);
        }

        static void Disc(Vector2 c, float r, byte bit)
        {
            for (int cz = Mathf.FloorToInt((c.y - r - gz0) / Cell); cz <= Mathf.FloorToInt((c.y + r - gz0) / Cell); cz++)
                for (int cx = Mathf.FloorToInt((c.x - r - gx0) / Cell); cx <= Mathf.FloorToInt((c.x + r - gx0) / Cell); cx++)
                {
                    Vector2 q = new Vector2(gx0 + (cx + 0.5f) * Cell, gz0 + (cz + 0.5f) * Cell);
                    if ((q - c).sqrMagnitude <= r * r) Mark(cx, cz, bit);
                }
        }

        static void Line(Vector2[] pts, float half, byte bit, bool loop = false)
        {
            float h = Mathf.Max(half, Cell * 0.75f);
            int segs = loop ? pts.Length : pts.Length - 1;
            for (int k = 0; k < segs; k++)
            {
                Vector2 a = pts[k], b = pts[(k + 1) % pts.Length], ab = b - a;
                float L2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
                int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - h - gx0) / Cell), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + h - gx0) / Cell);
                int z0 = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - h - gz0) / Cell), z1 = Mathf.FloorToInt((Mathf.Max(a.y, b.y) + h - gz0) / Cell);
                for (int cz = z0; cz <= z1; cz++)
                    for (int cx = x0; cx <= x1; cx++)
                    {
                        Vector2 q = new Vector2(gx0 + (cx + 0.5f) * Cell, gz0 + (cz + 0.5f) * Cell);
                        float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / L2);
                        if ((a + ab * u - q).sqrMagnitude <= h * h) Mark(cx, cz, bit);
                    }
            }
        }

        // ---------------- L'itinéraire ----------------

        static float nextSolve;
        static float[] gBuf; static int[] fromBuf;

        /// <summary>À appeler à chaque image (par la minicarte).</summary>
        public static void Tick(Vector3 me)
        {
            if (!Active) return;
            if ((Flat(me) - Flat(Target)).magnitude < 25f)
            {
                Clear();
                ArrivedAt = Time.time;
                return;
            }
            // On recalcule régulièrement (et tout de suite si on s'est éloigné du tracé)
            bool off = Route.Count > 0 && DistToRoute(me) > 22f;
            if (Time.unscaledTime < nextSolve && !off) { TrimFront(me); return; }
            nextSolve = Time.unscaledTime + 2.5f;
            Solve(me);
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static float DistToRoute(Vector3 me)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Mathf.Min(Route.Count, 40); i++) best = Mathf.Min(best, (Flat(Route[i]) - Flat(me)).sqrMagnitude);
            return Mathf.Sqrt(best);
        }

        static void TrimFront(Vector3 me)
        {
            int cut = 0; float best = float.MaxValue;
            for (int i = 0; i < Mathf.Min(Route.Count, 30); i++)
            {
                float d = (Flat(Route[i]) - Flat(me)).sqrMagnitude;
                if (d < best) { best = d; cut = i; }
            }
            if (cut > 0) Route.RemoveRange(0, cut);
            Measure();
        }

        static void Measure()
        {
            float len = 0f;
            for (int i = 1; i < Route.Count; i++) len += (Flat(Route[i]) - Flat(Route[i - 1])).magnitude;
            Remaining = len;
        }

        static int Nearest(Vector3 p, byte mask, float radius)
        {
            int cx = Mathf.FloorToInt((p.x - gx0) / Cell), cz = Mathf.FloorToInt((p.z - gz0) / Cell);
            int R = Mathf.CeilToInt(radius / Cell);
            int best = -1; float bd = float.MaxValue;
            for (int dz = -R; dz <= R; dz++)
                for (int dx = -R; dx <= R; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 0 || z < 0 || x >= gw || z >= gh) continue;
                    if ((ground[z * gw + x] & mask) == 0) continue;
                    float d = dx * dx + dz * dz;
                    if (d < bd) { bd = d; best = z * gw + x; }
                }
            return best;
        }

        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };
        static readonly float[] DC = { 1f, 1f, 1f, 1f, 1.414f, 1.414f, 1.414f, 1.414f };

        static void Solve(Vector3 me)
        {
            if (ground == null) Build();
            // Départ : sur l'autoroute si on y roule (au-dessus du sol), sinon sur la route
            int startLayer = 0;
            int sCell = Nearest(me, 1, 10f);
            if (sCell < 0 || (Highways.Near(Flat(me), 1f) && me.y > CityTerrain.Height(me.x, me.z) + 3f))
            {
                int h = Nearest(me, 2, 14f);
                if (h >= 0) { sCell = h; startLayer = 1; }
            }
            if (sCell < 0) sCell = Nearest(me, 3, 80f);
            if (sCell >= 0 && startLayer == 0 && (ground[sCell] & 1) == 0) startLayer = 1;
            int tCell = Nearest(Target, 1, 90f);
            if (sCell < 0 || tCell < 0) { Route.Clear(); Route.Add(me); Route.Add(Target); Measure(); return; }

            int N = gw * gh;
            if (gBuf == null || gBuf.Length != N * 2) { gBuf = new float[N * 2]; fromBuf = new int[N * 2]; }
            var g = gBuf; var from = fromBuf;
            for (int i = 0; i < g.Length; i++) { g[i] = float.MaxValue; from[i] = -1; }
            var open = new Heap();
            int s = sCell * 2 + startLayer;
            g[s] = 0f;
            int tx = tCell % gw, tz = tCell / gw;
            float H(int cell) { int x = cell % gw, z = cell / gw; return Mathf.Sqrt((x - tx) * (x - tx) + (z - tz) * (z - tz)) * 0.55f; }
            open.Push(s, H(sCell));
            int goal = -1, iter = 0;
            while (open.Count > 0 && iter++ < 400000)
            {
                int st = open.Pop(out float fcur);
                int cell = st >> 1, layer = st & 1;
                if (cell == tCell && layer == 0) { goal = st; break; }
                float gc = g[st];
                if (fcur - H(cell) > gc + 0.01f) continue;   // entrée périmée
                int x = cell % gw, z = cell / gw;
                byte bit = (byte)(layer == 0 ? 1 : 2);
                float cost = layer == 0 ? 1f : 0.55f;
                for (int k = 0; k < 8; k++)
                {
                    int nx = x + DX[k], nz = z + DZ[k];
                    if (nx < 0 || nz < 0 || nx >= gw || nz >= gh) continue;
                    int nc = nz * gw + nx;
                    if ((ground[nc] & bit) == 0) continue;
                    int ns = nc * 2 + layer;
                    float ng = gc + DC[k] * cost;
                    if (ng < g[ns]) { g[ns] = ng; from[ns] = st; open.Push(ns, ng + H(nc)); }
                }
                // Changer de niveau (bretelle, bout de pont)
                if ((ground[cell] & 4) != 0 && (ground[cell] & 3) == 3)
                {
                    int ns = cell * 2 + (1 - layer);
                    float ng = gc + 2f;
                    if (ng < g[ns]) { g[ns] = ng; from[ns] = st; open.Push(ns, ng + H(cell)); }
                }
            }
            Route.Clear();
            if (goal < 0) { Route.Add(me); Route.Add(Target); Measure(); return; }
            var cells = new List<int>();
            for (int st = goal; st >= 0; st = from[st]) cells.Add(st >> 1);
            cells.Reverse();
            Route.Add(me);
            for (int i = 0; i < cells.Count; i += 2)
            {
                int c = cells[i];
                Route.Add(new Vector3(gx0 + (c % gw + 0.5f) * Cell, 0f, gz0 + (c / gw + 0.5f) * Cell));
            }
            Route.Add(Target);
            Measure();
        }

        /// <summary>Petit tas binaire (file de priorité) pour A*.</summary>
        class Heap
        {
            readonly List<(int id, float f)> a = new List<(int, float)>();
            public int Count => a.Count;
            public void Push(int id, float f)
            {
                a.Add((id, f));
                int i = a.Count - 1;
                while (i > 0) { int p = (i - 1) / 2; if (a[p].f <= a[i].f) break; (a[p], a[i]) = (a[i], a[p]); i = p; }
            }
            public int Pop(out float f)
            {
                var top = a[0]; f = top.f;
                a[0] = a[a.Count - 1]; a.RemoveAt(a.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, r = l + 1, m = i;
                    if (l < a.Count && a[l].f < a[m].f) m = l;
                    if (r < a.Count && a[r].f < a[m].f) m = r;
                    if (m == i) break;
                    (a[m], a[i]) = (a[i], a[m]); i = m;
                }
                return top.id;
            }
        }
    }
}
