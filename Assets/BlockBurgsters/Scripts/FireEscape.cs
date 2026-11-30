using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Escalier de secours métallique en zigzag contre une façade, façon New York :
    /// des volées de marches qui montent de 3 m en alternant de sens, des paliers à chaque étage,
    /// une cage de garde-corps, puis une échelle jusqu'au toit.
    /// Les marches sont des rampes invisibles (le personnage y monte en marchant) habillées de marches.
    /// </summary>
    public static class FireEscape
    {
        public const float LandingW = 1.2f;   // largeur d'un palier (le long du mur)
        public const float Run = 4.2f;        // longueur d'une volée (le long du mur) : pente d'environ 35°
        public const float Rise = 3f;         // hauteur d'une volée (un étage)
        public const float LaneW = 0.85f;     // largeur d'une volée
        public const float WallGap = 0.1f;
        public const float Width = LandingW * 2 + Run;     // 6,6 m le long du mur
        public const float Depth = WallGap + LaneW * 2;    // 1,8 m de profondeur
        const float SafeHeadroom = 2.2f;      // en dessous, la cage est ouverte : on entre depuis le trottoir

        /// <summary>
        /// wallStart : point au ras du mur, au sol, à l'extrémité gauche de l'escalier ;
        /// outward : direction qui sort du mur ; roofTop : hauteur (monde) du dessus du toit.
        /// Renvoie false si le bâtiment est trop bas pour un escalier.
        /// </summary>
        public static bool Create(Transform parent, Vector3 wallStart, Vector3 outward, float roofTop)
        {
            outward.y = 0f; outward.Normalize();
            float groundY = wallStart.y;
            float height = roofTop - groundY;
            int flights = Mathf.FloorToInt((height - 2.5f) / Rise);
            if (flights < 1) return false;

            var root = new GameObject("EscalierSecours").transform;
            root.SetParent(parent, true);
            root.position = wallStart;
            root.rotation = Quaternion.LookRotation(outward);   // x = le long du mur, z = vers la rue
            // Avec LookRotation(outward), l'axe x local pointe à droite quand on regarde la rue :
            // on construit de x = 0 à x = -Width pour rester du bon côté du point de départ.
            root.gameObject.isStatic = true;

            Color metal = VoxelKit.Hex("#2F333B");
            Color tread = VoxelKit.Hex("#4A505C");
            float slope = Mathf.Atan2(Rise, Run) * Mathf.Rad2Deg;
            float len = Mathf.Sqrt(Run * Run + Rise * Rise);

            float y = 0f;
            for (int k = 0; k < flights; k++)
            {
                int lane = k % 2;
                bool forward = lane == 0;                       // volée paire : vers la droite, impaire : retour
                float x0 = forward ? LandingW : LandingW + Run;
                float x1 = forward ? LandingW + Run : LandingW;
                float zc = WallGap + LaneW * (lane + 0.5f);

                // Rampe invisible sur laquelle on marche
                var ramp = new GameObject("Rampe");
                ramp.transform.SetParent(root, false);
                ramp.transform.localPosition = L((x0 + x1) / 2f, y + Rise / 2f - 0.06f, zc);
                // L() inverse l'axe x : une volée « vers la droite » monte donc vers les x locaux négatifs.
                ramp.transform.localRotation = Quaternion.Euler(0, 0, forward ? -slope : slope);
                ramp.AddComponent<BoxCollider>().size = new Vector3(len, 0.1f, LaneW);

                // Limons (côtés de la volée) et marches
                foreach (float side in new[] { -1f, 1f })
                {
                    var s = VoxelKit.Cube("Limon", root, L((x0 + x1) / 2f, y + Rise / 2f - 0.05f, zc + side * (LaneW / 2f - 0.03f)),
                                          new Vector3(len, 0.18f, 0.05f), metal, false);
                    s.transform.localRotation = ramp.transform.localRotation;
                }
                int steps = 14;
                for (int i = 0; i < steps; i++)
                {
                    float t = (i + 0.5f) / steps;
                    VoxelKit.Cube("Marche", root, L(Mathf.Lerp(x0, x1, t), y + Rise * t + 0.02f, zc),
                                  new Vector3(Run / steps * 0.8f, 0.04f, LaneW - 0.08f), tread, false);
                }

                // Palier d'arrivée (toute la profondeur)
                y += Rise;
                float lx = forward ? LandingW + Run + LandingW / 2f : LandingW / 2f;
                VoxelKit.Cube("Palier", root, L(lx, y - 0.04f, WallGap + LaneW), new Vector3(LandingW, 0.08f, LaneW * 2f), tread);

                // Garde-corps visible du palier (barre à 1 m)
                VoxelKit.Cube("GardeCorps", root, L(Width / 2f, y + 1.0f, Depth), new Vector3(Width, 0.05f, 0.05f), metal, false);
                VoxelKit.Cube("GardeCorps", root, L(Width / 2f, y + 0.5f, Depth), new Vector3(Width, 0.04f, 0.04f), metal, false);
            }
            float top = y;

            // Montants de la cage (visuels) sur toute la hauteur
            float cageH = top + 1.1f;
            foreach (float x in new[] { 0f, LandingW, LandingW + Run, Width })
                VoxelKit.Cube("Montant", root, L(x, cageH / 2f, Depth), new Vector3(0.07f, cageH, 0.07f), metal, false);
            foreach (float x in new[] { 0f, Width })
                VoxelKit.Cube("Console", root, L(x, Rise, Depth / 2f), new Vector3(0.06f, 0.06f, Depth), metal, false);

            // Parois invisibles pour ne pas tomber (au-dessus de 2,2 m, en dessous on entre librement)
            float wallH = top + 1.2f - SafeHeadroom;
            Invisible(root, L(Width / 2f, SafeHeadroom + wallH / 2f, Depth + 0.03f), new Vector3(Width, wallH, 0.06f));
            Invisible(root, L(-0.03f, SafeHeadroom + wallH / 2f, Depth / 2f), new Vector3(0.06f, wallH, Depth));
            Invisible(root, L(Width + 0.03f, SafeHeadroom + wallH / 2f, Depth / 2f), new Vector3(0.06f, wallH, Depth));
            // Séparation entre les deux volées (seulement le long des marches, pas devant les paliers)
            Invisible(root, L(LandingW + Run / 2f, SafeHeadroom + wallH / 2f, WallGap + LaneW), new Vector3(Run - 0.2f, wallH, 0.04f));

            // Dernier palier → échelle jusqu'au toit
            float ladderX = (flights % 2 == 1) ? LandingW + Run + LandingW / 2f : LandingW / 2f;
            Vector3 ladderWall = root.TransformPoint(L(ladderX, 0f, 0f));
            Ladder.Create(root, ladderWall, outward, groundY + top, roofTop);
            return true;
        }

        /// <summary>Coordonnées locales : x le long du mur (vers la gauche en regardant la rue), y en haut, z vers la rue.</summary>
        static Vector3 L(float x, float y, float z) => new Vector3(-x, y, z);

        static void Invisible(Transform parent, Vector3 localPos, Vector3 size)
        {
            var go = new GameObject("Paroi");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<BoxCollider>().size = size;
        }
    }
}
