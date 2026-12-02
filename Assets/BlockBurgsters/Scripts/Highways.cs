using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les autoroutes de l'île, toutes en 2 × 2 voies de la même largeur (16 m), avec un muret au milieu :
    /// - le Périphérique, une boucle autour du centre-ville ;
    /// - l'A1, qui fait le tour de l'île (Pointe-aux-Blocs, Bloc-Plage, Saint-Cube, les Hauts de l'Est)
    ///   puis file vers l'aéroport par un grand pont ; elle rejoint le Périphérique par deux échangeurs ;
    /// - le Pont du Port, qui relie le port à l'île de l'aéroport.
    /// Aux échangeurs, quatre bretelles (une voie) descendent jusqu'à la route croisée ; l'autoroute passe
    /// au-dessus des routes qu'elle croise (ponts), sur des talus ou dans des tranchées ailleurs (le sol est
    /// remodelé autour d'elle, voir Shape), et sur des viaducs au-dessus des ravins et de la mer.
    /// </summary>
    public static class Highways
    {
        public const float Half = 11f;         // demi-largeur de l'autoroute (toujours la même) : 2 × 2 larges voies et des bandes d'arrêt
        public const float RampHalf = 5f;      // bretelle : une voie et ses bas-côtés
        public const float Clearance = 7.5f;   // hauteur de la chaussée au-dessus d'une route qu'elle enjambe
        const float RampLength = 100f, Taper = 30f;

        public class Way
        {
            public string name;
            public Vector2[] p;
            public float[] s, d, g;              // distance le long du tracé, hauteur de la chaussée, sol d'origine
            public float half, len, lift = 0.12f;
            public bool loop, median, ramp;
            public bool exit; public float exitTop;   // bretelle de sortie : hauteur où elle quitte l'autoroute
            public bool[] railOffR, railOffL, medianOff;
            public Rect box;
            public int N => p.Length;
        }

        public static readonly List<Way> Ways = new List<Way>();
        public static Way Peri, A1, PortBridge;
        struct SignSpot { public Way w; public float s; public int side; public string text; }
        static readonly List<SignSpot> signs = new List<SignSpot>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Ways.Clear(); signs.Clear(); ready = false; Peri = A1 = PortBridge = null; }

        // ---------------- Tracé ----------------

        public static void Plan()
        {
            Ways.Clear(); signs.Clear(); ready = false;
            if (!Island.Planned) return;
            float total = CityGrid.Total, k = total / 220f;

            // Le Périphérique : un rectangle aux coins arrondis, à ~38 m de la ville (sens horaire)
            Peri = NewWay("Peripherique", RoundRect(-38f * k, -42f * k, total + 38f * k, total + 30f * k, 38f * k, 2.5f), Half, true, true);

            // L'A1 : du sud-ouest de la ville, tout le tour de l'île, puis le pont de l'aéroport
            Vector2 B = Island.AirC + new Vector2(0f, 12f);          // le centre des installations de l'aéroport
            Vector2 round = B + new Vector2(-70f, -100f);             // le rond-point devant l'aérogare
            Vector2[] ctrl =
            {
                V(-80, -48), V(-125, -54), V(-168, -82), V(-188, -140), V(-192, -210), V(-176, -268), V(-138, -312), V(-112, -345),
                V(-104, -385), V(-98, -430), V(-70, -462), V(-25, -487), V(35, -500), V(90, -500), V(140, -494), V(188, -470),
                V(222, -444), V(255, -410), V(290, -373), V(330, -330), V(375, -312), V(420, -306), V(452, -296), V(458, -265),
                V(455, -235), V(455, -215), V(458, -150), V(465, -80), V(468, -10), V(462, 45), V(440, 78), V(400, 88),
                V(356, 99), V(325, 128), V(310, 170), V(305, 230), V(325, 290), V(362, 340), V(410, 420), V(450, 485),
            };
            for (int i = 0; i < ctrl.Length; i++) ctrl[i] *= k;
            var a1 = new List<Vector2>(ctrl) { round + new Vector2(-40f, -8f), round + new Vector2(-15f, -2f) };
            A1 = NewWay("A1", CoastRoads.Smooth(a1.ToArray(), 2.5f), Half, false, true);

            // Le Pont du Port : de la Corniche (au nord de la ville) à la pointe ouest de l'île de l'aéroport
            Vector2 portStart = Nearest(CoastRoads.Roads[0].pts, new Vector2(215f, 365f) * k);
            Vector2 tip = Island.AirShore(new Vector2(Island.AirC.x - 400f, Island.AirC.y), 30f);
            PortBridge = NewWay("Pont du Port", CoastRoads.Smooth(new[] { portStart, portStart + new Vector2(2f, 24f), new Vector2(265f, 470f) * k, tip + new Vector2(-30f, -10f), tip }, 2.5f), 6.5f, false, false);

            // Les routes de l'île de l'aéroport : du pont à l'aérogare, le rond-point et le parvis
            CoastRoads.Circles.Add((round, 14f));
            var isle = CoastRoads.Smooth(new[] { tip, tip + new Vector2(35f, -20f), B + new Vector2(-190f, -70f), B + new Vector2(-122f, -82f), round + new Vector2(-15f, 4f), round }, 3f);
            CoastRoads.Roads.Add((isle, 5.5f));
            CoastRoads.Roads.Add((new[] { round, round + new Vector2(0f, 14f) }, 5.5f));

            // Les hauteurs : ponts au-dessus des routes croisées, viaducs au-dessus de la mer
            Profile(Peri, 0.08f, Crossings(Peri, 0f), null);
            Profile(A1, 0.10f, Crossings(A1, 0f), new List<(float, float)> { (A1.len, CityTerrain.Height(A1.p[A1.N - 1].x, A1.p[A1.N - 1].y)) });
            Profile(PortBridge, 0.08f, Crossings(PortBridge, 12f), new List<(float, float)>
            {
                (0f, CityTerrain.Height(portStart.x, portStart.y)), (PortBridge.len, CityTerrain.Height(tip.x, tip.y)),
            });

            // Les échangeurs du Périphérique (σ = +1 : côté ville)
            Interchange(Peri, CoastRoads.Roads[1].pts, "Porte de l'Ouest", 18f, 25f);
            Interchange(Peri, CoastRoads.Roads[2].pts, "Porte du Nord", 18f, 25f);
            Interchange(Peri, Districts.Contreforts, "Porte des Contreforts", 18f, 25f);
            // Les échangeurs de l'A1
            Interchange(A1, Districts.Cubieres, "Pointe-aux-Blocs - Les Cubieres", 20f, 20f);
            Interchange(A1, Districts.AccessBlocPlage, "Bloc-Plage", 20f, 20f);
            Interchange(A1, Districts.AccessSaintCube, "Saint-Cube-les-Bains", 20f, 20f);
            Interchange(A1, Districts.PlateauSouth, "Les Hauts de l'Est", 20f, 20f);

            // Échangeur Ouest : le début de l'A1 se sépare en deux branches qui rejoignent le Périphérique
            Vector2 d0 = (A1.p[1] - A1.p[0]).normalized, n0 = new Vector2(d0.y, -d0.x);
            float sw = NearestS(Peri, new Vector2(-38f * k, 6f * k)), ss = NearestS(Peri, new Vector2(22f * k, -42f * k));
            Link("Echangeur Ouest (nord)", A1, 0f, n0 * 1f, 3.8f, -d0, Peri, sw, -1, +1);
            Link("Echangeur Ouest (sud)", A1, 0f, -n0 * 1f, 3.8f, -d0, Peri, ss, -1, -1);
            MedianGap(A1, 0f, 35f);
            MedianGap(A1, A1.len, 25f);
            Sign(Peri, ss + 70f, -1, "A1  Pointe-aux-Blocs\nBloc-Plage");
            Sign(A1, 90f, -1, "Peripherique\nBlockburg");

            // Échangeur Est : deux branches entre l'A1 (à l'est) et le Périphérique ; l'A1 continue vers l'aéroport
            float sq = NearestS(A1, new Vector2(312f, 165f) * k);
            Vector2 qd = Dir(A1, Index(A1, sq)), qn = new Vector2(qd.y, -qd.x);
            float en = NearestS(Peri, new Vector2(total + 38f * k, 205f * k)), es = NearestS(Peri, new Vector2(total + 38f * k, 125f * k));
            Link("Echangeur Est (nord)", A1, sq, -qn * (Half - 3f), 0f, -qn, Peri, en, -1, -1);
            Link("Echangeur Est (sud)", A1, sq, -qn * (Half - 3f), 0f, -qn, Peri, es, -1, +1);
            Sign(Peri, en - 80f, -1, "A1  Aeroport\nSaint-Cube");
            Sign(A1, sq - 110f, 1, "Aeroport\nPeripherique");

            // Les chemins de terre ne traversent pas les autoroutes
            for (int i = CoastRoads.Paths.Count - 1; i >= 0; i--)
            {
                var kept = ClipAway(CoastRoads.Paths[i], 17f);
                if (kept == null) CoastRoads.Paths.RemoveAt(i); else CoastRoads.Paths[i] = kept;
            }

            BuildShape();
        }

        static Vector2 V(float x, float z) => new Vector2(x, z);

        static Way NewWay(string name, Vector2[] pts, float half, bool loop, bool median)
        {
            var w = new Way { name = name, p = pts, half = half, loop = loop, median = median };
            int n = pts.Length;
            w.s = new float[n];
            for (int i = 1; i < n; i++) w.s[i] = w.s[i - 1] + (pts[i] - pts[i - 1]).magnitude;
            w.len = w.s[n - 1] + (loop ? (pts[0] - pts[n - 1]).magnitude : 0f);
            w.d = new float[n]; w.g = new float[n];
            w.railOffR = new bool[n]; w.railOffL = new bool[n]; w.medianOff = new bool[n];
            Vector2 mn = pts[0], mx = pts[0];
            foreach (var q in pts) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); }
            w.box = Rect.MinMaxRect(mn.x, mn.y, mx.x, mx.y);
            Ways.Add(w);
            return w;
        }

        static Vector2[] RoundRect(float x0, float z0, float x1, float z1, float r, float step)
        {
            var pts = new List<Vector2>();
            void Seg(Vector2 a, Vector2 b)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / step));
                for (int i = 0; i < n; i++) pts.Add(Vector2.Lerp(a, b, i / (float)n));
            }
            void Arc(Vector2 c, float a0, float a1)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(a1 - a0) * r / step));
                for (int i = 0; i < n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n); pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            }
            float h = Mathf.PI / 2f;
            Seg(new Vector2(x0, z0 + r), new Vector2(x0, z1 - r)); Arc(new Vector2(x0 + r, z1 - r), Mathf.PI, h);
            Seg(new Vector2(x0 + r, z1), new Vector2(x1 - r, z1)); Arc(new Vector2(x1 - r, z1 - r), h, 0f);
            Seg(new Vector2(x1, z1 - r), new Vector2(x1, z0 + r)); Arc(new Vector2(x1 - r, z0 + r), 0f, -h);
            Seg(new Vector2(x1 - r, z0), new Vector2(x0 + r, z0)); Arc(new Vector2(x0 + r, z0 + r), -h, -Mathf.PI);
            return pts.ToArray();
        }

        // ---------------- Outils sur un tracé ----------------

        static int Wrap(Way w, int i) => w.loop ? ((i % w.N) + w.N) % w.N : Mathf.Clamp(i, 0, w.N - 1);

        static Vector2 Dir(Way w, int i)
        {
            Vector2 a = w.p[Wrap(w, i - 1)], b = w.p[Wrap(w, i + 1)];
            if (!w.loop && i <= 0) a = w.p[0];
            if (!w.loop && i >= w.N - 1) b = w.p[w.N - 1];
            return (b - a).normalized;
        }

        static float SDist(Way w, float a, float b)
        {
            float d = Mathf.Abs(a - b);
            return w.loop ? Mathf.Min(d, w.len - d) : d;
        }

        static float WrapS(Way w, float s) => w.loop ? Mathf.Repeat(s, w.len) : Mathf.Clamp(s, 0f, w.len);

        static int Index(Way w, float s)
        {
            s = WrapS(w, s);
            int lo = 0, hi = w.N - 1;
            while (lo < hi) { int m = (lo + hi + 1) / 2; if (w.s[m] <= s) lo = m; else hi = m - 1; }
            return lo;
        }

        /// <summary>Position, direction et hauteur de la chaussée à la distance s.</summary>
        static void At(Way w, float s, out Vector2 pos, out Vector2 dir, out float deck)
        {
            s = WrapS(w, s);
            int i = Index(w, s), j = Wrap(w, i + 1);
            float segEnd = j == 0 && w.loop ? w.len : w.s[j];
            float u = j == i ? 0f : Mathf.Clamp01((s - w.s[i]) / Mathf.Max(0.001f, segEnd - w.s[i]));
            pos = Vector2.Lerp(w.p[i], w.p[j], u);
            dir = Vector2.Lerp(Dir(w, i), Dir(w, j), u).normalized;
            deck = Mathf.Lerp(w.d[i], w.d[j], u);
        }

        static float NearestS(Way w, Vector2 q)
        {
            int best = 0; float b = float.MaxValue;
            for (int i = 0; i < w.N; i++) { float d = (w.p[i] - q).sqrMagnitude; if (d < b) { b = d; best = i; } }
            return w.s[best];
        }

        static Vector2 Nearest(Vector2[] pts, Vector2 q)
        {
            Vector2 best = pts[0]; float b = float.MaxValue;
            foreach (var p in pts) { float d = (p - q).sqrMagnitude; if (d < b) { b = d; best = p; } }
            return best;
        }

        static Vector2 ClosestOn(Vector2[] pts, Vector2 q)
        {
            Vector2 best = pts[0]; float b = float.MaxValue;
            for (int k = 0; k < pts.Length - 1; k++)
            {
                Vector2 a = pts[k], ab = pts[k + 1] - a;
                float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                Vector2 c = a + ab * u;
                float d = (c - q).sqrMagnitude;
                if (d < b) { b = d; best = c; }
            }
            return best;
        }

        /// <summary>Distance du point à l'axe d'un tracé.</summary>
        public static float DistTo(Way w, Vector2 q)
        {
            float best = float.MaxValue;
            int segs = w.loop ? w.N : w.N - 1;
            for (int i = 0; i < segs; i++)
            {
                Vector2 a = w.p[i], ab = w.p[Wrap(w, i + 1)] - a;
                float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                best = Mathf.Min(best, (a + ab * u - q).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Une autoroute (ou une bretelle) passe-t-elle à moins de « margin » m du bord de sa chaussée ?</summary>
        public static bool Near(Vector2 q, float margin)
        {
            foreach (var w in Ways)
            {
                float m = w.half + margin;
                if (q.x < w.box.xMin - m || q.x > w.box.xMax + m || q.y < w.box.yMin - m || q.y > w.box.yMax + m) continue;
                if (DistTo(w, q) < m) return true;
            }
            return false;
        }

        /// <summary>Où le tracé croise-t-il les routes (et à quelle hauteur faut-il passer au-dessus) ?</summary>
        static List<(float s, float need)> Crossings(Way w, float skipStart)
        {
            var list = new List<(float, float)>();
            int segs = w.loop ? w.N : w.N - 1;
            foreach (var (pts, half) in CoastRoads.Roads)
            {
                for (int i = 0; i < segs; i++)
                {
                    Vector2 a = w.p[i], r = w.p[Wrap(w, i + 1)] - a;
                    for (int j = 0; j < pts.Length - 1; j++)
                    {
                        Vector2 c = pts[j], sv = pts[j + 1] - c;
                        float den = r.x * sv.y - r.y * sv.x;
                        if (Mathf.Abs(den) < 1e-6f) continue;
                        Vector2 ac = c - a;
                        float t = (ac.x * sv.y - ac.y * sv.x) / den, u = (ac.x * r.y - ac.y * r.x) / den;
                        if (t < 0f || t > 1f || u < 0f || u > 1f) continue;
                        float s = w.s[i] + t * r.magnitude;
                        if (!w.loop && s < skipStart) continue;
                        Vector2 x = a + r * t;
                        // Le pont passe au-dessus du sol le plus haut de la route aux abords (elle n'a pas à plonger dessous)
                        float top = CityTerrain.Height(x.x, x.y);
                        foreach (var q in pts) if ((q - x).sqrMagnitude < 35f * 35f) top = Mathf.Max(top, CityTerrain.Height(q.x, q.y));
                        list.Add((s, top + Clearance));
                    }
                }
            }
            return list;
        }

        // ---------------- Profil en long ----------------

        /// <summary>
        /// La hauteur de la chaussée : le sol lissé (pente limitée, on comble les creux étroits), relevé
        /// au-dessus des routes croisées et de la mer, et calé sur les points imposés (pins).
        /// </summary>
        static void Profile(Way w, float G, List<(float s, float need)> humps, List<(float s, float h)> pins)
        {
            int n = w.N;
            var g = w.g;
            for (int i = 0; i < n; i++) g[i] = CityTerrain.Height(w.p[i].x, w.p[i].y);
            // 1) On comble les creux de moins de ~80 m (ravins) : la chaussée reste au niveau des bords
            const int W = 32;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float l = float.MinValue, r = float.MinValue;
                for (int j = i - W; j <= i; j++) if (w.loop || j >= 0) l = Mathf.Max(l, g[Wrap(w, j)]);
                for (int j = i; j <= i + W; j++) if (w.loop || j < n) r = Mathf.Max(r, g[Wrap(w, j)]);
                d[i] = Mathf.Max(g[i], Mathf.Min(l, r));
            }
            // 2) Lissage (moyenne glissante sur ~100 m)
            for (int pass = 0; pass < 2; pass++)
            {
                var e = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float sum = 0f; int c = 0;
                    for (int j = i - 20; j <= i + 20; j++) { if (!w.loop && (j < 0 || j >= n)) continue; sum += d[Wrap(w, j)]; c++; }
                    e[i] = sum / c;
                }
                d = e;
            }
            // 3) Pente limitée : moyenne d'une enveloppe « talus » et d'une enveloppe « tranchée »
            float[] Env(bool up)
            {
                var o = (float[])d.Clone();
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 1; i < n + (w.loop ? n : 0); i++)
                    {
                        int a = Wrap(w, i - 1), b = Wrap(w, i);
                        float m = G * (w.p[b] - w.p[a]).magnitude;
                        o[b] = up ? Mathf.Max(o[b], o[a] - m) : Mathf.Min(o[b], o[a] + m);
                    }
                    for (int i = n - 2 + (w.loop ? n : 0); i >= 0; i--)
                    {
                        int a = Wrap(w, i + 1), b = Wrap(w, i);
                        float m = G * (w.p[b] - w.p[a]).magnitude;
                        o[b] = up ? Mathf.Max(o[b], o[a] - m) : Mathf.Min(o[b], o[a] + m);
                    }
                }
                return o;
            }
            var U = Env(true); var L = Env(false);
            for (int i = 0; i < n; i++) d[i] = (U[i] + L[i]) * 0.5f;
            // 4) Au-dessus de la mer : au moins 10 m (les bateaux passent dessous)
            var all = new List<(float s, float need)>(humps);
            for (int i = 0; i < n; i++) if (g[i] < Island.SeaLevel + 0.5f) all.Add((w.s[i], Island.SeaLevel + 10f));
            foreach (var (sc, need) in all)
                for (int i = 0; i < n; i++) d[i] = Mathf.Max(d[i], need - G * SDist(w, w.s[i], sc));
            // 5) Les points imposés (raccords)
            if (pins != null)
                foreach (var (sp, h) in pins)
                    for (int i = 0; i < n; i++)
                    {
                        float m = G * SDist(w, w.s[i], sp);
                        d[i] = Mathf.Clamp(d[i], h - m, h + m);
                    }
            w.d = d;
        }

        // ---------------- Échangeurs et bretelles ----------------

        /// <summary>
        /// Un échangeur en losange : l'autoroute passe au-dessus de la route ; de chaque côté, une bretelle de sortie
        /// et une d'entrée longent l'autoroute puis descendent jusqu'à la route.
        /// oPlus / oMinus : écart des bretelles côté droit (σ = +1) et gauche.
        /// </summary>
        static void Interchange(Way w, Vector2[] road, string name, float oPlus, float oMinus)
        {
            if (road == null || road.Length < 2) return;
            float sc = -1f;
            int segs = w.loop ? w.N : w.N - 1;
            for (int i = 0; i < segs && sc < 0f; i++)
            {
                Vector2 a = w.p[i], r = w.p[Wrap(w, i + 1)] - a;
                for (int j = 0; j < road.Length - 1; j++)
                {
                    Vector2 c = road[j], sv = road[j + 1] - c;
                    float den = r.x * sv.y - r.y * sv.x;
                    if (Mathf.Abs(den) < 1e-6f) continue;
                    Vector2 ac = c - a;
                    float t = (ac.x * sv.y - ac.y * sv.x) / den, u = (ac.x * r.y - ac.y * r.x) / den;
                    if (t < 0f || t > 1f || u < 0f || u > 1f) continue;
                    sc = w.s[i] + t * r.magnitude;
                    break;
                }
            }
            if (sc < 0f) return;
            foreach (int sigma in new[] { 1, -1 })
                foreach (int tau in new[] { 1, -1 })
                    Ramp(w, sc, road, sigma, tau, sigma > 0 ? oPlus : oMinus, name);
            // Les panneaux, un peu avant les sorties (on roule à droite)
            Sign(w, sc - RampLength - 30f, 1, "Sortie\n" + name);
            Sign(w, sc + RampLength + 30f, -1, "Sortie\n" + name);
        }

        static void Ramp(Way w, float sc, Vector2[] road, int sigma, int tau, float o1, string name)
        {
            float o0 = w.half - RampHalf + 0.3f;
            float s0 = sc + tau * RampLength;
            if (!w.loop && (s0 < 5f || s0 > w.len - 5f)) return;
            var pts = new List<Vector2>(); var us = new List<float>();
            float best = float.MaxValue;
            for (float u = 0f; u <= RampLength + 40f; u += 2.5f)
            {
                At(w, s0 - tau * u, out Vector2 pos, out Vector2 dir, out _);
                Vector2 n = new Vector2(dir.y, -dir.x);
                float o = Mathf.Lerp(o0, o1, Mathf.SmoothStep(0f, 1f, u / Taper));
                Vector2 q = pos + n * sigma * o;
                float dist = CoastRoads.DistToPolyline(q, road);
                if (u > Taper && dist > best + 0.3f) break;      // on a dépassé la route
                pts.Add(q); us.Add(u);
                best = Mathf.Min(best, dist);
                if (dist < 1.5f) break;
            }
            if (pts.Count < 6) return;
            // Une bretelle qui couperait une autre route en chemin (à niveau) : on y renonce
            float acc = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                acc += (pts[i] - pts[i - 1]).magnitude;
                if (us[i] < Taper * 0.5f || CoastRoads.DistToPolyline(pts[i], road) < 12f) continue;
                foreach (var (op, oh) in CoastRoads.Roads)
                    if (op != road && CoastRoads.DistToPolyline(pts[i], op) < oh + RampHalf + 1f) return;
            }
            Vector2 end = ClosestOn(road, pts[pts.Count - 1]);
            pts.Add(end); us.Add(us[us.Count - 1] + (end - pts[pts.Count - 2]).magnitude);
            var r = NewWay("Bretelle " + name, pts.ToArray(), RampHalf, false, false);
            r.ramp = true; r.lift = 0.09f;
            // Hauteur : collée à l'autoroute tant qu'elle s'en écarte, puis descente régulière jusqu'à la route
            At(w, s0 - tau * Taper, out _, out _, out float hT);
            float hEnd = CityTerrain.Height(end.x, end.y);
            float lenAfter = Mathf.Max(1f, r.len - Taper);
            r.exit = true; r.exitTop = hT;
            for (int i = 0; i < r.N; i++)
            {
                r.g[i] = CityTerrain.Height(r.p[i].x, r.p[i].y);
                if (us[i] <= Taper) { At(w, s0 - tau * us[i], out _, out _, out float hd); r.d[i] = hd; }
                else r.d[i] = Mathf.Lerp(hT, hEnd, Mathf.SmoothStep(0f, 1f, (r.s[i] - Taper) / lenAfter));
            }
            // Pas de glissière là où la bretelle se détache (ni sur l'autoroute, ni sur la bretelle), ni au carrefour
            int rampSide = sigma * tau;      // côté de la bretelle qui regarde l'autoroute (+1 : droite)
            for (int i = 0; i < r.N; i++)
            {
                if (r.s[i] < Taper + 8f) { if (rampSide > 0) r.railOffR[i] = true; else r.railOffL[i] = true; }
                if (r.s[i] > r.len - 12f) r.railOffR[i] = r.railOffL[i] = true;
            }
            RailGap(w, s0 + tau * 3f, s0 - tau * (Taper + 8f), sigma);
        }

        /// <summary>Supprime la glissière du côté « side » entre s0 et s1.</summary>
        static void RailGap(Way w, float s0, float s1, int side)
        {
            float a = Mathf.Min(s0, s1), b = Mathf.Max(s0, s1);
            for (int i = 0; i < w.N; i++)
            {
                float s = w.s[i];
                bool inside = s >= a && s <= b;
                if (w.loop && !inside) inside = (s + w.len >= a && s + w.len <= b) || (s - w.len >= a && s - w.len <= b);
                if (!inside) continue;
                if (side > 0) w.railOffR[i] = true; else w.railOffL[i] = true;
            }
        }

        static void MedianGap(Way w, float s, float half)
        {
            for (int i = 0; i < w.N; i++) if (SDist(w, w.s[i], s) < half) w.medianOff[i] = true;
        }

        /// <summary>
        /// Une branche d'échangeur entre deux autoroutes : elle part de a (à sa, décalée de offA, direction tanA),
        /// et rejoint b à sb, sur son côté sideB, en roulant dans le sens dirB (+1 : sens du tracé).
        /// </summary>
        static void Link(string name, Way a, float sa, Vector2 offA, float extra, Vector2 tanA, Way b, float sb, int sideB, int dirB)
        {
            At(a, sa, out Vector2 pa, out Vector2 da, out float ha);
            At(b, sb, out Vector2 pb, out Vector2 db, out float hb);
            Vector2 nb = new Vector2(db.y, -db.x);
            Vector2 P0 = pa + offA.normalized * (offA.magnitude + extra) + tanA * 2f;
            Vector2 P3 = pb + nb * sideB * (b.half - RampHalf + 0.3f);
            Vector2 tanB = db * dirB;
            float chord = (P3 - P0).magnitude;
            Vector2 P1 = P0 + tanA * chord * 0.45f, P2 = P3 - tanB * chord * 0.45f;
            var raw = new List<Vector2>();
            for (int i = 0; i <= 200; i++)
            {
                float t = i / 200f, mt = 1f - t;
                raw.Add(mt * mt * mt * P0 + 3f * mt * mt * t * P1 + 3f * mt * t * t * P2 + t * t * t * P3);
            }
            var pts = new List<Vector2> { raw[0] };
            float acc = 0f;
            for (int i = 1; i < raw.Count; i++)
            {
                acc += (raw[i] - raw[i - 1]).magnitude;
                if (acc >= 2.5f || i == raw.Count - 1) { pts.Add(raw[i]); acc = 0f; }
            }
            var l = NewWay(name, pts.ToArray(), RampHalf, false, false);
            l.ramp = true; l.lift = 0.09f - 0.005f * (linkCount++ % 2);
            for (int i = 0; i < l.N; i++)
            {
                l.g[i] = CityTerrain.Height(l.p[i].x, l.p[i].y);
                l.d[i] = Mathf.Lerp(ha, hb, Mathf.SmoothStep(0f, 1f, l.s[i] / l.len));
                if (l.s[i] < 25f || l.s[i] > l.len - 25f) l.railOffR[i] = l.railOffL[i] = true;
            }
            // Les deux autoroutes s'ouvrent pour laisser passer la branche (glissières et muret central)
            float sideA = Vector2.Dot(offA, new Vector2(da.y, -da.x)) >= 0f ? 1 : -1;
            RailGap(a, sa - 30f, sa + 30f, (int)sideA);
            if (sa < 1f) { RailGap(a, 0f, 30f, 1); RailGap(a, 0f, 30f, -1); }
            MedianGap(a, sa, 30f);
            RailGap(b, sb - 30f, sb + 30f, sideB);
            MedianGap(b, sb, 30f);
        }

        static int linkCount;

        static void Sign(Way w, float s, int side, string text)
        {
            if (!w.loop && (s < 0f || s > w.len)) return;
            signs.Add(new SignSpot { w = w, s = WrapS(w, s), side = side, text = text });
        }

        /// <summary>Garde le plus long morceau d'un chemin qui reste loin des autoroutes.</summary>
        static Vector2[] ClipAway(Vector2[] pts, float margin)
        {
            int bestS = -1, bestE = -1, s = -1;
            for (int i = 0; i <= pts.Length; i++)
            {
                bool ok = i < pts.Length && !Near(pts[i], margin);
                if (ok && s < 0) s = i;
                if (!ok && s >= 0) { if (i - s > bestE - bestS) { bestS = s; bestE = i; } s = -1; }
            }
            if (bestS < 0 || bestE - bestS < 4) return null;
            var o = new Vector2[bestE - bestS];
            System.Array.Copy(pts, bestS, o, 0, o.Length);
            return o;
        }

        // ---------------- Le sol remodelé (talus et tranchées) ----------------

        const float Cell = 2f;
        static bool ready;
        static float gx0, gz0;
        static int gw, gh;
        static float[] gW, gT;

        /// <summary>
        /// Le sol autour des autoroutes : relevé (talus) ou creusé (tranchée) jusqu'à la chaussée, puis il rejoint
        /// le relief en pente douce. Là où la chaussée est haute (pont, viaduc), on ne touche à rien.
        /// </summary>
        public static float Shape(float x, float z, float h)
        {
            if (!ready) return h;
            float fx = (x - gx0) / Cell - 0.5f, fz = (z - gz0) / Cell - 0.5f;
            int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz);
            if (ix < 0 || iz < 0 || ix >= gw - 1 || iz >= gh - 1) return h;
            float u = fx - ix, v = fz - iz;
            float W = 0f, WT = 0f;
            void Add(int cx, int cz, float b)
            {
                int c = cz * gw + cx;
                float w = gW[c] * b;
                W += w; WT += w * gT[c];
            }
            Add(ix, iz, (1f - u) * (1f - v)); Add(ix + 1, iz, u * (1f - v));
            Add(ix, iz + 1, (1f - u) * v); Add(ix + 1, iz + 1, u * v);
            if (W < 0.001f) return h;
            return Mathf.Lerp(h, WT / W, Mathf.Clamp01(W));
        }

        /// <summary>
        /// Une fois les routes terrassées : chaque bretelle descend exactement jusqu'à la chaussée de la route
        /// qu'elle rejoint (et non plus jusqu'au terrain d'origine).
        /// </summary>
        public static void RefitRamps()
        {
            foreach (var r in Ways)
            {
                if (!r.exit) continue;
                if (!RoadGrade.HeightOnRoads(r.p[r.N - 1], RampHalf + 8f, out float hEnd)) continue;
                float lenAfter = Mathf.Max(1f, r.len - Taper);
                for (int i = 0; i < r.N; i++)
                    if (r.s[i] > Taper) r.d[i] = Mathf.Lerp(r.exitTop, hEnd, Mathf.SmoothStep(0f, 1f, (r.s[i] - Taper) / lenAfter));
            }
        }

        /// <summary>Recalcule le sol des autoroutes une fois toutes les routes connues (elles passent dessous, dans une tranchée du talus).</summary>
        public static void RebuildShape() { if (Ways.Count > 0) BuildShape(); }

        static void BuildShape()
        {
            ready = false;
            Vector2 mn = new Vector2(float.MaxValue, float.MaxValue), mx = -mn;
            foreach (var w in Ways) { mn = Vector2.Min(mn, w.box.min); mx = Vector2.Max(mx, w.box.max); }
            mn -= Vector2.one * 45f; mx += Vector2.one * 45f;
            gx0 = mn.x; gz0 = mn.y;
            gw = Mathf.CeilToInt((mx.x - mn.x) / Cell) + 1; gh = Mathf.CeilToInt((mx.y - mn.y) / Cell) + 1;
            gW = new float[gw * gh]; gT = new float[gw * gh];
            float total = CityGrid.Total;
            // Les routes qui passent sous l'autoroute : le talus s'ouvre pour elles (distance au bord de chaque route)
            var clear = new float[gw * gh];
            for (int c = 0; c < clear.Length; c++) clear[c] = 99f;
            foreach (var (pts, half) in CoastRoads.Roads)
                for (int k = 0; k < pts.Length - 1; k++)
                {
                    Vector2 a = pts[k], ab = pts[k + 1] - a;
                    float L2 = Mathf.Max(0.0001f, ab.sqrMagnitude), R = half + 7f;
                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, pts[k + 1].x) - R - gx0) / Cell), x1 = Mathf.CeilToInt((Mathf.Max(a.x, pts[k + 1].x) + R - gx0) / Cell);
                    int z0 = Mathf.FloorToInt((Mathf.Min(a.y, pts[k + 1].y) - R - gz0) / Cell), z1 = Mathf.CeilToInt((Mathf.Max(a.y, pts[k + 1].y) + R - gz0) / Cell);
                    for (int cz = Mathf.Max(0, z0); cz <= Mathf.Min(gh - 1, z1); cz++)
                        for (int cx = Mathf.Max(0, x0); cx <= Mathf.Min(gw - 1, x1); cx++)
                        {
                            Vector2 q = new Vector2(gx0 + (cx + 0.5f) * Cell, gz0 + (cz + 0.5f) * Cell);
                            float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / L2);
                            float e = (a + ab * u - q).magnitude - half;
                            int c = cz * gw + cx;
                            if (e < clear[c]) clear[c] = e;
                        }
                }
            foreach (var w in Ways)
            {
                int segs = w.loop ? w.N : w.N - 1;
                for (int i = 0; i < segs; i++)
                {
                    int j = Wrap(w, i + 1);
                    float f = Mathf.Max(w.d[i] - w.g[i], w.d[j] - w.g[j]);
                    if (f > 6f) continue;                                  // pont ou viaduc : le sol reste tel quel
                    float wf = f > 3f ? (6f - f) / 3f : 1f;
                    float cut = Mathf.Max(0f, Mathf.Max(w.g[i] - w.d[i], w.g[j] - w.d[j]));
                    float core = w.half + 2.5f, blend = Mathf.Clamp(Mathf.Max(cut, Mathf.Max(f, 0f)) * 1.5f + 6f, 8f, 26f);
                    float R = core + blend;
                    Vector2 a = w.p[i], ab = w.p[j] - a;
                    float L2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, w.p[j].x) - R - gx0) / Cell), x1 = Mathf.CeilToInt((Mathf.Max(a.x, w.p[j].x) + R - gx0) / Cell);
                    int z0 = Mathf.FloorToInt((Mathf.Min(a.y, w.p[j].y) - R - gz0) / Cell), z1 = Mathf.CeilToInt((Mathf.Max(a.y, w.p[j].y) + R - gz0) / Cell);
                    for (int cz = Mathf.Max(0, z0); cz <= Mathf.Min(gh - 1, z1); cz++)
                        for (int cx = Mathf.Max(0, x0); cx <= Mathf.Min(gw - 1, x1); cx++)
                        {
                            Vector2 q = new Vector2(gx0 + (cx + 0.5f) * Cell, gz0 + (cz + 0.5f) * Cell);
                            // Jamais dans la ville (et en douceur à son bord)
                            float kx = Mathf.Max(-8f - q.x, 0f, q.x - total - 8f), kz = Mathf.Max(-30f - q.y, 0f, q.y - total - 8f);
                            float dk = Mathf.Sqrt(kx * kx + kz * kz);
                            if (dk <= 0f) continue;
                            float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / L2);
                            float r = (a + ab * u - q).magnitude;
                            if (r > R) continue;
                            int c = cz * gw + cx;
                            // Une route croise ici (sous un pont) : on ne la recouvre pas (bretelles exceptées : elles y descendent)
                            bool rampEnd = w.ramp && (q - w.p[w.N - 1]).sqrMagnitude < 18f * 18f;
                            float open = rampEnd ? 1f : Mathf.SmoothStep(0f, 1f, (clear[c] - 1.5f) / 5f);
                            float wt = (r <= core ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (r - core) / blend)) * wf * Mathf.SmoothStep(0f, 1f, dk / 10f) * open;
                            if (wt > gW[c]) { gW[c] = wt; gT[c] = Mathf.Lerp(w.d[i], w.d[j], u) - 0.15f; }
                        }
                }
            }
            ready = true;
        }

        // ---------------- Construction ----------------

        static Material asphalt, rampAsphalt, concrete, pier, paint, lampMat, blue;

        public static void Build(Transform parent)
        {
            if (Ways.Count == 0) return;
            var root = new GameObject("Autoroutes").transform;
            root.SetParent(parent, false);
            asphalt = VoxelKit.Solid(VoxelKit.Hex("#3B3F47"), 0.3f);
            rampAsphalt = VoxelKit.Solid(VoxelKit.Hex("#41454E"), 0.3f);
            concrete = VoxelKit.Solid(VoxelKit.Hex("#C9C4BA"));
            pier = VoxelKit.Solid(VoxelKit.Hex("#A9A49C"));
            paint = VoxelKit.Solid(VoxelKit.Hex("#F2F2EC"));
            lampMat = VoxelKit.Glow(VoxelKit.Hex("#FFE6A8"), 2.2f);
            blue = VoxelKit.Solid(VoxelKit.Hex("#2F6FDE"));
            foreach (var w in Ways) BuildWay(root, w);
            foreach (var sg in signs) BuildSign(root, sg);
        }

        static void BuildWay(Transform parent, Way w)
        {
            var t = new GameObject(w.name).transform;
            t.SetParent(parent, false);
            int n = w.N, segs = w.loop ? n : n - 1;
            var dirs = new Vector2[n]; var nrm = new Vector2[n];
            for (int i = 0; i < n; i++) { dirs[i] = Dir(w, i); nrm[i] = new Vector2(dirs[i].y, -dirs[i].x); }
            float Y(int i) => w.d[i] + w.lift;
            Vector3 P(int i, float off, float y) { Vector2 q = w.p[i] + nrm[i] * off; return new Vector3(q.x, y, q.y); }
            float GroundAt(int i, float off) { Vector2 q = w.p[i] + nrm[i] * off; return CityTerrain.Height(q.x, q.y); }
            var elevated = new bool[n];
            for (int i = 0; i < n; i++)
                elevated[i] = w.d[i] - Mathf.Min(GroundAt(i, w.half), Mathf.Min(GroundAt(i, -w.half), GroundAt(i, 0f))) > 1.3f;

            // La chaussée
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i < n; i++)
            {
                v.Add(P(i, -w.half, Y(i))); uv.Add(new Vector2(0f, w.s[i]));
                v.Add(P(i, w.half, Y(i))); uv.Add(new Vector2(1f, w.s[i]));
            }
            for (int i = 0; i < segs; i++)
            {
                int a = 2 * i, b = 2 * Wrap(w, i + 1);
                Up(v, tri, a, a + 1, b); Up(v, tri, a + 1, b + 1, b);
            }
            MeshObject(t, "Chaussee", v, uv, tri, w.ramp ? rampAsphalt : asphalt, true);

            // Les marquages (une seule pièce)
            v = new List<Vector3>(); tri = new List<int>();
            void Stripe(float off, float width, bool dashed)
            {
                for (int i = 0; i < segs; i++)
                {
                    int j = Wrap(w, i + 1);
                    if (dashed && Mathf.Repeat(w.s[i], 12f) > 4f) continue;
                    Vector3 a0 = P(i, off - width / 2f, Y(i) + 0.02f), a1 = P(i, off + width / 2f, Y(i) + 0.02f);
                    Vector3 b0 = P(j, off - width / 2f, Y(j) + 0.02f), b1 = P(j, off + width / 2f, Y(j) + 0.02f);
                    Quad(v, tri, a0, a1, b1, b0, Vector3.up);
                }
            }
            float edge = w.half - 0.45f;
            Stripe(edge, 0.22f, false); Stripe(-edge, 0.22f, false);
            if (w.median) { Stripe(0.85f, 0.18f, false); Stripe(-0.85f, 0.18f, false); float lane = (edge + 0.85f) / 2f; Stripe(lane, 0.18f, true); Stripe(-lane, 0.18f, true); }
            else if (!w.ramp) Stripe(0f, 0.18f, true);
            MeshObject(t, "Marquages", v, null, tri, paint, false);

            // Le muret central, les glissières (là où l'on pourrait tomber) et le tablier des ponts
            var cv = new List<Vector3>(); var ct = new List<int>();
            if (w.median) BoxAlong(w, nrm, cv, ct, 0f, 0.6f, i => Y(i), i => Y(i) + 0.8f, i => !w.medianOff[i], segs);
            BoxAlong(w, nrm, cv, ct, w.half + 0.2f, 0.4f, i => Y(i) - 0.05f, i => Y(i) + 0.9f, i => elevated[i] && !w.railOffR[i], segs);
            BoxAlong(w, nrm, cv, ct, -w.half - 0.2f, 0.4f, i => Y(i) - 0.05f, i => Y(i) + 0.9f, i => elevated[i] && !w.railOffL[i], segs);
            if (cv.Count > 0) MeshObject(t, "Murets", cv, null, ct, concrete, true);
            var dv = new List<Vector3>(); var dt = new List<int>();
            BoxAlong(w, nrm, dv, dt, 0f, 2f * w.half + 0.8f, i => Y(i) - 1.3f, i => Y(i) - 0.03f, i => elevated[i], segs, true);
            if (dv.Count > 0) MeshObject(t, "Tablier", dv, null, dt, concrete, false);

            // Les piles des ponts et viaducs (jamais au milieu d'une route)
            float since = 99f;
            for (int i = 0; i < segs; i++)
            {
                since += (w.p[Wrap(w, i + 1)] - w.p[i]).magnitude;
                if (since < 24f) continue;
                float ground = GroundAt(i, 0f);
                if (w.d[i] - ground < 3.2f) continue;
                Vector2 q = w.p[i];
                if (OnSomething(q, w)) continue;
                since = 0f;
                float bottom = ground - 2f, top = Y(i) - 1.3f;
                float yaw = Mathf.Atan2(dirs[i].x, dirs[i].y) * Mathf.Rad2Deg;
                var pl = VoxelKit.Cube("Pile", t, new Vector3(q.x, (bottom + top) / 2f, q.y), new Vector3(Mathf.Min(2f * w.half - 3f, 9f), top - bottom, 2.2f), pier);
                pl.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                var cap = VoxelKit.Cube("Chevetre", t, new Vector3(q.x, top - 0.45f, q.y), new Vector3(2f * w.half, 0.9f, 2.6f), pier, false);
                cap.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            // Les lampadaires sur le muret central
            if (w.median)
            {
                float acc = 0f;
                for (int i = 0; i < segs; i++)
                {
                    acc += (w.p[Wrap(w, i + 1)] - w.p[i]).magnitude;
                    if (acc < 60f || w.medianOff[i]) continue;
                    acc = 0f;
                    Vector3 b = P(i, 0f, Y(i) + 0.8f);
                    float yaw = Mathf.Atan2(dirs[i].x, dirs[i].y) * Mathf.Rad2Deg;
                    var l = new GameObject("Lampadaire").transform;
                    l.SetParent(t, false);
                    l.SetPositionAndRotation(b, Quaternion.Euler(0f, yaw, 0f));
                    VoxelKit.Cube("Mat", l, new Vector3(0f, 4.5f, 0f), new Vector3(0.22f, 9f, 0.22f), VoxelKit.Hex("#9AA0AA"), false);
                    VoxelKit.Cube("Bras", l, new Vector3(0f, 9f, 0f), new Vector3(4.6f, 0.18f, 0.25f), VoxelKit.Hex("#9AA0AA"), false);
                    VoxelKit.Cube("Lampe", l, new Vector3(2.3f, 8.85f, 0f), new Vector3(1.2f, 0.22f, 0.5f), lampMat, false);
                    VoxelKit.Cube("Lampe", l, new Vector3(-2.3f, 8.85f, 0f), new Vector3(1.2f, 0.22f, 0.5f), lampMat, false);
                }
            }
        }

        /// <summary>Une pile ici tomberait-elle sur une route, une autre autoroute ou dans la ville ?</summary>
        static bool OnSomething(Vector2 q, Way self)
        {
            float total = CityGrid.Total;
            if (q.x > -10f && q.x < total + 10f && q.y > -32f && q.y < total + 10f) return true;
            foreach (var (pts, half) in CoastRoads.Roads)
                if (CoastRoads.DistToPolyline(q, pts) < half + 3f) return true;
            foreach (var o in Ways)
            {
                if (o == self) continue;
                float m = o.half + 2.5f;
                if (q.x < o.box.xMin - m || q.x > o.box.xMax + m || q.y < o.box.yMin - m || q.y > o.box.yMax + m) continue;
                if (DistTo(o, q) < m) return true;
            }
            return false;
        }

        /// <summary>Une bande en relief (muret, glissière, tablier) le long du tracé, là où mask est vrai.</summary>
        static void BoxAlong(Way w, Vector2[] nrm, List<Vector3> v, List<int> t, float off, float width,
                             System.Func<int, float> y0, System.Func<int, float> y1, System.Func<int, bool> mask, int segs, bool bottom = false)
        {
            for (int i = 0; i < segs; i++)
            {
                int j = Wrap(w, i + 1);
                if (!mask(i) || !mask(j)) continue;
                Vector2 li = w.p[i] + nrm[i] * (off - width / 2f), ri = w.p[i] + nrm[i] * (off + width / 2f);
                Vector2 lj = w.p[j] + nrm[j] * (off - width / 2f), rj = w.p[j] + nrm[j] * (off + width / 2f);
                Vector3 L(Vector2 q, float y) => new Vector3(q.x, y, q.y);
                Vector3 outL = new Vector3(-nrm[i].x, 0f, -nrm[i].y), outR = -outL;
                Quad(v, t, L(li, y1(i)), L(ri, y1(i)), L(rj, y1(j)), L(lj, y1(j)), Vector3.up);
                Quad(v, t, L(li, y0(i)), L(li, y1(i)), L(lj, y1(j)), L(lj, y0(j)), outL);
                Quad(v, t, L(ri, y0(i)), L(ri, y1(i)), L(rj, y1(j)), L(rj, y0(j)), outR);
                if (bottom) Quad(v, t, L(li, y0(i)), L(ri, y0(i)), L(rj, y0(j)), L(lj, y0(j)), Vector3.down);
                // Les bouts (là où la bande commence ou s'arrête)
                Vector3 fwd = new Vector3(w.p[j].x - w.p[i].x, 0f, w.p[j].y - w.p[i].y);
                if (!mask(Wrap(w, i - 1)) || (!w.loop && i == 0)) Quad(v, t, L(li, y0(i)), L(ri, y0(i)), L(ri, y1(i)), L(li, y1(i)), -fwd);
                if (!mask(Wrap(w, j + 1)) || (!w.loop && j == w.N - 1)) Quad(v, t, L(lj, y0(j)), L(rj, y0(j)), L(rj, y1(j)), L(lj, y1(j)), fwd);
            }
        }

        static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            int k = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) { t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3); }
            else { t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k); t.Add(k + 3); t.Add(k + 2); }
        }

        static void Up(List<Vector3> v, List<int> tri, int a, int b, int c)
        {
            if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y >= 0f) { tri.Add(a); tri.Add(b); tri.Add(c); }
            else { tri.Add(a); tri.Add(c); tri.Add(b); }
        }

        static GameObject MeshObject(Transform parent, string name, List<Vector3> v, List<Vector2> uv, List<int> tri, Material mat, bool collider)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v);
            if (uv != null) mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
            return go;
        }

        static Font font;

        /// <summary>Un panneau bleu au-dessus de la voie de droite (portique), lisible par ceux qui arrivent.</summary>
        static void BuildSign(Transform parent, SignSpot sg)
        {
            var w = sg.w;
            At(w, sg.s, out Vector2 pos, out Vector2 dir, out float deck);
            Vector2 n = new Vector2(dir.y, -dir.x) * sg.side;
            Vector2 fwd = dir * sg.side;                       // le sens des voitures de ce côté
            float y = deck + w.lift;
            var s = new GameObject("Panneau").transform;
            s.SetParent(parent, false);
            Vector2 foot = pos + n * (w.half + 0.3f);
            s.SetPositionAndRotation(new Vector3(foot.x, y, foot.y), Quaternion.LookRotation(new Vector3(fwd.x, 0f, fwd.y)));
            // (repère local : +z = sens de circulation, -x = vers le milieu de la chaussée si side = +1)
            VoxelKit.Cube("Pied", s, new Vector3(0f, 3.4f, 0f), new Vector3(0.3f, 6.8f, 0.3f), VoxelKit.Hex("#9AA0AA"), true);
            VoxelKit.Cube("Potence", s, new Vector3(-4f, 6.6f, 0f), new Vector3(8.2f, 0.3f, 0.3f), VoxelKit.Hex("#9AA0AA"), false);
            float px = -5f;     // (on roule à droite : le panneau est au-dessus de la voie de droite)
            VoxelKit.Cube("Panneau", s, new Vector3(px, 5.6f, 0.05f), new Vector3(5.6f, 2.2f, 0.12f), blue, false);
            VoxelKit.Cube("Cadre", s, new Vector3(px, 5.6f, -0.02f), new Vector3(5.4f, 2.0f, 0.02f), VoxelKit.Hex("#F2F2EC"), false);
            VoxelKit.Cube("Fond", s, new Vector3(px, 5.6f, -0.04f), new Vector3(5.2f, 1.8f, 0.02f), blue, false);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Texte");
            go.transform.SetParent(s, false);
            go.transform.localPosition = new Vector3(px, 5.6f, -0.08f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.text = sg.text; tm.fontSize = 64; tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontStyle = FontStyle.Bold; tm.color = Color.white;
            go.GetComponent<MeshRenderer>().sharedMaterial = VoxelKit.TextMat(font);
        }
    }
}
