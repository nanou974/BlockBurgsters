using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Le profil en long des routes de l'île (hors de la ville) : comme un vrai terrassement, chaque route
    /// suit le relief lissé, sans jamais dépasser une pente raisonnable (déblais et remblais), et elle arrive
    /// exactement à la hauteur des routes qu'elle rejoint, des bretelles d'autoroute et des ronds-points.
    /// Sous les ponts d'autoroute, elle reste au niveau du sol (la hauteur libre est garantie).
    /// Le sol est ensuite remodelé autour de chaque chaussée (voir Shape, appelé par CityTerrain).
    /// </summary>
    public static class RoadGrade
    {
        const float Cell = 2f;
        static bool ready;
        static float gx0, gz0;
        static int gw, gh;
        static float[] gW, gT;

        /// <summary>Profil de chaque route (même ordre que CoastRoads.Roads).</summary>
        static readonly List<float[]> profiles = new List<float[]>();   // null : pas encore calculé
        /// <summary>Les points imposés de chaque route (pour les outils de vérification).</summary>
        public static readonly Dictionary<int, List<string>> PinLog = new Dictionary<int, List<string>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { ready = false; profiles.Clear(); gW = gT = null; }

        /// <summary>La pente maximale d'une route (la route en lacets grimpe plus fort).</summary>
        static float MaxGrade(Vector2[] pts) => pts == CoastRoads.Lacets ? 0.15f : 0.10f;

        public static void Plan()
        {
            ready = false;
            profiles.Clear(); PinLog.Clear();
            var roads = CoastRoads.Roads;
            if (roads.Count == 0) return;

            // Les ronds-points et raquettes : à plat, à la hauteur du sol en leur centre
            // (la hauteur d'un rond-point est donnée par la première route qui y passe)
            var circleH = new float[CoastRoads.Circles.Count];
            var circleSet = new bool[circleH.Length];
            for (int r = 0; r < roads.Count; r++) profiles.Add(null);

            // L'ordre : d'abord les routes déjà « tenues » (par la ville, ou par des routes déjà calées) aux deux bouts,
            // pour qu'une rue qui relie deux routes soit calée APRÈS elles (et les rejoigne à leur hauteur).
            var done = new bool[roads.Count];
            int Anchors(int r)
            {
                var p = roads[r].pts;
                if (p.Length < 2) return 0;
                int a = 0;
                foreach (var e in new[] { p[0], p[p.Length - 1] })
                {
                    bool ok = Island.DistToKeep(e.x, e.y) < 10f;
                    for (int j = 0; j < roads.Count && !ok; j++)
                        if (done[j] && j != r && CoastRoads.DistToPolyline(e, roads[j].pts) < roads[j].half + 3f) ok = true;
                    if (ok) a++;
                }
                return a;
            }
            for (int step = 0; step < roads.Count; step++)
            {
                int r = -1, best = -1;
                if (step == 0) r = 0;   // la Corniche d'abord
                else
                    for (int q = 0; q < roads.Count; q++)
                    {
                        if (done[q]) continue;
                        int a = Anchors(q);
                        if (a > best) { best = a; r = q; }
                        if (a == 2) break;
                    }
                done[r] = true;
                var (pts, half) = roads[r];
                int n = pts.Length;
                var s = new float[n];
                for (int i = 1; i < n; i++) s[i] = s[i - 1] + (pts[i] - pts[i - 1]).magnitude;
                var g = new float[n];
                for (int i = 0; i < n; i++) g[i] = CityTerrain.Height(pts[i].x, pts[i].y);
                var pins = new List<(float s, float h)>();
                var caps = new List<(float s, float h)>();
                var dbg = new List<string>();
                PinLog[r] = dbg;
                void Pin(float ps, float ph, string tag) { pins.Add((ps, ph)); dbg.Add(tag + "@" + ps.ToString("0.0") + "=" + ph.ToString("0.00")); }

                // En ville (et à son bord) : la rue garde le sol de la ville
                for (int i = 0; i < n; i++) if (Island.DistToKeep(pts[i].x, pts[i].y) < 10f) Pin(s[i], g[i], "ville");
                // Ronds-points et raquettes
                for (int c = 0; c < circleH.Length; c++)
                {
                    if (!circleSet[c]) continue;
                    var (cc, cr) = CoastRoads.Circles[c];
                    for (int i = 0; i < n; i++) if ((pts[i] - cc).magnitude < cr + 1f) Pin(s[i], circleH[c], "rond");
                }
                // Les bretelles qui arrivent sur cette route, et les autoroutes qui passent au-dessus
                foreach (var w in Highways.Ways)
                {
                    if (w.ramp)
                    {
                        Vector2 e = w.p[w.N - 1];
                        continue;   // les bretelles s'adaptent à la route (voir Highways.RefitRamps)
                    }
                    int segs = w.loop ? w.N : w.N - 1;
                    for (int i = 0; i < segs; i++)
                    {
                        Vector2 a = w.p[i], b = w.p[(i + 1) % w.N];
                        for (int k = 0; k < n - 1; k++)
                            if (Cross(a, b, pts[k], pts[k + 1], out Vector2 x, out float u))
                            {
                                float dk = Mathf.Lerp(w.d[i], w.d[(i + 1) % w.N], 0.5f);
                                float gx = CityTerrain.Height(x.x, x.y);
                                if (dk - gx > 4f)
                                {
                                    // Sous un pont : à peu près le sol moyen des abords, sans jamais dépasser la hauteur libre
                                    float sx = Mathf.Lerp(s[k], s[k + 1], u), sum = 0f; int cnt = 0;
                                    for (int q = 0; q < n; q++) if (Mathf.Abs(s[q] - sx) < 20f) { sum += g[q]; cnt++; }
                                    float around = cnt > 0 ? sum / cnt : gx;
                                    caps.Add((sx, dk - Highways.Clearance - 0.3f));
                                    dbg.Add("pont@" + sx.ToString("0.0") + "<" + (dk - Highways.Clearance).ToString("0.00"));
                                }
                            }
                    }
                }
                // Les routes déjà calées : on les rejoint à leur hauteur (bouts en T, croisements)
                for (int j = 0; j < roads.Count; j++)
                {
                    if (j == r || profiles[j] == null) continue;
                    var (pj, hj) = roads[j];
                    var dj = profiles[j];
                    var sj = Cum(pj);
                    foreach (int i in new[] { 0, n - 1 })
                        if (CoastRoads.DistToPolyline(pts[i], pj) < hj + 3f) Pin(s[i], ProfileAt(pj, sj, dj, pts[i]), "bout" + j);
                    foreach (int i in new[] { 0, pj.Length - 1 })
                        if (CoastRoads.DistToPolyline(pj[i], pts) < half + 3f) Pin(S(pts, s, pj[i]), dj[i], "arrivee" + j);
                    for (int k = 0; k < n - 1; k++)
                        for (int m = 0; m < pj.Length - 1; m++)
                            if (Cross(pts[k], pts[k + 1], pj[m], pj[m + 1], out Vector2 x, out float u))
                            {
                                float um = (x - pj[m]).magnitude / Mathf.Max(0.001f, (pj[m + 1] - pj[m]).magnitude);
                                Pin(Mathf.Lerp(s[k], s[k + 1], u), Mathf.Lerp(dj[m], dj[m + 1], um), "croise" + j);
                            }
                }
                var prof = Profile(pts, s, g, MaxGrade(pts), pins, caps, r == 0);
                profiles[r] = prof;
                for (int c = 0; c < circleH.Length; c++)
                {
                    if (circleSet[c]) continue;
                    var (cc, cr) = CoastRoads.Circles[c];
                    if (CoastRoads.DistToPolyline(cc, pts) > cr + 1f) continue;
                    circleH[c] = ProfileAt(pts, s, prof, cc);
                    circleSet[c] = true;
                }
            }
            CircleHeights = circleH; CircleSet = circleSet;
            BuildShape();
        }

        static float[] Cum(Vector2[] p)
        {
            var s = new float[p.Length];
            for (int i = 1; i < p.Length; i++) s[i] = s[i - 1] + (p[i] - p[i - 1]).magnitude;
            return s;
        }

        /// <summary>Abscisse (le long de la route) du point de la route le plus proche de q.</summary>
        static float S(Vector2[] p, float[] s, Vector2 q)
        {
            float best = float.MaxValue, bs = 0f;
            for (int k = 0; k < p.Length - 1; k++)
            {
                Vector2 a = p[k], ab = p[k + 1] - a;
                float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                float d = (a + ab * u - q).sqrMagnitude;
                if (d < best) { best = d; bs = Mathf.Lerp(s[k], s[k + 1], u); }
            }
            return bs;
        }

        static float ProfileAt(Vector2[] p, float[] s, float[] d, Vector2 q)
        {
            float sq = S(p, s, q);
            int k = 0;
            while (k < p.Length - 2 && s[k + 1] < sq) k++;
            return Mathf.Lerp(d[k], d[k + 1], Mathf.InverseLerp(s[k], s[k + 1], sq));
        }

        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 x, out float t)
        {
            x = Vector2.zero; t = 0f;
            Vector2 r = b - a, q = d - c;
            float den = r.x * q.y - r.y * q.x;
            if (Mathf.Abs(den) < 1e-5f) return false;
            float tt = ((c.x - a.x) * q.y - (c.y - a.y) * q.x) / den, u = ((c.x - a.x) * r.y - (c.y - a.y) * r.x) / den;
            if (tt < 0f || tt > 1f || u < 0f || u > 1f) return false;
            x = a + r * tt;
            t = u;   // position sur le segment (c, d)
            return true;
        }

        /// <summary>Le sol lissé, à pente limitée, calé sur les points imposés.</summary>
        static float[] Profile(Vector2[] p, float[] s, float[] g, float G, List<(float s, float h)> pins, List<(float s, float h)> caps, bool loop)
        {
            int n = p.Length;
            float len = s[n - 1];
            int Wrap(int i) => loop ? ((i % n) + n) % n : Mathf.Clamp(i, 0, n - 1);
            float SD(float a, float b) { float d = Mathf.Abs(a - b); return loop ? Mathf.Min(d, len - d) : d; }
            // 1) Lissage : moyenne glissante sur ~40 m
            var d = (float[])g.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var e = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float sum = 0f, wsum = 0f;
                    for (int j = i - 12; j <= i + 12; j++)
                    {
                        if (!loop && (j < 0 || j >= n)) continue;
                        int jj = Wrap(j);
                        if (SD(s[i], s[jj]) > 20f) continue;
                        sum += d[jj]; wsum += 1f;
                    }
                    e[i] = sum / wsum;
                }
                d = e;
            }
            // 2) Pente limitée : moyenne d'une enveloppe « remblai » et d'une enveloppe « déblai »
            float[] Env(bool up)
            {
                var o = (float[])d.Clone();
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 1; i < n + (loop ? n : 0); i++)
                    {
                        int a = Wrap(i - 1), b = Wrap(i);
                        float m = G * (p[b] - p[a]).magnitude;
                        o[b] = up ? Mathf.Max(o[b], o[a] - m) : Mathf.Min(o[b], o[a] + m);
                    }
                    for (int i = n - 2 + (loop ? n : 0); i >= 0; i--)
                    {
                        int a = Wrap(i + 1), b = Wrap(i);
                        float m = G * (p[b] - p[a]).magnitude;
                        o[b] = up ? Mathf.Max(o[b], o[a] - m) : Mathf.Min(o[b], o[a] + m);
                    }
                }
                return o;
            }
            var U = Env(true); var L = Env(false);
            for (int i = 0; i < n; i++) d[i] = (U[i] + L[i]) * 0.5f;
            // 3) Les points imposés (en ville, raccords, ronds-points, sous les ponts). Ils doivent TOUS être respectés :
            // si deux d'entre eux sont trop près pour la pente normale, la route monte plus fort entre eux.
            var ps = new List<(float s, float h)>();
            pins.Sort((x, y) => x.s.CompareTo(y.s));
            foreach (var pin in pins)
            {
                if (ps.Count > 0 && pin.s - ps[ps.Count - 1].s < 1f)
                {
                    var last = ps[ps.Count - 1];
                    ps[ps.Count - 1] = (last.s, (last.h + pin.h) * 0.5f);   // deux exigences au même endroit : on coupe la poire en deux
                }
                else ps.Add(pin);
            }
            // La pente permise entre deux points imposés voisins (au moins G) ; on mesure les écarts en « hauteur permise »
            float Rate(float sm)
            {
                if (ps.Count < 2) return G;
                for (int k = 0; k < ps.Count - 1; k++)
                    if (sm >= ps[k].s && sm <= ps[k + 1].s)
                        return Mathf.Max(G, Mathf.Abs(ps[k + 1].h - ps[k].h) / Mathf.Max(0.5f, ps[k + 1].s - ps[k].s) * 1.02f);
                if (!loop) return G;
                float gap = len - ps[ps.Count - 1].s + ps[0].s;
                return Mathf.Max(G, Mathf.Abs(ps[0].h - ps[ps.Count - 1].h) / Mathf.Max(0.5f, gap) * 1.02f);
            }
            var c = new float[n];
            for (int i = 1; i < n; i++) c[i] = c[i - 1] + Rate((s[i] + s[i - 1]) * 0.5f) * (s[i] - s[i - 1]);
            float C = c[n - 1] + (loop ? Rate(len) * (p[0] - p[n - 1]).magnitude : 0f);
            float CAt(float sp)
            {
                int k = 0;
                while (k < n - 2 && s[k + 1] < sp) k++;
                return Mathf.Lerp(c[k], c[k + 1], Mathf.InverseLerp(s[k], s[k + 1], sp));
            }
            foreach (var (sp, h) in ps)
            {
                float cp = CAt(sp);
                for (int i = 0; i < n; i++)
                {
                    float m = Mathf.Abs(c[i] - cp);
                    if (loop) m = Mathf.Min(m, C - m);
                    d[i] = Mathf.Clamp(d[i], h - m, h + m);
                }
            }
            // 4) Sous les ponts : jamais plus haut que la hauteur libre (la route plonge doucement si besoin)
            foreach (var (sp, h) in caps)
                for (int i = 0; i < n; i++) d[i] = Mathf.Min(d[i], h + 0.12f * SD(s[i], sp));
            return d;
        }

        /// <summary>Hauteur de la chaussée de la route la plus proche (si une route passe à moins de « reach » m).</summary>
        public static bool HeightOnRoads(Vector2 q, float reach, out float h)
        {
            h = 0f;
            float best = reach;
            bool found = false;
            for (int r = 0; r < profiles.Count; r++)
            {
                if (profiles[r] == null) continue;
                var p = CoastRoads.Roads[r].pts;
                float d = CoastRoads.DistToPolyline(q, p);
                if (d < best) { best = d; h = ProfileAt(p, Cum(p), profiles[r], q); found = true; }
            }
            return found;
        }

        // ---------------- Le sol remodelé ----------------

        /// <summary>Hauteur du sol remodelé autour des routes (appelé par CityTerrain.Height, après les autoroutes).</summary>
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

        /// <summary>Le profil calculé de la route r (pour les outils de vérification).</summary>
        public static float[] ProfileOf(int r) => r >= 0 && r < profiles.Count ? profiles[r] : null;

        /// <summary>Hauteur de la chaussée de la route r au point le plus proche de q (pour les outils de vérification).</summary>
        public static float RoadHeight(int r, Vector2 q)
        {
            if (r < 0 || r >= profiles.Count) return CityTerrain.Height(q.x, q.y);
            var p = CoastRoads.Roads[r].pts;
            return ProfileAt(p, Cum(p), profiles[r], q);
        }

        static float[] CircleHeights = new float[0];
        static bool[] CircleSet = new bool[0];

        static void BuildShape()
        {
            ready = false;
            var roads = CoastRoads.Roads;
            Vector2 mn = new Vector2(float.MaxValue, float.MaxValue), mx = -mn;
            foreach (var (pts, _) in roads) foreach (var q in pts) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); }
            mn -= Vector2.one * 40f; mx += Vector2.one * 40f;
            gx0 = mn.x; gz0 = mn.y;
            gw = Mathf.CeilToInt((mx.x - mn.x) / Cell) + 1; gh = Mathf.CeilToInt((mx.y - mn.y) / Cell) + 1;
            gW = new float[gw * gh]; gT = new float[gw * gh];
            var rank = new float[gw * gh];
            // Sur les chaussées : moyenne des routes qui se rejoignent (pondérée par la proximité de leur axe),
            // pour des carrefours sans marche ; autour : le talus le plus marqué.
            var cw = new float[gw * gh]; var ct = new float[gw * gh]; var kf = new float[gw * gh];
            var bestR = new float[gw * gh]; var bestT = new float[gw * gh];
            for (int c = 0; c < bestR.Length; c++) bestR[c] = 999f;
            var touched = new List<int>();
            for (int r = 0; r < roads.Count; r++)
            {
                var (pts, half) = roads[r];
                var d = profiles[r];
                float core = half + 1.2f;
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    float g0 = CityTerrain.Height(pts[i].x, pts[i].y), g1 = CityTerrain.Height(pts[i + 1].x, pts[i + 1].y);
                    float f = Mathf.Max(Mathf.Abs(d[i] - g0), Mathf.Abs(d[i + 1] - g1));
                    float blend = Mathf.Clamp(f * 1.8f + 3f, 3f, 22f);
                    float R = core + blend;
                    Vector2 a = pts[i], ab = pts[i + 1] - a;
                    float L2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, pts[i + 1].x) - R - gx0) / Cell), x1 = Mathf.CeilToInt((Mathf.Max(a.x, pts[i + 1].x) + R - gx0) / Cell);
                    int z0 = Mathf.FloorToInt((Mathf.Min(a.y, pts[i + 1].y) - R - gz0) / Cell), z1 = Mathf.CeilToInt((Mathf.Max(a.y, pts[i + 1].y) + R - gz0) / Cell);
                    for (int cz = Mathf.Max(0, z0); cz <= Mathf.Min(gh - 1, z1); cz++)
                        for (int cx = Mathf.Max(0, x0); cx <= Mathf.Min(gw - 1, x1); cx++)
                        {
                            Vector2 q = new Vector2(gx0 + (cx + 0.5f) * Cell, gz0 + (cz + 0.5f) * Cell);
                            float dk = Island.DistToKeep(q.x, q.y);
                            if (dk <= 0f) continue;                       // jamais dans la ville
                            float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / L2);
                            float rr = (a + ab * u - q).magnitude;
                            if (rr > R) continue;
                            int c = cz * gw + cx;
                            float k = Mathf.SmoothStep(0f, 1f, dk / 8f);
                            kf[c] = k;
                            float t = Mathf.Lerp(d[i], d[i + 1], u) - 0.02f;
                            if (rr <= core)
                            {
                                if (bestR[c] > 900f) touched.Add(c);
                                if (rr < bestR[c]) { bestR[c] = rr; bestT[c] = t; }
                                continue;
                            }
                            float wt = (1f - Mathf.SmoothStep(0f, 1f, (rr - core) / blend)) * k;
                            if (wt > rank[c]) { rank[c] = wt; gW[c] = wt; gT[c] = t; }
                        }
                }
                foreach (int c in touched)
                {
                    float w = 1f / (0.4f + bestR[c]);
                    cw[c] += w; ct[c] += w * bestT[c];
                    bestR[c] = 999f;
                }
                touched.Clear();
            }
            for (int c = 0; c < cw.Length; c++)
                if (cw[c] > 0f) { gW[c] = kf[c]; gT[c] = ct[c] / cw[c]; rank[c] = 2f; }
            // Les ronds-points et raquettes : à plat
            for (int k = 0; k < CoastRoads.Circles.Count; k++)
            {
                var (cc, cr) = CoastRoads.Circles[k];
                float hc = k < CircleSet.Length && CircleSet[k] ? CircleHeights[k] : CityTerrain.Height(cc.x, cc.y);
                float R = cr + 6f;
                int x0 = Mathf.FloorToInt((cc.x - R - gx0) / Cell), x1 = Mathf.CeilToInt((cc.x + R - gx0) / Cell);
                int z0 = Mathf.FloorToInt((cc.y - R - gz0) / Cell), z1 = Mathf.CeilToInt((cc.y + R - gz0) / Cell);
                for (int cz = Mathf.Max(0, z0); cz <= Mathf.Min(gh - 1, z1); cz++)
                    for (int cx = Mathf.Max(0, x0); cx <= Mathf.Min(gw - 1, x1); cx++)
                    {
                        Vector2 q = new Vector2(gx0 + (cx + 0.5f) * Cell, gz0 + (cz + 0.5f) * Cell);
                        float dk = Island.DistToKeep(q.x, q.y);
                        if (dk <= 0f) continue;
                        float rr = (q - cc).magnitude;
                        if (rr > R) continue;
                        float wt = (rr <= cr + 1f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (rr - cr - 1f) / 5f)) * Mathf.SmoothStep(0f, 1f, dk / 8f);
                        int c = cz * gw + cx;
                        float score = wt + (rr <= cr + 1f ? 3f : 0f);
                        if (score > rank[c]) { rank[c] = score; gW[c] = wt; gT[c] = hc - 0.02f; }
                    }
            }
            ready = true;
        }
    }
}
