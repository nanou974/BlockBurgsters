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
        static void ResetOnPlay() { X = new float[0]; Z = new float[0]; }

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
