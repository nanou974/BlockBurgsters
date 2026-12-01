using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Le plan des rues de Blockburg. Comme à New York ou Chicago, c'est une grille… mais pas parfaite :
    /// les rues ne sont pas toutes à la même distance, donc les pâtés de maisons ont des tailles variées
    /// (des petits pâtés serrés, de grands îlots). Tout le monde passe par ici pour savoir où sont les rues.
    /// Carrefour (i, j) = croisement de la i-ème rue nord-sud (en x) et de la j-ème rue est-ouest (en z).
    /// </summary>
    public static class CityGrid
    {
        public static int N { get; private set; } = 5;          // pâtés par côté (N + 1 rues dans chaque sens)
        public static float Road { get; private set; } = 10f;   // largeur d'une rue
        public static float[] X = new float[0], Z = new float[0]; // axe de chaque rue (milieu de la chaussée)
        public static float Total => X.Length > 0 ? X[N] + Road / 2f : N * 42f + Road;

        // Proportions des pâtés : la moyenne fait 1 (la ville garde la même taille au total)
        static readonly float[] ShapeX = { 0.875f, 1.25f, 1f, 0.75f, 1.125f };
        static readonly float[] ShapeZ = { 1.125f, 0.8125f, 1f, 1.25f, 0.8125f };

        public static void Setup(int blocksPerSide, float averageBlock, float road)
        {
            N = blocksPerSide; Road = road;
            X = Axis(ShapeX, averageBlock);
            Z = Axis(ShapeZ, averageBlock);
            BuildAvenue();
        }

        // ---------------- L'avenue en diagonale (« Bloc-Broadway ») ----------------

        /// <summary>Carrefours traversés par l'avenue, du sud-ouest au nord-est (carrefours en étoile).</summary>
        public static Vector2Int[] AvenueNodes = new Vector2Int[0];
        /// <summary>Tracé complet de l'avenue (x, z), d'une plage à l'autre en passant par AvenueNodes.</summary>
        public static Vector2[] Avenue = new Vector2[0];
        public const float AvenueHalf = 5f;   // demi-largeur de la chaussée

        static void BuildAvenue()
        {
            var nodes = new System.Collections.Generic.List<Vector2Int>();
            for (int k = Mathf.Max(0, N - 3); k <= N; k++)
            {
                var v = new Vector2Int(k - Mathf.Max(0, N - 3), k);
                if (v.x <= N && v.y <= N) nodes.Add(v);
            }
            AvenueNodes = nodes.ToArray();
            if (AvenueNodes.Length < 2) { Avenue = new Vector2[0]; return; }
            var pts = new System.Collections.Generic.List<Vector2>();
            Vector2 P(Vector2Int k) => new Vector2(X[k.x], Z[k.y]);
            Vector2 first = P(AvenueNodes[0]), second = P(AvenueNodes[1]);
            Vector2 last = P(AvenueNodes[AvenueNodes.Length - 1]), before = P(AvenueNodes[AvenueNodes.Length - 2]);
            float reach = 45f;   // un peu au-delà de la ville (la côte est au moins 85 m plus loin)
            pts.Add(Extend(first, (first - second).normalized, -reach, Total + reach));
            foreach (var k in AvenueNodes) pts.Add(P(k));
            pts.Add(Extend(last, (last - before).normalized, -reach, Total + reach));
            Avenue = pts.ToArray();
        }

        /// <summary>Prolonge la demi-droite (p, d) jusqu'au bord du carré [lo, hi].</summary>
        static Vector2 Extend(Vector2 p, Vector2 d, float lo, float hi)
        {
            float t = 9999f;
            if (d.x > 0.001f) t = Mathf.Min(t, (hi - p.x) / d.x);
            if (d.x < -0.001f) t = Mathf.Min(t, (lo - p.x) / d.x);
            if (d.y > 0.001f) t = Mathf.Min(t, (hi - p.y) / d.y);
            if (d.y < -0.001f) t = Mathf.Min(t, (lo - p.y) / d.y);
            return p + d * t;
        }

        /// <summary>Distance (à plat) du point à l'axe de l'avenue.</summary>
        public static float AvenueDistance(float x, float z)
        {
            float best = 9999f;
            var p = new Vector2(x, z);
            for (int k = 0; k < Avenue.Length - 1; k++)
            {
                Vector2 a = Avenue[k], ab = Avenue[k + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                best = Mathf.Min(best, (a + ab * t - p).magnitude);
            }
            return best;
        }
        public static float AvenueDistance(Vector3 p) => AvenueDistance(p.x, p.z);

        /// <summary>Le rectangle (x0, z0)-(x1, z1) passe-t-il à moins de « margin » de l'axe de l'avenue ?</summary>
        public static bool RectNearAvenue(float x0, float z0, float x1, float z1, float margin)
        {
            for (int k = 0; k < Avenue.Length - 1; k++)
            {
                Vector2 a = Avenue[k], b = Avenue[k + 1];
                int steps = Mathf.CeilToInt((b - a).magnitude);
                for (int s = 0; s <= steps; s++)
                {
                    Vector2 q = Vector2.Lerp(a, b, s / (float)steps);
                    float dx = Mathf.Max(x0 - q.x, 0f, q.x - x1), dz = Mathf.Max(z0 - q.y, 0f, q.y - z1);
                    if (dx * dx + dz * dz < margin * margin) return true;
                }
            }
            return false;
        }

        /// <summary>Position du carrefour k sur l'avenue (-1 s'il n'en fait pas partie).</summary>
        public static int AvenueIndex(Vector2Int k)
        {
            for (int i = 0; i < AvenueNodes.Length; i++) if (AvenueNodes[i] == k) return i;
            return -1;
        }

        /// <summary>Y a-t-il une rue du carrefour k vers k + d ? (rues de la grille, ou l'avenue en diagonale)</summary>
        public static bool Linked(Vector2Int k, Vector2Int d)
        {
            var to = k + d;
            if (to.x < 0 || to.y < 0 || to.x > N || to.y > N || k.x < 0 || k.y < 0 || k.x > N || k.y > N) return false;
            if (d.x == 0 || d.y == 0) return Mathf.Abs(d.x + d.y) == 1;
            int a = AvenueIndex(k), b = AvenueIndex(to);
            return a >= 0 && b >= 0 && Mathf.Abs(a - b) == 1;
        }

        static float[] Axis(float[] shape, float block)
        {
            // Les tailles se répètent si la ville a plus de 5 pâtés ; on les recale pour garder la taille totale
            float sum = 0f;
            for (int i = 0; i < N; i++) sum += shape[i % shape.Length];
            float scale = N * block / sum;
            var a = new float[N + 1];
            a[0] = Road / 2f;
            for (int i = 0; i < N; i++)
                a[i + 1] = a[i] + Road + Mathf.Round(shape[i % shape.Length] * scale);
            // Le dernier arrondi tombe pile sur la taille d'origine
            a[N] = N * (block + Road) + Road / 2f;
            return a;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { X = new float[0]; Z = new float[0]; Avenue = new Vector2[0]; AvenueNodes = new Vector2Int[0]; }

        // ---------------- Carrefours et pâtés ----------------

        public static Vector3 Node(Vector2Int k) => new Vector3(X[k.x], 0f, Z[k.y]);
        public static Vector3 Node(int i, int j) => new Vector3(X[i], 0f, Z[j]);
        public static float BlockW(int i) => X[i + 1] - X[i] - Road;   // largeur (en x) des pâtés de la colonne i
        public static float BlockD(int j) => Z[j + 1] - Z[j] - Road;   // profondeur (en z) des pâtés de la rangée j
        /// <summary>Coin sud-ouest du pâté (i, j) (bord du trottoir).</summary>
        public static Vector3 Corner(int i, int j) => new Vector3(X[i] + Road / 2f, 0f, Z[j] + Road / 2f);
        public static Vector3 BlockCenter(int i, int j) => new Vector3((X[i] + X[i + 1]) / 2f, 0f, (Z[j] + Z[j + 1]) / 2f);
        /// <summary>Distance moyenne d'un carrefour au suivant.</summary>
        public static float AvgPitch => (Total - Road) / Mathf.Max(1, N);

        /// <summary>Rue la plus proche (indice) sur un axe.</summary>
        public static int Nearest(float[] axis, float v)
        {
            int best = 0;
            for (int k = 1; k < axis.Length; k++) if (Mathf.Abs(axis[k] - v) < Mathf.Abs(axis[best] - v)) best = k;
            return best;
        }
        public static int NearestX(float x) => Nearest(X, x);
        public static int NearestZ(float z) => Nearest(Z, z);
        public static Vector2Int NearestNode(Vector3 p) => new Vector2Int(NearestX(p.x), NearestZ(p.z));

        /// <summary>Position « en nombre de rues » le long d'un axe (2,5 = à mi-chemin entre la rue 2 et la rue 3).</summary>
        public static float Fraction(float[] axis, float v)
        {
            if (v <= axis[0]) return (v - axis[0]) / AvgPitch;
            for (int k = 0; k < axis.Length - 1; k++)
                if (v <= axis[k + 1]) return k + (v - axis[k]) / (axis[k + 1] - axis[k]);
            return axis.Length - 1 + (v - axis[axis.Length - 1]) / AvgPitch;
        }

        /// <summary>Indice du pâté qui contient v sur cet axe (hors chaussée), ou -1 sur une rue.</summary>
        public static int BlockIndex(float[] axis, float v)
        {
            for (int k = 0; k < axis.Length - 1; k++)
                if (v > axis[k] + Road / 2f && v < axis[k + 1] - Road / 2f) return k;
            return -1;
        }

        /// <summary>Le point (x, z) est-il sur un trottoir (dans un pâté de maisons) ?</summary>
        public static bool InBlock(float x, float z) => X.Length > 0 && BlockIndex(X, x) >= 0 && BlockIndex(Z, z) >= 0;
    }
}
