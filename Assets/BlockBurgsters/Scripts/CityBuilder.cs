using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Fabrique un petit quartier : routes, trottoirs, bâtiments en gros blocs,
    /// et mobilier urbain en micro-voxels (lampadaires, arbres, bancs, bouches d'incendie).
    /// </summary>
    public class CityBuilder
    {
        readonly Transform root;
        readonly int n;
        readonly float block, road;
        const float SidewalkHeight = 0.15f;
        const float SidewalkWidth = 3f;

        // Palette « acidulée » du jour (voir docs/DIRECTION_ARTISTIQUE.md)
        static readonly string[] WallColors =
            { "#FFB3C7", "#FFD98E", "#A8E6CF", "#9AD0FF", "#C9B6FF", "#FFC7A1", "#F3F0E8", "#B8F0F0" };
        static readonly string[] GlassColors = { "#3A6EA5", "#2E8FA3", "#4B4F8C", "#2F5F7F" };

        public CityBuilder(Transform root, int blocksPerSide, float blockSize, float roadWidth)
        {
            this.root = root; n = blocksPerSide; block = blockSize; road = roadWidth;
        }

        // Zones du trottoir occupées par une échelle ou un escalier de secours (pas de mobilier dessus)
        readonly List<Rect> reserved = new List<Rect>();
        public List<Rect> Reserved => reserved;
        Vector2 innerMin, innerMax;   // emprise constructible du pâté en cours

        bool IsReserved(Vector3 p)
        {
            if (CityGrid.AvenueDistance(p) < CityGrid.AvenueHalf + 1.1f) return true;   // rien sur l'avenue en diagonale
            foreach (var r in reserved)
                if (r.Contains(new Vector2(p.x, p.z))) return true;
            return false;
        }

        void Reserve(Vector3 a, Vector3 b, float margin)
        {
            reserved.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - margin, Mathf.Min(a.z, b.z) - margin,
                                         Mathf.Max(a.x, b.x) + margin, Mathf.Max(a.z, b.z) + margin));
        }

        float Pitch => CityGrid.AvgPitch;   // distance moyenne d'un carrefour au suivant
        float Total => CityGrid.Total;
        float bw, bd;                         // taille du pâté en cours (en x, en z) : les pâtés n'ont pas tous la même taille

        public void Build()
        {
            BuildGround();
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                // Coin du pâté de maisons (i, j)
                Vector3 corner = CityGrid.Corner(i, j);
                bw = CityGrid.BlockW(i); bd = CityGrid.BlockD(j);
                BuildCityBlock(corner, i, j);
            }
            BuildRoadMarkings();
            BuildAvenue();
        }

        // ---------------- L'avenue en diagonale (« Bloc-Broadway ») ----------------

        /// <summary>
        /// Une grande avenue qui coupe la grille en diagonale, d'une plage à l'autre, comme Broadway à New York.
        /// Elle passe par des carrefours « en étoile » (6 branches) et laisse des petites places triangulaires.
        /// </summary>
        void BuildAvenue()
        {
            var pts = CityGrid.Avenue;
            if (pts.Length < 2) return;
            var av = new GameObject("Avenue Bloc-Broadway").transform;
            av.SetParent(root, false);
            float hw = CityGrid.AvenueHalf;
            const float Lift = 0.17f;   // juste au-dessus des trottoirs

            // Chaussée : un ruban qui suit les collines, avec des virages en onglet aux coudes
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float dist = 0f;
            for (int k = 0; k < pts.Length - 1; k++)
            {
                Vector2 a = pts[k], b = pts[k + 1];
                int steps = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 2f));
                for (int s = (k == 0 ? 0 : 1); s <= steps; s++)
                {
                    Vector2 q = Vector2.Lerp(a, b, s / (float)steps);
                    Vector2 dir = (b - a).normalized;
                    // au coude : la moyenne des deux directions
                    if (s == steps && k < pts.Length - 2) dir = ((b - a).normalized + (pts[k + 2] - b).normalized).normalized;
                    if (s == 0 && k > 0) dir = ((a - pts[k - 1]).normalized + (b - a).normalized).normalized;
                    Vector2 side = new Vector2(dir.y, -dir.x) * hw;
                    if (v.Count > 0) dist += (q - new Vector2(v[v.Count - 1].x + v[v.Count - 2].x, v[v.Count - 1].z + v[v.Count - 2].z) / 2f).magnitude;
                    foreach (var o in new[] { q - side, q + side })
                    {
                        v.Add(new Vector3(o.x, CityTerrain.Height(o.x, o.y) + Lift, o.y));
                        uv.Add(new Vector2(o == q - side ? 0f : 1f, dist));
                    }
                    if (v.Count >= 4)
                    {
                        int i0 = v.Count - 4;
                        AddUp(v, tri, i0, i0 + 1, i0 + 2);
                        AddUp(v, tri, i0 + 1, i0 + 3, i0 + 2);
                    }
                }
            }
            var mesh = new Mesh { name = "Avenue", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Chaussee");
            go.transform.SetParent(av, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = VoxelKit.Solid(VoxelKit.Hex("#454952"), 0.3f);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            // Double ligne jaune au milieu, lampadaires de chaque côté, sauf dans les carrefours
            Color yellow = VoxelKit.Hex("#FFD23F");
            for (int k = 0; k < pts.Length - 1; k++)
            {
                Vector2 a = pts[k], b = pts[k + 1], dir = (b - a).normalized;
                float len = (b - a).magnitude, yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                Vector2 side = new Vector2(dir.y, -dir.x);
                for (float s = 2f; s < len - 2f; s += 4f)
                {
                    Vector2 q = a + dir * s;
                    if (NearCrossing(q.x, q.y)) continue;
                    foreach (float o in new[] { -0.18f, 0.18f })
                    {
                        Vector2 m = q + side * o;
                        var mk = VoxelKit.Cube("Ligne", av, new Vector3(m.x, CityTerrain.Height(m.x, m.y) + Lift + 0.02f, m.y),
                                               new Vector3(0.14f, 0.02f, 2.6f), yellow, false);
                        mk.transform.rotation = CityTerrain.Tilt(m.x, m.y, yaw);
                    }
                }
                for (float s = 7f; s < len - 3f; s += 14f)
                {
                    Vector2 q = a + dir * s;
                    foreach (float o in new[] { -1f, 1f })
                    {
                        Vector2 l = q + side * o * (hw + 1.2f);
                        if (NearCrossing(l.x, l.y) || OnGridRoad(l.x, l.y)) continue;
                        float lampYaw = Mathf.Atan2(-side.x * o, -side.y * o) * Mathf.Rad2Deg;   // le bras vers la chaussée
                        LampOnAvenue(av, new Vector3(l.x, 0f, l.y), lampYaw);
                    }
                }
            }
        }

        static void AddUp(List<Vector3> v, List<int> tri, int a, int b, int c)
        {
            if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y >= 0f) { tri.Add(a); tri.Add(b); tri.Add(c); }
            else { tri.Add(a); tri.Add(c); tri.Add(b); }
        }

        /// <summary>Sur une rue de la grille (chaussée) ?</summary>
        bool OnGridRoad(float x, float z)
        {
            if (x < 0f || z < 0f || x > Total || z > Total) return false;
            return CityGrid.BlockIndex(CityGrid.X, x) < 0 || CityGrid.BlockIndex(CityGrid.Z, z) < 0;
        }

        /// <summary>Près d'un carrefour de la grille ?</summary>
        bool NearCrossing(float x, float z)
        {
            if (x < -2f || z < -2f || x > Total + 2f || z > Total + 2f) return false;
            return Mathf.Abs(CityGrid.X[CityGrid.NearestX(x)] - x) < road / 2f + 1f || Mathf.Abs(CityGrid.Z[CityGrid.NearestZ(z)] - z) < road / 2f + 1f;
        }

        void LampOnAvenue(Transform parent, Vector3 p, float yaw)
        {
            // Lamp() refuse les points sur l'avenue : ceux-ci sont juste à côté, sur le bord
            Lamp(parent, p, yaw);
        }

        void BuildGround()
        {
            // Bitume de toute la zone : une nappe qui suit les collines
            CityTerrain.Sheet("Bitume", root, 0f, 0f, Total, Total, 2f, 0f,
                              VoxelKit.Solid(VoxelKit.Hex("#4A4E57"), 0.3f), true);

            // Herbe tout autour (4 bandes qui passent un peu sous la route), pour ne pas finir dans le vide
            var grass = VoxelKit.Solid(VoxelKit.Hex("#7DCB6A"));
            float m = 100f, o = 4f;
            CityTerrain.Sheet("Herbe", root, -m, -m, Total + m, o, 4f, -0.03f, grass, true);
            CityTerrain.Sheet("Herbe", root, -m, Total - o, Total + m, Total + m, 4f, -0.03f, grass, true);
            CityTerrain.Sheet("Herbe", root, -m, o, o, Total - o, 4f, -0.03f, grass, true);
            CityTerrain.Sheet("Herbe", root, Total - o, o, Total + m, Total - o, 4f, -0.03f, grass, true);

            // Murets invisibles au bord pour ne pas tomber de la carte (assez hauts pour les collines)
            // (au milieu de l'eau, au-delà de la plage : voir Island.cs)
            float h = 40f, t = 1f, L = Total + 2f * (Island.Margin + 26f), off = L / 2;
            Vector3 c = new Vector3(Total / 2, 0f, Total / 2);
            Wall(c + new Vector3(off, 0, 0), new Vector3(t, h, L));
            Wall(c + new Vector3(-off, 0, 0), new Vector3(t, h, L));
            Wall(c + new Vector3(0, 0, off), new Vector3(L, h, t));
            Wall(c + new Vector3(0, 0, -off), new Vector3(L, h, t));
        }

        /// <summary>Hauteur du dessus du trottoir au point p.</summary>
        static float Walk(Vector3 p) => CityTerrain.Height(p.x, p.z) + SidewalkHeight;

        void Wall(Vector3 pos, Vector3 size)
        {
            var w = new GameObject("Limite");
            w.transform.SetParent(root, false);
            w.transform.position = pos;
            w.AddComponent<BoxCollider>().size = size;
        }

        void BuildCityBlock(Vector3 corner, int i, int j)
        {
            var blockRoot = new GameObject($"Pate_{i}_{j}").transform;
            blockRoot.SetParent(root, false);

            // Trottoir (un peu surélevé) qui couvre tout le pâté et suit la pente, avec sa bordure
            CityTerrain.Sheet("Trottoir", blockRoot, corner.x, corner.z, corner.x + bw, corner.z + bd, 2f,
                              SidewalkHeight, VoxelKit.Solid(VoxelKit.Hex("#C9CCD3")), true,
                              SidewalkHeight + 0.3f, VoxelKit.Solid(VoxelKit.Hex("#E8E9EE")));

            // Le pâté central devient un petit parc
            bool park = (i == n / 2 && j == n / 2);
            // Boutiques du joueur : le garage au premier pâté, deux armureries plus loin
            ShopKind? shop = null;
            if (!park && i == 0 && j == 0) shop = ShopKind.Garage;
            else if (!park && n >= 3 && ((i == n - 1 && j == 0) || (i == 0 && j == n - 1))) shop = ShopKind.Armurerie;
            else if (!park && n >= 3 && i == Mathf.Max(0, n / 2 - 1) && j == n - 1) shop = ShopKind.Hopital;   // (pas sur l'avenue)
            else if (!park && n >= 3 && i == n - 1 && j == n / 2) shop = ShopKind.Police;
            else if (!park && n >= 5) shop = BusinessAt(i, j, out propId);
            shopFace = shop.HasValue ? Vector3.left : Vector3.zero;
            // Centre-ville : des tours ; en périphérie : des immeubles bas
            float fromCenter = new Vector2(i - (n - 1) / 2f, j - (n - 1) / 2f).magnitude / Mathf.Max(1f, (n - 1) / 2f * 1.414f);
            heightScale = Mathf.Lerp(1.45f, 0.55f, fromCenter);
            if (park) BuildPark(blockRoot, corner);
            else BuildBuildings(blockRoot, corner);
            if (shop.HasValue) BuildShop(blockRoot, corner, shop.Value);
            shopFace = Vector3.zero;
            propId = null;

            BuildStreetFurniture(blockRoot, corner);
        }

        float heightScale = 1f;
        int Floors(int min, int max) => Mathf.Max(4, Mathf.RoundToInt(Random.Range(min, max) * heightScale));

        void BuildBuildings(Transform parent, Vector3 corner)
        {
            // On découpe la parcelle (moins le trottoir) en 2x2 lots, parfois fusionnés.
            float iw = bw - SidewalkWidth * 2, id = bd - SidewalkWidth * 2;
            Vector3 origin = corner + new Vector3(SidewalkWidth, SidewalkHeight, SidewalkWidth);
            innerMin = new Vector2(origin.x, origin.z);
            innerMax = innerMin + new Vector2(iw, id);
            float hw = iw / 2, hd = id / 2;
            float clear = CityGrid.AvenueHalf + SidewalkWidth + 0.5f;   // l'avenue et ses trottoirs
            if (CityGrid.RectNearAvenue(origin.x, origin.z, origin.x + iw, origin.z + id, clear))
            {
                // Pâté coupé par l'avenue : des immeubles en gradins de chaque côté, et une petite place triangulaire
                const int Lots = 3;
                float lw = iw / Lots, ld = id / Lots;
                for (int a = 0; a < Lots; a++)
                for (int b = 0; b < Lots; b++)
                {
                    Vector3 lc = origin + new Vector3(a * lw, 0, b * ld);
                    if (CityGrid.RectNearAvenue(lc.x, lc.z, lc.x + lw - 0.5f, lc.z + ld - 0.5f, clear)) continue;
                    Building(parent, lc, new Vector2(lw - 0.5f, ld - 0.5f), Floors(6, 22));
                }
                return;
            }
            int layout = Random.Range(0, 3);
            if (heightScale > 1.2f && layout == 2) layout = Random.Range(0, 2);   // pas de petits immeubles en plein centre
            if (layout == 0)
            {
                // Une grande tour
                Building(parent, origin, new Vector2(iw, id), Floors(24, 40));
            }
            else if (layout == 1)
            {
                // Deux bâtiments côte à côte
                // (coupés dans le sens de la longueur du pâté)
                if (iw >= id)
                {
                    Building(parent, origin, new Vector2(hw - 0.5f, id), Floors(8, 22));
                    Building(parent, origin + new Vector3(hw + 0.5f, 0, 0), new Vector2(hw - 0.5f, id), Floors(8, 30));
                }
                else
                {
                    Building(parent, origin, new Vector2(iw, hd - 0.5f), Floors(8, 22));
                    Building(parent, origin + new Vector3(0, 0, hd + 0.5f), new Vector2(iw, hd - 0.5f), Floors(8, 30));
                }
            }
            else
            {
                // Quatre petits immeubles
                for (int a = 0; a < 2; a++)
                for (int b = 0; b < 2; b++)
                    Building(parent, origin + new Vector3(a * (hw + 0.5f), 0, b * (hd + 0.5f)),
                             new Vector2(hw - 0.5f, hd - 0.5f), Floors(5, 16));
            }
        }

        void Building(Transform parent, Vector3 lotCorner, Vector2 lot, int floors)
        {
            // Les tailles sont arrondies au mètre : 1 bloc = 1 mètre.
            float w = Mathf.Floor(lot.x), d = Mathf.Floor(lot.y);
            float h = floors;
            Color wall = VoxelKit.Hex(WallColors[Random.Range(0, WallColors.Length)]);
            Color glass = VoxelKit.Hex(GlassColors[Random.Range(0, GlassColors.Length)]);
            int style = Random.Range(0, 3);
            var mat = VoxelKit.Facade(wall, glass, style);

            Vector3 basePos = lotCorner + new Vector3(lot.x / 2, 0, lot.y / 2);
            // En pente, le bas du bâtiment s'enfonce dans le sol côté haut et touche le trottoir côté bas.
            CityTerrain.MinMax(basePos.x - w / 2, basePos.z - d / 2, basePos.x + w / 2, basePos.z + d / 2, out float gMin, out float gMax);
            basePos.y = gMin + SidewalkHeight - 0.4f;
            float bury = gMax + SidewalkHeight - basePos.y;   // partie cachée côté haut
            h = floors + bury;
            var b = VoxelKit.Block("Batiment", parent, basePos, new Vector3(w, h, d), mat);
            b.isStatic = true;

            // Toit : rebord + petits équipements (clim, antenne) en micro-voxels
            Color roof = Color.Lerp(wall, Color.gray, 0.5f);
            VoxelKit.Cube("Toit", b.transform, new Vector3(0, h / 2 + 0.15f, 0), new Vector3(w + 0.3f, 0.3f, d + 0.3f), roof);
            int units = Random.Range(1, 4);
            for (int k = 0; k < units; k++)
            {
                var p = new Vector3(Random.Range(-w / 3, w / 3), h / 2 + 0.7f, Random.Range(-d / 3, d / 3));
                VoxelKit.Cube("Clim", b.transform, p, new Vector3(1.2f, 0.8f, 1.2f), VoxelKit.Hex("#D5D8DE"));
            }
            if (h > 20)
            {
                VoxelKit.Cube("Antenne", b.transform, new Vector3(w / 4, h / 2 + 3f, d / 4), new Vector3(0.2f, 6f, 0.2f),
                              VoxelKit.Hex("#9AA0A8"), false);
                VoxelKit.Cube("Feu", b.transform, new Vector3(w / 4, h / 2 + 6.1f, d / 4), Vector3.one * 0.35f,
                              VoxelKit.Glow(VoxelKit.Hex("#FF3B6B"), 4f), false);
            }

            AddClimbable(b.transform, basePos, w, d, basePos.y + h + 0.3f);

            // Une enseigne néon criarde sur certains bâtiments
            if (Random.value < 0.5f)
            {
                string[] neon = { "#FF4FD8", "#22E8FF", "#9B5CFF", "#FFE14F" };
                var c = VoxelKit.Hex(neon[Random.Range(0, neon.Length)]);
                float front = Walk(basePos + new Vector3(0, 0, -d / 2)) - basePos.y;   // sol devant la façade
                float sy = front + Mathf.Min(floors - 1.5f, 4f) - h / 2;
                VoxelKit.Cube("Enseigne", b.transform, new Vector3(0, sy, -d / 2 - 0.15f),
                              new Vector3(Mathf.Min(w * 0.6f, 8f), 1f, 0.2f), VoxelKit.Glow(c, 2.5f), false);
            }
        }

        /// <summary>
        /// Pour pouvoir monter sur les toits : un escalier de secours (immeubles moyens)
        /// ou une échelle, sur une façade qui donne sur la rue.
        /// </summary>
        void AddClimbable(Transform building, Vector3 basePos, float w, float d, float roofTop)
        {
            // Façades qui donnent sur le trottoir : (centre de la façade, direction vers la rue, largeur)
            var faces = new List<(Vector3 c, Vector3 n, float len)>();
            if (Mathf.Abs(basePos.z - d / 2 - innerMin.y) < 1f) faces.Add((basePos + new Vector3(0, 0, -d / 2), Vector3.back, w));
            if (Mathf.Abs(basePos.z + d / 2 - innerMax.y) < 1f) faces.Add((basePos + new Vector3(0, 0, d / 2), Vector3.forward, w));
            if (Mathf.Abs(basePos.x - w / 2 - innerMin.x) < 1f) faces.Add((basePos + new Vector3(-w / 2, 0, 0), Vector3.left, d));
            if (Mathf.Abs(basePos.x + w / 2 - innerMax.x) < 1f) faces.Add((basePos + new Vector3(w / 2, 0, 0), Vector3.right, d));
            faces.RemoveAll(face => face.n == shopFace);   // pas d'échelle sur la devanture d'une boutique
            if (faces.Count == 0) return;
            var f = faces[Random.Range(0, faces.Count)];
            Vector3 along = Quaternion.LookRotation(f.n) * Vector3.right;
            float height = roofTop - Walk(f.c);

            bool stairs = height >= 7f && height <= 31f && f.len >= FireEscape.Width + 2f && Random.value < 0.6f;
            if (stairs)
            {
                float off = Random.Range(-(f.len - FireEscape.Width) / 2f + 1f, (f.len - FireEscape.Width) / 2f - 1f);
                Vector3 start = f.c + along * (off + FireEscape.Width / 2f);   // l'escalier s'étend vers -along
                start.y = Walk(start - along * FireEscape.LandingW);              // pied de la première volée
                if (FireEscape.Create(building, start, f.n, roofTop))
                {
                    Reserve(start, start - along * FireEscape.Width + f.n * FireEscape.Depth, 0.5f);
                    return;
                }
            }
            float lo = Random.Range(-f.len / 2f + 1.5f, f.len / 2f - 1.5f);
            Vector3 foot = f.c + along * lo;
            Ladder.Create(building, foot, f.n, Walk(foot + f.n * 0.6f), roofTop);
            Reserve(foot - along * 0.5f, foot + along * 0.5f + f.n * 1.4f, 0.4f);
        }

        Vector3 shopFace;   // façade réservée à une boutique dans le pâté en cours
        string propId;      // propriété à vendre dans le pâté en cours

        /// <summary>Planque, supérettes, banque et propriétés (grande ville seulement).</summary>
        ShopKind? BusinessAt(int i, int j, out string prop)
        {
            prop = null;
            if (i == 0 && j == 1) return ShopKind.Planque;
            if ((i == 1 && j == 0) || (i == n - 2 && j == n - 1)) return ShopKind.Superette;
            if (i == n / 2 && j == n / 2 - 1) return ShopKind.Banque;
            if (i == 1 && j == n / 2) prop = "laverie";
            else if (i == n - 2 && j == 1) prop = "snack";
            else if (i == n - 2 && j == n - 2) prop = "club";
            else if (i == 1 && j == 1) prop = "tour";
            return prop != null ? ShopKind.Propriete : (ShopKind?)null;
        }

        /// <summary>
        /// Devanture d'une boutique sur la façade ouest du pâté (côté rue) : armurerie ou garage.
        /// Le joueur entre avec Y / E en se tenant devant la porte (marquage lumineux au sol).
        /// </summary>
        void BuildShop(Transform parent, Vector3 corner, ShopKind kind)
        {
            bool garage = kind == ShopKind.Garage;
            float fx = corner.x + SidewalkWidth;                  // plan de la façade
            float zc = corner.z + (garage ? 22f : bd * 0.3f);     // milieu de la devanture
            float width = garage ? 5.4f : 5f;
            float y0 = Walk(new Vector3(fx - 0.6f, 0f, zc));
            if (kind == ShopKind.Hopital || kind == ShopKind.Police) { BuildPublicBuilding(parent, corner, kind); return; }
            if (kind != ShopKind.Armurerie && kind != ShopKind.Garage) { BuildBusiness(parent, corner, kind); return; }
            var root = new GameObject(garage ? "Garage" : "Armurerie").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(fx, y0, zc);

            Color frame = VoxelKit.Hex(garage ? "#2B3442" : "#2A2224");
            // Cadre de la devanture, un peu en saillie, qui descend sous le trottoir (pente)
            VoxelKit.Cube("Devanture", root, new Vector3(0f, 1.2f, 0f), new Vector3(1f, 4.4f, width), frame);
            if (garage)
            {
                // Grand rideau métallique à lamelles
                for (int k = 0; k < 9; k++)
                    VoxelKit.Cube("Lamelle", root, new Vector3(-0.53f, 0.17f + k * 0.31f, 0f), new Vector3(0.06f, 0.27f, 4.2f),
                                  VoxelKit.Hex(k % 2 == 0 ? "#AEB6C2" : "#98A1AE"), false, 0.5f);
                // Bandes jaunes et noires sur les montants
                for (int k = 0; k < 6; k++)
                foreach (float s in new[] { -2.35f, 2.35f })
                    VoxelKit.Cube("Bande", root, new Vector3(-0.53f, 0.25f + k * 0.5f, s), new Vector3(0.05f, 0.25f, 0.4f),
                                  VoxelKit.Hex("#FFD23F"), false);
            }
            else
            {
                // Porte vitrée au milieu, deux vitrines éclairées avec des silhouettes d'armes
                VoxelKit.Cube("Porte", root, new Vector3(-0.53f, 1.15f, 0f), new Vector3(0.06f, 2.3f, 1.2f), VoxelKit.Hex("#5C3A2A"), false);
                VoxelKit.Cube("Poignee", root, new Vector3(-0.58f, 1.1f, 0.4f), new Vector3(0.05f, 0.08f, 0.2f), VoxelKit.Hex("#D9B24A"), false, 0.8f);
                foreach (float s in new[] { -1.65f, 1.65f })
                {
                    VoxelKit.Cube("Vitrine", root, new Vector3(-0.52f, 1.4f, s), new Vector3(0.05f, 1.6f, 1.5f),
                                  VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.8f), false);
                    VoxelKit.Cube("Silhouette", root, new Vector3(-0.56f, 1.5f, s), new Vector3(0.03f, 0.14f, 0.9f), VoxelKit.Hex("#1B1D24"), false);
                    VoxelKit.Cube("Silhouette", root, new Vector3(-0.56f, 1.4f, s - 0.3f), new Vector3(0.03f, 0.3f, 0.12f), VoxelKit.Hex("#1B1D24"), false);
                }
                // Auvent rayé rouge et blanc
                int stripes = 8;
                for (int k = 0; k < stripes; k++)
                {
                    var st = VoxelKit.Cube("Auvent", root, new Vector3(-1.05f, 3.05f, -width / 2f + (k + 0.5f) * width / stripes),
                                           new Vector3(1.2f, 0.1f, width / stripes), VoxelKit.Hex(k % 2 == 0 ? "#E8324A" : "#F7F3EA"), false);
                    st.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
                }
            }
            // Enseigne lumineuse et son texte
            Color neon = VoxelKit.Hex(garage ? "#22E8FF" : "#FF4F5E");
            VoxelKit.Cube("Enseigne", root, new Vector3(-0.6f, 3.75f, 0f), new Vector3(0.15f, 0.8f, width - 0.4f), VoxelKit.Hex("#14161C"), false);
            VoxelKit.Cube("Neon", root, new Vector3(-0.6f, 3.32f, 0f), new Vector3(0.17f, 0.06f, width - 0.4f), VoxelKit.Glow(neon, 3f), false);
            Label(root, new Vector3(-0.69f, 3.75f, 0f), garage ? "GARAGE" : "ARMURERIE PAN! PAN!", neon, garage ? 0.11f : 0.065f);

            // Marquage lumineux au sol devant la porte
            VoxelKit.Cube("Marquage", root, new Vector3(-0.95f, 0.02f, 0f), new Vector3(0.7f, 0.03f, garage ? 3.6f : 1.2f),
                          VoxelKit.Glow(VoxelKit.Hex(garage ? "#22E8FF" : "#FFE14F"), 1.5f), false);

            // Zone d'interaction
            var zone = root.gameObject.AddComponent<ShopZone>();
            zone.kind = kind;
            zone.title = garage ? "Garage de Dylan" : "Armurerie Pan! Pan!";
            zone.door = new Vector3(fx - 1.2f, y0, zc);
            // Place de stationnement devant le garage, le long du trottoir, dans le sens de la circulation
            zone.carSpot = new Vector3(corner.x - 1.15f, 0f, zc);
            zone.carYaw = 0f;
            Reserve(new Vector3(fx - 1.05f, 0, zc - width / 2f - 0.3f), new Vector3(fx, 0, zc + width / 2f + 0.3f), 0f);
        }

        /// <summary>
        /// Façade de la clinique Sainte-Bloc (on s'y réveille après « HORS LIGNE ») ou du commissariat
        /// (on en ressort après une arrestation). Pas de menu : ce sont des points de réapparition.
        /// </summary>
        void BuildPublicBuilding(Transform parent, Vector3 corner, ShopKind kind)
        {
            bool hospital = kind == ShopKind.Hopital;
            float fx = corner.x + SidewalkWidth;
            float zc = corner.z + bd * 0.45f;
            float width = 7f;
            float y0 = Walk(new Vector3(fx - 0.6f, 0f, zc));
            var root = new GameObject(hospital ? "Clinique" : "Commissariat").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(fx, y0, zc);

            Color frame = VoxelKit.Hex(hospital ? "#E8ECEF" : "#1F2B4D");
            Color accent = VoxelKit.Hex(hospital ? "#FF3B4E" : "#2A6BFF");
            VoxelKit.Cube("Devanture", root, new Vector3(0f, 1.6f, 0f), new Vector3(1f, 5.2f, width), frame);
            // Grandes portes vitrées et marquise
            var glass = VoxelKit.Glass(VoxelKit.Hex(hospital ? "#9FD8E8" : "#5C7FB5"), 0.5f);
            VoxelKit.Cube("Portes", root, new Vector3(-0.53f, 1.2f, 0f), new Vector3(0.06f, 2.4f, 2.4f), glass, false);
            VoxelKit.Cube("Montant", root, new Vector3(-0.56f, 1.2f, 0f), new Vector3(0.05f, 2.4f, 0.08f), Color.Lerp(frame, Color.black, 0.3f), false);
            VoxelKit.Cube("Marquise", root, new Vector3(-1.2f, 2.9f, 0f), new Vector3(1.6f, 0.15f, 4f), Color.Lerp(frame, Color.black, 0.15f), false);
            foreach (float s in new[] { -2.4f, 2.4f })
                VoxelKit.Cube("Fenetre", root, new Vector3(-0.52f, 1.5f, s), new Vector3(0.05f, 1.4f, 1.6f),
                              VoxelKit.Glow(VoxelKit.Hex(hospital ? "#DFF6FF" : "#BFD3FF"), 0.6f), false);
            if (hospital)
            {
                // Grande croix rouge lumineuse
                var red = VoxelKit.Glow(accent, 3f);
                VoxelKit.Cube("Croix", root, new Vector3(-0.62f, 4.1f, -2.6f), new Vector3(0.1f, 1.1f, 0.36f), red, false);
                VoxelKit.Cube("Croix", root, new Vector3(-0.62f, 4.1f, -2.6f), new Vector3(0.1f, 0.36f, 1.1f), red, false);
                // Bande rouge « urgences » au-dessus de la porte
                VoxelKit.Cube("Bande", root, new Vector3(-0.52f, 2.55f, 0f), new Vector3(0.05f, 0.25f, width - 0.4f), accent, false);
            }
            else
            {
                // Lampes bleues de chaque côté de l'entrée
                foreach (float s in new[] { -1.5f, 1.5f })
                    VoxelKit.Cube("Lampe", root, new Vector3(-0.65f, 2.2f, s), new Vector3(0.25f, 0.4f, 0.25f), VoxelKit.Glow(accent, 3f), false);
                VoxelKit.Cube("Bande", root, new Vector3(-0.52f, 2.55f, 0f), new Vector3(0.05f, 0.25f, width - 0.4f), VoxelKit.Hex("#E8E9EE"), false);
            }
            VoxelKit.Cube("Enseigne", root, new Vector3(-0.6f, 4.1f, 0.6f), new Vector3(0.15f, 0.8f, width - 2f), VoxelKit.Hex("#14161C"), false);
            Label(root, new Vector3(-0.69f, 4.1f, 0.6f), hospital ? "CLINIQUE SAINTE-BLOC" : "POLICE DE BLOCKBURG", hospital ? VoxelKit.Hex("#FF6B7A") : VoxelKit.Hex("#6FA8FF"), 0.06f);

            var zone = root.gameObject.AddComponent<ShopZone>();
            zone.kind = kind;
            zone.title = hospital ? "Clinique Sainte-Bloc" : "Commissariat";
            zone.door = new Vector3(fx - 1.2f, y0, zc);
            zone.carSpot = new Vector3(corner.x - 1.15f, 0f, zc);
            Reserve(new Vector3(fx - 2.1f, 0, zc - width / 2f - 0.3f), new Vector3(fx, 0, zc + width / 2f + 0.3f), 0f);
        }

        /// <summary>Façade de la planque, d'une supérette, de la banque ou d'une propriété à vendre.</summary>
        void BuildBusiness(Transform parent, Vector3 corner, ShopKind kind)
        {
            float fx = corner.x + SidewalkWidth;
            float zc = corner.z + bd * 0.5f;
            float width = kind == ShopKind.Banque ? 9f : 6f;
            float y0 = Walk(new Vector3(fx - 0.6f, 0f, zc));
            var prop = kind == ShopKind.Propriete ? Properties.Get(propId) : null;
            string name, label; Color frame, accent;
            switch (kind)
            {
                case ShopKind.Planque: name = "Planque de Dylan"; label = "PLANQUE"; frame = VoxelKit.Hex("#2B2F3A"); accent = VoxelKit.Hex("#4CFF7A"); break;
                case ShopKind.Superette: name = "Bloc-Market 24/7"; label = "BLOC-MARKET 24/7"; frame = VoxelKit.Hex("#F3F4F7"); accent = VoxelKit.Hex("#2FD05A"); break;
                case ShopKind.Banque: name = "Banque Cubique de Blockburg"; label = "BANQUE CUBIQUE"; frame = VoxelKit.Hex("#E9E4D8"); accent = VoxelKit.Hex("#FFCC33"); break;
                default: name = prop != null ? prop.name : "Propriété"; label = prop != null ? prop.name.ToUpper() : "PROPRIÉTÉ"; frame = VoxelKit.Hex("#3A2E4A"); accent = VoxelKit.Hex("#FF5CD6"); break;
            }
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(fx, y0, zc);

            VoxelKit.Cube("Devanture", root, new Vector3(0f, 1.6f, 0f), new Vector3(1f, 5.2f, width), frame);
            Color dark = Color.Lerp(frame, Color.black, 0.45f);
            switch (kind)
            {
                case ShopKind.Planque:
                    // Porte blindée, digicode, petite lampe
                    VoxelKit.Cube("Porte", root, new Vector3(-0.53f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 1.1f), VoxelKit.Hex("#5B636F"), false, 0.6f);
                    VoxelKit.Cube("Digicode", root, new Vector3(-0.56f, 1.3f, 0.8f), new Vector3(0.04f, 0.25f, 0.18f), VoxelKit.Glow(accent, 1.5f), false);
                    VoxelKit.Cube("Lampe", root, new Vector3(-0.65f, 2.5f, 0f), new Vector3(0.2f, 0.15f, 0.4f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 2f), false);
                    break;
                case ShopKind.Superette:
                    VoxelKit.Cube("Vitrine", root, new Vector3(-0.52f, 1.3f, 0f), new Vector3(0.05f, 2.4f, width - 0.6f), VoxelKit.Glow(VoxelKit.Hex("#E8FFF0"), 0.7f), false);
                    VoxelKit.Cube("Porte", root, new Vector3(-0.55f, 1.15f, 0f), new Vector3(0.04f, 2.3f, 1.3f), VoxelKit.Glass(VoxelKit.Hex("#9FD8C8"), 0.5f), false);
                    for (int k = 0; k < 6; k++)
                    {
                        var st = VoxelKit.Cube("Auvent", root, new Vector3(-1.05f, 3.05f, -width / 2f + (k + 0.5f) * width / 6f),
                                               new Vector3(1.2f, 0.1f, width / 6f), VoxelKit.Hex(k % 2 == 0 ? "#2FD05A" : "#F7F3EA"), false);
                        st.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
                    }
                    break;
                case ShopKind.Banque:
                    // Colonnes, marches et grande porte du coffre
                    foreach (float s in new[] { -3.6f, -1.8f, 1.8f, 3.6f })
                        VoxelKit.Cube("Colonne", root, new Vector3(-0.85f, 2f, s), new Vector3(0.6f, 4f, 0.6f), VoxelKit.Hex("#F5F1E6"));
                    VoxelKit.Cube("Fronton", root, new Vector3(-0.85f, 4.25f, 0f), new Vector3(0.8f, 0.5f, width), VoxelKit.Hex("#F5F1E6"));
                    VoxelKit.Cube("Porte", root, new Vector3(-0.53f, 1.3f, 0f), new Vector3(0.06f, 2.6f, 1.8f), VoxelKit.Hex("#8C6A2A"), false, 0.7f);
                    VoxelKit.Cube("Poignee", root, new Vector3(-0.58f, 1.3f, 0.6f), new Vector3(0.06f, 0.3f, 0.06f), VoxelKit.Hex("#FFD34A"), false, 0.9f);
                    break;
                default:
                    VoxelKit.Cube("Porte", root, new Vector3(-0.53f, 1.15f, 0f), new Vector3(0.06f, 2.3f, 1.4f), dark, false);
                    foreach (float s in new[] { -2f, 2f })
                        VoxelKit.Cube("Vitrine", root, new Vector3(-0.52f, 1.5f, s), new Vector3(0.05f, 1.6f, 1.4f), VoxelKit.Glow(accent, 0.6f), false);
                    break;
            }
            VoxelKit.Cube("Enseigne", root, new Vector3(-0.6f, kind == ShopKind.Banque ? 4.9f : 3.9f, 0f), new Vector3(0.15f, 0.8f, width - 0.6f), VoxelKit.Hex("#14161C"), false);
            VoxelKit.Cube("Neon", root, new Vector3(-0.6f, kind == ShopKind.Banque ? 4.45f : 3.45f, 0f), new Vector3(0.17f, 0.06f, width - 0.6f), VoxelKit.Glow(accent, 3f), false);
            Label(root, new Vector3(-0.69f, kind == ShopKind.Banque ? 4.9f : 3.9f, 0f), label, accent, Mathf.Min(0.07f, 0.9f / Mathf.Max(8, label.Length)));
            VoxelKit.Cube("Marquage", root, new Vector3(-0.95f, 0.02f, 0f), new Vector3(0.7f, 0.03f, 1.2f), VoxelKit.Glow(accent, 1.5f), false);

            var zone = root.gameObject.AddComponent<ShopZone>();
            zone.kind = kind;
            zone.title = name;
            zone.propId = propId;
            zone.door = new Vector3(fx - 1.2f, y0, zc);
            zone.carSpot = new Vector3(corner.x - 1.15f, 0f, zc);
            if (kind == ShopKind.Propriete)
            {
                // Panneau « À VENDRE » (ou « À TOI » une fois achetée)
                var sale = new GameObject("AVendre").transform;
                sale.SetParent(root, false);
                VoxelKit.Cube("Panneau", sale, new Vector3(-0.62f, 2.7f, -width / 2f + 1.1f), new Vector3(0.08f, 0.6f, 1.6f), VoxelKit.Hex("#E8324A"), false);
                Label(sale, new Vector3(-0.67f, 2.7f, -width / 2f + 1.1f), "À VENDRE", Color.white, 0.035f);
                var mine = new GameObject("ATOI").transform;
                mine.SetParent(root, false);
                VoxelKit.Cube("Panneau", mine, new Vector3(-0.62f, 2.7f, -width / 2f + 1.1f), new Vector3(0.08f, 0.6f, 1.6f), VoxelKit.Hex("#2FD05A"), false);
                Label(mine, new Vector3(-0.67f, 2.7f, -width / 2f + 1.1f), "À TOI", Color.white, 0.04f);
                mine.gameObject.SetActive(false);
                zone.forSale = sale.gameObject; zone.ownedSign = mine.gameObject;
            }
            Reserve(new Vector3(fx - 1.6f, 0, zc - width / 2f - 0.3f), new Vector3(fx, 0, zc + width / 2f + 0.3f), 0f);
        }

        static Font labelFont;

        /// <summary>Texte en 3D lisible depuis la rue (côté -x).</summary>
        static void Label(Transform parent, Vector3 localPos, string text, Color color, float size)
        {
            if (labelFont == null) labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Texte");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = labelFont;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = labelFont.material;
        }

        void BuildPark(Transform parent, Vector3 corner)
        {
            float sw = SidewalkWidth;
            CityTerrain.Sheet("Pelouse", parent, corner.x + sw, corner.z + sw, corner.x + bw - sw, corner.z + bd - sw, 2f,
                              SidewalkHeight + 0.06f, VoxelKit.Solid(VoxelKit.Hex("#8EDB6F")), false);
            for (int k = 0; k < 9; k++)
            {
                var p = corner + new Vector3(Random.Range(6f, bw - 6f), 0f, Random.Range(6f, bd - 6f));
                Tree(parent, p);
            }
            // Fontaine
            var f = corner + new Vector3(bw / 2, 0f, bd / 2);
            f.y = Walk(f);
            VoxelKit.Cube("Fontaine", parent, f + Vector3.up * 0.2f, new Vector3(4f, 0.8f, 4f), VoxelKit.Hex("#E8E9EE"));
            VoxelKit.Cube("Eau", parent, f + Vector3.up * 0.62f, new Vector3(3.4f, 0.05f, 3.4f), VoxelKit.Hex("#5EC8F2"), false, 0.9f);
            VoxelKit.Cube("Jet", parent, f + Vector3.up * 1.2f, new Vector3(0.4f, 1.2f, 0.4f), VoxelKit.Hex("#BFEFFF"), false, 0.9f);
        }

        void BuildStreetFurniture(Transform parent, Vector3 corner)
        {
            float y = SidewalkHeight;
            // Le long des 4 côtés, en alternance tous les 4 m : lampadaire, arbre, lampadaire...
            // (beaucoup d'objets qui défilent = meilleure sensation de vitesse)
            int k2 = 0;
            for (float s = 4f; s <= bw - 4f; s += 4f, k2++)
            {
                if (k2 % 2 == 0)
                {
                    // le bras du lampadaire pointe vers la route
                    Lamp(parent, corner + new Vector3(s, y, 0.8f), 180f);
                    Lamp(parent, corner + new Vector3(s, y, bd - 0.8f), 0f);
                }
                else
                {
                    Tree(parent, corner + new Vector3(s, y, 1.4f));
                    Tree(parent, corner + new Vector3(s, y, bd - 1.4f));
                }
            }
            k2 = 0;
            for (float s = 4f; s <= bd - 4f; s += 4f, k2++)
            {
                if (k2 % 2 == 0)
                {
                    Lamp(parent, corner + new Vector3(0.8f, y, s), -90f);
                    Lamp(parent, corner + new Vector3(bw - 0.8f, y, s), 90f);
                }
                else
                {
                    Tree(parent, corner + new Vector3(1.4f, y, s));
                    Tree(parent, corner + new Vector3(bw - 1.4f, y, s));
                }
            }
            // Potelets aux 4 coins du pâté
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(bw, 0), new Vector2(0, bd), new Vector2(bw, bd) })
            {
                float sx = c.x == 0 ? 1f : -1f, sz = c.y == 0 ? 1f : -1f;
                for (int b = 1; b <= 2; b++)
                {
                    Bollard(parent, corner + new Vector3(c.x + sx * 0.4f, y, c.y + sz * (0.4f + b * 1.0f)));
                    Bollard(parent, corner + new Vector3(c.x + sx * (0.4f + b * 1.0f), y, c.y + sz * 0.4f));
                }
            }
            // Quelques arbres en pot, bancs et bouches d'incendie
            for (int k = 0; k < 3; k++)
            {
                int side = Random.Range(0, 4);
                float s = Random.Range(3f, (side < 2 ? bw : bd) - 3f);
                Vector3 p = side switch
                {
                    0 => new Vector3(s, y, 2.6f),
                    1 => new Vector3(s, y, bd - 2.6f),
                    2 => new Vector3(2.6f, y, s),
                    _ => new Vector3(bw - 2.6f, y, s),
                };
                float r = Random.value;
                if (r < 0.4f) Tree(parent, corner + p);
                else if (r < 0.75f) Bench(parent, corner + p, side);
                else Hydrant(parent, corner + p);
            }
        }

        void Lamp(Transform parent, Vector3 p, float yaw)
        {
            if (IsReserved(p)) return;
            p.y = Walk(p);
            var lamp = new GameObject("Lampadaire").transform;
            lamp.SetParent(parent, false);
            lamp.position = p;
            lamp.rotation = Quaternion.Euler(0, yaw, 0);
            var lb = lamp.gameObject.AddComponent<Breakable>();
            lb.mass = 80f;
            lb.repairDistance = Pitch * 2f;
            Color metal = VoxelKit.Hex("#3C4250");
            VoxelKit.Cube("Pied", lamp, new Vector3(0, 0.1f, 0), new Vector3(0.4f, 0.2f, 0.4f), metal);
            VoxelKit.Cube("Poteau", lamp, new Vector3(0, 2.2f, 0), new Vector3(0.16f, 4.2f, 0.16f), metal);
            VoxelKit.Cube("Bras", lamp, new Vector3(0, 4.3f, 0.5f), new Vector3(0.12f, 0.12f, 1.1f), metal, false);
            VoxelKit.Cube("Lampe", lamp, new Vector3(0, 4.2f, 1.0f), new Vector3(0.36f, 0.12f, 0.5f),
                          VoxelKit.Glow(VoxelKit.Hex("#FFF2C2"), 1.5f), false);
        }

        void Bollard(Transform parent, Vector3 p)
        {
            if (IsReserved(p)) return;
            p.y = Walk(p);
            var b = new GameObject("Potelet").transform;
            b.SetParent(parent, false);
            b.position = p;
            VoxelKit.Cube("Poteau", b, new Vector3(0, 0.4f, 0), new Vector3(0.18f, 0.8f, 0.18f), VoxelKit.Hex("#3C4250"));
            VoxelKit.Cube("Bande", b, new Vector3(0, 0.65f, 0), new Vector3(0.19f, 0.08f, 0.19f), VoxelKit.Hex("#F4F4F0"), false);
            var br = b.gameObject.AddComponent<Breakable>();
            br.mass = 20f;
            br.breakSpeedKmh = 10f;
            br.carKeepsSpeed = 0.95f;
            br.repairDistance = Pitch * 2f;
        }

        void Tree(Transform parent, Vector3 p)
        {
            if (IsReserved(p)) return;
            p.y = Walk(p);
            var t = new GameObject("Arbre").transform;
            t.SetParent(parent, false);
            t.position = p;
            float h = Random.Range(2.2f, 3.5f);
            VoxelKit.Cube("Tronc", t, new Vector3(0, h / 2, 0), new Vector3(0.35f, h, 0.35f), VoxelKit.Hex("#8A5A3B"));
            string[] greens = { "#5DBB63", "#78D16B", "#4FA85A" };
            Color leaf = VoxelKit.Hex(greens[Random.Range(0, greens.Length)]);
            VoxelKit.Cube("Feuilles", t, new Vector3(0, h + 0.6f, 0), new Vector3(2.2f, 1.6f, 2.2f), leaf, false);
            VoxelKit.Cube("Feuilles", t, new Vector3(0, h + 1.6f, 0), new Vector3(1.4f, 0.8f, 1.4f), leaf * 1.08f, false);
        }

        void Bench(Transform parent, Vector3 p, int side)
        {
            if (IsReserved(p)) return;
            p.y = Walk(p);
            var b = new GameObject("Banc").transform;
            b.SetParent(parent, false);
            b.position = p;
            b.rotation = Quaternion.Euler(0, side < 2 ? 0 : 90, 0);
            Color wood = VoxelKit.Hex("#C98A4B"), metal = VoxelKit.Hex("#3C4250");
            VoxelKit.Cube("Assise", b, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.1f, 0.5f), wood);
            VoxelKit.Cube("Dossier", b, new Vector3(0, 0.8f, 0.22f), new Vector3(1.8f, 0.4f, 0.08f), wood, false);
            VoxelKit.Cube("Pied", b, new Vector3(-0.75f, 0.2f, 0), new Vector3(0.1f, 0.4f, 0.45f), metal, false);
            VoxelKit.Cube("Pied", b, new Vector3(0.75f, 0.2f, 0), new Vector3(0.1f, 0.4f, 0.45f), metal, false);
        }

        void Hydrant(Transform parent, Vector3 p)
        {
            if (IsReserved(p)) return;
            p.y = Walk(p);
            var h = new GameObject("BoucheIncendie").transform;
            h.SetParent(parent, false);
            h.position = p;
            var hb = h.gameObject.AddComponent<Breakable>();
            hb.mass = 40f;
            hb.breakSpeedKmh = 20f;
            hb.kind = Breakable.Kind.BoucheIncendie;
            hb.repairDistance = Pitch * 2f;
            Color red = VoxelKit.Hex("#E8404A");
            VoxelKit.Cube("Corps", h, new Vector3(0, 0.35f, 0), new Vector3(0.3f, 0.7f, 0.3f), red);
            VoxelKit.Cube("Tete", h, new Vector3(0, 0.75f, 0), new Vector3(0.22f, 0.12f, 0.22f), red, false);
            VoxelKit.Cube("Cotes", h, new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.12f, 0.12f), red, false);
        }

        void BuildRoadMarkings()
        {
            // Pointillés blancs au milieu des routes
            var marks = new GameObject("Marquages").transform;
            marks.SetParent(root, false);
            Color white = VoxelKit.Hex("#F4F4F0");
            for (int k = 0; k <= n; k++)
            {
                for (float s = 1f; s < Total; s += 4f)
                {
                    if (!IsIntersection(CityGrid.X, s)) Mark("Ligne", marks, s, CityGrid.Z[k], new Vector3(2f, 0.02f, 0.2f), white);
                    if (!IsIntersection(CityGrid.Z, s)) Mark("Ligne", marks, CityGrid.X[k], s, new Vector3(0.2f, 0.02f, 2f), white);
                }
            }
            BuildCrosswalks(marks, white);
        }

        /// <summary>Passages piétons (bandes blanches) sur les 4 côtés de chaque carrefour.</summary>
        void BuildCrosswalks(Transform marks, Color white)
        {
            for (int i = 0; i <= n; i++)
            for (int j = 0; j <= n; j++)
            {
                float x0 = CityGrid.X[i] - road / 2f, z0 = CityGrid.Z[j] - road / 2f;   // coin du carrefour
                for (float w = 0.75f; w < road; w += 1.25f)
                {
                    // devant et derrière le carrefour (bandes parallèles à la route)
                    if (j < n) Mark("Zebra", marks, x0 + w, z0 + road + 1.6f, new Vector3(0.6f, 0.02f, 2.6f), white);
                    if (j > 0) Mark("Zebra", marks, x0 + w, z0 - 1.6f, new Vector3(0.6f, 0.02f, 2.6f), white);
                    if (i < n) Mark("Zebra", marks, x0 + road + 1.6f, z0 + w, new Vector3(2.6f, 0.02f, 0.6f), white);
                    if (i > 0) Mark("Zebra", marks, x0 - 1.6f, z0 + w, new Vector3(2.6f, 0.02f, 0.6f), white);
                }
            }
        }

        /// <summary>Marquage peint : une plaque très fine posée à plat sur la pente.</summary>
        static void Mark(string name, Transform parent, float x, float z, Vector3 size, Color c)
        {
            var m = VoxelKit.Cube(name, parent, new Vector3(x, CityTerrain.Height(x, z) + 0.02f, z), size, c, false);
            m.transform.rotation = CityTerrain.Tilt(x, z);
        }

        bool IsIntersection(float[] axis, float s)
        {
            for (int k = 0; k <= n; k++)
            {
                float start = axis[k] - road / 2f;
                if (s > start - 4f && s < start + road + 4f) return true;
            }
            return false;
        }
    }
}
