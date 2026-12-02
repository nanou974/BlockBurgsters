using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les quartiers autour de Blockburg : plus on s'éloigne du centre-ville, moins c'est dense.
    /// - tout près de la ville : petits immeubles de 4 à 9 étages ;
    /// - un peu plus loin : immeubles bas et pavillons mélangés ;
    /// - loin : pavillons, puis quelques villas ;
    /// - en montagne : seulement quelques chalets, bien espacés (quelques-uns au km²).
    /// Quartiers : Ouest, Nord (au-delà de la route du nord), les Contreforts (au sud) et les Hauts de l'Est (sur le plateau).
    /// </summary>
    public static class Districts
    {
        public enum Kind { Immeuble, Pavillon, Villa, Chalet, Place, Manoir, Entrepot, Silo }

        public struct Lot
        {
            public Vector2 c;
            public float yaw;       // l'avant (+z local) regarde la rue
            public float w, d;      // largeur (x local), profondeur (z local)
            public float height;    // hauteur des immeubles (m)
            public Kind kind;
            public Vector2[] own;   // la rue devant le terrain
            public float R => 0.5f * Mathf.Sqrt(w * w + d * d);
        }

        public static readonly List<Lot> Lots = new List<Lot>();
        static readonly List<(Vector2[] pts, float half)> streets = new List<(Vector2[], float)>();
        public const float StreetHalf = 5.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Lots.Clear(); streets.Clear(); Routes.Clear(); rich.Clear(); industry.Clear(); Labels.Clear(); }

        /// <summary>Les rues du quartier riche (villas de luxe) et de la zone industrielle (entrepôts).</summary>
        static readonly List<Vector2[]> rich = new List<Vector2[]>(), industry = new List<Vector2[]>();
        /// <summary>Les noms des quartiers, pour la grande carte.</summary>
        public static readonly List<(string name, Vector2 at)> Labels = new List<(string, Vector2)>();

        /// <summary>Un terrain (ou un bâtiment) occupe-t-il ce point ?</summary>
        public static bool Occupied(Vector2 p, float pad)
        {
            foreach (var l in Lots)
                if ((l.c - p).sqrMagnitude < (l.R + pad) * (l.R + pad)) return true;
            return false;
        }

        /// <summary>Une route a changé de tracé (raccourcie ou prolongée) : on suit partout.</summary>
        public static void Replace(Vector2[] old, Vector2[] neu)
        {
            for (int i = 0; i < streets.Count; i++) if (streets[i].pts == old) streets[i] = (neu, streets[i].half);
            for (int i = 0; i < settleStreets.Count; i++) if (settleStreets[i].pts == old) settleStreets[i] = (neu, settleStreets[i].st);
            for (int i = 0; i < rich.Count; i++) if (rich[i] == old) rich[i] = neu;
            for (int i = 0; i < industry.Count; i++) if (industry[i] == old) industry[i] = neu;
            for (int i = 0; i < Routes.Count; i++) if (Routes[i] == old) Routes[i] = neu;
            for (int i = 0; i < Lots.Count; i++) if (Lots[i].own == old) { var l = Lots[i]; l.own = neu; Lots[i] = l; }
            if (Contreforts == old) Contreforts = neu;
            if (PlateauSouth == old) PlateauSouth = neu;
            if (Cubieres == old) Cubieres = neu;
            if (AccessBlocPlage == old) AccessBlocPlage = neu;
            if (AccessSaintCube == old) AccessSaintCube = neu;
        }

        /// <summary>
        /// Dernier passage, une fois toutes les routes tracées et raccordées : on retire tout terrain dont la maison,
        /// le jardin, la haie ou la boîte aux lettres empiéterait sur une chaussée, un rond-point ou une autoroute.
        /// </summary>
        public static void PruneLots()
        {
            for (int i = Lots.Count - 1; i >= 0; i--)
            {
                var lot = Lots[i];
                if (lot.kind == Kind.Place) continue;
                // Tout ce qui dépasse devant la maison (haie, boîte aux lettres) : jusqu'à d/2 + 3 m vers la rue
                float reach = Mathf.Max(lot.R, lot.d / 2f + 3f);
                bool bad = Highways.Near(lot.c, reach + 2f);
                foreach (var (pts, half) in CoastRoads.Roads)
                {
                    if (bad) break;
                    float d = CoastRoads.DistToPolyline(lot.c, pts);
                    // sa propre rue : elle passe devant, à bonne distance (le terrain a été placé pour)
                    if (pts == lot.own) bad = d < half + lot.d / 2f + 1.5f;
                    else bad = d < half + reach + 0.8f;
                }
                foreach (var (cc, cr) in CoastRoads.Circles) if (!bad && (cc - lot.c).magnitude < cr + reach + 1f) bad = true;
                foreach (var (cc, cr) in CoastRoads.Junctions) if (!bad && (cc - lot.c).magnitude < cr + reach + 1f) bad = true;
                if (bad) Lots.RemoveAt(i);
            }
        }

        /// <summary>Distance au centre-ville (au carré de la ville).</summary>
        static float CityDist(Vector2 p)
        {
            float t = CityGrid.Total;
            float dx = Mathf.Max(-p.x, 0f, p.x - t), dz = Mathf.Max(-p.y, 0f, p.y - t);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // ---------------- Tracé ----------------

        /// <summary>Les rues des quartiers, des villes et des villages, et les routes de campagne.</summary>
        public static void PlanStreets()
        {
            Lots.Clear(); streets.Clear(); settleStreets.Clear(); rich.Clear(); industry.Clear(); Labels.Clear();
            Contreforts = null; PlateauSouth = null; Cubieres = null; AccessBlocPlage = null; AccessSaintCube = null;
            if (!Island.Planned) return;
            float total = CityGrid.Total, k = total / 220f;
            int n = CityGrid.N;
            float x0 = CityGrid.X[0], z1 = CityGrid.Z[Mathf.Min(1, n)], nx = CityGrid.X[Mathf.Min(3, n)], cx = CityGrid.X[Mathf.Min(4, n)], z0 = CityGrid.Z[0];

            // Quartier Ouest : une rue principale qui prolonge la rue du sud-ouest, et des rues de traverse
            var w1 = Street(new Vector2(x0, z1), new Vector2(x0 - 175f * k, z1 - 10f * k), 3f, 0.4f, true);
            if (w1 != null)
            {
                Cross(w1, 0.5f, new Vector2(0f, -1f), 45f * k, 2.3f);
                Cross(w1, 0.85f, new Vector2(0f, -1f), 55f * k, 1.7f);
            }

            // La zone industrielle et portuaire, au nord : entre le périphérique et le port
            for (int r = 1; r < 3; r++)
            {
                float z = total + (30f + 35f * r) * k;
                Add(industry, Street(new Vector2(nx, z), new Vector2(nx + 120f * k, z + 4f), 2f, r * 1.3f, true));
                Street(new Vector2(nx, z), new Vector2(nx - 120f * k, z - 3f), 2.5f, r * 0.7f + 0.5f, true);   // (vers la marina : des maisons)
            }
            Labels.Add(("Zone industrielle", new Vector2(nx + 60f * k, total + 70f * k)));

            // Les Jardins du Piton (le quartier riche) : au pied de la montagne, côté ville. La rue des Contreforts
            // descend de la ville, deux allées la traversent, et la route en lacets monte au milieu des villas.
            var c1 = Street(new Vector2(cx, z0), new Vector2(cx + 6f * k, z0 - 160f * k), 3f, 1.9f, true);
            Contreforts = c1;
            if (c1 != null)
            {
                CoastRoads.SouthRoadsX.Add(cx);   // le métro aérien ne pose pas de pile sur cette rue
                rich.Add(c1);
                Add(rich, Street(new Vector2(cx - 60f * k, -92f * k), new Vector2(cx + 80f * k, -97f * k), 3f, 0.3f, false));
                Add(rich, Street(new Vector2(cx - 45f * k, -126f * k), new Vector2(cx + 70f * k, -130f * k), 3f, 2.6f, false));
            }
            if (CoastRoads.Lacets.Length > 2) rich.Add(CoastRoads.Lacets);
            Labels.Add(("Les Jardins du Piton", new Vector2(cx - 30f * k, -110f * k)));

            // Les Hauts de l'Est : sur le plateau, à l'est du ravin
            Street(new Vector2(515f, 125f) * k, new Vector2(500f, 215f) * k, 3f, 0.8f, false);
            Street(new Vector2(518f, 120f) * k, new Vector2(530f, -70f) * k, 3f, 2.2f, false);
            Street(new Vector2(445f, 165f) * k, new Vector2(615f, 170f) * k, 2.5f, 1.4f, false);
            Street(new Vector2(492f, 60f) * k, new Vector2(620f, 60f) * k, 2.5f, 0.2f, false);
            PlateauSouth = Street(new Vector2(440f, -10f) * k, new Vector2(620f, -12f) * k, 2.5f, 2.9f, false);

            // Les petites villes et les villages, et les routes qui les relient à Blockburg
            foreach (var st in Island.Settlements) PlanSettlement(st, settleStreets);
            Connect(k, c1 != null ? c1[c1.Length - 1] / k : new Vector2(175f, -125f));
            // Les routes d'accès aux échangeurs de l'autoroute : Bloc-Plage (vers le sud) et Saint-Cube (vers l'ouest)
            foreach (var st in Island.Settlements)
            {
                Rect r = st.rect; Vector2 c = r.center;
                if (st.name == "Bloc-Plage") AccessBlocPlage = Access(new Vector2(c.x, r.yMin - 6f), new Vector2(c.x, r.yMin - 51f * k));
                if (st.name == "Saint-Cube-les-Bains") AccessSaintCube = Access(new Vector2(r.xMin - 4f, c.y), new Vector2(r.xMin - 75f * k, c.y));
            }
        }

        /// <summary>Les rues qui croisent l'autoroute aux échangeurs (voir Highways).</summary>
        public static Vector2[] Contreforts, PlateauSouth, Cubieres, AccessBlocPlage, AccessSaintCube;
        static readonly List<(Vector2[] pts, Island.Settlement st)> settleStreets = new List<(Vector2[] pts, Island.Settlement st)>();

        static void Add(List<Vector2[]> list, Vector2[] pts) { if (pts != null) list.Add(pts); }

        static Vector2[] Access(Vector2 a, Vector2 b)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((b - a).magnitude / 4f));
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) pts[i] = Vector2.Lerp(a, b, i / (float)n);
            CoastRoads.Roads.Add((pts, StreetHalf));
            return pts;
        }

        /// <summary>Les maisons et immeubles le long des rues (une fois les autoroutes tracées).</summary>
        public static void PlanLots()
        {
            if (!Island.Planned) return;
            int seed = 17;
            // Les terrains le long des rues
            // Le quartier riche et la zone industrielle d'abord (ils ont leurs propres bâtiments)
            foreach (var pts in rich) PlaceSpecial(pts, pts == CoastRoads.Lacets ? CoastRoads.LacetsHalf : StreetHalf, new System.Random(seed++), false);
            foreach (var pts in industry) PlaceSpecial(pts, StreetHalf, new System.Random(seed++), true);
            foreach (var (pts, half) in streets)
            {
                bool special = rich.Contains(pts) || industry.Contains(pts);
                foreach (var ss in settleStreets) if (ss.pts == pts) special = true;
                if (!special) PlaceAlong(pts, half, new System.Random(seed++));
            }
            foreach (var (pts, st) in settleStreets)
            {
                Vector2 c = st.Center; bool town = st.town;
                // En ville : immeubles de 4-5 étages autour de la place, puis pavillons ; au village : maisons
                PlaceAlong(pts, StreetHalf, new System.Random(seed++), p => town ? 75f + 2.5f * (p - c).magnitude : 230f + 1.5f * (p - c).magnitude);
            }
            // Les chalets de montagne, le long de la route en lacets et des chemins
            PlaceChalets(new System.Random(99));
        }

        // ---------------- Villes et villages ----------------

        /// <summary>Le plan d'une petite ville (3 × 3 rues et une place) ou d'un village (une rue et une traverse).</summary>
        static void PlanSettlement(Island.Settlement st, List<(Vector2[] pts, Island.Settlement st)> list)
        {
            Rect r = st.rect; Vector2 c = r.center;
            if (st.town)
            {
                foreach (float dx in new[] { -30f, 0f, 30f })
                    list.Add((AddStraight(new Vector2(c.x + dx, r.yMin - 4f), new Vector2(c.x + dx, r.yMax + 4f)), st));
                foreach (float dz in new[] { -27f, 0f, 27f })
                    list.Add((AddStraight(new Vector2(r.xMin - 4f, c.y + dz), new Vector2(r.xMax + 4f, c.y + dz)), st));
                // La place du village, avec sa fontaine et sa mairie
                Lots.Add(new Lot { kind = Kind.Place, c = c + new Vector2(15f, 13.5f), w = 20f, d = 17f, yaw = 180f });
            }
            else
            {
                list.Add((AddStraight(new Vector2(c.x, r.yMin - 6f), new Vector2(c.x, r.yMax + 6f)), st));
                list.Add((AddStraight(new Vector2(r.xMin - 6f, c.y + 4f), new Vector2(r.xMax + 6f, c.y + 4f)), st));
                Lots.Add(new Lot { kind = Kind.Place, c = c + new Vector2(11f, 14f), w = 12f, d = 10f, yaw = 180f });
            }
        }

        static Vector2[] AddStraight(Vector2 a, Vector2 b)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((b - a).magnitude / 4f));
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) pts[i] = Vector2.Lerp(a, b, i / (float)n);
            CoastRoads.Roads.Add((pts, StreetHalf));
            streets.Add((pts, StreetHalf));
            return pts;
        }

        /// <summary>Une route de campagne qui passe par tous ces points (en ondulant), sans être coupée.</summary>
        static Vector2[] Route(float k, float amp, params Vector2[] ctrl)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i < ctrl.Length - 1; i++)
            {
                var seg = Wiggle(ctrl[i] * k, ctrl[i + 1] * k, amp, i * 1.7f);
                for (int j = i == 0 ? 0 : 1; j < seg.Length; j++) pts.Add(seg[j]);
            }
            // On s'arrête avant la plage (la Corniche passe à 48 m de la côte)
            int keepN = pts.Count;
            for (int i = 0; i < pts.Count; i++) if (Island.Inland(pts[i].x, pts[i].y) < 44f) { keepN = i; break; }
            if (keepN < 4) return null;
            var arr = pts.GetRange(0, keepN).ToArray();
            CoastRoads.Roads.Add((arr, StreetHalf));
            Routes.Add(arr);
            return arr;
        }

        /// <summary>Les routes de campagne (pour la carte et les panneaux).</summary>
        public static readonly List<Vector2[]> Routes = new List<Vector2[]>();

        /// <summary>Les routes entre Blockburg, les villes et les villages.</summary>
        static void Connect(float k, Vector2 contreforts)
        {
            Routes.Clear();
            var V = new System.Func<float, float, Vector2>((x, z) => new Vector2(x, z));
            // (L'autoroute A1 relie Blockburg à Pointe-aux-Blocs, Bloc-Plage et Saint-Cube : voir Highways.)
            // Route des Cubières : du village de montagne à Pointe-aux-Blocs (échangeur de l'A1 en chemin)
            Cubieres = Route(k, 4f, V(-85f, -250f), V(-112f, -298f), V(-141f, -345f));
            // Route du Ravin : des Contreforts au Hameau du Ravin, puis jusqu'à l'est de la ville (sous le périphérique)
            Route(k, 4f, contreforts, V(240f, -150f), V(274f, -168f));
            Route(k, 2f, V(300f, -144f), V(302f, -120f), V(305f, -95f), V(302f, -40f), V(288f, 20f), V(262f, 52f), V(232f, 57f), V(221f, 51f));
            // Route de Saint-Cube : des Hauts de l'Est jusqu'à Saint-Cube-les-Bains, puis vers la Corniche (côte est)
            Route(k, 4f, V(530f, -70f), V(535f, -130f), V(525f, -172f));
            Route(k, 4f, V(571f, -215f), V(610f, -225f), V(640f, -235f));
        }

        /// <summary>Une rue de a vers b (qui ondule un peu), coupée là où il ne faut pas construire (mer, ravin, ville…).</summary>
        static Vector2[] Street(Vector2 a, Vector2 b, float amp, float phase, bool fromCity)
        {
            var raw = Wiggle(a, b, amp, phase);
            // On garde le plus long morceau continu de points valables
            int bestS = -1, bestE = -1, s = -1;
            for (int i = 0; i <= raw.Length; i++)
            {
                bool ok = i < raw.Length && (fromCity && i * 4f < 18f || RoadOk(raw[i]));
                if (ok && s < 0) s = i;
                if (!ok && s >= 0)
                {
                    if (i - s > bestE - bestS) { bestS = s; bestE = i; }
                    s = -1;
                }
            }
            if (bestS < 0 || (bestE - bestS) * 4f < 30f) return null;
            var pts = new Vector2[bestE - bestS];
            System.Array.Copy(raw, bestS, pts, 0, pts.Length);
            CoastRoads.Roads.Add((pts, StreetHalf));
            streets.Add((pts, StreetHalf));
            return pts;
        }

        /// <summary>Une rue de traverse qui part de la rue « main » à la fraction t, dans la direction dir.</summary>
        static void Cross(Vector2[] main, float t, Vector2 dir, float len, float phase)
        {
            Vector2 a = main[Mathf.Clamp(Mathf.RoundToInt(t * (main.Length - 1)), 0, main.Length - 1)];
            var pts = Street(a, a + dir * len, 2f, phase, true);
        }

        static bool RoadOk(Vector2 p)
        {
            if (Island.Inland(p.x, p.y) < 62f) return false;              // la Corniche et la plage restent libres
            if (Island.DistToKeep(p.x, p.y) < 8f) return false;           // ni dans la ville, ni sur l'aérodrome
            if (Island.RavineDist(p.x, p.y, out _) < Island.RavineHalf + 8f) return false;
            if (Island.Mountain(p.x, p.y) > 32f) return false;            // trop raide pour un quartier
            return true;
        }

        static Vector2[] Wiggle(Vector2 a, Vector2 b, float amp, float phase)
        {
            float len = (b - a).magnitude;
            int count = Mathf.Max(2, Mathf.CeilToInt(len / 4f));
            Vector2 dir = (b - a) / Mathf.Max(0.01f, len), side = new Vector2(dir.y, -dir.x);
            var pts = new Vector2[count + 1];
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                float w = Mathf.Sin(t * Mathf.PI) * (amp * Mathf.Sin(t * len / 45f + phase) + amp * 0.5f * Mathf.Sin(t * len / 17f + phase * 2f));
                pts[i] = Vector2.Lerp(a, b, t) + side * w;
            }
            return pts;
        }

        // ---------------- Terrains ----------------

        /// <summary>Grandes villas (quartier riche) ou entrepôts et silos (zone industrielle) le long d'une rue.</summary>
        static void PlaceSpecial(Vector2[] pts, float half, System.Random rnd, bool industrial)
        {
            var cum = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + (pts[i] - pts[i - 1]).magnitude;
            float len = cum[pts.Length - 1];
            foreach (float o in new[] { -1f, 1f })
            {
                float s = 14f + (float)rnd.NextDouble() * 6f;
                // Sur la route en lacets, seulement le bas (les villas restent au pied de la montagne)
                float end = pts == CoastRoads.Lacets ? len * 0.4f : len - 10f;
                while (s < end)
                {
                    int i = 1;
                    while (i < pts.Length - 1 && cum[i] < s) i++;
                    float u = Mathf.InverseLerp(cum[i - 1], cum[i], s);
                    Vector2 p = Vector2.Lerp(pts[i - 1], pts[i], u);
                    Vector2 dir = (pts[i] - pts[i - 1]).normalized, side = new Vector2(dir.y, -dir.x) * o;
                    var lot = new Lot();
                    if (!industrial) { lot.kind = Kind.Manoir; lot.w = 22f; lot.d = 22f; }
                    else if (rnd.NextDouble() < 0.2) { lot.kind = Kind.Silo; lot.w = 12f; lot.d = 12f; }
                    else { lot.kind = Kind.Entrepot; lot.w = 24f + (float)rnd.NextDouble() * 8f; lot.d = 18f; lot.height = 8f + (float)rnd.NextDouble() * 4f; }
                    lot.c = p + side * (half + 2f + lot.d / 2f);
                    lot.yaw = Mathf.Atan2(-side.x, -side.y) * Mathf.Rad2Deg;
                    if (LotOk(lot, pts)) { lot.own = pts; Lots.Add(lot); s += lot.w + (industrial ? 6f : 10f); }
                    else s += 6f;
                }
            }
        }

        static void PlaceAlong(Vector2[] pts, float half, System.Random rnd, System.Func<Vector2, float> density = null)
        {
            if (density == null) density = CityDist;
            var cum = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + (pts[i] - pts[i - 1]).magnitude;
            float len = cum[pts.Length - 1];
            foreach (float o in new[] { -1f, 1f })
            {
                float s = 9f + (float)rnd.NextDouble() * 4f;
                while (s < len - 6f)
                {
                    int i = 1;
                    while (i < pts.Length - 1 && cum[i] < s) i++;
                    float u = Mathf.InverseLerp(cum[i - 1], cum[i], s);
                    Vector2 p = Vector2.Lerp(pts[i - 1], pts[i], u);
                    Vector2 dir = (pts[i] - pts[i - 1]).normalized, side = new Vector2(dir.y, -dir.x) * o;
                    float dist = density(p);
                    var lot = new Lot();
                    float step;
                    double r = rnd.NextDouble();
                    if (dist < 110f)
                    {
                        lot.kind = Kind.Immeuble;
                        lot.w = 12f + (float)rnd.NextDouble() * 5f; lot.d = 10f + (float)rnd.NextDouble() * 4f;
                        lot.height = Mathf.Round(Mathf.Lerp(27f, 12f, dist / 110f) + (float)rnd.NextDouble() * 4f);
                        step = lot.w + 3f;
                    }
                    else if (dist < 220f)
                    {
                        if (r < 0.45)
                        {
                            lot.kind = Kind.Immeuble;
                            lot.w = 10f + (float)rnd.NextDouble() * 3f; lot.d = 9f + (float)rnd.NextDouble() * 2f;
                            lot.height = 8f + (float)rnd.NextDouble() * 4f;
                        }
                        else { lot.kind = Kind.Pavillon; lot.w = 7f; lot.d = 6f; }
                        step = 16f;
                    }
                    else if (dist < 350f)
                    {
                        lot.kind = r < 0.2 ? Kind.Villa : Kind.Pavillon;
                        lot.w = lot.kind == Kind.Villa ? 11f : 7f; lot.d = lot.kind == Kind.Villa ? 8f : 6f;
                        step = lot.kind == Kind.Villa ? 26f : 18f;
                        if (rnd.NextDouble() < 0.15) { s += step; continue; }
                    }
                    else
                    {
                        lot.kind = Kind.Villa; lot.w = 11f; lot.d = 8f;
                        step = 34f;
                        if (rnd.NextDouble() < 0.4) { s += step; continue; }
                    }
                    float back = half + 2.6f + (lot.kind == Kind.Immeuble ? 0.5f : 2.5f);   // trottoir ou jardin devant
                    lot.c = p + side * (back + lot.d / 2f);
                    lot.yaw = Mathf.Atan2(-side.x, -side.y) * Mathf.Rad2Deg;          // l'avant regarde la rue
                    if (LotOk(lot, pts)) { lot.own = pts; Lots.Add(lot); }
                    s += step;
                }
            }
        }

        static bool LotOk(Lot lot, Vector2[] own)
        {
            Vector2 c = lot.c; float r = lot.R;
            if (Island.Inland(c.x, c.y) < 45f + r) return false;
            if (Island.DistToKeep(c.x, c.y) < 6f + r) return false;
            if (Island.RavineDist(c.x, c.y, out _) < Island.RavineHalf + r + 4f) return false;
            if (CityGrid.AvenueDistance(c.x, c.y) < 6f + r) return false;
            if (lot.kind != Kind.Chalet && Island.Mountain(c.x, c.y) > (lot.kind == Kind.Manoir ? 45f : 25f) && !Island.InSettlement(c.x, c.y, 4f)) return false;
            foreach (var (pts, half) in CoastRoads.Roads)
            {
                if (pts == own) continue;
                if (CoastRoads.DistToPolyline(c, pts) < half + r + 1.5f) return false;
            }
            if (own != null && CoastRoads.DistToPolyline(c, own) < StreetHalf + r * 0.55f) return false;
            if (Highways.Near(c, r + 4f)) return false;
            foreach (var p in CoastRoads.Paths) if (CoastRoads.DistToPolyline(c, p) < r + 2f) return false;
            foreach (var (cc, cr) in CoastRoads.Circles) if ((cc - c).magnitude < cr + r + 2f) return false;
            if (Occupied(c, r + 1.5f)) return false;
            CityTerrain.MinMax(c.x - r, c.y - r, c.x + r, c.y + r, out float gMin, out float gMax);
            if (gMax - gMin > (lot.kind == Kind.Immeuble || lot.kind == Kind.Manoir || lot.kind == Kind.Entrepot ? 6.5f : 4f)) return false;
            if (gMin < Island.SeaLevel + 1.5f) return false;
            return true;
        }

        static void PlaceChalets(System.Random rnd)
        {
            var chalets = new List<Vector2>();
            var routes = new List<Vector2[]>(CoastRoads.Paths);
            if (CoastRoads.Lacets.Length > 2) routes.Insert(0, CoastRoads.Lacets);
            foreach (var pts in routes)
                for (int i = 2; i < pts.Length - 2; i += 2)
                {
                    Vector2 p = pts[i];
                    if (Island.Mountain(p.x, p.y) < 25f) continue;
                    bool far = true;
                    foreach (var q in chalets) if ((q - p).sqrMagnitude < 95f * 95f) { far = false; break; }
                    if (!far || (p - CoastRoads.Belvedere).magnitude < 35f || rnd.NextDouble() < 0.35) continue;
                    Vector2 dir = (pts[i + 1] - pts[i - 1]).normalized;
                    Vector2 side = new Vector2(dir.y, -dir.x) * (rnd.NextDouble() < 0.5 ? -1f : 1f);
                    var lot = new Lot { kind = Kind.Chalet, w = 7f, d = 6f };
                    lot.c = p + side * 12f;
                    lot.yaw = Mathf.Atan2(-side.x, -side.y) * Mathf.Rad2Deg;
                    if (!LotOk(lot, pts))
                    {
                        lot.c = p - side * 12f; lot.yaw += 180f;
                        if (!LotOk(lot, pts)) continue;
                    }
                    lot.own = pts;
                    Lots.Add(lot);
                    chalets.Add(p);
                }
        }

        // ---------------- Construction ----------------

        static readonly string[] Walls = { "#FFE3B3", "#CDEBFF", "#FFD0DC", "#D8F5C8", "#F3F0E8", "#E6D8FF", "#FFF1C9", "#D9E4EA" };
        static readonly string[] Roofs = { "#C2553F", "#3F5E8C", "#5C4B3E", "#3D7A55" };
        static readonly string[] AptWalls = { "#F2C9A0", "#BFD8E8", "#E8B8C8", "#CFE3B0", "#E9E2D0", "#C8B8E8", "#F0D78C" };
        static readonly string[] AptGlass = { "#3A6EA5", "#2E8FA3", "#4B4F8C", "#2F5F7F" };

        public static void Build(Transform parent)
        {
            var root = new GameObject("Quartiers de l'ile").transform;
            root.SetParent(parent, false);
            var rnd = new System.Random(4242);
            foreach (var lot in Lots)
            {
                switch (lot.kind)
                {
                    case Kind.Immeuble: Apartment(root, lot, rnd); break;
                    case Kind.Pavillon:
                        CoastRoads.House(root, lot.c, lot.yaw, VoxelKit.Hex(Walls[rnd.Next(Walls.Length)]), VoxelKit.Hex(Roofs[rnd.Next(Roofs.Length)]), rnd);
                        break;
                    case Kind.Villa: Villa(root, lot, rnd); break;
                    case Kind.Chalet: Chalet(root, lot, rnd); break;
                    case Kind.Place: Square(root, lot); break;
                    case Kind.Manoir: Manoir(root, lot, rnd); break;
                    case Kind.Entrepot: Warehouse(root, lot, rnd); break;
                    case Kind.Silo: Silo(root, lot, rnd); break;
                }
            }
            StreetLamps(root);
            foreach (var st in Island.Settlements) Welcome(root, st);
        }

        static Transform Place(Transform parent, string name, Lot lot, out float up)
        {
            float r = lot.R;
            CityTerrain.MinMax(lot.c.x - r * 0.8f, lot.c.y - r * 0.8f, lot.c.x + r * 0.8f, lot.c.y + r * 0.8f, out float gMin, out float gMax);
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(new Vector3(lot.c.x, gMin - 0.3f, lot.c.y), Quaternion.Euler(0f, lot.yaw, 0f));
            up = gMax - gMin + 0.3f;   // partie enterrée côté haut
            t.gameObject.isStatic = true;
            return t;
        }

        /// <summary>Petit immeuble de quartier : façade à fenêtres, hall vitré, toit avec rebord.</summary>
        static void Apartment(Transform parent, Lot lot, System.Random rnd)
        {
            var t = Place(parent, "Immeuble", lot, out float up);
            float h = lot.height + up;
            var mat = VoxelKit.Facade(VoxelKit.Hex(AptWalls[rnd.Next(AptWalls.Length)]), VoxelKit.Hex(AptGlass[rnd.Next(AptGlass.Length)]), rnd.Next(3));
            var b = VoxelKit.Block("Bloc", t, Vector3.zero, new Vector3(Mathf.Floor(lot.w), h, Mathf.Floor(lot.d)), mat);
            b.transform.localRotation = Quaternion.identity;
            b.isStatic = true;
            Color rim = VoxelKit.Hex("#8E8A84");
            VoxelKit.Cube("Rebord", t, new Vector3(0f, h + 0.15f, 0f), new Vector3(Mathf.Floor(lot.w) + 0.3f, 0.3f, Mathf.Floor(lot.d) + 0.3f), rim);
            VoxelKit.Cube("Clim", t, new Vector3(lot.w * 0.2f, h + 0.7f, -lot.d * 0.15f), new Vector3(1.2f, 0.8f, 1.2f), VoxelKit.Hex("#D5D8DE"));
            // Hall d'entrée vitré et auvent, côté rue (+z)
            float fz = Mathf.Floor(lot.d) / 2f + 0.03f;
            VoxelKit.Cube("Hall", t, new Vector3(0f, up + 1.3f, fz), new Vector3(2.4f, 2.6f, 0.06f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.8f), false);
            VoxelKit.Cube("Auvent", t, new Vector3(0f, up + 2.9f, fz + 0.7f), new Vector3(3.4f, 0.15f, 1.4f), VoxelKit.Hex("#3C4250"), false);
            // Quelques balcons
            for (float y = up + 4f; y < h - 2f; y += 3f)
                if (rnd.NextDouble() < 0.6)
                {
                    float x = (rnd.NextDouble() < 0.5 ? -1f : 1f) * lot.w * 0.28f;
                    VoxelKit.Cube("Balcon", t, new Vector3(x, y, fz + 0.5f), new Vector3(2.6f, 0.15f, 1f), VoxelKit.Hex("#E8E8EE"), false);
                    VoxelKit.Cube("Garde-corps", t, new Vector3(x, y + 0.5f, fz + 0.98f), new Vector3(2.6f, 0.9f, 0.06f), VoxelKit.Glass(VoxelKit.Hex("#BFE6FF"), 0.4f), false);
                }
        }

        /// <summary>Villa moderne : cube blanc à toit plat, grande baie vitrée, piscine et palmier derrière.</summary>
        static void Villa(Transform parent, Lot lot, System.Random rnd)
        {
            var t = Place(parent, "Villa", lot, out float up);
            float w = lot.w, d = lot.d, hh = 3.4f + up;
            Color white = VoxelKit.Hex(rnd.NextDouble() < 0.6 ? "#F6F4EE" : "#E9DCC8");
            VoxelKit.Cube("Rez", t, new Vector3(0f, hh / 2f, 0f), new Vector3(w, hh, d), white);
            VoxelKit.Cube("Etage", t, new Vector3(-w * 0.18f, hh + 1.6f, -0.6f), new Vector3(w * 0.62f, 3.2f, d - 1.2f), white);
            VoxelKit.Cube("Toit", t, new Vector3(-w * 0.18f, hh + 3.3f, -0.6f), new Vector3(w * 0.62f + 0.5f, 0.25f, d - 0.7f), VoxelKit.Hex("#3C4250"), false);
            var glass = VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.6f);
            VoxelKit.Cube("Baie", t, new Vector3(w * 0.15f, up + 1.5f, d / 2f + 0.03f), new Vector3(w * 0.5f, 2.2f, 0.05f), glass, false);
            VoxelKit.Cube("Baie haut", t, new Vector3(-w * 0.18f, hh + 1.6f, d / 2f - 0.57f), new Vector3(w * 0.4f, 1.6f, 0.05f), glass, false);
            VoxelKit.Cube("Porte", t, new Vector3(-w * 0.32f, up + 1.1f, d / 2f + 0.03f), new Vector3(1.1f, 2.2f, 0.06f), VoxelKit.Hex("#5A3E2B"), false);
            // Piscine derrière la maison
            VoxelKit.Cube("Margelle", t, new Vector3(0f, up + 0.05f, -d / 2f - 3.2f), new Vector3(w * 0.8f, 0.2f, 5f), VoxelKit.Hex("#E9E2D0"), false);
            VoxelKit.Cube("Eau", t, new Vector3(0f, up + 0.17f, -d / 2f - 3.2f), new Vector3(w * 0.7f, 0.06f, 4f), VoxelKit.Glow(VoxelKit.Hex("#3FD0F0"), 0.5f), false);
            Island.Palm(t, t.position + t.rotation * new Vector3(w / 2f + 1.5f, up, -d / 2f - 1f), (float)rnd.NextDouble() * 360f, 5f + (float)rnd.NextDouble() * 2f);
            Car(parent, t, new Vector3(w / 2f + 2f, 0f, d / 2f - 0.5f), lot.yaw, rnd);
            // Haie et portail
            VoxelKit.Cube("Haie", t, new Vector3(w * 0.25f, up + 0.5f, d / 2f + 2.4f), new Vector3(w * 0.45f, 1f, 0.7f), VoxelKit.Hex("#3FAE4E"), false);
            VoxelKit.Cube("Portail", t, new Vector3(-w * 0.3f, up + 0.6f, d / 2f + 2.4f), new Vector3(2.6f, 1.2f, 0.1f), VoxelKit.Hex("#2E3138"), false);
        }

        /// <summary>
        /// Grande villa du quartier riche : deux volumes blancs à toits plats, baies vitrées, garage,
        /// grande piscine, haie tout autour, portail entre deux piliers à lanternes dorées, palmiers.
        /// </summary>
        static void Manoir(Transform parent, Lot lot, System.Random rnd)
        {
            var t = Place(parent, "Villa de luxe", lot, out float up);
            Color wall = VoxelKit.Hex(rnd.NextDouble() < 0.5 ? "#F6F4EE" : (rnd.NextDouble() < 0.5 ? "#EADFCB" : "#DCE6EE"));
            Color dark = VoxelKit.Hex("#2E3138"), hedge = VoxelKit.Hex("#2F8F45");
            float b = up;     // le niveau du jardin (la partie enterrée est sous le sol côté haut)
            // Socle (le terrain est aplani sur toute la parcelle)
            VoxelKit.Cube("Socle", t, new Vector3(0f, b / 2f, 0f), new Vector3(22f, b + 0.05f, 22f), VoxelKit.Hex("#8DC46E"));
            // La maison
            VoxelKit.Cube("Rez", t, new Vector3(0f, b + 1.9f, -1f), new Vector3(15f, 3.8f, 8f), wall);
            VoxelKit.Cube("Etage", t, new Vector3(-2.5f, b + 5.4f, -1.8f), new Vector3(9f, 3.2f, 7f), wall);
            VoxelKit.Cube("Toit", t, new Vector3(0f, b + 3.9f, -0.6f), new Vector3(16f, 0.3f, 9.2f), dark, false);
            VoxelKit.Cube("Toit haut", t, new Vector3(-2.5f, b + 7.1f, -1.6f), new Vector3(10f, 0.3f, 8f), dark, false);
            var glass = VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.7f);
            VoxelKit.Cube("Baie", t, new Vector3(-2f, b + 1.8f, 3.03f), new Vector3(7f, 2.8f, 0.05f), glass, false);
            VoxelKit.Cube("Baie haut", t, new Vector3(-2.5f, b + 5.4f, 1.73f), new Vector3(6f, 2f, 0.05f), glass, false);
            VoxelKit.Cube("Garage", t, new Vector3(4.8f, b + 1.4f, 3.03f), new Vector3(4f, 2.6f, 0.06f), VoxelKit.Hex("#5A606C"), false);
            VoxelKit.Cube("Allee", t, new Vector3(4.8f, b + 0.07f, 7f), new Vector3(4f, 0.1f, 8f), VoxelKit.Hex("#C9C4BA"), false);
            Car(parent, t, new Vector3(4.8f, 0f, 6.6f), lot.yaw, rnd, true);
            // La piscine derrière, avec sa margelle et deux transats
            VoxelKit.Cube("Margelle", t, new Vector3(0f, b + 0.08f, -8f), new Vector3(14f, 0.16f, 5.4f), VoxelKit.Hex("#EFE8D8"), false);
            VoxelKit.Cube("Eau", t, new Vector3(0f, b + 0.18f, -8f), new Vector3(12.5f, 0.06f, 4f), VoxelKit.Glow(VoxelKit.Hex("#3FD0F0"), 0.5f), false);
            foreach (float x in new[] { -8.5f, -9.7f })
                VoxelKit.Cube("Transat", t, new Vector3(x, b + 0.3f, -6.5f), new Vector3(0.7f, 0.1f, 1.8f), Color.white, false);
            // La haie tout autour, le portail et ses piliers
            VoxelKit.Cube("Haie", t, new Vector3(-11f, b + 0.8f, 0f), new Vector3(0.8f, 1.6f, 22f), hedge);
            VoxelKit.Cube("Haie", t, new Vector3(11f, b + 0.8f, 0f), new Vector3(0.8f, 1.6f, 22f), hedge);
            VoxelKit.Cube("Haie", t, new Vector3(0f, b + 0.8f, -11f), new Vector3(22f, 1.6f, 0.8f), hedge);
            VoxelKit.Cube("Haie", t, new Vector3(-4.5f, b + 0.8f, 11f), new Vector3(13f, 1.6f, 0.8f), hedge);
            VoxelKit.Cube("Haie", t, new Vector3(9.5f, b + 0.8f, 11f), new Vector3(3f, 1.6f, 0.8f), hedge);
            var gold = VoxelKit.Glow(VoxelKit.Hex("#FFC94A"), 1.6f);
            foreach (float x in new[] { 2.4f, 7.6f })
            {
                VoxelKit.Cube("Pilier", t, new Vector3(x, b + 1.1f, 11f), new Vector3(0.8f, 2.2f, 0.8f), VoxelKit.Hex("#E9E2D0"));
                VoxelKit.Cube("Lanterne", t, new Vector3(x, b + 2.45f, 11f), new Vector3(0.5f, 0.5f, 0.5f), gold, false);
            }
            VoxelKit.Cube("Portail", t, new Vector3(5f, b + 0.9f, 11f), new Vector3(4.4f, 1.6f, 0.1f), VoxelKit.Hex("#1E2026"), false);
            // Les palmiers du jardin
            foreach (var q in new[] { new Vector3(-9f, b, 8f), new Vector3(9f, b, -9f), new Vector3(-9f, b, -9f) })
                if (rnd.NextDouble() < 0.8) Island.Palm(t, t.position + t.rotation * q, (float)rnd.NextDouble() * 360f, 6f + (float)rnd.NextDouble() * 3f);
        }

        /// <summary>Entrepôt de la zone industrielle : bardage coloré, quais de chargement, toit en sheds.</summary>
        static void Warehouse(Transform parent, Lot lot, System.Random rnd)
        {
            var t = Place(parent, "Entrepot", lot, out float up);
            string[] cols = { "#8FA3B8", "#C9B27A", "#9CB59A", "#B8A1A1", "#A9ADB5", "#D08A4E" };
            Color wall = VoxelKit.Hex(cols[rnd.Next(cols.Length)]), roof = VoxelKit.Hex("#5E6470");
            float w = lot.w, d = lot.d, h = lot.height + up;
            VoxelKit.Cube("Hall", t, new Vector3(0f, h / 2f, 0f), new Vector3(w, h, d), wall);
            int sheds = Mathf.Max(2, Mathf.RoundToInt(w / 6f));
            for (int k = 0; k < sheds; k++)
            {
                float x = -w / 2f + (k + 0.5f) * w / sheds;
                VoxelKit.Cube("Shed", t, new Vector3(x, h + 0.9f, 0f), new Vector3(w / sheds * 0.7f, 1.8f, d), roof, false);
                VoxelKit.Cube("Verriere", t, new Vector3(x + w / sheds * 0.38f, h + 0.9f, 0f), new Vector3(0.1f, 1.6f, d - 0.4f), VoxelKit.Glow(VoxelKit.Hex("#CFE8FF"), 0.4f), false);
            }
            // Quais de chargement côté rue (portes grises, bande jaune et noire)
            int doors = Mathf.Max(2, Mathf.FloorToInt(w / 7f));
            for (int k = 0; k < doors; k++)
            {
                float x = -w / 2f + (k + 0.5f) * w / doors;
                VoxelKit.Cube("Porte", t, new Vector3(x, up + 2f, d / 2f + 0.03f), new Vector3(4f, 4f, 0.06f), VoxelKit.Hex("#6B707A"), false);
                VoxelKit.Cube("Bande", t, new Vector3(x, up + 4.3f, d / 2f + 0.04f), new Vector3(4.2f, 0.3f, 0.06f), VoxelKit.Hex(k % 2 == 0 ? "#FFD23F" : "#22252B"), false);
            }
            VoxelKit.Cube("Bureau", t, new Vector3(w / 2f - 3f, up + 1.6f, d / 2f + 1.6f), new Vector3(5f, 3.2f, 3f), VoxelKit.Hex("#E9E2D0"));
            VoxelKit.Cube("Vitre", t, new Vector3(w / 2f - 3f, up + 1.8f, d / 2f + 3.12f), new Vector3(3.6f, 1.2f, 0.05f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.6f), false);
            // Quelques palettes et un conteneur devant
            if (rnd.NextDouble() < 0.6)
                VoxelKit.Cube("Conteneur", t, new Vector3(-w / 2f + 4f, up + 1.3f, d / 2f + 4.5f), new Vector3(6.1f, 2.6f, 2.4f), VoxelKit.Hex(cols[rnd.Next(cols.Length)]));
            VoxelKit.Cube("Palettes", t, new Vector3(0f, up + 0.4f, d / 2f + 2.2f), new Vector3(1.2f, 0.8f, 1.2f), VoxelKit.Hex("#B08A5A"));
        }

        /// <summary>Trois silos à grain (cylindres en blocs) et leur tour d'élévateur.</summary>
        static void Silo(Transform parent, Lot lot, System.Random rnd)
        {
            var t = Place(parent, "Silos", lot, out float up);
            Color c = VoxelKit.Hex(rnd.NextDouble() < 0.5 ? "#D9D6CE" : "#C9CED6");
            for (int k = -1; k <= 1; k++)
            {
                float x = k * 4f, h = 14f + up;
                VoxelKit.Cube("Silo", t, new Vector3(x, h / 2f, 0f), new Vector3(3.6f, h, 3.6f), c);
                VoxelKit.Cube("Silo", t, new Vector3(x, h / 2f, 0f), new Vector3(2.6f, h, 4.2f), c);
                VoxelKit.Cube("Silo", t, new Vector3(x, h / 2f, 0f), new Vector3(4.2f, h, 2.6f), c);
                VoxelKit.Cube("Chapeau", t, new Vector3(x, h + 0.6f, 0f), new Vector3(3f, 1.2f, 3f), VoxelKit.Hex("#8E8A84"), false);
            }
            VoxelKit.Cube("Elevateur", t, new Vector3(0f, (19f + up) / 2f, -3.5f), new Vector3(2f, 19f + up, 2f), VoxelKit.Hex("#C2553F"));
            VoxelKit.Cube("Passerelle", t, new Vector3(0f, 15f + up, -1.5f), new Vector3(10f, 0.6f, 1f), VoxelKit.Hex("#8E8A84"), false);
        }

        /// <summary>Chalet de montagne : bois, toit très pentu en marches, balcon, cheminée (et neige en altitude).</summary>
        static void Chalet(Transform parent, Lot lot, System.Random rnd)
        {
            var t = Place(parent, "Chalet", lot, out float up);
            float w = lot.w, d = lot.d, hh = 3.2f + up;
            Color wood = VoxelKit.Hex(rnd.NextDouble() < 0.5 ? "#9A6440" : "#7E5235"), roof = VoxelKit.Hex("#4A3A30");
            VoxelKit.Cube("Soubassement", t, new Vector3(0f, (up + 0.8f) / 2f, 0f), new Vector3(w + 0.2f, up + 0.8f, d + 0.2f), VoxelKit.Hex("#8C8A80"));
            VoxelKit.Cube("Murs", t, new Vector3(0f, hh / 2f + 0.2f, 0f), new Vector3(w, hh - 0.4f, d), wood);
            bool snowy = t.position.y > Island.SnowLine - 14f;
            for (int k = 0; k < 6; k++)
            {
                var c = VoxelKit.Cube("Toit", t, new Vector3(0f, hh + 0.25f + k * 0.55f, 0f), new Vector3(w + 1.2f - k * 1.25f, 0.55f, d + 1.4f), k == 5 || snowy && k >= 3 ? (snowy ? VoxelKit.Hex("#F4F8FF") : roof) : roof, false);
                if (w + 1.2f - k * 1.25f < 1f) Object.Destroy(c);
            }
            VoxelKit.Cube("Cheminee", t, new Vector3(w * 0.25f, hh + 2.6f, -1f), new Vector3(0.7f, 1.8f, 0.7f), VoxelKit.Hex("#8C8A80"), false);
            var lit = VoxelKit.Glow(VoxelKit.Hex("#FFD9A0"), 1f);
            VoxelKit.Cube("Porte", t, new Vector3(-1.6f, up + 1.1f, d / 2f + 0.02f), new Vector3(1f, 2.1f, 0.06f), VoxelKit.Hex("#4A2E1E"), false);
            VoxelKit.Cube("Fenetre", t, new Vector3(1.4f, up + 1.7f, d / 2f + 0.02f), new Vector3(1.4f, 1f, 0.05f), lit, false);
            // Balcon en bois à l'étage, sous le pignon
            VoxelKit.Cube("Balcon", t, new Vector3(0f, hh - 0.1f, d / 2f + 0.6f), new Vector3(w - 1f, 0.15f, 1.2f), wood, false);
            VoxelKit.Cube("Rambarde", t, new Vector3(0f, hh + 0.4f, d / 2f + 1.15f), new Vector3(w - 1f, 0.8f, 0.1f), VoxelKit.Hex("#6B4A35"), false);
            Car(parent, t, new Vector3(-w / 2f - 2.2f, 0f, 0.5f), lot.yaw, rnd);
            // Tas de bois
            VoxelKit.Cube("Bois", t, new Vector3(w / 2f + 0.6f, up + 0.5f, 0f), new Vector3(0.9f, 1f, 2.4f), VoxelKit.Hex("#A87A4F"), false);
        }

        /// <summary>Une voiture garée (parfois) à cet endroit du terrain (repère local de la maison).</summary>
        static void Car(Transform parent, Transform house, Vector3 local, float yaw, System.Random rnd, bool rich = false)
        {
            Vector3 p = house.TransformPoint(local);
            ParkedCars.Driveway(parent, new Vector2(p.x, p.z), yaw, rnd, rich);
        }

        /// <summary>La place : dalles claires, fontaine, bancs, et la mairie (ou la chapelle, au village) avec son horloge.</summary>
        static void Square(Transform parent, Lot lot)
        {
            var t = Place(parent, "Place", lot, out float up);
            float w = lot.w, d = lot.d;
            VoxelKit.Cube("Dalles", t, new Vector3(0f, up + 0.05f, 0f), new Vector3(w, 0.3f, d), VoxelKit.Hex("#E3DCCB"));
            VoxelKit.Cube("Bassin", t, new Vector3(0f, up + 0.45f, 1.5f), new Vector3(3.6f, 0.5f, 3.6f), VoxelKit.Hex("#B9B2A4"));
            VoxelKit.Cube("Eau", t, new Vector3(0f, up + 0.68f, 1.5f), new Vector3(3f, 0.05f, 3f), VoxelKit.Glow(VoxelKit.Hex("#3FD0F0"), 0.6f), false);
            VoxelKit.Cube("Jet", t, new Vector3(0f, up + 1.4f, 1.5f), new Vector3(0.3f, 1.4f, 0.3f), VoxelKit.Glass(VoxelKit.Hex("#BFEFFF"), 0.6f), false);
            foreach (float x in new[] { -w * 0.32f, w * 0.32f })
                VoxelKit.Cube("Banc", t, new Vector3(x, up + 0.45f, 1.5f), new Vector3(0.6f, 0.4f, 2.2f), VoxelKit.Hex("#8A5A3A"));
            // Mairie (ou chapelle) au fond de la place, l'horloge face à la place
            bool big = w > 15f;
            float mw = big ? 10f : 6f, md = big ? 5f : 4f, mh = big ? 7f : 5f;
            float mz = -d / 2f + md / 2f;
            VoxelKit.Cube("Mairie", t, new Vector3(0f, up + mh / 2f, mz), new Vector3(mw, mh, md), VoxelKit.Hex(big ? "#F2E6C9" : "#EFEDE6"));
            VoxelKit.Cube("Toit", t, new Vector3(0f, up + mh + 0.2f, mz), new Vector3(mw + 0.4f, 0.4f, md + 0.4f), VoxelKit.Hex("#8C4A3A"), false);
            VoxelKit.Cube("Tour", t, new Vector3(0f, up + mh + 2f, mz), new Vector3(2.4f, 4f, 2.4f), VoxelKit.Hex(big ? "#F2E6C9" : "#EFEDE6"));
            VoxelKit.Cube("Fleche", t, new Vector3(0f, up + mh + 4.6f, mz), new Vector3(1.6f, 1.2f, 1.6f), VoxelKit.Hex("#3F5E8C"), false);
            VoxelKit.Cube("Horloge", t, new Vector3(0f, up + mh + 2.6f, mz + 1.22f), new Vector3(1.4f, 1.4f, 0.05f), Color.white, false);
            VoxelKit.Cube("Aiguille", t, new Vector3(0f, up + mh + 2.8f, mz + 1.25f), new Vector3(0.1f, 0.6f, 0.02f), VoxelKit.Hex("#2E3138"), false);
            VoxelKit.Cube("Porte", t, new Vector3(0f, up + 1.2f, mz + md / 2f + 0.03f), new Vector3(1.6f, 2.4f, 0.06f), VoxelKit.Hex("#5A3E2B"), false);
            if (big)
            {
                VoxelKit.Cube("Drapeau", t, new Vector3(mw / 2f - 0.6f, up + mh + 1.6f, mz + md / 2f), new Vector3(0.08f, 3.2f, 0.08f), VoxelKit.Hex("#9AA0AA"), false);
                VoxelKit.Cube("Tissu", t, new Vector3(mw / 2f - 0.1f, up + mh + 2.8f, mz + md / 2f), new Vector3(1f, 0.6f, 0.04f), VoxelKit.Hex("#FF4FD8"), false);
            }
        }

        static Font labelFont;

        /// <summary>Panneau d'entrée « Bienvenue à … » sur chaque rue qui entre dans la ville ou le village.</summary>
        static void Welcome(Transform parent, Island.Settlement st)
        {
            if (labelFont == null) labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Rect r = st.rect;
            // Un panneau au nord et un au sud (sur le bas-côté de la rue nord-sud du centre)
            foreach (float s in new[] { -1f, 1f })
            {
                Vector2 p = new Vector2(r.center.x + 5.5f, s < 0f ? r.yMin - 8f : r.yMax + 8f);
                var g = new GameObject("Panneau " + st.name).transform;
                g.SetParent(parent, false);
                g.SetPositionAndRotation(new Vector3(p.x, CityTerrain.Height(p.x, p.y), p.y), Quaternion.Euler(0f, s < 0f ? 180f : 0f, 0f));
                foreach (float x in new[] { -1.4f, 1.4f })
                    VoxelKit.Cube("Pied", g, new Vector3(x, 1.1f, 0f), new Vector3(0.12f, 2.2f, 0.12f), VoxelKit.Hex("#9AA0AA"), false);
                VoxelKit.Cube("Panneau", g, new Vector3(0f, 2.4f, 0f), new Vector3(3.6f, 1.1f, 0.08f), Color.white, false);
                VoxelKit.Cube("Bord", g, new Vector3(0f, 2.4f, -0.01f), new Vector3(3.8f, 1.3f, 0.06f), VoxelKit.Hex("#E0383E"), false);
                var txt = new GameObject("Nom").transform;
                txt.SetParent(g, false);
                txt.localPosition = new Vector3(0f, 2.4f, 0.06f);
                txt.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var tm = txt.gameObject.AddComponent<TextMesh>();
                tm.font = labelFont; tm.text = st.name; tm.fontSize = 64; tm.characterSize = st.name.Length > 14 ? 0.03f : 0.04f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontStyle = FontStyle.Bold;
                tm.color = VoxelKit.Hex("#2E3138");
                txt.GetComponent<MeshRenderer>().sharedMaterial = VoxelKit.TextMat(labelFont);
            }
        }

        /// <summary>Des lampadaires le long des rues des quartiers (un tous les ~32 m, en quinconce).</summary>
        static void StreetLamps(Transform parent)
        {
            var glow = VoxelKit.Glow(VoxelKit.Hex("#FFE6A8"), 2f);
            Color pole = VoxelKit.Hex("#5A606C");
            foreach (var (pts, half) in streets)
            {
                float acc = 12f; int side = 1;
                for (int i = 1; i < pts.Length; i++)
                {
                    acc += (pts[i] - pts[i - 1]).magnitude;
                    if (acc < 32f) continue;
                    acc = 0f; side = -side;
                    Vector2 dir = (pts[i] - pts[i - 1]).normalized, sd = new Vector2(dir.y, -dir.x) * side;
                    Vector2 p = pts[i] + sd * (half + 0.9f);
                    if (Occupied(p, 0.5f)) continue;
                    float g = CityTerrain.Height(p.x, p.y);
                    var l = new GameObject("Lampadaire").transform;
                    l.SetParent(parent, false);
                    l.SetPositionAndRotation(new Vector3(p.x, g, p.y), Quaternion.LookRotation(new Vector3(-sd.x, 0f, -sd.y)));
                    VoxelKit.Cube("Mat", l, new Vector3(0f, 2.8f, 0f), new Vector3(0.15f, 5.6f, 0.15f), pole, false);
                    VoxelKit.Cube("Bras", l, new Vector3(0f, 5.6f, 0.6f), new Vector3(0.1f, 0.1f, 1.2f), pole, false);
                    VoxelKit.Cube("Lampe", l, new Vector3(0f, 5.5f, 1.1f), new Vector3(0.5f, 0.15f, 0.5f), glow, false);
                }
            }
        }
    }
}
