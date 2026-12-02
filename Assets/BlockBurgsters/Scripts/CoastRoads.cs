using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les routes hors de la grille, entre la ville et la plage :
    /// - la « Corniche », une route qui fait le tour de l'île en suivant la côte (virages et courbes) ;
    /// - trois routes qui la relient à la ville (au sud, à l'ouest, au nord) ;
    /// - un rond-point au sud, avec au milieu la statue du « Grand Influenceur » (bronze verdi, selfie à la main) ;
    /// - deux impasses de pavillons (« Lotissement des Mouettes » et « Clos des Pélicans »), avec leur raquette de demi-tour.
    /// Les PNJ ne les empruntent pas encore : c'est le terrain de jeu du joueur.
    /// </summary>
    public static class CoastRoads
    {
        public const float Half = 4.5f;      // demi-largeur de la chaussée
        const float Lift = 0.06f;            // au-dessus de l'herbe
        /// <summary>Tous les tracés (pour la carte) : (points, demi-largeur).</summary>
        public static readonly List<(Vector2[] pts, float half)> Roads = new List<(Vector2[], float)>();
        /// <summary>Ronds-points et raquettes (centre, rayon) pour la carte.</summary>
        public static readonly List<(Vector2 c, float r)> Circles = new List<(Vector2, float)>();
        /// <summary>Abscisses des routes qui partent vers le sud (le métro aérien ne pose pas de pilier dessus).</summary>
        public static readonly List<float> SouthRoadsX = new List<float>();
        /// <summary>Chemins de terre dans les collines (à pied, à moto, en tout-terrain…).</summary>
        public static readonly List<Vector2[]> Paths = new List<Vector2[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Paths.Clear(); Roads.Clear(); Circles.Clear(); SouthRoadsX.Clear(); Viaduct = new Vector2[0]; Lacets = new Vector2[0]; }

        static Material asphalt;

        /// <summary>Calcule les tracés (avant de construire la ville : rien ne doit être posé dessus).</summary>
        public static void Plan()
        {
            Roads.Clear(); Circles.Clear(); SouthRoadsX.Clear(); Paths.Clear(); Viaduct = new Vector2[0]; Lacets = new Vector2[0];
            float total = CityGrid.Total;
            int n = CityGrid.N;

            // La Corniche : elle suit la côte, à 48 m à l'intérieur des terres (donc toute en courbes)
            var ring = new List<Vector2>();
            for (float d = 0f; d <= 360.01f; d += 1.2f) ring.Add(Island.CoastPoint(d * Mathf.Deg2Rad, 48f));
            Roads.Add((ring.ToArray(), Half));

            // Routes vers la ville (qui ondulent un peu) : à l'ouest et au nord
            float wz = CityGrid.Z[Mathf.Min(3, n)], nx = CityGrid.X[Mathf.Min(3, n)];
            Vector2 west = OnRing(ring, p => p.x < 0f, p => Mathf.Abs(p.y - wz) + Mathf.Abs(p.x) * 0.02f);
            Vector2 north = OnRing(ring, p => p.y > total, p => Mathf.Abs(p.x - nx) + Mathf.Abs(p.y - total) * 0.02f);
            var westRoad = Wiggle(new Vector2(0f, wz), west, 6f, 0.7f);
            Roads.Add((westRoad, Half));
            Roads.Add((Wiggle(new Vector2(nx, total), north, 3f, 1.3f), Half));
            Circles.Add((west, 14f));   // le rond-point de la statue, là où la route de l'ouest rejoint la Corniche

            // Deux impasses de pavillons, qui partent de la route de l'ouest
            Vector2 b1 = Along(westRoad, 0.35f), b2 = Along(westRoad, 0.7f);
            var imp1 = Wiggle(b1, b1 + new Vector2(8f, 58f), 3f, 2.1f);
            var imp2 = Wiggle(b2, b2 + new Vector2(-6f, -58f), 3f, 0.4f);
            Roads.Add((imp1, 3.5f)); Circles.Add((imp1[imp1.Length - 1], 8f));
            Roads.Add((imp2, 3.5f)); Circles.Add((imp2[imp2.Length - 1], 8f));

            // La route en lacets : du sud de la ville, elle grimpe vers le Piton des Blocs jusqu'au belvédère
            float sx = CityGrid.X[Mathf.Min(2, n)];
            SouthRoadsX.Add(sx);
            var lac = new List<Vector2>();
            Vector2 top = Island.C + new Vector2(-30f, -70f);           // le sommet
            Vector2 start = new Vector2(sx, 0f), end = Vector2.Lerp(start, top, 0.8f);
            Vector2 fwd = (end - start).normalized, side = new Vector2(fwd.y, -fwd.x);
            for (int k = 0; k <= 160; k++)
            {
                float t = k / 160f;
                float swing = Mathf.Sin(t * Mathf.PI * 7f) * 34f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.34f, t));
                lac.Add(Vector2.Lerp(start, end, t) + side * swing);
            }
            Lacets = lac.ToArray();
            Roads.Add((Lacets, 3.8f));
            Belvedere = end;

            // L'autoroute A1 « la Transcube » : du quartier Ouest, elle contourne la ville par le sud,
            // longe l'aérodrome et franchit le ravin de l'Est sur un grand viaduc pour monter aux Hauts de l'Est.
            float scale = total / 220f;
            Vector2[] ctrl =
            {
                new Vector2(-58f, 51f), new Vector2(-62f, 0f), new Vector2(-50f, -45f), new Vector2(-15f, -66f), new Vector2(50f, -72f),
                new Vector2(120f, -72f), new Vector2(190f, -80f), new Vector2(250f, -92f), new Vector2(305f, -92f), new Vector2(335f, -70f),
                new Vector2(342f, -20f), new Vector2(345f, 15f), new Vector2(360f, 30f), new Vector2(420f, 32f), new Vector2(455f, 45f),
                new Vector2(480f, 70f), new Vector2(500f, 95f), new Vector2(515f, 125f),
            };
            for (int i = 0; i < ctrl.Length; i++) ctrl[i] *= scale;
            Viaduct = Smooth(ctrl, 2.5f);

            // Chemins de terre : du belvédère au sommet, à travers les collines vers le second piton, et jusqu'à la côte sud
            Vector2 peak2 = Island.C + new Vector2(230f, -130f);
            Paths.Add(Wiggle(Belvedere, top, 9f, 0.3f));
            Vector2 mid2 = Lacets[Mathf.Min(Lacets.Length - 1, 100)];
            Paths.Add(Wiggle(mid2, Vector2.Lerp(mid2, peak2, 0.85f), 14f, 2.4f));
            Vector2 coast2 = OnRing(ring, p => true, p => (p - peak2).sqrMagnitude);
            Paths.Add(Wiggle(coast2, Vector2.Lerp(coast2, peak2, 0.8f), 10f, 1.1f));
            Vector2 south = OnRing(ring, p => true, p => (p - (top + new Vector2(-40f, -400f))).sqrMagnitude);
            Paths.Add(Wiggle(top, south, 16f, 0.8f));

            Districts.Plan();   // les quartiers autour de la ville (rues ajoutées à Roads)
        }

        /// <summary>Courbe douce (Catmull-Rom) passant par les points, un point tous les « step » mètres.</summary>
        static Vector2[] Smooth(Vector2[] c, float step)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < c.Length - 1; i++)
            {
                Vector2 p0 = c[Mathf.Max(0, i - 1)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(c.Length - 1, i + 2)];
                int n = Mathf.Max(1, Mathf.CeilToInt((p2 - p1).magnitude / step));
                for (int s = 0; s < n; s++)
                {
                    float t = s / (float)n, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(c[c.Length - 1]);
            return o.ToArray();
        }

        /// <summary>Tracé de l'autoroute (sa hauteur, viaducs compris, est calculée à la construction).</summary>
        public static Vector2[] Viaduct = new Vector2[0];
        public static Vector2[] Lacets = new Vector2[0];
        public static Vector2 Belvedere;

        /// <summary>Une route de a à b qui ondule (« rien n'est droit »).</summary>
        static Vector2[] Wiggle(Vector2 a, Vector2 b, float amp, float phase)
        {
            float len = (b - a).magnitude;
            int count = Mathf.Max(2, Mathf.CeilToInt(len / 4f));
            Vector2 dir = (b - a) / Mathf.Max(0.01f, len), side = new Vector2(dir.y, -dir.x);
            var pts = new Vector2[count + 1];
            for (int k = 0; k <= count; k++)
            {
                float t = k / (float)count;
                float w = Mathf.Sin(t * Mathf.PI) * (amp * Mathf.Sin(t * len / 45f + phase) + amp * 0.5f * Mathf.Sin(t * len / 17f + phase * 2f));
                pts[k] = Vector2.Lerp(a, b, t) + side * w;
            }
            return pts;
        }

        static Vector2 Along(Vector2[] pts, float t) => pts[Mathf.Clamp(Mathf.RoundToInt(t * (pts.Length - 1)), 0, pts.Length - 1)];

        static Vector2 OnRing(List<Vector2> ring, System.Func<Vector2, bool> side, System.Func<Vector2, float> score)
        {
            Vector2 best = ring[0]; float b = float.MaxValue;
            foreach (var p in ring) if (side(p) && score(p) < b) { b = score(p); best = p; }
            return best;
        }

        public static void Build(Transform city)
        {
            if (Roads.Count == 0) Plan();
            var root = new GameObject("Corniche et routes de l'ile").transform;
            root.SetParent(city, false);
            asphalt = VoxelKit.Solid(VoxelKit.Hex("#4A4E57"), 0.3f);
            for (int r = 0; r < Roads.Count; r++)
            {
                var (pts, half) = Roads[r];
                Ribbon(root, r == 0 ? "Corniche" : "Route", pts, half, Lift + r * 0.004f);
                CenterLine(root, pts, r == 0);
            }
            for (int k = 0; k < Circles.Count; k++)
                Disc(root, Circles[k].c, Circles[k].r, Lift + 0.03f);

            Statue(root, Circles[0].c);
            Houses(root, Roads[3].pts[0], Roads[3].pts[Roads[3].pts.Length - 1], 11);
            Houses(root, Roads[4].pts[0], Roads[4].pts[Roads[4].pts.Length - 1], 23);
            DeadEndSign(root, Roads[3].pts[0], Roads[3].pts[2]);
            DeadEndSign(root, Roads[4].pts[0], Roads[4].pts[2]);
            BuildBelvedere(root, Belvedere, Lacets.Length > 2 ? (Lacets[Lacets.Length - 1] - Lacets[Lacets.Length - 3]).normalized : Vector2.up);
            BuildHighway(root);
            BuildPaths(root);
            Districts.Build(root);
        }

        /// <summary>Les chemins de terre : une piste battue, des piquets en bois, un panneau au départ.</summary>
        static void BuildPaths(Transform parent)
        {
            var root = new GameObject("Chemins de terre").transform;
            root.SetParent(parent, false);
            var dirt = VoxelKit.Solid(VoxelKit.Hex("#8A6A45"), 0.05f);
            Color wood = VoxelKit.Hex("#6B4630");
            for (int p = 0; p < Paths.Count; p++)
            {
                var pts = Paths[p];
                var go = Ribbon(root, "Sentier", pts, 1.3f, Lift + 0.02f);
                go.GetComponent<MeshRenderer>().sharedMaterial = dirt;
                // Piquets tous les ~10 m, d'un côté puis de l'autre
                float acc = 0f; int n = 0;
                for (int k = 1; k < pts.Length; k++)
                {
                    acc += (pts[k] - pts[k - 1]).magnitude;
                    if (acc < 10f) continue;
                    acc = 0f; n++;
                    Vector2 d = (pts[k] - pts[k - 1]).normalized, side = new Vector2(d.y, -d.x) * (n % 2 == 0 ? 1.8f : -1.8f);
                    Vector2 q = pts[k] + side;
                    float h = CityTerrain.Height(q.x, q.y);
                    if (h < Island.SeaLevel + 0.5f) continue;
                    VoxelKit.Cube("Piquet", root, new Vector3(q.x, h + 0.45f, q.y), new Vector3(0.14f, 0.9f, 0.14f), wood, false);
                }
                // Panneau en bois au départ du chemin
                Vector2 s0 = pts[0], s1 = pts[Mathf.Min(2, pts.Length - 1)];
                Vector2 dd = (s1 - s0).normalized, sp = s0 + new Vector2(dd.y, -dd.x) * 2.2f;
                float hs = CityTerrain.Height(sp.x, sp.y);
                VoxelKit.Cube("PoteauSentier", root, new Vector3(sp.x, hs + 0.8f, sp.y), new Vector3(0.14f, 1.6f, 0.14f), wood, false);
                var plank = VoxelKit.Cube("PlancheSentier", root, new Vector3(sp.x, hs + 1.45f, sp.y), new Vector3(1.0f, 0.3f, 0.06f), VoxelKit.Hex("#B08A5A"), false);
                plank.transform.rotation = Quaternion.LookRotation(new Vector3(dd.x, 0f, dd.y)) * Quaternion.Euler(0f, 90f, 0f);
            }
        }

        // ---------------- Le viaduc de la Route du Large ----------------

        /// <summary>Hauteur de la chaussée de l'autoroute en chaque point (viaducs au-dessus des creux).</summary>
        public static float[] HighwayDeck = new float[0];

        static float[] HighwayProfile(Vector2[] pts)
        {
            int n = pts.Length;
            var g = new float[n];
            for (int i = 0; i < n; i++) g[i] = CityTerrain.Height(pts[i].x, pts[i].y);
            // 1) On comble les creux de moins de ~80 m de large (la chaussée reste au niveau des bords) : les viaducs
            const int W = 32;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float l = float.MinValue, r = float.MinValue;
                for (int j = Mathf.Max(0, i - W); j <= i; j++) l = Mathf.Max(l, g[j]);
                for (int j = i; j <= Mathf.Min(n - 1, i + W); j++) r = Mathf.Max(r, g[j]);
                d[i] = Mathf.Max(g[i], Mathf.Min(l, r));
            }
            // 2) Pente maximale de 9 % (on relève, jamais on ne creuse)
            const float G = 0.09f;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 1; i < n; i++) d[i] = Mathf.Max(d[i], d[i - 1] - G * (pts[i] - pts[i - 1]).magnitude);
                for (int i = n - 2; i >= 0; i--) d[i] = Mathf.Max(d[i], d[i + 1] - G * (pts[i] - pts[i + 1]).magnitude);
            }
            // 3) Aux croisements avec d'autres routes (et aux deux bouts), l'autoroute redescend au niveau du sol
            var anchor = new List<int> { 0, n - 1 };
            for (int i = 0; i < n; i += 2)
                for (int r = 0; r < Roads.Count; r++)
                    if (DistToPolyline(pts[i], Roads[r].pts) < Roads[r].half + 2f) { anchor.Add(i); break; }
            var cum = new float[n];
            for (int i = 1; i < n; i++) cum[i] = cum[i - 1] + (pts[i] - pts[i - 1]).magnitude;
            for (int i = 0; i < n; i++)
            {
                float cap = float.MaxValue;
                foreach (int a in anchor) cap = Mathf.Min(cap, g[a] + G * Mathf.Abs(cum[i] - cum[a]));
                d[i] = Mathf.Max(g[i], Mathf.Min(d[i], cap));
            }
            return d;
        }

        public static float DistToPolyline(Vector2 p, Vector2[] pts)
        {
            float best = float.MaxValue;
            for (int k = 0; k < pts.Length - 1; k++)
            {
                Vector2 a = pts[k], ab = pts[k + 1] - a;
                float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                best = Mathf.Min(best, (a + ab * u - p).magnitude);
            }
            return best;
        }

        /// <summary>L'autoroute : 2 × 2 voies, viaducs en béton sur piles, glissières, lampadaires et panneaux.</summary>
        static void BuildHighway(Transform parent)
        {
            var pts = Viaduct;
            if (pts.Length < 4) return;
            var root = new GameObject("Autoroute A1 (la Transcube)").transform;
            root.SetParent(parent, false);
            var h = HighwayProfile(pts);
            HighwayDeck = h;
            const float half = 6.5f, lift = 0.12f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i < pts.Length; i++)
            {
                Vector2 dir = (pts[Mathf.Min(pts.Length - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                Vector2 side = new Vector2(dir.y, -dir.x) * half;
                v.Add(new Vector3(pts[i].x - side.x, h[i] + lift, pts[i].y - side.y)); uv.Add(new Vector2(0f, i));
                v.Add(new Vector3(pts[i].x + side.x, h[i] + lift, pts[i].y + side.y)); uv.Add(new Vector2(1f, i));
                if (i > 0) { int b = v.Count - 4; Up(v, tri, b, b + 1, b + 2); Up(v, tri, b + 1, b + 3, b + 2); }
            }
            MeshObject(root, "Chaussee", v, uv, tri, asphalt, true);
            Color concrete = VoxelKit.Hex("#C9C4BA"), dark = VoxelKit.Hex("#8E8A84");
            var lamp = VoxelKit.Glow(VoxelKit.Hex("#FFE6A8"), 2.2f);
            float sinceLamp = 0f, sincePile = 99f;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = new Vector3(pts[i].x, h[i] + lift, pts[i].y), b = new Vector3(pts[i + 1].x, h[i + 1] + lift, pts[i + 1].y);
                Vector3 mid = (a + b) / 2f, d = b - a;
                if (d.sqrMagnitude < 0.01f) continue;
                var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
                Vector3 right = rot * Vector3.right;
                float ground = CityTerrain.Height(mid.x, mid.z);
                float above = mid.y - ground;
                sinceLamp += d.magnitude; sincePile += d.magnitude;
                if (above > 1.4f)
                {
                    // Tablier en béton sous la chaussée, et glissières (on ne tombe pas !)
                    float thick = Mathf.Min(1.4f, above - 0.2f);
                    var t = VoxelKit.Cube("Tablier", root, mid - Vector3.up * (thick / 2f + 0.02f), new Vector3(half * 2f + 0.8f, thick, d.magnitude + 0.15f), concrete);
                    t.transform.rotation = rot;
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var g = VoxelKit.Cube("Glissiere", root, mid + right * s * (half + 0.2f) + Vector3.up * 0.5f, new Vector3(0.4f, 1f, d.magnitude + 0.15f), concrete);
                        g.transform.rotation = rot;
                    }
                }
                // Piles (jamais au milieu d'une autre route)
                if (above > 3.5f && sincePile > 18f)
                {
                    Vector2 q = new Vector2(mid.x, mid.z);
                    bool onRoad = false;
                    foreach (var (rp, rh) in Roads) if (DistToPolyline(q, rp) < rh + 2.5f) { onRoad = true; break; }
                    if (!onRoad)
                    {
                        sincePile = 0f;
                        float bottom = ground - 2f, topY = mid.y - 1.3f;
                        var pile = VoxelKit.Cube("Pile", root, new Vector3(mid.x, (bottom + topY) / 2f, mid.z), new Vector3(6f, topY - bottom, 2.2f), dark);
                        pile.transform.rotation = rot;
                        var cap = VoxelKit.Cube("Chevetre", root, new Vector3(mid.x, topY - 0.5f, mid.z), new Vector3(half * 2f, 1f, 2.4f), dark);
                        cap.transform.rotation = rot;
                    }
                }
                if (sinceLamp > 45f)
                {
                    sinceLamp = 0f;
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector3 p = mid + right * s * (half + 0.3f);
                        VoxelKit.Cube("Mat", root, p + Vector3.up * 4f, new Vector3(0.15f, 7f, 0.15f), VoxelKit.Hex("#9AA0AA"), false);
                        var l = VoxelKit.Cube("Lampe", root, p + Vector3.up * 7.4f - right * s * 0.8f, new Vector3(1.6f, 0.2f, 0.5f), lamp, false);
                        l.transform.rotation = rot;
                    }
                }
            }
            // Marquages : ligne continue au milieu, pointillés entre les voies
            for (int i = 1; i < pts.Length - 1; i++)
            {
                Vector2 d2 = (pts[i + 1] - pts[i - 1]).normalized;
                Vector2 sd = new Vector2(d2.y, -d2.x);
                float slope = (h[i + 1] - h[i - 1]) / Mathf.Max(0.1f, (pts[i + 1] - pts[i - 1]).magnitude);
                var rot = Quaternion.LookRotation(new Vector3(d2.x, slope, d2.y));
                var c = VoxelKit.Cube("Ligne", root, new Vector3(pts[i].x, h[i] + lift + 0.03f, pts[i].y), new Vector3(0.25f, 0.02f, 2.6f), VoxelKit.Hex("#FFD23F"), false);
                c.transform.rotation = rot;
                if (i % 3 != 0) continue;
                foreach (float s in new[] { -3.2f, 3.2f })
                {
                    Vector2 q = pts[i] + sd * s;
                    var m = VoxelKit.Cube("Pointille", root, new Vector3(q.x, h[i] + lift + 0.03f, q.y), new Vector3(0.18f, 0.02f, 3f), Color.white, false);
                    m.transform.rotation = rot;
                }
            }
            // Panneaux bleus à chaque bout
            HighwaySign(root, pts[2], pts[0], h[2], "A1  Hauts de l'Est");
            HighwaySign(root, pts[pts.Length - 3], pts[pts.Length - 1], h[pts.Length - 3], "A1  Blockburg-Ouest");
        }

        static void HighwaySign(Transform parent, Vector2 at, Vector2 from, float y, string text)
        {
            Vector2 dir = (at - from).normalized, side = new Vector2(dir.y, -dir.x);
            Vector2 p = at + side * 8.2f;
            var s = new GameObject("Panneau A1").transform;
            s.SetParent(parent, false);
            s.SetPositionAndRotation(new Vector3(p.x, CityTerrain.Height(p.x, p.y), p.y), Quaternion.LookRotation(new Vector3(-dir.x, 0f, -dir.y)));
            foreach (float x in new[] { -1.6f, 1.6f })
                VoxelKit.Cube("Pied", s, new Vector3(x, 2f, 0f), new Vector3(0.15f, 4f, 0.15f), VoxelKit.Hex("#9AA0AA"), false);
            VoxelKit.Cube("Panneau", s, new Vector3(0f, 4.2f, 0.1f), new Vector3(4.2f, 1.4f, 0.1f), VoxelKit.Hex("#2F6FDE"), false);
            VoxelKit.Cube("Cadre", s, new Vector3(0f, 4.2f, 0.16f), new Vector3(3.9f, 1.1f, 0.02f), Color.white, false);
            VoxelKit.Cube("Fond", s, new Vector3(0f, 4.2f, 0.18f), new Vector3(3.7f, 0.9f, 0.02f), VoxelKit.Hex("#2F6FDE"), false);
        }

        /// <summary>Le belvédère au bout de la route en lacets : plateforme, garde-corps et longue-vue.</summary>
        static void BuildBelvedere(Transform parent, Vector2 at, Vector2 dir)
        {
            float g = CityTerrain.Height(at.x, at.y);
            var b = new GameObject("Belvedere du Piton des Blocs").transform;
            b.SetParent(parent, false);
            b.SetPositionAndRotation(new Vector3(at.x, g, at.y), Quaternion.LookRotation(new Vector3(-dir.x, 0f, -dir.y)));
            Color stone = VoxelKit.Hex("#B9B4AC"), wood = VoxelKit.Hex("#8E6542");
            VoxelKit.Cube("Plateforme", b, new Vector3(0f, 0.1f, 0f), new Vector3(16f, 0.5f, 12f), stone);
            for (int k = -3; k <= 3; k++)
                VoxelKit.Cube("Barriere", b, new Vector3(k * 2.4f, 0.9f, -5.8f), new Vector3(0.2f, 1.2f, 0.2f), wood, false);
            VoxelKit.Cube("Rampe", b, new Vector3(0f, 1.45f, -5.8f), new Vector3(15f, 0.15f, 0.2f), wood);
            VoxelKit.Cube("PiedLongueVue", b, new Vector3(3f, 0.9f, -4.5f), new Vector3(0.2f, 1.2f, 0.2f), VoxelKit.Hex("#3C4250"), false);
            var scope = VoxelKit.Cube("LongueVue", b, new Vector3(3f, 1.6f, -4.6f), new Vector3(0.3f, 0.3f, 0.9f), VoxelKit.Hex("#2E6FDE"), false);
            scope.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            VoxelKit.Cube("Panneau", b, new Vector3(-5f, 1.6f, 4.5f), new Vector3(2.4f, 1f, 0.1f), wood, false);
            VoxelKit.Cube("Ecriteau", b, new Vector3(-5f, 1.6f, 4.44f), new Vector3(2.1f, 0.7f, 0.02f), VoxelKit.Hex("#F3EFD8"), false);
        }

        // ---------------- Chaussées ----------------

        /// <summary>Un ruban de route qui suit le relief, le long d'un tracé (virages en onglet).</summary>
        public static GameObject Ribbon(Transform parent, string name, Vector2[] pts, float half, float lift)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            var dense = new List<Vector2>();
            for (int k = 0; k < pts.Length - 1; k++)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt((pts[k + 1] - pts[k]).magnitude / 2f));
                for (int s = (k == 0 ? 0 : 1); s <= steps; s++) dense.Add(Vector2.Lerp(pts[k], pts[k + 1], s / (float)steps));
            }
            float dist = 0f;
            for (int i = 0; i < dense.Count; i++)
            {
                Vector2 prev = dense[Mathf.Max(0, i - 1)], next = dense[Mathf.Min(dense.Count - 1, i + 1)];
                Vector2 dir = (next - prev).normalized;
                Vector2 side = new Vector2(dir.y, -dir.x) * half;
                if (i > 0) dist += (dense[i] - dense[i - 1]).magnitude;
                Vector2 l = dense[i] - side, r = dense[i] + side;
                v.Add(new Vector3(l.x, CityTerrain.Height(l.x, l.y) + lift, l.y)); uv.Add(new Vector2(0f, dist));
                v.Add(new Vector3(r.x, CityTerrain.Height(r.x, r.y) + lift, r.y)); uv.Add(new Vector2(1f, dist));
                if (i > 0)
                {
                    int i0 = v.Count - 4;
                    Up(v, tri, i0, i0 + 1, i0 + 2);
                    Up(v, tri, i0 + 1, i0 + 3, i0 + 2);
                }
            }
            return MeshObject(parent, name, v, uv, tri, asphalt != null ? asphalt : VoxelKit.Solid(VoxelKit.Hex("#4A4E57"), 0.3f), true);
        }

        static void Disc(Transform parent, Vector2 c, float radius, float lift)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            v.Add(new Vector3(c.x, CityTerrain.Height(c.x, c.y) + lift, c.y)); uv.Add(Vector2.zero);
            const int Seg = 28;
            for (int k = 0; k <= Seg; k++)
            {
                float t = k / (float)Seg * Mathf.PI * 2f;
                Vector2 p = c + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * radius;
                v.Add(new Vector3(p.x, CityTerrain.Height(p.x, p.y) + lift, p.y)); uv.Add(p);
                if (k > 0) Up(v, tri, 0, k, k + 1);
            }
            MeshObject(parent, "Rond", v, uv, tri, asphalt, true);
        }

        static GameObject MeshObject(Transform parent, string name, List<Vector3> v, List<Vector2> uv, List<int> tri, Material mat, bool collider)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        static void Up(List<Vector3> v, List<int> tri, int a, int b, int c)
        {
            if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y >= 0f) { tri.Add(a); tri.Add(b); tri.Add(c); }
            else { tri.Add(a); tri.Add(c); tri.Add(b); }
        }

        static void CenterLine(Transform parent, Vector2[] pts, bool corniche)
        {
            Color c = corniche ? VoxelKit.Hex("#F4F4F0") : VoxelKit.Hex("#E8E8E0");
            float acc = 0f;
            for (int k = 0; k < pts.Length - 1; k++)
            {
                Vector2 a = pts[k], b = pts[k + 1], dir = (b - a).normalized;
                float len = (b - a).magnitude, yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                for (float s = (4f - acc % 4f) % 4f; s < len; s += 4f)
                {
                    Vector2 q = a + dir * s;
                    if (NearCircle(q, 2f) || CityGrid.AvenueDistance(q.x, q.y) < CityGrid.AvenueHalf + 1f) continue;
                    var m = VoxelKit.Cube("Ligne", parent, new Vector3(q.x, CityTerrain.Height(q.x, q.y) + Lift + 0.03f, q.y),
                                          new Vector3(0.18f, 0.02f, 2f), c, false);
                    m.transform.rotation = CityTerrain.Tilt(q.x, q.y, yaw);
                }
                acc += len;
            }
        }

        static bool NearCircle(Vector2 q, float extra)
        {
            foreach (var (c, r) in Circles) if ((q - c).magnitude < r + extra) return true;
            return false;
        }

        // ---------------- Décor ----------------

        /// <summary>Le « Grand Influenceur » : statue de bronze verdi, perche à selfie levée, sur un socle de pierre.</summary>
        static void Statue(Transform parent, Vector2 at)
        {
            float g = CityTerrain.Height(at.x, at.y);
            var s = new GameObject("Statue du Grand Influenceur").transform;
            s.SetParent(parent, false);
            s.position = new Vector3(at.x, g, at.y);
            Color grass = VoxelKit.Hex("#8EDB6F"), curb = VoxelKit.Hex("#E8E9EE"), stone = VoxelKit.Hex("#B9B4AC");
            Color bronze = VoxelKit.Hex("#5FA89A"), dark = VoxelKit.Hex("#3E7F73");
            // Terre-plein : bordure + pelouse (avec collision : on ne traverse pas le rond-point)
            VoxelKit.Cube("Bordure", s, new Vector3(0f, 0.15f, 0f), new Vector3(11f, 0.4f, 11f), curb);
            VoxelKit.Cube("Pelouse", s, new Vector3(0f, 0.36f, 0f), new Vector3(10.2f, 0.06f, 10.2f), grass, false);
            VoxelKit.Cube("Socle", s, new Vector3(0f, 1.6f, 0f), new Vector3(3f, 2.6f, 3f), stone);
            VoxelKit.Cube("Plaque", s, new Vector3(0f, 1.6f, 1.52f), new Vector3(1.8f, 0.5f, 0.04f), VoxelKit.Hex("#C9A13B"), false, 0.8f);
            // Le personnage (grosse tête, sourire figé), le bras levé tient le téléphone au bout de la perche
            float b = 2.9f;
            VoxelKit.Cube("Jambes", s, new Vector3(0f, b + 1.1f, 0f), new Vector3(1.4f, 2.2f, 0.9f), dark, false, 0.6f);
            VoxelKit.Cube("Corps", s, new Vector3(0f, b + 3.1f, 0f), new Vector3(1.9f, 2f, 1.1f), bronze, false, 0.6f);
            VoxelKit.Cube("Tete", s, new Vector3(0f, b + 4.8f, 0f), new Vector3(1.6f, 1.5f, 1.4f), bronze, false, 0.6f);
            VoxelKit.Cube("Sourire", s, new Vector3(0f, b + 4.5f, 0.71f), new Vector3(0.9f, 0.15f, 0.04f), dark, false);
            VoxelKit.Cube("Lunettes", s, new Vector3(0f, b + 5f, 0.71f), new Vector3(1.3f, 0.3f, 0.06f), dark, false);
            VoxelKit.Cube("BrasBaisse", s, new Vector3(-1.2f, b + 3.2f, 0f), new Vector3(0.5f, 1.8f, 0.5f), bronze, false, 0.6f);
            var arm = VoxelKit.Cube("BrasLeve", s, new Vector3(1.3f, b + 4.4f, 0.2f), new Vector3(0.5f, 2f, 0.5f), bronze, false, 0.6f);
            arm.transform.localRotation = Quaternion.Euler(-20f, 0f, -25f);
            var stick = VoxelKit.Cube("Perche", s, new Vector3(2.2f, b + 6.2f, 0.7f), new Vector3(0.12f, 2.6f, 0.12f), dark, false);
            stick.transform.localRotation = Quaternion.Euler(-20f, 0f, -25f);
            VoxelKit.Cube("Telephone", s, new Vector3(2.8f, b + 7.4f, 1.1f), new Vector3(0.7f, 1.1f, 0.12f), dark, false);
            VoxelKit.Cube("Ecran", s, new Vector3(2.8f, b + 7.4f, 1.04f), new Vector3(0.55f, 0.9f, 0.02f), VoxelKit.Glow(VoxelKit.Hex("#FF4FD8"), 2f), false);
        }

        /// <summary>Des pavillons des deux côtés d'une impasse (de a vers b).</summary>
        static void Houses(Transform parent, Vector2 a, Vector2 b, int seed)
        {
            var rnd = new System.Random(seed);
            Vector2 dir = (b - a).normalized, side = new Vector2(dir.y, -dir.x);
            float len = (b - a).magnitude;
            string[] walls = { "#FFE3B3", "#CDEBFF", "#FFD0DC", "#D8F5C8", "#F3F0E8", "#E6D8FF" };
            string[] roofs = { "#C2553F", "#3F5E8C", "#5C4B3E", "#3D7A55" };
            for (float s = 10f; s < len - 6f; s += 13f)
            foreach (float o in new[] { -1f, 1f })
            {
                Vector2 p = a + dir * s + side * o * 10.5f;
                if (CityGrid.AvenueDistance(p.x, p.y) < 12f) continue;
                float yaw = Mathf.Atan2(-side.x * o, -side.y * o) * Mathf.Rad2Deg;   // la façade regarde la rue
                House(parent, p, yaw, VoxelKit.Hex(walls[rnd.Next(walls.Length)]), VoxelKit.Hex(roofs[rnd.Next(roofs.Length)]), rnd);
            }
        }

        internal static void House(Transform parent, Vector2 at, float yaw, Color wall, Color roof, System.Random rnd)
        {
            CityTerrain.MinMax(at.x - 4f, at.y - 4f, at.x + 4f, at.y + 4f, out float gMin, out float gMax);
            var h = new GameObject("Pavillon").transform;
            h.SetParent(parent, false);
            h.SetPositionAndRotation(new Vector3(at.x, gMin - 0.3f, at.y), Quaternion.Euler(0f, yaw, 0f));
            float up = gMax - gMin + 0.3f;
            float w = 7f, d = 6f, hh = 3.4f + up;
            VoxelKit.Cube("Murs", h, new Vector3(0f, hh / 2f, 0f), new Vector3(w, hh, d), wall);
            // Toit en deux pentes, en marches
            for (int k = 0; k < 4; k++)
                VoxelKit.Cube("Toit", h, new Vector3(0f, hh + 0.25f + k * 0.5f, 0f), new Vector3(w + 0.4f, 0.5f, d + 0.4f - k * 1.6f), roof, false);
            VoxelKit.Cube("Cheminee", h, new Vector3(2f, hh + 1.8f, -1f), new Vector3(0.6f, 1.4f, 0.6f), VoxelKit.Hex("#9A8F86"), false);
            float y0 = up;
            VoxelKit.Cube("Porte", h, new Vector3(-1.5f, y0 + 1.05f, d / 2f + 0.02f), new Vector3(1f, 2.1f, 0.06f), VoxelKit.Hex("#6B4A35"), false);
            var lit = VoxelKit.Glow(VoxelKit.Hex("#FFE6A8"), 0.9f);
            VoxelKit.Cube("Fenetre", h, new Vector3(1.3f, y0 + 1.7f, d / 2f + 0.02f), new Vector3(1.6f, 1.1f, 0.05f), lit, false);
            VoxelKit.Cube("Fenetre", h, new Vector3(w / 2f + 0.02f, y0 + 1.7f, 0f), new Vector3(0.05f, 1.1f, 1.6f), lit, false);
            // Petite haie et boîte aux lettres
            VoxelKit.Cube("Haie", h, new Vector3(1.5f, y0 + 0.4f, d / 2f + 2.2f), new Vector3(3.5f, 0.8f, 0.7f), VoxelKit.Hex("#3FAE4E"), false);
            VoxelKit.Cube("BoiteLettres", h, new Vector3(-3f, y0 + 0.6f, d / 2f + 2.6f), new Vector3(0.4f, 0.4f, 0.5f),
                          rnd.NextDouble() < 0.5 ? VoxelKit.Hex("#E0383E") : VoxelKit.Hex("#FFD23F"), false);
            VoxelKit.Cube("PiedBoite", h, new Vector3(-3f, y0 + 0.2f, d / 2f + 2.6f), new Vector3(0.1f, 0.4f, 0.1f), VoxelKit.Hex("#3C4250"), false);
        }

        static void DeadEndSign(Transform parent, Vector2 a, Vector2 b)
        {
            Vector2 dir = (b - a).normalized, side = new Vector2(dir.y, -dir.x);
            Vector2 p = a + dir * 8f + side * 5.2f;
            var s = new GameObject("Panneau Impasse").transform;
            s.SetParent(parent, false);
            s.SetPositionAndRotation(new Vector3(p.x, CityTerrain.Height(p.x, p.y), p.y), Quaternion.LookRotation(new Vector3(-dir.x, 0f, -dir.y)));
            VoxelKit.Cube("Mat", s, new Vector3(0f, 1.2f, 0f), new Vector3(0.08f, 2.4f, 0.08f), VoxelKit.Hex("#9AA0AA"), false);
            VoxelKit.Cube("Panneau", s, new Vector3(0f, 2.4f, 0.06f), new Vector3(0.7f, 0.7f, 0.04f), VoxelKit.Hex("#2F6FDE"), false);
            VoxelKit.Cube("Barre", s, new Vector3(0f, 2.55f, 0.09f), new Vector3(0.45f, 0.12f, 0.02f), VoxelKit.Hex("#E0383E"), false);
            VoxelKit.Cube("Trait", s, new Vector3(0f, 2.25f, 0.09f), new Vector3(0.12f, 0.4f, 0.02f), Color.white, false);
        }
    }
}
