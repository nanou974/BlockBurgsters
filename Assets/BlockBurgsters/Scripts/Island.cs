using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Blockburg est une île, façon La Réunion : un contour découpé (criques, caps), des plages tout autour,
    /// un massif au centre (le « Piton des Blocs ») et des collines, la ville sur la côte nord.
    /// Rien n'est carré : le relief et la côte sont calculés ici et CityTerrain.Height s'en sert partout.
    /// </summary>
    public static class Island
    {
        public const float Beach = 30f;          // largeur de la plage (du bord de l'herbe à l'eau)
        public static float SeaLevel { get; private set; } = -10f;
        public static float Total { get; private set; }
        public static Vector2 C { get; private set; }          // centre de l'île (le Piton est un peu à côté)
        public static Vector3 Center => new Vector3(C.x, 0f, C.y);
        public static float MaxR { get; private set; } = 600f;
        public static bool Planned { get; private set; }

        const int Rays = 720;
        static float[] radius = new float[Rays];
        static Rect[] keep = new Rect[0];      // la ville, l'aérodrome, le métro aérien : plats, pas de montagne
        static Vector2 peak, peak2;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { SeaLevel = -10f; Planned = false; flatReady = false; Settlements.Clear(); }

        /// <summary>Dessine l'île (contour, mer, montagnes) avant que quoi que ce soit ne soit construit.</summary>
        public static void Plan(float total, float amplitude)
        {
            Total = total;
            SeaLevel = -(2.6f + 2.2f + 1.1f) * amplitude - 1.6f;     // sous le point le plus bas des collines de la ville
            keep = new[]
            {
                Rect.MinMaxRect(-8f, -30f, total + 8f, total + 8f),      // la ville et son métro aérien
                Rect.MinMaxRect(total + 10f, -70f, total + 90f, total + 70f),   // la plaine de l'Est (ancien aérodrome) : pas de montagne
            };
            // La ville est sur la côte nord : le centre de l'île est au sud-est
            C = new Vector2(total * 0.75f, -total * 0.55f);
            peak = C + new Vector2(-30f, -70f);
            peak2 = C + new Vector2(230f, -130f);
            // L'île de l'aéroport, au large au nord-est (une grande île plate, reliée par deux ponts)
            AirC = new Vector2(600f, 600f) * (total / 220f);
            AirLevel = SeaLevel + 3.5f;
            // Les petites villes et les villages (aplanis, et toujours bien à l'intérieur des terres)
            Settlements.Clear(); flatReady = false;
            float sk = total / 220f;
            AddSettlement("Pointe-aux-Blocs", new Vector2(-185f, -385f) * sk, new Vector2(45f, 40f), 55f, true);
            AddSettlement("Saint-Cube-les-Bains", new Vector2(525f, -215f) * sk, new Vector2(45f, 40f), 55f, true);
            AddSettlement("Les Cubières", new Vector2(-60f, -250f) * sk, new Vector2(25f, 25f), 35f, false);
            AddSettlement("Bloc-Plage", new Vector2(90f, -450f) * sk, new Vector2(25f, 25f), 35f, false);
            AddSettlement("Le Hameau du Ravin", new Vector2(300f, -170f) * sk, new Vector2(25f, 25f), 35f, false);
            // Rayon de la côte dans chaque direction : un ovale découpé, mais toujours 80 m au-delà de la ville
            float max = 0f;
            var need = new float[Rays];
            for (int i = 0; i < Rays; i++)
            {
                float t = i / (float)Rays * Mathf.PI * 2f;
                float baseR = 450f + 75f * Mathf.Cos(2f * (t - 0.5f)) + 30f * Mathf.Sin(3f * t + 1f) + 18f * Mathf.Sin(5f * t + 2f)
                            + 11f * Mathf.Sin(7f * t + 0.5f) + 7f * Mathf.Sin(11f * t + 3f) + 4f * Mathf.Sin(17f * t + 1.3f) + 2.5f * Mathf.Sin(29f * t);
                radius[i] = baseR;
                need[i] = Need(t);
            }
            // La côte reste toujours bien au-delà de la ville (on « gonfle » le besoin sur ±15° avant de lisser)
            for (int i = 0; i < Rays; i++)
            {
                float far = 0f;
                for (int j = -30; j <= 30; j++) far = Mathf.Max(far, need[(i + j + Rays) % Rays]);
                float t = i / (float)Rays * Mathf.PI * 2f;
                radius[i] = Mathf.Max(radius[i], far + 95f + 12f * Mathf.Sin(9f * t));
            }
            // On adoucit les cassures (pas de pointe bizarre)
            for (int pass = 0; pass < 6; pass++)
            {
                var b = new float[Rays];
                for (int i = 0; i < Rays; i++)
                    b[i] = (radius[(i + Rays - 2) % Rays] + radius[(i + Rays - 1) % Rays] * 2f + radius[i] * 3f + radius[(i + 1) % Rays] * 2f + radius[(i + 2) % Rays]) / 9f;
                radius = b;
            }
            for (int i = 0; i < Rays; i++) max = Mathf.Max(max, radius[i]);
            MaxR = max;
            // Le ravin de l'Est : une gorge nord-sud qui sépare l'aérodrome des Hauts de l'Est (plateau)
            float k = total / 220f;
            Vector2[] raw = { new Vector2(348f, -340f), new Vector2(362f, -250f), new Vector2(372f, -165f), new Vector2(384f, -80f),
                              new Vector2(393f, 0f), new Vector2(398f, 80f), new Vector2(392f, 160f), new Vector2(400f, 240f) };
            RavineAxis = new Vector2[raw.Length];
            ravMin = new Vector2(1e9f, 1e9f); ravMax = new Vector2(-1e9f, -1e9f);
            for (int i = 0; i < raw.Length; i++)
            {
                RavineAxis[i] = raw[i] * k;
                ravMin = Vector2.Min(ravMin, RavineAxis[i]); ravMax = Vector2.Max(ravMax, RavineAxis[i]);
            }
            Planned = true;
            // Hauteur de chaque ville : la hauteur médiane du terrain d'origine (sans aplanir)
            for (int i = 0; i < Settlements.Count; i++)
            {
                var st = Settlements[i];
                var hs = new List<float>();
                for (int a = 0; a <= 4; a++)
                    for (int b = 0; b <= 4; b++)
                        hs.Add(CityTerrain.Height(Mathf.Lerp(st.rect.xMin, st.rect.xMax, a / 4f), Mathf.Lerp(st.rect.yMin, st.rect.yMax, b / 4f)));
                hs.Sort();
                st.target = Mathf.Max(hs[hs.Count / 2], SeaLevel + 3.5f);
                Settlements[i] = st;
            }
            flatReady = true;
        }

        /// <summary>Jusqu'où, dans la direction t, s'étendent la ville et l'aérodrome (vus du centre de l'île).</summary>
        static float Need(float t)
        {
            Vector2 d = new Vector2(Mathf.Cos(t), Mathf.Sin(t));
            float far = 0f;
            for (float r = 0f; r < 1600f; r += 2f)
            {
                Vector2 p = C + d * r;
                foreach (var k in keep) if (k.Contains(p)) { far = r; break; }
                foreach (var st in Settlements) if (st.rect.Contains(p)) { far = r; break; }
            }
            return far;
        }

        // ---------------- Petites villes et villages ----------------

        public struct Settlement
        {
            public string name;
            public Rect rect;
            public float blend, target;
            public bool town;
            public Vector2 Center => rect.center;
        }
        public static readonly List<Settlement> Settlements = new List<Settlement>();
        static bool flatReady;

        static void AddSettlement(string name, Vector2 c, Vector2 half, float blend, bool town)
        {
            Settlements.Add(new Settlement { name = name, rect = new Rect(c - half, half * 2f), blend = blend, town = town });
        }

        /// <summary>Distance au bord de la ville / du village (0 dedans).</summary>
        public static float SettlementDist(Settlement st, float x, float z)
        {
            float dx = Mathf.Max(st.rect.xMin - x, 0f, x - st.rect.xMax), dz = Mathf.Max(st.rect.yMin - z, 0f, z - st.rect.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Dans une ville ou un village (ou tout près) ?</summary>
        public static bool InSettlement(float x, float z, float margin)
        {
            foreach (var st in Settlements) if (SettlementDist(st, x, z) <= margin) return true;
            return false;
        }

        /// <summary>Les villes et villages sont posés sur un terrain aplani, qui rejoint le relief en douceur.</summary>
        public static float Flatten(float x, float z, float h)
        {
            if (!flatReady) return h;
            foreach (var st in Settlements)
            {
                float d = SettlementDist(st, x, z);
                if (d >= st.blend) continue;
                float w = 1f - Mathf.SmoothStep(0f, 1f, d / st.blend);
                h = Mathf.Lerp(h, st.target, w);
            }
            return h;
        }

        // ---------------- Le ravin de l'Est ----------------

        public static Vector2[] RavineAxis = new Vector2[0];
        public const float RavineHalf = 34f, RavineDepth = 32f, PlateauUp = 18f;
        static Vector2 ravMin, ravMax;

        /// <summary>Distance à l'axe du ravin ; east = vrai si l'on est du côté du plateau (à l'est).</summary>
        public static float RavineDist(float x, float z, out bool east)
        {
            float best = float.MaxValue; east = false;
            for (int i = 0; i < RavineAxis.Length - 1; i++)
            {
                Vector2 a = RavineAxis[i], ab = RavineAxis[i + 1] - a, ap = new Vector2(x, z) - a;
                float u = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
                float d = (a + ab * u - new Vector2(x, z)).magnitude;
                if (d < best) { best = d; east = ab.x * ap.y - ab.y * ap.x < 0f; }
            }
            return best;
        }

        /// <summary>
        /// Le relief autour du ravin : les deux bords sont relevés (le plateau des Hauts de l'Est est large à l'est),
        /// puis la gorge est creusée jusqu'à une rivière, un peu au-dessus de la mer. Rien près de la côte.
        /// </summary>
        public static float Gorge(float x, float z, float h)
        {
            if (!Planned || RavineAxis.Length < 2) return h;
            if (x < ravMin.x - 110f || x > ravMax.x + 270f || z < ravMin.y - 270f || z > ravMax.y + 270f) return h;
            float d = RavineDist(x, z, out bool east);
            if (d > (east ? 260f : 100f)) return h;
            float fi = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 110f, Inland(x, z)));
            if (fi <= 0f) return h;
            float up = east ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(150f, 260f, d))
                            : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 100f, d));
            float k = Total / 220f;
            up *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-260f * k, -120f * k, z));   // le plateau s'abaisse vers Saint-Cube
            h += PlateauUp * up * fi;
            if (d >= RavineHalf) return h;
            float bottom = Mathf.Max(SeaLevel + 1.6f, h - RavineDepth);
            float cut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7f, RavineHalf, d));
            return Mathf.Lerp(h, bottom, cut * fi);
        }

        /// <summary>La gorge est-elle vraiment creusée ici (pour la rivière) ?</summary>
        public static float RavineStrength(float x, float z) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 110f, Inland(x, z)));

        public const float SnowLine = 84f;

        public static float Angle(float x, float z) { float a = Mathf.Atan2(z - C.y, x - C.x); return a < 0f ? a + Mathf.PI * 2f : a; }

        /// <summary>Distance du centre de l'île à la côte, dans la direction de (x, z).</summary>
        public static float CoastR(float x, float z) => RadiusAt(Angle(x, z));
        public static float RadiusAt(float angle)
        {
            float f = angle / (Mathf.PI * 2f) * Rays;
            int i = Mathf.FloorToInt(f);
            float u = f - i;
            return Mathf.Lerp(radius[((i % Rays) + Rays) % Rays], radius[(((i + 1) % Rays) + Rays) % Rays], u);
        }
        public static Vector2 Dir(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        /// <summary>Le point à « inland » mètres à l'intérieur de la côte, dans la direction angle.</summary>
        public static Vector2 CoastPoint(float angle, float inland) => C + Dir(angle) * (RadiusAt(angle) - inland);

        /// <summary>De combien de mètres on est à l'intérieur des terres (négatif : en mer).</summary>
        public static float Inland(float x, float z)
        {
            if (!Planned) return 9999f;
            float dx = x - C.x, dz = z - C.y;
            return CoastR(x, z) - Mathf.Sqrt(dx * dx + dz * dz);
        }

        internal static float DistToKeep(float x, float z)
        {
            float best = 9999f;
            foreach (var k in keep)
            {
                float dx = Mathf.Max(k.xMin - x, 0f, x - k.xMax), dz = Mathf.Max(k.yMin - z, 0f, z - k.yMax);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        /// <summary>Le massif : le Piton des Blocs, un second sommet, des crêtes et des ravines.</summary>
        public static float Mountain(float x, float z)
        {
            if (!Planned) return 0f;
            if (AirInland(x, z) > -40f) return 0f;   // l'île de l'aéroport est plate
            float mask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(35f, 170f, DistToKeep(x, z)));
            if (mask <= 0f) return 0f;
            Vector2 p = new Vector2(x, z);
            float h = 105f * Mathf.Exp(-(p - peak).sqrMagnitude / (240f * 240f))
                    + 35f * Mathf.Exp(-(p - peak2).sqrMagnitude / (110f * 110f))
                    + 9f * Mathf.Sin(x * 0.021f + 0.4f) * Mathf.Sin(z * 0.017f + 1.1f)
                    + 5f * Mathf.Sin((x - z) * 0.036f + 2f) + 2.5f * Mathf.Sin((x + 2f * z) * 0.07f);
            float coast = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Beach, 150f, Inland(x, z)));
            return Mathf.Max(0f, h) * mask * coast;
        }

        /// <summary>Applique la côte : la plage descend vers la mer, puis le fond marin.</summary>
        public static float Coast(float x, float z, float h)
        {
            if (!Planned) return h;
            float s = Inland(x, z);
            float r = s >= Beach ? h
                    : s > 0f ? Mathf.Lerp(SeaLevel + 0.5f, h, Mathf.SmoothStep(0f, 1f, s / Beach))
                    : Mathf.Max(SeaLevel + 0.5f + s * 0.14f, SeaLevel - 9f);
            float w = PortWeight(x, z);
            return w > 0f ? Mathf.Lerp(r, PortLevel, w) : r;
        }

        // ---------------- Le port (au nord, entre le Pont du Port et l'A1) ----------------

        /// <summary>Le port s'étend de PortA0 à PortA1 (angles autour du centre de l'île), jusqu'au quai à QuayOut m en mer.</summary>
        public const float PortA0 = 69f * Mathf.Deg2Rad, PortA1 = 82f * Mathf.Deg2Rad, QuayOut = 40f, PortInner = 15f;
        const float PortBlendA = 2f * Mathf.Deg2Rad, PortBlendIn = 28f;
        public static float PortLevel => SeaLevel + 5f;

        /// <summary>1 sur les quais du port, 0 ailleurs (avec un fondu vers l'intérieur et sur les côtés).</summary>
        public static float PortWeight(float x, float z)
        {
            if (!Planned) return 0f;
            float a = Angle(x, z);
            if (a < PortA0 - PortBlendA || a > PortA1 + PortBlendA) return 0f;
            float s = Inland(x, z);
            if (s < -QuayOut || s > PortInner + PortBlendIn) return 0f;
            float wa = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PortA0 - PortBlendA, PortA0, a))
                     * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PortA1 + PortBlendA, PortA1, a));
            float wi = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PortInner, PortInner + PortBlendIn, s));
            return wa * wi;
        }

        /// <summary>Sur les quais (là où on peut poser des conteneurs) ?</summary>
        public static bool InPort(float x, float z, float margin = 0f)
        {
            if (!Planned) return false;
            float a = Angle(x, z), s = Inland(x, z), r = Mathf.Max(1f, CoastR(x, z));
            float m = margin / r;
            return a > PortA0 + m && a < PortA1 - m && s > -QuayOut + margin && s < PortInner - margin;
        }

        // ---------------- L'île de l'aéroport ----------------

        public static Vector2 AirC { get; private set; } = new Vector2(600f, 600f);
        public const float AirA = 300f, AirB = 140f, AirBeach = 22f;
        public static float AirLevel { get; private set; } = -6f;

        /// <summary>Distance du centre de l'île de l'aéroport à sa côte, dans la direction th.</summary>
        static float AirRadius(float th)
        {
            float c = Mathf.Cos(th), s = Mathf.Sin(th);
            return AirA * AirB / Mathf.Sqrt(AirB * AirB * c * c + AirA * AirA * s * s) + 8f * Mathf.Sin(5f * th) + 5f * Mathf.Sin(9f * th + 1f);
        }

        /// <summary>De combien de mètres on est à l'intérieur de l'île de l'aéroport (négatif : en mer).</summary>
        public static float AirInland(float x, float z)
        {
            if (!Planned) return -9999f;
            float dx = x - AirC.x, dz = z - AirC.y;
            return AirRadius(Mathf.Atan2(dz, dx)) - Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Le sol de l'île de l'aéroport (plat, avec sa plage) ; très bas ailleurs.</summary>
        public static float AirportHeight(float x, float z)
        {
            float s = AirInland(x, z);
            if (s < -80f) return -9999f;
            if (s >= AirBeach) return AirLevel;
            if (s > 0f) return Mathf.Lerp(SeaLevel + 0.5f, AirLevel, Mathf.SmoothStep(0f, 1f, s / AirBeach));
            return Mathf.Max(SeaLevel + 0.5f + s * 0.14f, SeaLevel - 9f);
        }

        /// <summary>À l'intérieur des terres, sur l'une ou l'autre île.</summary>
        public static float InlandAny(float x, float z) => Mathf.Max(Inland(x, z), AirInland(x, z));

        /// <summary>Le point de la côte de l'île de l'aéroport dans la direction de p (pour un naufragé).</summary>
        public static Vector2 AirShore(Vector2 p, float inland)
        {
            float th = Mathf.Atan2(p.y - AirC.y, p.x - AirC.x);
            return AirC + Dir(th) * (AirRadius(th) - inland);
        }

        static void BuildAirportLand(Transform root)
        {
            const int Ang = 360, Rings = 30, SandRings = 10;
            var gv = new List<Vector3>(); var guv = new List<Vector2>(); var gt = new List<int>();
            var sv = new List<Vector3>(); var suv = new List<Vector2>(); var st = new List<int>();
            gv.Add(new Vector3(AirC.x, AirLevel - 0.08f, AirC.y)); guv.Add(AirC);
            for (int a = 0; a < Ang; a++)
            {
                float t = a / (float)Ang * Mathf.PI * 2f, r = AirRadius(t) - AirBeach + 2f;
                for (int k = 1; k <= Rings; k++)
                {
                    Vector2 p = AirC + Dir(t) * (r * k / Rings);
                    gv.Add(V(p.x, p.y)); guv.Add(p);
                }
                float r0 = AirRadius(t) - AirBeach - 1f, r1 = AirRadius(t) + 40f;
                for (int k = 0; k <= SandRings; k++)
                {
                    Vector2 p = AirC + Dir(t) * Mathf.Lerp(r0, r1, k / (float)SandRings);
                    sv.Add(V(p.x, p.y) + Vector3.down * 0.02f); suv.Add(p);
                }
            }
            int G(int a, int k) => k == 0 ? 0 : 1 + (a % Ang) * Rings + (k - 1);
            for (int a = 0; a < Ang; a++)
                for (int k = 0; k < Rings; k++)
                {
                    if (k == 0) { Tri(gv, gt, 0, G(a, 1), G(a + 1, 1)); continue; }
                    Tri(gv, gt, G(a, k), G(a, k + 1), G(a + 1, k));
                    Tri(gv, gt, G(a, k + 1), G(a + 1, k + 1), G(a + 1, k));
                }
            int S(int a, int k) => (a % Ang) * (SandRings + 1) + k;
            for (int a = 0; a < Ang; a++)
                for (int k = 0; k < SandRings; k++)
                {
                    Tri(sv, st, S(a, k), S(a, k + 1), S(a + 1, k));
                    Tri(sv, st, S(a, k + 1), S(a + 1, k + 1), S(a + 1, k));
                }
            Mesh(root, "Ile de l'aeroport", gv, guv, gt, VoxelKit.Solid(VoxelKit.Hex("#7DCB6A")));
            Mesh(root, "Plage de l'aeroport", sv, suv, st, VoxelKit.Solid(VoxelKit.Hex("#F2DA94"), 0.1f));
            // Quelques palmiers sur la plage
            var rnd = new System.Random(5);
            for (int i = 0; i < 70; i++)
            {
                float t = (float)rnd.NextDouble() * Mathf.PI * 2f;
                Vector2 p = AirC + Dir(t) * (AirRadius(t) - AirBeach * (0.3f + 0.5f * (float)rnd.NextDouble()));
                if (NearRoad(p)) continue;
                Palm(root, new Vector3(p.x, CityTerrain.Height(p.x, p.y), p.y), (float)rnd.NextDouble() * 360f, 5f + (float)rnd.NextDouble() * 3f);
            }
        }

        // ---------------- Construction ----------------

        public static void Build(Transform parent, float total)
        {
            var root = new GameObject("Ile et ocean").transform;
            root.SetParent(parent, false);
            BuildLand(root);
            BuildAirportLand(root);
            BuildOcean(root);
            BuildIslets(root);
            BuildRiver(root);
            root.gameObject.AddComponent<Ocean>();
        }

        static bool InCity(float x, float z) => x > -1f && z > -1f && x < Total + 1f && z < Total + 1f;

        /// <summary>Le sol de l'île : herbe (et roche sur les sommets) puis la plage, en anneaux qui suivent la côte.</summary>
        static void BuildLand(Transform root)
        {
            const int Ang = 540, Rings = 90, SandRings = 14;
            var grassV = new List<Vector3>(); var grassUV = new List<Vector2>(); var grassT = new List<int>();
            var sandV = new List<Vector3>(); var sandUV = new List<Vector2>(); var sandT = new List<int>();
            // Herbe : du centre jusqu'au haut de la plage
            grassV.Add(V(C.x, C.y)); grassUV.Add(C);
            for (int a = 0; a < Ang; a++)
            {
                float t = a / (float)Ang * Mathf.PI * 2f;
                float r = RadiusAt(t) - Beach + 2f;
                for (int k = 1; k <= Rings; k++)
                {
                    Vector2 p = C + Dir(t) * (r * k / Rings);
                    grassV.Add(V(p.x, p.y)); grassUV.Add(p);
                }
            }
            int G(int a, int k) => k == 0 ? 0 : 1 + (a % Ang) * Rings + (k - 1);
            for (int a = 0; a < Ang; a++)
                for (int k = 0; k < Rings; k++)
                {
                    if (k == 0) { Tri(grassV, grassT, 0, G(a, 1), G(a + 1, 1)); continue; }
                    Tri(grassV, grassT, G(a, k), G(a, k + 1), G(a + 1, k));
                    Tri(grassV, grassT, G(a, k + 1), G(a + 1, k + 1), G(a + 1, k));
                }
            // Plage : du haut de la plage jusque sous l'eau
            for (int a = 0; a < Ang; a++)
            {
                float t = a / (float)Ang * Mathf.PI * 2f;
                float r0 = RadiusAt(t) - Beach - 1f, r1 = RadiusAt(t) + 40f;
                for (int k = 0; k <= SandRings; k++)
                {
                    Vector2 p = C + Dir(t) * Mathf.Lerp(r0, r1, k / (float)SandRings);
                    sandV.Add(V(p.x, p.y) + Vector3.down * 0.02f); sandUV.Add(p);
                }
            }
            int S(int a, int k) => (a % Ang) * (SandRings + 1) + k;
            for (int a = 0; a < Ang; a++)
                for (int k = 0; k < SandRings; k++)
                {
                    Tri(sandV, sandT, S(a, k), S(a, k + 1), S(a + 1, k));
                    Tri(sandV, sandT, S(a, k + 1), S(a + 1, k + 1), S(a + 1, k));
                }
            Mesh(root, "Herbe et collines", grassV, grassUV, grassT, VoxelKit.Solid(VoxelKit.Hex("#7DCB6A")));
            // La neige sur les sommets : une couche blanche, un peu au-dessus de l'herbe, aux bords irréguliers
            var snowV = new List<Vector3>(); var snowUV = new List<Vector2>(); var snowT = new List<int>();
            var remap = new Dictionary<int, int>();
            int Snow(int i)
            {
                if (remap.TryGetValue(i, out int j)) return j;
                j = snowV.Count; snowV.Add(grassV[i] + Vector3.up * 0.12f); snowUV.Add(grassUV[i]); remap[i] = j;
                return j;
            }
            for (int i = 0; i < grassT.Count; i += 3)
            {
                Vector3 a = grassV[grassT[i]], b = grassV[grassT[i + 1]], c = grassV[grassT[i + 2]];
                float y = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                float wobble = 3f * Mathf.Sin(a.x * 0.09f) + 2f * Mathf.Sin(a.z * 0.13f + 1f);
                if (y < SnowLine + wobble) continue;
                snowT.Add(Snow(grassT[i])); snowT.Add(Snow(grassT[i + 1])); snowT.Add(Snow(grassT[i + 2]));
            }
            if (snowT.Count > 0) Mesh(root, "Neige", snowV, snowUV, snowT, VoxelKit.Solid(VoxelKit.Hex("#F4F8FF"), 0.35f));
            Mesh(root, "Plage", sandV, sandUV, sandT, VoxelKit.Solid(VoxelKit.Hex("#F2DA94"), 0.1f));

            // Rochers sur les hauteurs, palmiers et parasols sur la plage
            var rnd = new System.Random(7);
            Color rock = VoxelKit.Hex("#9A9286"), rockDark = VoxelKit.Hex("#7A746C");
            for (int i = 0; i < 260; i++)
            {
                float t = (float)rnd.NextDouble() * Mathf.PI * 2f;
                Vector2 p = C + Dir(t) * (RadiusAt(t) * Mathf.Sqrt((float)rnd.NextDouble()));
                float h = CityTerrain.Height(p.x, p.y);
                if (Mountain(p.x, p.y) < 25f || NearRoad(p)) continue;
                float sz = 2f + (float)rnd.NextDouble() * 5f;
                var r = VoxelKit.Cube("Rocher", root, new Vector3(p.x, h + sz * 0.3f, p.y), new Vector3(sz, sz * 0.8f, sz * 0.9f), rnd.NextDouble() < 0.5 ? rock : rockDark);
                r.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 90f, 0f);
                r.isStatic = true;
            }
            for (int i = 0; i < 220; i++)
            {
                float t = (float)rnd.NextDouble() * Mathf.PI * 2f;
                Vector2 p = C + Dir(t) * (RadiusAt(t) * Mathf.Sqrt((float)rnd.NextDouble()));
                float m = Mountain(p.x, p.y);
                if (m < 4f || NearRoad(p)) continue;
                Palm(root, new Vector3(p.x, CityTerrain.Height(p.x, p.y), p.y), (float)rnd.NextDouble() * 360f, 5f + (float)rnd.NextDouble() * 4f);
            }
            for (int i = 0; i < 140; i++)
            {
                float t = (float)rnd.NextDouble() * Mathf.PI * 2f;
                Vector2 p = CoastPoint(t, Beach * (0.25f + 0.45f * (float)rnd.NextDouble()));
                if (InCity(p.x, p.y) || NearRoad(p)) continue;
                Vector3 at = new Vector3(p.x, CityTerrain.Height(p.x, p.y), p.y);
                if (at.y < SeaLevel + 0.7f) continue;
                if (rnd.NextDouble() < 0.6) Palm(root, at, (float)rnd.NextDouble() * 360f, 5f + (float)rnd.NextDouble() * 3f);
                else Parasol(root, at, (float)rnd.NextDouble() * 360f, rnd.Next(4));
            }
        }

        /// <summary>Près d'une route ou d'un bâtiment (pour ne pas planter un palmier au milieu) ?</summary>
        static bool NearRoad(Vector2 p)
        {
            if (PortWeight(p.x, p.y) > 0f || Marina.Near(p)) return true;
            if (DistToKeep(p.x, p.y) < 6f) return true;
            if (CityGrid.AvenueDistance(p.x, p.y) < 9f) return true;
            if (Districts.Occupied(p, 2f)) return true;
            if (InSettlement(p.x, p.y, 6f)) return true;
            if (Highways.Near(p, 12f)) return true;
            foreach (var pts in CoastRoads.Paths)
                for (int k = 0; k < pts.Length - 1; k++)
                {
                    Vector2 a = pts[k], ab = pts[k + 1] - a;
                    float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
                    if ((a + ab * u - p).magnitude < 3f) return true;
                }
            foreach (var (pts, half) in CoastRoads.Roads)
                for (int k = 0; k < pts.Length - 1; k++)
                {
                    Vector2 a = pts[k], ab = pts[k + 1] - a;
                    float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
                    if ((a + ab * u - p).magnitude < half + 4f) return true;
                }
            return false;
        }

        static Vector3 V(float x, float z)
        {
            float y = CityTerrain.Height(x, z) - 0.08f;
            if (InCity(x, z)) y -= 0.35f;   // sous le bitume de la ville
            return new Vector3(x, y, z);
        }

        static void Mesh(Transform root, string name, List<Vector3> v, List<Vector2> uv, List<int> tri, Material mat)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
        }

        /// <summary>Ajoute un triangle dont la face regarde vers le haut.</summary>
        static void Tri(List<Vector3> v, List<int> tris, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (n.y >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); }
        }

        static GameObject Quad(Transform root, string name, float y, float size, Material mat)
        {
            var mesh = new Mesh { name = name };
            float h = size / 2f;
            Vector3 c = Center;
            // Découpé en carreaux de moins de 400 m (la physique n'aime pas les très grands triangles)
            int n = Mathf.Max(1, Mathf.CeilToInt(size / 400f));
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n; j++)
                {
                    float u = i / (float)n, w = j / (float)n;
                    v.Add(c + new Vector3(-h + size * u, y, -h + size * w)); uv.Add(new Vector2(u, w));
                }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    int a = i * (n + 1) + j, b = a + n + 1;
                    tri.Add(a); tri.Add(a + 1); tri.Add(b + 1);
                    tri.Add(a); tri.Add(b + 1); tri.Add(b);
                }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>La rivière au fond du ravin, jusqu'à la mer des deux côtés.</summary>
        static void BuildRiver(Transform root)
        {
            if (RavineAxis.Length < 2) return;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var dense = new List<Vector2>();
            for (int i = 0; i < RavineAxis.Length - 1; i++)
            {
                int n = Mathf.CeilToInt((RavineAxis[i + 1] - RavineAxis[i]).magnitude / 3f);
                for (int s = 0; s < n; s++) dense.Add(Vector2.Lerp(RavineAxis[i], RavineAxis[i + 1], s / (float)n));
            }
            dense.Add(RavineAxis[RavineAxis.Length - 1]);
            const float half = 3.5f;
            float dist = 0f;
            bool open = false;
            for (int i = 0; i < dense.Count; i++)
            {
                Vector2 p = dense[i];
                bool wet = RavineStrength(p.x, p.y) > 0.3f && Inland(p.x, p.y) > 20f;
                if (!wet) { open = false; continue; }
                Vector2 dir = (dense[Mathf.Min(dense.Count - 1, i + 1)] - dense[Mathf.Max(0, i - 1)]).normalized;
                Vector2 side = new Vector2(dir.y, -dir.x) * half;
                float y = CityTerrain.Height(p.x, p.y) + 0.25f;
                if (i > 0) dist += (dense[i] - dense[i - 1]).magnitude;
                v.Add(new Vector3(p.x - side.x, y, p.y - side.y)); uv.Add(new Vector2(0f, dist));
                v.Add(new Vector3(p.x + side.x, y, p.y + side.y)); uv.Add(new Vector2(1f, dist));
                if (open) { int b = v.Count - 4; Tri(v, t, b, b + 1, b + 2); Tri(v, t, b + 1, b + 3, b + 2); }
                open = true;
            }
            if (t.Count == 0) return;
            var go = new GameObject("Riviere du ravin");
            go.transform.SetParent(root, false);
            var mesh = new UnityEngine.Mesh { name = "Riviere" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = VoxelKit.Glass(VoxelKit.Hex("#2FB6D6"), 0.8f);
        }

        static void BuildOcean(Transform root)
        {
            // Le fond (sable mouillé, plus sombre) puis la surface turquoise, légèrement transparente près des plages
            var floor = Quad(root, "Fond marin", SeaLevel - 9.05f, 9000f, VoxelKit.Solid(VoxelKit.Hex("#2C7F8E"), 0.1f));
            floor.AddComponent<MeshCollider>().sharedMesh = floor.GetComponent<MeshFilter>().sharedMesh;   // un avion qui s'abîme en mer touche le fond
            var sea = Quad(root, "Ocean", SeaLevel, 9000f, VoxelKit.Glass(VoxelKit.Hex("#1EA6C8"), 0.82f));
            sea.GetComponent<MeshRenderer>().receiveShadows = true;
        }

        // ---------------- Îlots ----------------

        static void BuildIslets(Transform root)
        {
            // (angle en degrés, distance au large de la côte, rayon, phare ?)
            var islets = new (float ang, float off, float r, bool lighthouse)[]
            {
                (100f, 230f, 34f, true), (120f, 380f, 22f, false), (170f, 240f, 18f, false),
                (230f, 420f, 40f, false), (300f, 300f, 26f, false), (345f, 520f, 30f, false),
            };
            int seed = 11;
            foreach (var isl in islets)
            {
                float a = isl.ang * Mathf.Deg2Rad;
                Vector2 p = C + Dir(a) * (RadiusAt(a) + isl.off);
                Islet(root, new Vector3(p.x, 0f, p.y), isl.r, isl.lighthouse, seed++);
            }
        }

        static void Islet(Transform root, Vector3 center, float radius, bool lighthouse, int seed)
        {
            var rnd = new System.Random(seed);
            var t = new GameObject("Ilot").transform;
            t.SetParent(root, false);
            t.position = new Vector3(center.x, SeaLevel, center.z);
            Color sand = VoxelKit.Hex("#F2DA94"), grass = VoxelKit.Hex("#7DCB6A"), rock = VoxelKit.Hex("#9A9286");
            const float cell = 6f;
            // Gros blocs en gradins : sable au bord, herbe et rochers au sommet
            int layers = 4;
            var tops = new List<Vector3>();
            for (int l = 0; l < layers; l++)
            {
                float r = radius * (1f - l * 0.22f);
                float y0 = -4f + l * 2.2f, h = l == 0 ? 5f : 2.2f;
                for (float x = -r; x <= r; x += cell)
                for (float z = -r; z <= r; z += cell)
                {
                    float wob = 1f + 0.18f * Mathf.Sin(x * 0.21f + seed) * Mathf.Cos(z * 0.17f + seed);
                    if (new Vector2(x, z).magnitude > r * wob) continue;
                    Color col = l <= 1 ? sand : (l == layers - 1 && rnd.NextDouble() < 0.3 ? rock : grass);
                    VoxelKit.Cube("Bloc", t, new Vector3(x, y0 + h / 2f, z), new Vector3(cell, h, cell), col, false);
                    if (l == layers - 1 || (l == layers - 2 && rnd.NextDouble() < 0.25)) tops.Add(new Vector3(x, y0 + h, z));
                }
            }
            // Palmiers au sommet
            foreach (var top in tops)
                if (rnd.NextDouble() < 0.45) Palm(t, t.position + top, (float)rnd.NextDouble() * 360f, 6f + (float)rnd.NextDouble() * 4f, true);
            if (lighthouse && tops.Count > 0)
            {
                // Le phare de Blockburg : rayé rouge et blanc, lanterne qui brille la nuit
                Vector3 b = tops[tops.Count / 2];
                var ph = new GameObject("Phare").transform;
                ph.SetParent(t, false);
                ph.localPosition = b;
                for (int k = 0; k < 7; k++)
                    VoxelKit.Cube("Tour", ph, new Vector3(0f, 1.5f + k * 3f, 0f), new Vector3(4f - k * 0.25f, 3f, 4f - k * 0.25f),
                                  k % 2 == 0 ? VoxelKit.Hex("#F4F2EE") : VoxelKit.Hex("#E0383E"), false);
                VoxelKit.Cube("Balcon", ph, new Vector3(0f, 21.2f, 0f), new Vector3(3.6f, 0.4f, 3.6f), VoxelKit.Hex("#2E3440"), false);
                VoxelKit.Cube("Lanterne", ph, new Vector3(0f, 22.6f, 0f), new Vector3(2f, 2.4f, 2f), VoxelKit.Glow(VoxelKit.Hex("#FFE08A"), 3f), false);
                VoxelKit.Cube("Coupole", ph, new Vector3(0f, 24.2f, 0f), new Vector3(2.4f, 0.8f, 2.4f), VoxelKit.Hex("#E0383E"), false);
            }
            // Un seul lot de dessin pour tous les blocs de l'îlot
            StaticBatchingUtility.Combine(t.gameObject);
        }

        public static void Palm(Transform parent, Vector3 at, float yaw, float height, bool isStatic = false)
        {
            var p = new GameObject("Palmier").transform;
            p.SetParent(parent, true);
            p.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Color trunk = VoxelKit.Hex("#A2764E"), leaf = VoxelKit.Hex("#3FAE4E"), leafDark = VoxelKit.Hex("#2E8C3E");
            int seg = Mathf.RoundToInt(height / 0.8f);
            float lean = 0f;
            for (int k = 0; k < seg; k++)
            {
                lean = 0.04f * k * k / seg;
                VoxelKit.Cube("Tronc", p, new Vector3(lean, 0.4f + k * 0.8f, 0f), new Vector3(0.45f, 0.82f, 0.45f), k % 2 == 0 ? trunk : VoxelKit.Hex("#8E6542"), false);
            }
            Vector3 top = new Vector3(lean, seg * 0.8f, 0f);
            for (int f = 0; f < 6; f++)
            {
                float a = f * 60f;
                var fr = new GameObject("Palme").transform;
                fr.SetParent(p, false);
                fr.localPosition = top;
                fr.localRotation = Quaternion.Euler(0f, a, 0f);
                VoxelKit.Cube("Feuille", fr, new Vector3(0f, 0.05f, 1.0f), new Vector3(0.7f, 0.15f, 2.0f), f % 2 == 0 ? leaf : leafDark, false);
                VoxelKit.Cube("Feuille", fr, new Vector3(0f, -0.35f, 2.2f), new Vector3(0.55f, 0.15f, 1.0f), f % 2 == 0 ? leaf : leafDark, false);
            }
            VoxelKit.Cube("Noix", p, top + new Vector3(0.25f, -0.3f, 0.2f), new Vector3(0.35f, 0.35f, 0.35f), VoxelKit.Hex("#5A3B22"), false);
            // Le tronc arrête les voitures (pas les feuilles)
            if (!isStatic)
            {
                var col = p.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, height / 2f, 0f);
                col.size = new Vector3(0.5f, height, 0.5f);
            }
        }

        static void Parasol(Transform parent, Vector3 at, float yaw, int colorIndex)
        {
            Color[] tops = { VoxelKit.Hex("#FF5C8A"), VoxelKit.Hex("#FFC93A"), VoxelKit.Hex("#3FB8FF"), VoxelKit.Hex("#7CE05A") };
            var p = new GameObject("Parasol").transform;
            p.SetParent(parent, true);
            p.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            VoxelKit.Cube("Mat", p, new Vector3(0f, 1.2f, 0f), new Vector3(0.08f, 2.4f, 0.08f), Color.white, false);
            VoxelKit.Cube("Toile", p, new Vector3(0f, 2.4f, 0f), new Vector3(2.4f, 0.12f, 2.4f), tops[colorIndex], false);
            VoxelKit.Cube("Toile", p, new Vector3(0f, 2.55f, 0f), new Vector3(1.4f, 0.12f, 1.4f), tops[colorIndex], false);
            VoxelKit.Cube("Serviette", p, new Vector3(0.9f, 0.03f, 0.3f), new Vector3(0.8f, 0.04f, 1.7f), tops[(colorIndex + 2) % 4], false);
            // Transat
            VoxelKit.Cube("Transat", p, new Vector3(-0.9f, 0.3f, 0f), new Vector3(0.6f, 0.08f, 1.4f), Color.white, false);
            var back = VoxelKit.Cube("Dossier", p, new Vector3(-0.9f, 0.55f, 0.75f), new Vector3(0.6f, 0.08f, 0.6f), Color.white, false);
            back.transform.localRotation = Quaternion.Euler(-50f, 0f, 0f);
        }
    }

    /// <summary>
    /// La mer : une voiture qui coule éjecte le joueur (qui nage alors) ; trop loin au large, on est ramené sur la plage.
    /// </summary>
    public class Ocean : MonoBehaviour
    {
        PlayerController pc;
        float msgTime = -99f;
        GUIStyle big;

        void Update()
        {
            if (pc == null) { pc = FindFirstObjectByType<PlayerController>(); if (pc == null) return; }
            float sea = Island.SeaLevel;
            var car = pc.CurrentCar;
            if (car != null)
            {
                // La voiture coule : on sort et on nage
                if (!car.IsAircraft && !car.IsBoat && car.transform.position.y + 0.6f < sea - 0.9f) pc.EjectFromVehicle(false);
                return;
            }
            // Perdu au large (plus de 600 m de la côte) : un bateau te ramène sur la plage
            Vector3 p = pc.transform.position;
            if (!pc.IsSwimming || Island.InlandAny(p.x, p.z) > -600f) return;
            Vector2 sh = Island.AirInland(p.x, p.z) > Island.Inland(p.x, p.z)
                ? Island.AirShore(new Vector2(p.x, p.z), Island.AirBeach * 0.6f)
                : Island.CoastPoint(Island.Angle(p.x, p.z), Island.Beach * 0.6f);
            pc.Respawn(CityTerrain.OnGround(new Vector3(sh.x, 0f, sh.y), 0.2f));
            msgTime = Time.time;
        }

        void OnGUI()
        {
            if (Time.time - msgTime > 3f) return;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 26, fontStyle = FontStyle.Bold };
                big.normal.textColor = new Color(0.6f, 0.9f, 1f);
            }
            GUI.Label(new Rect(0, Screen.height * 0.22f, Screen.width, 40f), "Trop loin au large : un pêcheur te ramène sur la plage.", big);
        }
    }
}
