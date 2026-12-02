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
            BuildBoulevard();
        }

        /// <summary>
        /// Le Boulevard des Influenceurs : la rue est-ouest du milieu de la ville, avec un terre-plein central
        /// planté de palmiers et de fleurs (il s'arrête avant chaque carrefour pour laisser tourner).
        /// </summary>
        void BuildBoulevard()
        {
            int j = Mathf.Min(2, n);
            float z = CityGrid.Z[j];
            var t = new GameObject("Boulevard des Influenceurs").transform;
            t.SetParent(root, false);
            Color curb = VoxelKit.Hex("#C9CCD3"), grass = VoxelKit.Hex("#5FA84E");
            string[] flowers = { "#FF4FD8", "#FFD23F", "#FF8A00", "#F7F3EA" };
            for (int i = 0; i < n; i++)
            {
                float a = CityGrid.X[i] + road / 2f + 4f, b = CityGrid.X[i + 1] - road / 2f - 4f;
                if (b - a < 4f) continue;
                if (CityGrid.RectNearAvenue(a, z - 0.7f, b, z + 0.7f, CityGrid.AvenueHalf + 0.5f)) continue;
                int chunks = Mathf.CeilToInt((b - a) / 3f);
                float step = (b - a) / chunks;
                for (int k = 0; k < chunks; k++)
                {
                    float xm = a + (k + 0.5f) * step, h = CityTerrain.Height(xm, z);
                    VoxelKit.Cube("TerrePlein", t, new Vector3(xm, h - 0.06f, z), new Vector3(step + 0.02f, 0.6f, 1.3f), curb);
                    VoxelKit.Cube("Pelouse", t, new Vector3(xm, h + 0.25f, z), new Vector3(step + 0.02f, 0.04f, 1.0f), grass, false);
                    if (k % 3 == 1) Island.Palm(t, new Vector3(xm, h + 0.25f, z), Random.Range(0f, 360f), Random.Range(4.5f, 6.5f));
                    else
                        for (int f = 0; f < 3; f++)
                            VoxelKit.Cube("Fleurs", t, new Vector3(xm + Random.Range(-1f, 1f), h + 0.33f, z + Random.Range(-0.3f, 0.3f)), new Vector3(0.25f, 0.14f, 0.25f),
                                          VoxelKit.Hex(flowers[Random.Range(0, flowers.Length)]), false);
                }
                // Balises aux deux bouts du terre-plein, et le nom du boulevard
                foreach (float x in new[] { a, b })
                {
                    float h = CityTerrain.Height(x, z);
                    VoxelKit.Cube("Balise", t, new Vector3(x, h + 0.45f, z), new Vector3(0.3f, 0.9f, 0.3f), VoxelKit.Hex("#FFD23F"));
                    VoxelKit.Cube("Catadioptre", t, new Vector3(x, h + 0.7f, z), new Vector3(0.32f, 0.15f, 0.32f), VoxelKit.Glow(VoxelKit.Hex("#FF8A00"), 1.5f), false);
                }
                float hs = CityTerrain.Height(a + 1.2f, z);
                VoxelKit.Cube("PoteauNom", t, new Vector3(a + 1.2f, hs + 1.3f, z), new Vector3(0.08f, 2.2f, 0.08f), VoxelKit.Hex("#9AA1AB"), false);
                VoxelKit.Cube("PlaqueNom", t, new Vector3(a + 1.2f, hs + 2.3f, z), new Vector3(0.05f, 0.4f, 1.9f), VoxelKit.Hex("#2E6BE6"), false);
                Label(t, new Vector3(a + 1.17f, hs + 2.3f, z), "BD DES INFLUENCEURS", Color.white, 0.022f);
            }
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

            // L'herbe, les collines et la plage de l'île : voir Island.cs (plus de murets : la mer entoure l'île)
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
            annexZ = shop.HasValue && AnnexSize(shop.Value, out annexD, out annexW) ? corner.z + bd * 0.5f : -1f;
            // Centre-ville : des tours ; en périphérie : des immeubles bas
            float fromCenter = new Vector2(i - (n - 1) / 2f, j - (n - 1) / 2f).magnitude / Mathf.Max(1f, (n - 1) / 2f * 1.414f);
            heightScale = Mathf.Lerp(1.45f, 0.55f, fromCenter);
            if (park) BuildPark(blockRoot, corner);
            else BuildBuildings(blockRoot, corner);
            if (shop.HasValue) BuildShop(blockRoot, corner, shop.Value);
            shopFace = Vector3.zero;
            annexZ = -1f;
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
            if (annexZ > 0f)
            {
                // Armurerie, garage, planque : de vrais lieux où l'on entre. C'est une annexe basse côté rue ouest,
                // encadrée de deux petits immeubles ; le reste du pâté est construit plus loin.
                float zLo = annexZ - annexW / 2f - 0.5f, zHi = annexZ + annexW / 2f + 0.5f;
                if (zLo - origin.z >= 3f) Building(parent, origin, new Vector2(annexD, zLo - origin.z), Floors(3, 7));
                if (origin.z + id - zHi >= 3f) Building(parent, new Vector3(origin.x, origin.y, zHi), new Vector2(annexD, origin.z + id - zHi), Floors(3, 7));
                origin.x += annexD + 0.5f;
                iw -= annexD + 0.5f;
            }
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
            else
            {
                // Deux ou quatre bâtiments, séparés par un simple interstice… ou par une vraie ruelle
                // (pas de ruelle qui débouche sur la devanture d'une boutique, côté ouest)
                bool splitX = layout == 2 || iw >= id, splitZ = layout == 2 || iw < id;
                float gx = splitX && hw >= 9f && Random.value < 0.6f ? 4f : 1f;
                float gz = splitZ && hd >= 9f && shopFace == Vector3.zero && Random.value < 0.6f ? 4f : 1f;
                float wA = splitX ? hw - gx / 2f : iw, dA = splitZ ? hd - gz / 2f : id;
                for (int a = 0; a < (splitX ? 2 : 1); a++)
                for (int b = 0; b < (splitZ ? 2 : 1); b++)
                    Building(parent, origin + new Vector3(a * (hw + gx / 2f), 0, b * (hd + gz / 2f)), new Vector2(wA, dA),
                             layout == 2 ? Floors(5, 16) : (a + b == 0 ? Floors(8, 22) : Floors(8, 30)));
                if (gx > 1f) BuildAlley(parent, origin.x + hw - gx / 2f, origin.z, origin.x + hw + gx / 2f, origin.z + id, true);
                if (gz > 1f) BuildAlley(parent, origin.x, origin.z + hd - gz / 2f, origin.x + iw, origin.z + hd + gz / 2f, false);
            }
        }

        /// <summary>
        /// Une ruelle entre deux immeubles (alongZ : elle va du trottoir sud au trottoir nord, sinon d'ouest en est).
        /// Pavés, bennes, cartons, flaques, tags et guirlande. Parfois c'est une impasse (fermée par un mur),
        /// parfois un passage couvert (une passerelle relie les deux immeubles au-dessus).
        /// </summary>
        void BuildAlley(Transform parent, float x0, float z0, float x1, float z1, bool alongZ)
        {
            var t = new GameObject(alongZ ? "Ruelle (nord-sud)" : "Ruelle (est-ouest)").transform;
            t.SetParent(parent, false);
            CityTerrain.Sheet("Paves", t, x0 + 0.05f, z0, x1 - 0.05f, z1, 2f, SidewalkHeight + 0.02f, VoxelKit.Solid(VoxelKit.Hex("#6E6A66"), 0.25f), false);
            float len = alongZ ? z1 - z0 : x1 - x0, wid = alongZ ? x1 - x0 : z1 - z0;
            Vector3 P(float u, float v, float up)   // u : le long de la ruelle (0..len), v : en travers (-wid/2..wid/2)
            {
                float x = alongZ ? (x0 + x1) / 2f + v : x0 + u, z = alongZ ? z0 + u : (z0 + z1) / 2f + v;
                return new Vector3(x, Walk(new Vector3(x, 0f, z)) + up, z);
            }
            Vector3 Size(float l, float h, float w) => alongZ ? new Vector3(w, h, l) : new Vector3(l, h, w);
            int kind = Random.Range(0, 3);   // 0 : ruelle, 1 : impasse, 2 : passage couvert
            // Caniveau au milieu
            VoxelKit.Cube("Caniveau", t, P(len / 2f, 0f, 0.03f), Size(len - 0.4f, 0.02f, 0.25f), VoxelKit.Hex("#4A4744"), false);
            // Bennes, cartons, sacs, flaques (contre les murs, jamais au milieu)
            Color[] binCol = { VoxelKit.Hex("#2F6B3A"), VoxelKit.Hex("#3B4A6B"), VoxelKit.Hex("#8A3A2A") };
            for (float u = 2.5f; u < len - 2.5f; u += Random.Range(3.5f, 6f))
            {
                float side = Random.value < 0.5f ? -1f : 1f, v = side * (wid / 2f - 0.55f);
                switch (Random.Range(0, 4))
                {
                    case 0:
                        VoxelKit.Cube("Benne", t, P(u, v, 0.55f), Size(1.6f, 1.1f, 0.9f), binCol[Random.Range(0, binCol.Length)]);
                        VoxelKit.Cube("Couvercle", t, P(u, v, 1.13f), Size(1.65f, 0.06f, 0.95f), VoxelKit.Hex("#1B1D24"), false);
                        break;
                    case 1:
                        for (int k = 0; k < 3; k++)
                            VoxelKit.Cube("Carton", t, P(u + k * 0.15f, v, 0.25f + k * 0.45f), Size(0.6f, 0.45f, 0.55f), VoxelKit.Hex(k % 2 == 0 ? "#B08A5A" : "#9C7A4E"), k == 0);
                        break;
                    case 2:
                        for (int k = 0; k < 3; k++)
                            VoxelKit.Cube("Sac", t, P(u + k * 0.4f - 0.4f, v, 0.2f), Size(0.4f, 0.4f, 0.4f), VoxelKit.Hex("#1F2228"), false, 0.6f);
                        break;
                    default:
                        VoxelKit.Cube("Flaque", t, P(u, v * 0.3f, 0.035f), Size(1.4f, 0.01f, 0.9f), VoxelKit.Glass(VoxelKit.Hex("#9FB8D8"), 0.55f), false);
                        break;
                }
            }
            // Tags sur les murs
            string[] tagCol = { "#FF4FD8", "#22E8FF", "#C6FF3D", "#FF8A00", "#FFD23F" };
            for (int k = 0; k < 3; k++)
            {
                float u = Random.Range(2f, len - 2f), side = k % 2 == 0 ? -1f : 1f;
                VoxelKit.Cube("Tag", t, P(u, side * (wid / 2f - 0.02f), 1.4f), Size(Random.Range(1.2f, 2.4f), Random.Range(0.6f, 1.1f), 0.02f),
                              VoxelKit.Hex(tagCol[Random.Range(0, tagCol.Length)]), false);
            }
            // Guirlande d'ampoules en zigzag au-dessus de la ruelle
            for (float u = 1f; u < len - 1f; u += 1.2f)
            {
                float v = Mathf.PingPong(u * 0.9f, wid - 1f) - (wid - 1f) / 2f;
                VoxelKit.Cube("Ampoule", t, P(u, v, 4.2f - Mathf.Abs(v) * 0.15f), new Vector3(0.12f, 0.12f, 0.12f), VoxelKit.Glow(VoxelKit.Hex("#FFE6A8"), 3f), false);
            }
            if (kind == 1)
            {
                // Impasse : un vieux mur au fond, et un panneau à l'entrée
                VoxelKit.Cube("MurImpasse", t, P(len - 0.3f, 0f, 1.6f), Size(0.4f, 3.2f, wid), VoxelKit.Hex("#7A5A4A"));
                var sign = new GameObject("Panneau impasse").transform;
                sign.SetParent(t, false);
                sign.position = P(0.6f, -(wid / 2f - 0.3f), 0f);
                VoxelKit.Cube("Poteau", sign, new Vector3(0f, 1.1f, 0f), new Vector3(0.08f, 2.2f, 0.08f), VoxelKit.Hex("#9AA1AB"), false);
                VoxelKit.Cube("Plaque", sign, new Vector3(0f, 2.15f, 0f), new Vector3(0.7f, 0.7f, 0.7f) * 0.6f + Vector3.zero, VoxelKit.Hex("#2E6BE6"), false);
                VoxelKit.Cube("Barre", sign, new Vector3(0f, 2.15f, 0f), new Vector3(0.44f, 0.08f, 0.44f), VoxelKit.Hex("#E8324A"), false);
                VoxelKit.Cube("Barre", sign, new Vector3(0f, 2.29f, 0f), new Vector3(0.1f, 0.2f, 0.1f), Color.white, false);
            }
            else if (kind == 2)
            {
                // Passage couvert : une passerelle vitrée relie les deux immeubles (on peut marcher dessus)
                float u = len * Random.Range(0.35f, 0.65f), h = Random.Range(6f, 9f);
                VoxelKit.Cube("Passerelle", t, P(u, 0f, h), Size(3f, 2.6f, wid + 0.4f), VoxelKit.Hex("#3A3F4A"));
                foreach (float side in new[] { -1.52f, 1.52f })
                    VoxelKit.Cube("Vitres", t, P(u + side, 0f, h + 0.2f), Size(0.04f, 1.2f, wid - 0.4f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.7f), false);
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
        float annexZ = -1f, annexD, annexW;   // lieu où l'on entre dans le pâté en cours : milieu de la devanture (z) et taille, sinon -1
        const float GunShopD = 9f, GunShopW = 8f;     // armurerie : profondeur, largeur
        const float GarageD = 13f, GarageW = 13f;     // garage : 4 places côte à côte et l'allée devant
        const float HideoutD = 12f, HideoutW = 10f;   // planque : un vrai appartement

        static bool AnnexSize(ShopKind kind, out float d, out float w)
        {
            switch (kind)
            {
                case ShopKind.Armurerie: d = GunShopD; w = GunShopW; return true;
                case ShopKind.Garage: d = GarageD; w = GarageW; return true;
                case ShopKind.Planque: d = HideoutD; w = HideoutW; return true;
                case ShopKind.Superette: d = 10f; w = 9f; return true;
                case ShopKind.Banque: d = 12f; w = 11f; return true;
                case ShopKind.Vetements: d = 9f; w = 8f; return true;
                default: d = w = 0f; return false;
            }
        }
        string propId;      // propriété à vendre dans le pâté en cours

        /// <summary>Planque, supérettes, banque et propriétés (grande ville seulement).</summary>
        ShopKind? BusinessAt(int i, int j, out string prop)
        {
            prop = null;
            if (i == 0 && j == 1) return ShopKind.Planque;
            if ((i == 1 && j == 0) || (i == n - 2 && j == n - 1)) return ShopKind.Superette;
            if (i == 2 && j == 0) return ShopKind.Vetements;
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
            float zc = corner.z + (garage || kind == ShopKind.Armurerie ? bd * 0.5f : bd * 0.3f);   // milieu de la devanture
            float width = garage ? 5.4f : 5f;
            float y0 = Walk(new Vector3(fx - 0.6f, 0f, zc));
            if (kind == ShopKind.Hopital || kind == ShopKind.Police) { BuildPublicBuilding(parent, corner, kind); return; }
            if (kind == ShopKind.Superette || kind == ShopKind.Banque || kind == ShopKind.Vetements) { BuildStore(parent, corner, kind); return; }
            if (kind == ShopKind.Planque) { BuildHideout(parent, fx, zc, Walk(new Vector3(fx - 0.6f, 0f, zc))); return; }
            if (kind != ShopKind.Armurerie && kind != ShopKind.Garage) { BuildBusiness(parent, corner, kind); return; }
            if (kind == ShopKind.Armurerie) { BuildGunShop(parent, fx, zc, y0); return; }
            if (kind == ShopKind.Garage) { BuildGarageHall(parent, fx, zc, y0); return; }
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
        /// Gros œuvre d'un lieu où l'on entre (armurerie, garage, planque) : une annexe basse en façade ouest,
        /// avec une porte ouverte de demi-largeur « door » et de hauteur doorH, plancher, murs, plafond et toit.
        /// Le plancher (f, en local) passe au-dessus du trottoir partout dedans, même en pente ; les murs s'enfoncent dessous.
        /// Devant la porte : des marches, ou une rampe pour les voitures. Repère local : x vers l'intérieur (est),
        /// la façade est en x = 0 (son mur va de -0,5 à 0), le sol de la rue en y = 0.
        /// </summary>
        Transform Annex(Transform parent, string name, float fx, float zc, float y0, float D, float W, float H, float door, float doorH,
                        Color wallC, Color trim, Color floorC, bool ramp, out float f, out float top)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = new Vector3(fx, y0, zc);
            CityTerrain.MinMax(fx - 0.5f, zc - W / 2f, fx + D, zc + W / 2f, out float gMin, out float gMax);
            f = Mathf.Max(0f, gMax + SidewalkHeight - y0) + 0.05f;
            float b = gMin + SidewalkHeight - y0 - 0.8f;
            top = f + H;
            float ff = f, tp = top;
            void Wall(string n, float x0, float x1, float z0, float z1, float ya, float yb, Color c) =>
                VoxelKit.Cube(n, t, new Vector3((x0 + x1) / 2f, (ya + yb) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, yb - ya, z1 - z0), c);
            Wall("Facade", -0.5f, 0f, -W / 2f, -door, b, tp, wallC);
            Wall("Facade", -0.5f, 0f, door, W / 2f, b, tp, wallC);
            Wall("Linteau", -0.5f, 0f, -door, door, ff + doorH, tp, wallC);
            Wall("Seuil", -0.5f, 0f, -door, door, b, ff, trim);
            Wall("MurSud", -0.5f, D, -W / 2f, -W / 2f + 0.3f, b, tp, wallC);
            Wall("MurNord", -0.5f, D, W / 2f - 0.3f, W / 2f, b, tp, wallC);
            Wall("MurFond", D - 0.3f, D, -W / 2f, W / 2f, b, tp, wallC);
            Wall("Plancher", 0f, D - 0.3f, -W / 2f + 0.3f, W / 2f - 0.3f, b, ff, floorC);
            Wall("Plafond", -0.5f, D, -W / 2f, W / 2f, tp, tp + 0.4f, Color.Lerp(wallC, Color.black, 0.3f));
            Wall("Acrotere", -0.6f, D, -W / 2f, W / 2f, tp + 0.4f, tp + 0.8f, trim);
            VoxelKit.Cube("Clim", t, new Vector3(D * 0.6f, tp + 1.1f, 1.5f), new Vector3(1.4f, 0.7f, 1.2f), VoxelKit.Hex("#9AA1AB"));
            if (ramp && ff > 0.08f)
            {
                // Rampe douce pour que les voitures montent dans le garage
                float len = Mathf.Max(1.5f, ff * 8f);
                var r = VoxelKit.Cube("Rampe", t, new Vector3(-0.5f - len / 2f, ff / 2f - 0.1f, 0f), new Vector3(Mathf.Sqrt(len * len + ff * ff), 0.2f, door * 2f), trim);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(ff, len) * Mathf.Rad2Deg);
            }
            else
            {
                int steps = Mathf.CeilToInt(ff / 0.22f);
                for (int k = 1; k < steps; k++)
                    Wall("Marche", -0.5f - k * 0.32f, -0.5f - (k - 1) * 0.32f, -door - 0.2f, door + 0.2f, b, ff * (steps - k) / steps, trim);
            }
            return t;
        }

        /// <summary>Lampe d'intérieur (sans ombres, pour rester léger).</summary>
        static void RoomLight(Transform t, Vector3 local, float range, Color color, float intensity)
        {
            var go = new GameObject("Lumiere");
            go.transform.SetParent(t, false);
            go.transform.localPosition = local;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.None;
        }

        /// <summary>Un vendeur derrière son comptoir, immobile, tourné vers les clients.</summary>
        static void Seller(Transform t, Vector3 local, Vector3 faceWorld, string name)
        {
            var s = NpcFactory.CreateRandom(t.TransformPoint(local));
            s.name = name;
            s.transform.SetParent(t, true);
            s.transform.rotation = Quaternion.LookRotation(faceWorld);
            s.Shopkeeper();
        }

        /// <summary>
        /// Supérette, banque, boutique de vêtements : de vraies boutiques où l'on entre et où l'on parle
        /// au vendeur (caissier, banquier, vendeuse) pour acheter. Même gros œuvre que l'armurerie (Annex).
        /// </summary>
        void BuildStore(Transform parent, Vector3 corner, ShopKind kind)
        {
            float fx = corner.x + SidewalkWidth, zc = corner.z + bd * 0.5f;
            float y0 = Walk(new Vector3(fx - 0.6f, 0f, zc));
            AnnexSize(kind, out float D, out float W);
            string name, label, prompt; Color wallC, trim, floorC, accent;
            float door, doorH = 2.7f, H = 4.4f;
            switch (kind)
            {
                case ShopKind.Superette:
                    name = "Bloc-Market 24/7"; label = "BLOC-MARKET 24/7"; prompt = "parler au caissier";
                    wallC = VoxelKit.Hex("#F3F4F7"); trim = VoxelKit.Hex("#2FD05A"); floorC = VoxelKit.Hex("#E9E9EE"); accent = VoxelKit.Hex("#2FD05A"); door = 1.0f; break;
                case ShopKind.Banque:
                    name = "Banque Cubique de Blockburg"; label = "BANQUE CUBIQUE"; prompt = "parler au banquier";
                    wallC = VoxelKit.Hex("#E9E4D8"); trim = VoxelKit.Hex("#B9A77A"); floorC = VoxelKit.Hex("#D8D2C4"); accent = VoxelKit.Hex("#FFCC33"); door = 1.1f; doorH = 3.0f; H = 5.6f; break;
                default:
                    name = "Fringues Cubik"; label = "FRINGUES CUBIK"; prompt = "parler à la vendeuse";
                    wallC = VoxelKit.Hex("#2E2440"); trim = VoxelKit.Hex("#1A1426"); floorC = VoxelKit.Hex("#7A5236"); accent = VoxelKit.Hex("#B46CFF"); door = 0.9f; break;
            }
            var t = Annex(parent, name, fx, zc, y0, D, W, H, door, doorH, wallC, trim, floorC, false, out float f, out float top);

            // ---------- Devanture : vitrines lumineuses, enseigne, marquage ----------
            foreach (float s in new[] { -1f, 1f })
            {
                float zs = s * (door + (W / 2f - door) / 2f), ws = W / 2f - door - 0.8f;
                VoxelKit.Cube("Vitrine", t, new Vector3(-0.52f, f + 1.45f, zs), new Vector3(0.05f, 1.9f, ws), VoxelKit.Glow(Color.Lerp(accent, Color.white, 0.75f), 0.8f), false);
            }
            if (kind == ShopKind.Superette)
                for (int k = 0; k < 10; k++)
                {
                    var st = VoxelKit.Cube("Auvent", t, new Vector3(-1.05f, f + 3.05f, -(W - 1f) / 2f + (k + 0.5f) * (W - 1f) / 10f),
                                           new Vector3(1.2f, 0.1f, (W - 1f) / 10f), VoxelKit.Hex(k % 2 == 0 ? "#2FD05A" : "#F7F3EA"), false);
                    st.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
                }
            if (kind == ShopKind.Banque)
            {
                foreach (float s in new[] { -W / 2f + 0.6f, -door - 0.5f, door + 0.5f, W / 2f - 0.6f })
                    VoxelKit.Cube("Colonne", t, new Vector3(-0.85f, f + 2f, s), new Vector3(0.6f, 4f, 0.6f), VoxelKit.Hex("#F5F1E6"));
                VoxelKit.Cube("Fronton", t, new Vector3(-0.85f, f + 4.25f, 0f), new Vector3(0.8f, 0.5f, W), VoxelKit.Hex("#F5F1E6"));
            }
            float signY = f + (kind == ShopKind.Banque ? 4.95f : 3.85f);
            VoxelKit.Cube("Enseigne", t, new Vector3(-0.6f, signY, 0f), new Vector3(0.15f, 0.8f, W - 1.4f), VoxelKit.Hex("#14161C"), false);
            VoxelKit.Cube("Neon", t, new Vector3(-0.6f, signY - 0.43f, 0f), new Vector3(0.17f, 0.06f, W - 1.4f), VoxelKit.Glow(accent, 3f), false);
            Label(t, new Vector3(-0.69f, signY, 0f), label, accent, Mathf.Min(0.085f, 1.1f / Mathf.Max(8, label.Length)));
            VoxelKit.Cube("Marquage", t, new Vector3(-0.95f, 0.02f, 0f), new Vector3(0.7f, 0.03f, door * 2f), VoxelKit.Glow(accent, 1.5f), false);

            // ---------- Intérieur ----------
            Vector3 sellerAt, faceDir, clientAt;
            RoomLight(t, new Vector3(D / 2f, top - 0.7f, 0f), Mathf.Max(D, W) + 2f, kind == ShopKind.Superette ? new Color(0.92f, 1f, 0.95f) : new Color(1f, 0.9f, 0.78f), 2.2f);
            for (int k = 0; k < 2; k++)
                VoxelKit.Cube("Plafonnier", t, new Vector3(D * (0.3f + 0.4f * k), top - 0.05f, 0f), new Vector3(0.3f, 0.06f, W - 2.4f), VoxelKit.Glow(VoxelKit.Hex("#FFF6E6"), 2.2f), false);
            if (kind == ShopKind.Superette)
            {
                // Comptoir-caisse à droite en entrant (côté sud), caissier derrière, tourné vers le nord
                Wall(t, "Comptoir", 1.0f, 3.6f, -W / 2f + 1.3f, -W / 2f + 2.1f, f, f + 1.0f, VoxelKit.Hex("#2FD05A"));
                VoxelKit.Cube("Plateau", t, new Vector3(2.3f, f + 1.04f, -W / 2f + 1.7f), new Vector3(2.7f, 0.08f, 0.9f), VoxelKit.Hex("#30343C"));
                VoxelKit.Cube("Caisse", t, new Vector3(1.6f, f + 1.22f, -W / 2f + 1.6f), new Vector3(0.45f, 0.28f, 0.5f), VoxelKit.Hex("#30343C"));
                VoxelKit.Cube("Ecran", t, new Vector3(1.6f, f + 1.48f, -W / 2f + 1.45f), new Vector3(0.35f, 0.22f, 0.05f), VoxelKit.Glow(VoxelKit.Hex("#5BFF9E"), 1.2f), false);
                VoxelKit.Cube("Bonbons", t, new Vector3(3.1f, f + 1.2f, -W / 2f + 1.75f), new Vector3(0.6f, 0.25f, 0.5f), VoxelKit.Hex("#FF4FD8"), false);
                sellerAt = new Vector3(2.3f, f, -W / 2f + 0.8f); faceDir = Vector3.forward; clientAt = new Vector3(2.3f, f, -W / 2f + 3.1f);
                // Trois rayons de produits colorés et des frigos lumineux au fond
                string[] prod = { "#E8324A", "#FFD23F", "#2E6BE6", "#FF8A00", "#4CFF7A", "#FF4FD8", "#F7F3EA" };
                foreach (float zr in new[] { -0.6f, 1.6f })
                {
                    Wall(t, "Rayon", 4.4f, D - 1.6f, zr - 0.35f, zr + 0.35f, f, f + 1.7f, VoxelKit.Hex("#C9CCD3"));
                    for (int lvl = 0; lvl < 3; lvl++)
                    for (float x = 4.6f; x < D - 1.8f; x += 0.4f)
                    foreach (float side in new[] { -0.38f, 0.38f })
                        VoxelKit.Cube("Produit", t, new Vector3(x, f + 0.35f + lvl * 0.5f, zr + side), new Vector3(0.3f, 0.32f, 0.06f), VoxelKit.Hex(prod[Random.Range(0, prod.Length)]), false);
                }
                Wall(t, "Frigos", D - 1.1f, D - 0.3f, -W / 2f + 0.4f, W / 2f - 0.4f, f, f + 2.2f, VoxelKit.Hex("#9AA1AB"));
                VoxelKit.Cube("PortesFrigo", t, new Vector3(D - 1.12f, f + 1.15f, 0f), new Vector3(0.04f, 1.9f, W - 1.0f), VoxelKit.Glow(VoxelKit.Hex("#D8F4FF"), 1.0f), false);
                Wall(t, "BacFruits", 1.2f, 2.6f, W / 2f - 1.3f, W / 2f - 0.4f, f, f + 0.8f, VoxelKit.Hex("#8A6A45"));
                for (int k = 0; k < 10; k++)
                    VoxelKit.Cube("Fruit", t, new Vector3(1.35f + (k % 5) * 0.27f, f + 0.88f, W / 2f - 1.1f + (k / 5) * 0.4f), new Vector3(0.18f, 0.18f, 0.18f), VoxelKit.Hex(k % 3 == 0 ? "#FF8A00" : k % 3 == 1 ? "#E8324A" : "#FFD23F"), false);
            }
            else if (kind == ShopKind.Banque)
            {
                // Sol de marbre en damier, guichets vitrés en travers de la salle, porte du coffre au fond
                for (int a = 0; a < Mathf.FloorToInt(D - 0.3f); a++)
                for (int c = 0; c < Mathf.FloorToInt(W - 0.6f); c++)
                    VoxelKit.Cube("Marbre", t, new Vector3(a + 0.5f, f + 0.005f, -W / 2f + 0.3f + c + 0.5f), new Vector3(0.98f, 0.01f, 0.98f),
                                  VoxelKit.Hex((a + c) % 2 == 0 ? "#F2EEE4" : "#BFB8A8"), false, 0.7f);
                foreach (float s in new[] { -2.6f, 2.6f })
                    VoxelKit.Cube("Pilier", t, new Vector3(2.6f, f + H / 2f, s), new Vector3(0.6f, H, 0.6f), VoxelKit.Hex("#F5F1E6"));
                float gx = D - 4.2f;
                Wall(t, "Guichets", gx - 0.4f, gx + 0.4f, -W / 2f + 0.3f, W / 2f - 0.3f, f, f + 1.1f, VoxelKit.Hex("#6B4630"));
                VoxelKit.Cube("Plateau", t, new Vector3(gx, f + 1.14f, 0f), new Vector3(0.95f, 0.08f, W - 0.6f), VoxelKit.Hex("#2A1C14"), true, 0.6f);
                var glass = VoxelKit.Cube("Hygiaphone", t, new Vector3(gx, f + 1.95f, 0f), new Vector3(0.04f, 1.5f, W - 0.6f), VoxelKit.Glass(VoxelKit.Hex("#CFEFFF"), 0.25f));
                glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (float s in new[] { -2.4f, 0f, 2.4f })
                    VoxelKit.Cube("Numero", t, new Vector3(gx - 0.05f, f + 2.85f, s), new Vector3(0.04f, 0.3f, 0.6f), VoxelKit.Glow(accent, 1.4f), false);
                // Coffre : grosse porte ronde (en blocs) sur le mur du fond
                for (int k = 0; k < 5; k++)
                {
                    float r = 1.3f - k * 0.05f;
                    VoxelKit.Cube("Coffre", t, new Vector3(D - 0.34f - k * 0.02f, f + 1.7f, 0f), new Vector3(0.04f, r * 2f - k * 0.3f, r * 2f - (4 - k) * 0.3f), VoxelKit.Hex("#9AA1AB"), false, 0.8f);
                }
                VoxelKit.Cube("Volant", t, new Vector3(D - 0.45f, f + 1.7f, 0f), new Vector3(0.06f, 0.7f, 0.7f), VoxelKit.Hex("#D9B24A"), false, 0.9f);
                // Cordons de file d'attente, plantes
                for (int k = 0; k < 3; k++)
                    VoxelKit.Cube("Potelet", t, new Vector3(gx - 2.2f, f + 0.45f, -1.6f + k * 1.6f), new Vector3(0.1f, 0.9f, 0.1f), VoxelKit.Hex("#D9B24A"), false, 0.8f);
                VoxelKit.Cube("Cordon", t, new Vector3(gx - 2.2f, f + 0.8f, 0f), new Vector3(0.04f, 0.06f, 3.2f), VoxelKit.Hex("#C8342F"), false);
                foreach (float s in new[] { -W / 2f + 0.8f, W / 2f - 0.8f })
                {
                    VoxelKit.Cube("Pot", t, new Vector3(0.8f, f + 0.35f, s), new Vector3(0.6f, 0.7f, 0.6f), VoxelKit.Hex("#30343C"));
                    VoxelKit.Cube("Plante", t, new Vector3(0.8f, f + 1.2f, s), new Vector3(0.8f, 1.0f, 0.8f), VoxelKit.Hex("#3FAE4E"), false);
                }
                sellerAt = new Vector3(gx + 1.0f, f, 0f); faceDir = Vector3.left; clientAt = new Vector3(gx - 1.3f, f, 0f);
            }
            else
            {
                // Portants de vêtements colorés, mannequins, miroir, cabine d'essayage, comptoir au fond
                string[] cloth = { "#FF4FD8", "#22E8FF", "#4CFF7A", "#FFD23F", "#F7F3EA", "#1B1D24", "#D8443F", "#3F6FD8", "#B46CFF" };
                foreach (float zr in new[] { -W / 2f + 1.3f, W / 2f - 1.3f })
                {
                    Wall(t, "Portant", 1.6f, D - 3.2f, zr - 0.03f, zr + 0.03f, f + 1.55f, f + 1.6f, VoxelKit.Hex("#C9CCD3"));
                    foreach (float x in new[] { 1.6f, D - 3.2f })
                        Wall(t, "Pied", x - 0.03f, x + 0.03f, zr - 0.03f, zr + 0.03f, f, f + 1.6f, VoxelKit.Hex("#C9CCD3"));
                    for (float x = 1.8f; x < D - 3.3f; x += 0.22f)
                        VoxelKit.Cube("Vetement", t, new Vector3(x, f + 1.15f, zr), new Vector3(0.07f, 0.75f, 0.55f), VoxelKit.Hex(cloth[Random.Range(0, cloth.Length)]), false);
                }
                foreach (float s in new[] { -1.2f, 1.2f })
                {
                    VoxelKit.Cube("Socle", t, new Vector3(1.0f, f + 0.1f, s), new Vector3(0.5f, 0.2f, 0.5f), VoxelKit.Hex("#14161C"));
                    VoxelKit.Cube("Mannequin", t, new Vector3(1.0f, f + 1.0f, s), new Vector3(0.36f, 1.2f, 0.22f), VoxelKit.Hex(cloth[Random.Range(0, cloth.Length)]), false);
                    VoxelKit.Cube("TeteMannequin", t, new Vector3(1.0f, f + 1.78f, s), new Vector3(0.22f, 0.26f, 0.22f), VoxelKit.Hex("#E9E4D8"), false);
                }
                VoxelKit.Cube("Miroir", t, new Vector3(D / 2f, f + 1.6f, W / 2f - 0.32f), new Vector3(1.2f, 2.0f, 0.02f), VoxelKit.Glass(VoxelKit.Hex("#E8F4FF"), 0.6f), false);
                Wall(t, "Cabine", D - 2.6f, D - 0.3f, -W / 2f + 0.3f, -W / 2f + 0.4f, f, f + 2.4f, VoxelKit.Hex("#30343C"));
                VoxelKit.Cube("Rideau", t, new Vector3(D - 1.45f, f + 1.2f, -W / 2f + 1.9f), new Vector3(2.2f, 2.3f, 0.04f), VoxelKit.Hex("#B46CFF"), false);
                Wall(t, "Comptoir", D - 2.3f, D - 1.6f, -0.2f, W / 2f - 0.6f, f, f + 1.0f, VoxelKit.Hex("#14161C"));
                VoxelKit.Cube("Neon", t, new Vector3(D - 2.32f, f + 0.6f, (W / 2f - 0.8f) / 2f), new Vector3(0.03f, 0.05f, W / 2f - 0.6f), VoxelKit.Glow(accent, 2.5f), false);
                VoxelKit.Cube("SacShopping", t, new Vector3(D - 1.95f, f + 1.18f, 1.5f), new Vector3(0.3f, 0.35f, 0.15f), VoxelKit.Hex("#FF4FD8"), false);
                sellerAt = new Vector3(D - 1.1f, f, 1.4f); faceDir = Vector3.left; clientAt = new Vector3(D - 3.4f, f, 1.4f);
                Label(t, new Vector3(D - 0.34f, f + 3.2f, 0f), "NOUVELLE COLLECTION", accent, 0.04f);
            }
            Seller(t, sellerAt, faceDir, kind == ShopKind.Banque ? "Banquier" : kind == ShopKind.Superette ? "Caissier" : "Vendeuse");

            var zone = t.gameObject.AddComponent<ShopZone>();
            zone.kind = kind;
            zone.title = name;
            zone.prompt = prompt;
            zone.door = t.TransformPoint(clientAt);
            zone.carSpot = new Vector3(fx - 4.15f, 0f, zc);
            Reserve(new Vector3(fx - 1.6f, 0, zc - W / 2f - 0.3f), new Vector3(fx, 0, zc + W / 2f + 0.3f), 0f);
        }

        /// <summary>
        /// Le garage de Dylan : un grand hall où l'on entre à pied ou en voiture. Les voitures rangées y sont
        /// garées pour de vrai (4 places) : on monte dans l'une d'elles et on sort avec. Pour en ranger une,
        /// on entre en voiture et on appuie sur E (Y) dans l'allée. Voir GarageHall (Shops.cs).
        /// </summary>
        void BuildGarageHall(Transform parent, float fx, float zc, float y0)
        {
            const float D = GarageD, W = GarageW, H = 5.2f, door = 2.8f, doorH = 3.4f;
            Color wallC = VoxelKit.Hex("#2B3442"), trim = VoxelKit.Hex("#1A2029");
            var t = Annex(parent, "Garage", fx, zc, y0, D, W, H, door, doorH, wallC, trim, VoxelKit.Hex("#5A5E66"), true, out float f, out float top);

            // ---------- Devanture : rideau métallique relevé, montants jaunes et noirs, enseigne ----------
            VoxelKit.Cube("Rideau", t, new Vector3(-0.3f, f + doorH + 0.3f, 0f), new Vector3(0.6f, 0.6f, door * 2f + 0.2f), VoxelKit.Hex("#98A1AE"), false, 0.5f);
            for (int k = 0; k < 7; k++)
            foreach (float s in new[] { -door - 0.2f, door + 0.2f })
                VoxelKit.Cube("Bande", t, new Vector3(-0.53f, f + 0.25f + k * 0.5f, s), new Vector3(0.05f, 0.25f, 0.4f), VoxelKit.Hex(k % 2 == 0 ? "#FFD23F" : "#1B1D24"), false);
            Color neon = VoxelKit.Hex("#22E8FF");
            VoxelKit.Cube("Enseigne", t, new Vector3(-0.6f, f + doorH + 1.15f, 0f), new Vector3(0.15f, 0.8f, W - 2f), VoxelKit.Hex("#14161C"), false);
            VoxelKit.Cube("Neon", t, new Vector3(-0.6f, f + doorH + 0.72f, 0f), new Vector3(0.17f, 0.06f, W - 2f), VoxelKit.Glow(neon, 3f), false);
            Label(t, new Vector3(-0.69f, f + doorH + 1.15f, 0f), "GARAGE DE DYLAN", neon, 0.09f);
            VoxelKit.Cube("Marquage", t, new Vector3(-0.95f, 0.02f, 0f), new Vector3(0.7f, 0.03f, door * 2f - 0.4f), VoxelKit.Glow(VoxelKit.Hex("#22E8FF"), 1.5f), false);

            // ---------- Intérieur ----------
            // Quatre places le long du mur du fond, lignes blanches, numéros et butées de roues
            float[] bayZ = { -4.65f, -1.55f, 1.55f, 4.65f };
            float bayX = D - 3.2f;
            for (int k = 1; k < 4; k++)
                VoxelKit.Cube("Ligne", t, new Vector3(D - 3.6f, f + 0.01f, -W / 2f + 0.3f + k * 3.1f), new Vector3(5.8f, 0.01f, 0.12f), Color.white, false);
            for (int k = 0; k < 4; k++)
            {
                VoxelKit.Cube("Butee", t, new Vector3(D - 0.9f, f + 0.07f, bayZ[k]), new Vector3(0.25f, 0.14f, 1.8f), VoxelKit.Hex("#FFD23F"), false);
                VoxelKit.Cube("Numero", t, new Vector3(D - 0.32f, f + 2.6f, bayZ[k]), new Vector3(0.04f, 0.7f, 0.7f), VoxelKit.Glow(neon, 1.2f), false);
                Label(t, new Vector3(D - 0.35f, f + 2.6f, bayZ[k]), (k + 1).ToString(), VoxelKit.Hex("#14161C"), 0.08f);
            }
            // Bandes jaunes de l'allée
            VoxelKit.Cube("Allee", t, new Vector3(D - 6.6f, f + 0.01f, 0f), new Vector3(0.15f, 0.01f, W - 1f), VoxelKit.Hex("#FFD23F"), false);
            // Établi, outils, pneus et bidons côté nord, près de l'entrée
            Wall(t, "Etabli", 1.0f, 4.0f, W / 2f - 1.1f, W / 2f - 0.3f, f, f + 0.95f, VoxelKit.Hex("#6B4630"));
            VoxelKit.Cube("Panneau", t, new Vector3(2.5f, f + 1.9f, W / 2f - 0.33f), new Vector3(2.8f, 1.2f, 0.04f), VoxelKit.Hex("#C9B79A"), false);
            for (int k = 0; k < 5; k++)
                VoxelKit.Cube("Outil", t, new Vector3(1.4f + k * 0.55f, f + 1.9f, W / 2f - 0.37f), new Vector3(0.1f, 0.6f, 0.04f), VoxelKit.Hex(k % 2 == 0 ? "#C8342F" : "#30343C"), false);
            for (int k = 0; k < 4; k++)
                VoxelKit.Cube("Pneu", t, new Vector3(5.0f, f + 0.15f + k * 0.3f, W / 2f - 0.8f), new Vector3(0.8f, 0.28f, 0.8f), VoxelKit.Hex("#1B1D24"));
            VoxelKit.Cube("Bidon", t, new Vector3(5.9f, f + 0.45f, W / 2f - 0.7f), new Vector3(0.6f, 0.9f, 0.6f), VoxelKit.Hex("#C8342F"));
            // Second établi côté sud, avec un étau, et des servantes d'atelier (chariots à tiroirs rouges) à côté de chaque établi
            Wall(t, "Etabli", 3.2f, 6.0f, -W / 2f + 0.3f, -W / 2f + 1.1f, f, f + 0.95f, VoxelKit.Hex("#6B4630"));
            VoxelKit.Cube("Etau", t, new Vector3(5.5f, f + 1.08f, -W / 2f + 0.8f), new Vector3(0.3f, 0.2f, 0.25f), VoxelKit.Hex("#3B4A6B"), false, 0.6f);
            VoxelKit.Cube("Panneau", t, new Vector3(4.6f, f + 1.9f, -W / 2f + 0.33f), new Vector3(2.6f, 1.2f, 0.04f), VoxelKit.Hex("#C9B79A"), false);
            for (int k = 0; k < 5; k++)
                VoxelKit.Cube("Outil", t, new Vector3(3.6f + k * 0.5f, f + 1.9f, -W / 2f + 0.37f), new Vector3(0.1f, 0.6f, 0.04f), VoxelKit.Hex(k % 2 == 0 ? "#30343C" : "#FFD23F"), false);
            foreach (var at in new[] { new Vector3(4.5f, 0f, W / 2f - 1.6f), new Vector3(6.6f, 0f, -W / 2f + 0.75f), new Vector3(0.9f, 0f, W / 2f - 0.7f) })
            {
                VoxelKit.Cube("Servante", t, at + new Vector3(0f, f + 0.5f, 0f), new Vector3(0.75f, 0.85f, 0.5f), VoxelKit.Hex("#C8342F"), true, 0.5f);
                for (int k = 0; k < 4; k++)
                    VoxelKit.Cube("Tiroir", t, at + new Vector3(-0.38f, f + 0.25f + k * 0.18f, 0f), new Vector3(0.02f, 0.03f, 0.35f), VoxelKit.Hex("#C9CCD3"), false, 0.8f);
                foreach (float dx in new[] { -0.3f, 0.3f })
                    VoxelKit.Cube("Roulette", t, at + new Vector3(dx, f + 0.04f, 0f), new Vector3(0.08f, 0.08f, 0.08f), VoxelKit.Hex("#1B1D24"), false);
            }
            // Compresseur et taches d'huile sur le béton
            VoxelKit.Cube("Compresseur", t, new Vector3(7.3f, f + 0.4f, W / 2f - 0.7f), new Vector3(0.9f, 0.8f, 0.6f), VoxelKit.Hex("#2E6BE6"));
            for (int k = 0; k < 6; k++)
                VoxelKit.Cube("Tache", t, new Vector3(Random.Range(2f, D - 2f), f + 0.012f, Random.Range(-W / 2f + 1.5f, W / 2f - 1.5f)), new Vector3(Random.Range(0.4f, 1.1f), 0.01f, Random.Range(0.4f, 1.0f)), VoxelKit.Hex("#3E4148"), false, 0.7f);
            // Joints de dalle du béton
            for (float x = 2f; x < D - 0.5f; x += 3f)
                VoxelKit.Cube("Joint", t, new Vector3(x, f + 0.008f, 0f), new Vector3(0.04f, 0.01f, W - 0.7f), VoxelKit.Hex("#4A4E55"), false);
            // Petit bureau à l'entrée, côté sud : c'est là qu'on consulte ses voitures
            Wall(t, "Bureau", 1.2f, 2.8f, -W / 2f + 0.3f, -W / 2f + 1.1f, f, f + 0.85f, VoxelKit.Hex("#3B4A6B"));
            VoxelKit.Cube("Ecran", t, new Vector3(2.0f, f + 1.15f, -W / 2f + 0.6f), new Vector3(0.6f, 0.4f, 0.05f), VoxelKit.Glow(neon, 1.2f), false);
            VoxelKit.Cube("Affiche", t, new Vector3(2.0f, f + 2.3f, -W / 2f + 0.32f), new Vector3(1.4f, 1.0f, 0.02f), VoxelKit.Hex("#FF4FD8"), false);
            // Néons au plafond et lumière
            for (int k = 0; k < 3; k++)
                VoxelKit.Cube("Plafonnier", t, new Vector3(2.2f + k * 4f, top - 0.05f, 0f), new Vector3(0.3f, 0.06f, W - 3f), VoxelKit.Glow(VoxelKit.Hex("#E8F4FF"), 2.2f), false);
            RoomLight(t, new Vector3(D / 2f, top - 0.8f, 0f), 15f, new Color(0.9f, 0.95f, 1f), 2.4f);

            // ---------- Zones ----------
            var zone = t.gameObject.AddComponent<ShopZone>();
            zone.kind = ShopKind.Garage;
            zone.title = "Garage de Dylan";
            zone.prompt = "voir tes voitures";
            zone.door = t.TransformPoint(new Vector3(2.0f, f, -W / 2f + 2.0f));
            zone.carSpot = t.TransformPoint(new Vector3(D - 7.5f, f, 0f));   // l'allée : on s'y gare pour ranger la voiture
            zone.carYaw = 270f;
            var hall = t.gameObject.AddComponent<GarageHall>();
            hall.center = t.TransformPoint(new Vector3(D / 2f, f, 0f));
            hall.leaveRadius = Mathf.Max(D, W) / 2f + 3f;
            hall.bays = new Vector3[bayZ.Length];
            for (int k = 0; k < bayZ.Length; k++) hall.bays[k] = t.TransformPoint(new Vector3(bayX, f + 0.6f, bayZ[k]));
            hall.yaw = 270f;   // nez vers la porte
            Reserve(new Vector3(fx - 3.2f, 0, zc - door - 0.6f), new Vector3(fx, 0, zc + door + 0.6f), 0f);
        }

        /// <summary>
        /// La planque de Dylan : un petit studio de hacker. On y entre, on s'approche du lit et E (Y) permet
        /// de dormir et de sauvegarder.
        /// </summary>
        void BuildHideout(Transform parent, float fx, float zc, float y0)
        {
            // Plan (x vers l'intérieur, z du sud au nord) :
            //  entrée (x 0..2,6) → grand salon ouvert sur la cuisine (côté sud) → au fond, la chambre (nord) et la salle de bains (sud)
            const float D = HideoutD, W = HideoutW, H = 3.6f, door = 0.65f, doorH = 2.4f;
            Color wallC = VoxelKit.Hex("#2B2F3A"), trim = VoxelKit.Hex("#1A1D24");
            var t = Annex(parent, "Planque de Dylan", fx, zc, y0, D, W, H, door, doorH, wallC, trim, VoxelKit.Hex("#4A3426"), false, out float f, out float top);
            Color accent = VoxelKit.Hex("#4CFF7A"), plaster = VoxelKit.Hex("#E9E4D8"), wood = VoxelKit.Hex("#7A5236"), dark = VoxelKit.Hex("#30343C");

            // ---------- Devanture : porte blindée ouverte, digicode, lampe, enseigne discrète ----------
            var steel = VoxelKit.Cube("PorteBlindee", t, new Vector3(0.6f, f + doorH / 2f, -door - 0.5f), new Vector3(0.08f, doorH - 0.05f, 1.25f), VoxelKit.Hex("#5B636F"), false, 0.6f);
            steel.transform.localRotation = Quaternion.Euler(0f, 70f, 0f);
            VoxelKit.Cube("Digicode", t, new Vector3(-0.56f, f + 1.3f, door + 0.4f), new Vector3(0.04f, 0.25f, 0.18f), VoxelKit.Glow(accent, 1.5f), false);
            VoxelKit.Cube("Lampe", t, new Vector3(-0.65f, f + doorH + 0.25f, 0f), new Vector3(0.2f, 0.15f, 0.4f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 2f), false);
            VoxelKit.Cube("Enseigne", t, new Vector3(-0.6f, f + 3.1f, 0f), new Vector3(0.15f, 0.6f, 3.4f), VoxelKit.Hex("#14161C"), false);
            VoxelKit.Cube("Neon", t, new Vector3(-0.6f, f + 2.78f, 0f), new Vector3(0.17f, 0.05f, 3.4f), VoxelKit.Glow(accent, 3f), false);
            Label(t, new Vector3(-0.69f, f + 3.1f, 0f), "PLANQUE", accent, 0.06f);
            VoxelKit.Cube("Marquage", t, new Vector3(-0.95f, 0.02f, 0f), new Vector3(0.7f, 0.03f, door * 2f), VoxelKit.Glow(accent, 1.5f), false);
            foreach (float s in new[] { -3.2f, 3.2f })
                VoxelKit.Cube("Fenetre", t, new Vector3(-0.52f, f + 1.7f, s), new Vector3(0.05f, 1.2f, 1.6f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.6f), false);

            // ---------- Cloisons (avec des passages) ----------
            const float th = 0.15f;
            // Entrée : deux cloisons de chaque côté du couloir d'entrée
            Wall(t, "CloisonEntree", 0f, 2.6f, -1.4f - th, -1.4f, f, top, plaster);
            Wall(t, "CloisonEntree", 0f, 1.2f, 1.4f, 1.4f + th, f, top, plaster);   // côté nord : ouvert sur le coin bureau au bout
            // Chambre (fond nord) : x 7..12, z 1..5 ; porte en x 7,4..8,5
            Wall(t, "CloisonChambre", 7f, 7.4f, 1f, 1f + th, f, top, plaster);
            Wall(t, "CloisonChambre", 8.5f, D - 0.3f, 1f, 1f + th, f, top, plaster);
            Wall(t, "CloisonChambre", 7f, 7f + th, 1f, W / 2f - 0.3f, f, top, plaster);
            // Salle de bains (fond sud) : x 9..12, z -5..-1,6 ; porte en z -2,9..-1,9
            Wall(t, "CloisonSdb", 9f, D - 0.3f, -1.6f, -1.6f + th, f, top, plaster);
            Wall(t, "CloisonSdb", 9f, 9f + th, -W / 2f + 0.3f, -2.9f, f, top, plaster);
            Wall(t, "CloisonSdb", 9f, 9f + th, -1.9f, -1.6f, f, top, plaster);

            // ---------- Sols : parquet au salon, carrelage en cuisine et salle de bains, tapis ----------
            for (int k = 0; k < Mathf.FloorToInt((W - 0.6f) / 0.5f); k++)
                VoxelKit.Cube("Lame", t, new Vector3(D / 2f - 0.15f, f + 0.005f, -W / 2f + 0.3f + (k + 0.5f) * 0.5f), new Vector3(D - 0.4f, 0.01f, 0.48f),
                              VoxelKit.Hex(k % 2 == 0 ? "#7A5236" : "#6B4630"), false, 0.3f);
            for (int a = 0; a < 5; a++)
            for (int c = 0; c < 3; c++)
                VoxelKit.Cube("Carreau", t, new Vector3(3.5f + a + 0.5f, f + 0.012f, -W / 2f + 0.3f + c + 0.5f), new Vector3(0.98f, 0.01f, 0.98f),
                              VoxelKit.Hex((a + c) % 2 == 0 ? "#F2EEE4" : "#3B3436"), false, 0.4f);
            VoxelKit.Cube("Paillasson", t, new Vector3(0.7f, f + 0.02f, 0f), new Vector3(0.9f, 0.02f, 1.2f), VoxelKit.Hex("#8A6A45"), false);
            VoxelKit.Cube("Tapis", t, new Vector3(4.6f, f + 0.02f, 2.6f), new Vector3(2.6f, 0.02f, 2.2f), VoxelKit.Hex("#3B2A6B"), false);

            // ---------- Entrée : porte-manteau, meuble à chaussures, miroir ----------
            Wall(t, "MeubleChaussures", 0.4f, 1.8f, -1.4f + 0.02f, -1.0f, f, f + 0.8f, wood);
            VoxelKit.Cube("Baskets", t, new Vector3(0.9f, f + 0.86f, -1.2f), new Vector3(0.3f, 0.12f, 0.2f), Color.white, false);
            VoxelKit.Cube("PorteManteau", t, new Vector3(1.0f, f + 1.8f, 1.38f), new Vector3(0.8f, 0.08f, 0.06f), wood, false);
            VoxelKit.Cube("Veste", t, new Vector3(0.8f, f + 1.4f, 1.3f), new Vector3(0.35f, 0.7f, 0.1f), VoxelKit.Hex("#3F6FD8"), false);
            VoxelKit.Cube("Miroir", t, new Vector3(1.6f, f + 1.5f, -1.4f + 0.02f), new Vector3(0.6f, 1.0f, 0.02f), VoxelKit.Glass(VoxelKit.Hex("#E8F4FF"), 0.6f), false);

            // ---------- Cuisine ouverte (côté sud) : plan de travail, évier, plaques, frigo, placards, îlot et tabourets ----------
            Wall(t, "PlanDeTravail", 3.5f, 8.6f, -W / 2f + 0.3f, -W / 2f + 0.95f, f, f + 0.92f, VoxelKit.Hex("#F7F3EA"));
            VoxelKit.Cube("Dessus", t, new Vector3(6.05f, f + 0.94f, -W / 2f + 0.62f), new Vector3(5.1f, 0.05f, 0.7f), dark, true, 0.6f);
            VoxelKit.Cube("Evier", t, new Vector3(5.0f, f + 0.95f, -W / 2f + 0.62f), new Vector3(0.7f, 0.03f, 0.45f), VoxelKit.Hex("#C9CCD3"), false, 0.9f);
            VoxelKit.Cube("Robinet", t, new Vector3(5.0f, f + 1.12f, -W / 2f + 0.4f), new Vector3(0.05f, 0.3f, 0.05f), VoxelKit.Hex("#C9CCD3"), false, 0.9f);
            for (int k = 0; k < 4; k++)
                VoxelKit.Cube("Plaque", t, new Vector3(6.6f + (k % 2) * 0.3f, f + 0.97f, -W / 2f + 0.5f + (k / 2) * 0.28f), new Vector3(0.22f, 0.01f, 0.22f), VoxelKit.Glow(VoxelKit.Hex("#FF4F2E"), 0.6f), false);
            Wall(t, "Frigo", 8.6f, 8.9f + 0f, -W / 2f + 0.3f, -W / 2f + 1.0f, f, f + 2.0f, VoxelKit.Hex("#C9CCD3"));
            Wall(t, "Placards", 3.5f, 8.6f, -W / 2f + 0.3f, -W / 2f + 0.65f, f + 1.6f, f + 2.3f, VoxelKit.Hex("#F7F3EA"));
            Wall(t, "Ilot", 4.3f, 7.3f, -2.6f, -2.0f, f, f + 0.95f, wood);
            VoxelKit.Cube("DessusIlot", t, new Vector3(5.8f, f + 0.98f, -2.3f), new Vector3(3.2f, 0.06f, 0.8f), dark, true, 0.6f);
            for (int k = 0; k < 3; k++)
                VoxelKit.Cube("Tabouret", t, new Vector3(4.8f + k * 1.0f, f + 0.35f, -1.5f), new Vector3(0.35f, 0.7f, 0.35f), VoxelKit.Hex("#C8342F"));
            for (int k = 0; k < 3; k++)
                VoxelKit.Cube("Pizza", t, new Vector3(5.6f, f + 1.04f + k * 0.06f, -2.3f), new Vector3(0.45f, 0.05f, 0.45f), VoxelKit.Hex("#C8A06A"), false);

            // ---------- Salon (côté nord) : canapé face à la télé, table basse, coin bureau de hacker, plante ----------
            Wall(t, "Canape", 3.6f, 5.6f, 1.2f, 2.0f, f, f + 0.45f, VoxelKit.Hex("#4E5B3A"));
            Wall(t, "Dossier", 3.6f, 5.6f, 1.2f, 1.45f, f + 0.45f, f + 0.95f, VoxelKit.Hex("#4E5B3A"));
            VoxelKit.Cube("Coussin", t, new Vector3(4.0f, f + 0.6f, 1.7f), new Vector3(0.4f, 0.3f, 0.3f), VoxelKit.Hex("#FF4FD8"), false);
            Wall(t, "TableBasse", 4.1f, 5.1f, 2.5f, 3.1f, f, f + 0.4f, wood);
            VoxelKit.Cube("Manette", t, new Vector3(4.5f, f + 0.43f, 2.8f), new Vector3(0.2f, 0.05f, 0.12f), VoxelKit.Hex("#1B1D24"), false);
            Wall(t, "MeubleTele", 3.8f, 5.4f, W / 2f - 0.75f, W / 2f - 0.3f, f, f + 0.5f, dark);
            VoxelKit.Cube("Tele", t, new Vector3(4.6f, f + 1.4f, W / 2f - 0.35f), new Vector3(1.8f, 1.0f, 0.06f), VoxelKit.Glow(VoxelKit.Hex("#7FB8FF"), 1.1f), false);
            // Bureau de hacker contre la cloison de l'entrée, côté nord
            Wall(t, "Bureau", 1.4f, 3.0f, W / 2f - 0.95f, W / 2f - 0.3f, f + 0.72f, f + 0.8f, VoxelKit.Hex("#1B1D24"));
            for (int k = 0; k < 3; k++)
            {
                var scr = VoxelKit.Cube("Ecran", t, new Vector3(1.6f + k * 0.6f, f + 1.2f, W / 2f - 0.45f), new Vector3(0.55f, 0.4f, 0.05f), VoxelKit.Glow(accent, 1.4f), false);
                scr.transform.localRotation = Quaternion.Euler(0f, (k - 1) * 15f, 0f);
            }
            VoxelKit.Cube("Clavier", t, new Vector3(2.2f, f + 0.82f, W / 2f - 0.75f), new Vector3(0.6f, 0.03f, 0.2f), VoxelKit.Glow(VoxelKit.Hex("#FF4FD8"), 1.2f), false);
            VoxelKit.Cube("Chaise", t, new Vector3(2.2f, f + 0.5f, W / 2f - 1.5f), new Vector3(0.55f, 0.1f, 0.55f), VoxelKit.Hex("#C8342F"));
            VoxelKit.Cube("Pot", t, new Vector3(6.6f, f + 0.3f, W / 2f - 0.7f), new Vector3(0.5f, 0.6f, 0.5f), dark);
            VoxelKit.Cube("Plante", t, new Vector3(6.6f, f + 1.1f, W / 2f - 0.7f), new Vector3(0.7f, 1.0f, 0.7f), VoxelKit.Hex("#3FAE4E"), false);
            VoxelKit.Cube("Poster", t, new Vector3(6.98f, f + 2.0f, 3.0f), new Vector3(0.02f, 1.1f, 0.9f), VoxelKit.Hex("#FF4FD8"), false);

            // ---------- Chambre : grand lit, tables de nuit, armoire, lampe ----------
            float bx0 = D - 2.4f, bx1 = D - 0.3f, bz0 = 2.2f, bz1 = 3.9f;
            Wall(t, "Lit", bx0, bx1, bz0, bz1, f, f + 0.45f, dark);
            VoxelKit.Cube("Matelas", t, new Vector3((bx0 + bx1) / 2f, f + 0.55f, (bz0 + bz1) / 2f), new Vector3(2.0f, 0.2f, 1.6f), VoxelKit.Hex("#E9E4D8"), false);
            VoxelKit.Cube("Couette", t, new Vector3((bx0 + bx1) / 2f - 0.25f, f + 0.68f, (bz0 + bz1) / 2f), new Vector3(1.45f, 0.08f, 1.64f), VoxelKit.Hex("#22E8FF"), false);
            foreach (float zz in new[] { bz0 + 0.4f, bz1 - 0.4f })
                VoxelKit.Cube("Oreiller", t, new Vector3(bx1 - 0.3f, f + 0.72f, zz), new Vector3(0.4f, 0.15f, 0.6f), Color.white, false);
            Wall(t, "TableNuit", bx1 - 0.6f, bx1, bz1 + 0.1f, bz1 + 0.6f, f, f + 0.55f, wood);
            VoxelKit.Cube("Lampe", t, new Vector3(bx1 - 0.3f, f + 0.7f, bz1 + 0.35f), new Vector3(0.2f, 0.3f, 0.2f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 2f), false);
            Wall(t, "Armoire", 7.3f, 8.6f, W / 2f - 0.9f, W / 2f - 0.3f, f, f + 2.2f, wood);
            VoxelKit.Cube("Fenetre", t, new Vector3(D - 0.32f, f + 1.7f, 4.4f), new Vector3(0.02f, 1.0f, 0.8f), VoxelKit.Glow(VoxelKit.Hex("#9FD8F0"), 0.7f), false);

            // ---------- Salle de bains : douche, lavabo, WC ----------
            for (int a = 0; a < 2; a++)
            for (int c = 0; c < 3; c++)
                VoxelKit.Cube("Faience", t, new Vector3(9.9f + a * 0.9f, f + 0.015f, -W / 2f + 0.8f + c * 0.9f), new Vector3(0.88f, 0.01f, 0.88f), VoxelKit.Hex("#BFE3F0"), false, 0.6f);
            VoxelKit.Cube("Douche", t, new Vector3(D - 0.9f, f + 1.1f, -W / 2f + 1.0f), new Vector3(1.1f, 2.2f, 0.04f), VoxelKit.Glass(VoxelKit.Hex("#CFEFFF"), 0.3f), false);
            Wall(t, "Lavabo", 9.3f, 9.8f, -W / 2f + 0.3f, -W / 2f + 0.9f, f + 0.7f, f + 0.85f, Color.white);
            Wall(t, "WC", D - 0.9f, D - 0.3f, -2.6f, -2.1f, f, f + 0.45f, Color.white);

            // ---------- Lumières ----------
            for (int k = 0; k < 8; k++)
                VoxelKit.Cube("Guirlande", t, new Vector3(3.2f + k * 0.45f, top - 0.25f - (k % 2) * 0.1f, W / 2f - 0.4f), new Vector3(0.08f, 0.08f, 0.08f),
                              VoxelKit.Glow(VoxelKit.Hex(k % 3 == 0 ? "#FF4FD8" : k % 3 == 1 ? "#22E8FF" : "#FFD23F"), 3f), false);
            VoxelKit.Cube("Plafonnier", t, new Vector3(5f, top - 0.05f, 0f), new Vector3(0.6f, 0.06f, 0.6f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 2f), false);
            VoxelKit.Cube("Plafonnier", t, new Vector3(9.6f, top - 0.05f, 3f), new Vector3(0.5f, 0.06f, 0.5f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 2f), false);
            RoomLight(t, new Vector3(5f, top - 0.6f, 0f), 9f, new Color(1f, 0.85f, 0.7f), 1.8f);
            RoomLight(t, new Vector3(9.6f, top - 0.6f, 3f), 6f, new Color(1f, 0.85f, 0.7f), 1.2f);

            var zone = t.gameObject.AddComponent<ShopZone>();
            zone.kind = ShopKind.Planque;
            zone.title = "Planque de Dylan";
            zone.prompt = "dormir ou sauvegarder";
            zone.door = t.TransformPoint(new Vector3(bx0 - 0.7f, f, (bz0 + bz1) / 2f));   // au pied du lit, dans la chambre
            zone.carSpot = new Vector3(fx - 4.15f, 0f, zc);
            Reserve(new Vector3(fx - 1.6f, 0, zc - W / 2f - 0.3f), new Vector3(fx, 0, zc + W / 2f + 0.3f), 0f);
        }

        static void Wall(Transform t, string name, float x0, float x1, float z0, float z1, float ya, float yb, Color c) =>
            VoxelKit.Cube(name, t, new Vector3((x0 + x1) / 2f, (ya + yb) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, yb - ya, z1 - z0), c);

        /// <summary>
        /// L'armurerie « Pan! Pan! » : une vraie boutique où l'on entre par une porte ouverte.
        /// Dedans : carrelage, présentoirs, un mur d'armes derrière le comptoir et le vendeur.
        /// On lui parle (E / Y) devant le comptoir pour ouvrir le menu d'achat.
        /// Repère local : x vers l'intérieur (est), la façade est en x = 0, le sol de la rue en y = 0.
        /// </summary>
        void BuildGunShop(Transform parent, float fx, float zc, float y0)
        {
            const float D = GunShopD, W = GunShopW, H = 4.6f;
            const float door = 0.85f, doorH = 2.6f;
            Color brick = VoxelKit.Hex("#3A2A2C"), trim = VoxelKit.Hex("#1E1719");
            var t = Annex(parent, "Armurerie", fx, zc, y0, D, W, H, door, doorH, brick, trim, VoxelKit.Hex("#2B2B30"), false, out float f, out float top);
            var root = t;
            void Wall(string name, float x0, float x1, float z0, float z1, float ya, float yb, Color c) =>
                VoxelKit.Cube(name, t, new Vector3((x0 + x1) / 2f, (ya + yb) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, yb - ya, z1 - z0), c);

            // ---------- Devanture ----------
            // Encadrement de porte doré, et deux vitrines éclairées avec des silhouettes d'armes
            VoxelKit.Cube("Chambranle", t, new Vector3(-0.52f, f + doorH / 2f, -door - 0.06f), new Vector3(0.08f, doorH, 0.12f), VoxelKit.Hex("#D9B24A"), false, 0.8f);
            VoxelKit.Cube("Chambranle", t, new Vector3(-0.52f, f + doorH / 2f, door + 0.06f), new Vector3(0.08f, doorH, 0.12f), VoxelKit.Hex("#D9B24A"), false, 0.8f);
            VoxelKit.Cube("Chambranle", t, new Vector3(-0.52f, f + doorH + 0.06f, 0f), new Vector3(0.08f, 0.12f, door * 2f + 0.24f), VoxelKit.Hex("#D9B24A"), false, 0.8f);
            foreach (float s in new[] { -2.5f, 2.5f })
            {
                VoxelKit.Cube("Vitrine", t, new Vector3(-0.52f, f + 1.5f, s), new Vector3(0.05f, 1.7f, 2.2f),
                              VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.8f), false);
                VoxelKit.Cube("Silhouette", t, new Vector3(-0.56f, f + 1.65f, s), new Vector3(0.03f, 0.14f, 1.3f), VoxelKit.Hex("#1B1D24"), false);
                VoxelKit.Cube("Silhouette", t, new Vector3(-0.56f, f + 1.5f, s - 0.45f), new Vector3(0.03f, 0.32f, 0.14f), VoxelKit.Hex("#1B1D24"), false);
                VoxelKit.Cube("Silhouette", t, new Vector3(-0.56f, f + 1.15f, s + 0.2f), new Vector3(0.03f, 0.1f, 0.8f), VoxelKit.Hex("#1B1D24"), false);
            }
            // Auvent rayé rouge et blanc au-dessus de la porte et des vitrines
            int stripes = 12;
            float awn = W - 1f;
            for (int k = 0; k < stripes; k++)
            {
                var st = VoxelKit.Cube("Auvent", t, new Vector3(-1.05f, f + 3.05f, -awn / 2f + (k + 0.5f) * awn / stripes),
                                       new Vector3(1.2f, 0.1f, awn / stripes), VoxelKit.Hex(k % 2 == 0 ? "#E8324A" : "#F7F3EA"), false);
                st.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            }
            Color neon = VoxelKit.Hex("#FF4F5E");
            VoxelKit.Cube("Enseigne", t, new Vector3(-0.6f, f + 3.85f, 0f), new Vector3(0.15f, 0.8f, W - 1.4f), VoxelKit.Hex("#14161C"), false);
            VoxelKit.Cube("Neon", t, new Vector3(-0.6f, f + 3.42f, 0f), new Vector3(0.17f, 0.06f, W - 1.4f), VoxelKit.Glow(neon, 3f), false);
            Label(t, new Vector3(-0.69f, f + 3.85f, 0f), "ARMURERIE PAN! PAN!", neon, 0.085f);
            VoxelKit.Cube("Marquage", t, new Vector3(-0.95f, 0.02f, 0f), new Vector3(0.7f, 0.03f, door * 2f),
                          VoxelKit.Glow(VoxelKit.Hex("#FFE14F"), 1.5f), false);

            // ---------- Intérieur ----------
            // Carrelage en damier
            for (int a = 0; a < Mathf.FloorToInt(D - 0.3f); a++)
            for (int cc = 0; cc < Mathf.FloorToInt(W - 0.6f); cc++)
                VoxelKit.Cube("Carreau", t, new Vector3(a + 0.5f, f + 0.005f, -W / 2f + 0.3f + cc + 0.5f), new Vector3(0.98f, 0.01f, 0.98f),
                              VoxelKit.Hex((a + cc) % 2 == 0 ? "#D9D2C3" : "#3B3436"), false, 0.4f);
            // Lambris en bois sur le bas des murs, papier peint bordeaux au-dessus
            Color wood = VoxelKit.Hex("#6B4630"), paper = VoxelKit.Hex("#5A1E2A");
            foreach (float s in new[] { -1f, 1f })
            {
                float zi = s * (W / 2f - 0.31f);
                VoxelKit.Cube("Lambris", t, new Vector3(D / 2f, f + 0.6f, zi), new Vector3(D - 0.6f, 1.2f, 0.02f), wood, false);
                VoxelKit.Cube("Papier", t, new Vector3(D / 2f, f + 2.9f, zi), new Vector3(D - 0.6f, 3.4f, 0.02f), paper, false);
            }
            VoxelKit.Cube("Lambris", t, new Vector3(D - 0.31f, f + 0.6f, 0f), new Vector3(0.02f, 1.2f, W - 0.6f), wood, false);
            VoxelKit.Cube("Papier", t, new Vector3(D - 0.31f, f + 2.9f, 0f), new Vector3(0.02f, 3.4f, W - 0.6f), paper, false);
            VoxelKit.Cube("PapierFacade", t, new Vector3(0.01f, f + 2.9f, 0f), new Vector3(0.02f, 3.4f, W - 0.6f), paper, false);

            // Comptoir (laisse un passage côté nord pour le vendeur) avec une vitrine à pistolets sur le dessus
            float cx = D - 2.6f, cz0 = -W / 2f + 0.3f, cz1 = W / 2f - 1.4f;
            Wall("Comptoir", cx - 0.4f, cx + 0.4f, cz0, cz1, f, f + 1.0f, wood);
            VoxelKit.Cube("Plateau", t, new Vector3(cx, f + 1.04f, (cz0 + cz1) / 2f), new Vector3(0.95f, 0.08f, cz1 - cz0 + 0.1f), VoxelKit.Hex("#2A1C14"), true, 0.6f);
            var caseMat = VoxelKit.Glass(VoxelKit.Hex("#CFEFFF"), 0.25f);
            VoxelKit.Cube("Presentoir", t, new Vector3(cx, f + 1.28f, -0.8f), new Vector3(0.7f, 0.4f, 2.4f), caseMat, false);
            for (int k = 0; k < 3; k++)
            {
                float z = -1.6f + k * 0.8f;
                VoxelKit.Cube("Pistolet", t, new Vector3(cx, f + 1.12f, z), new Vector3(0.22f, 0.05f, 0.3f), VoxelKit.Hex("#1B1D24"), false, 0.7f);
                VoxelKit.Cube("Crosse", t, new Vector3(cx + 0.08f, f + 1.12f, z - 0.12f), new Vector3(0.1f, 0.05f, 0.14f), VoxelKit.Hex("#6B4630"), false);
            }
            VoxelKit.Cube("Caisse", t, new Vector3(cx, f + 1.22f, 1.3f), new Vector3(0.5f, 0.28f, 0.45f), VoxelKit.Hex("#30343C"));
            VoxelKit.Cube("EcranCaisse", t, new Vector3(cx - 0.1f, f + 1.48f, 1.3f), new Vector3(0.05f, 0.22f, 0.35f), VoxelKit.Glow(VoxelKit.Hex("#5BFF9E"), 1.2f), false);
            VoxelKit.Cube("Sonnette", t, new Vector3(cx - 0.25f, f + 1.11f, 0.5f), new Vector3(0.1f, 0.06f, 0.1f), VoxelKit.Hex("#D9B24A"), false, 0.9f);

            // Râtelier d'armes derrière le comptoir : panneau perforé, fusils de toutes les couleurs
            VoxelKit.Cube("Ratelier", t, new Vector3(D - 0.36f, f + 2.2f, -0.4f), new Vector3(0.06f, 2.2f, W - 2f), VoxelKit.Hex("#C9B79A"), false);
            string[] gunCol = { "#1B1D24", "#2F3B2A", "#1B1D24", "#5C3A2A", "#22E8FF", "#1B1D24", "#FF4FD8" };
            for (int row = 0; row < 3; row++)
            for (int k = 0; k < 3; k++)
            {
                float y = f + 1.45f + row * 0.7f, z = -2.7f + k * 2.0f + (row % 2) * 0.4f;
                Color gc = VoxelKit.Hex(gunCol[(row * 3 + k) % gunCol.Length]);
                VoxelKit.Cube("Fusil", t, new Vector3(D - 0.42f, y, z), new Vector3(0.06f, 0.1f, 1.4f), gc, false, 0.6f);
                VoxelKit.Cube("Crosse", t, new Vector3(D - 0.42f, y - 0.07f, z - 0.62f), new Vector3(0.06f, 0.22f, 0.3f), VoxelKit.Hex("#6B4630"), false);
                VoxelKit.Cube("Chargeur", t, new Vector3(D - 0.42f, y - 0.12f, z + 0.05f), new Vector3(0.06f, 0.2f, 0.1f), VoxelKit.Hex("#30343C"), false);
            }
            // Le gros lance-pétards, en vedette tout en haut
            VoxelKit.Cube("Tube", t, new Vector3(D - 0.45f, f + 3.6f, -0.4f), new Vector3(0.18f, 0.18f, 1.8f), VoxelKit.Hex("#4E5B3A"), false);
            VoxelKit.Cube("Ogive", t, new Vector3(D - 0.45f, f + 3.6f, 0.6f), new Vector3(0.2f, 0.2f, 0.25f), VoxelKit.Hex("#E8324A"), false);
            Label(t, new Vector3(D - 0.4f, f + 4.15f, -0.4f), "PAS DE QUESTIONS, PAS DE FACTURE", VoxelKit.Hex("#FFE14F"), 0.035f);

            // Étagères à munitions le long du mur sud, boîtes colorées
            string[] boxCol = { "#4E5B3A", "#C8342F", "#D9B24A", "#3B4A6B", "#8A5A3A" };
            for (int lvl = 0; lvl < 3; lvl++)
            {
                float y = f + 0.5f + lvl * 0.7f;
                Wall("Etagere", 0.6f, cx - 0.9f, -W / 2f + 0.3f, -W / 2f + 0.8f, y - 0.03f, y + 0.03f, VoxelKit.Hex("#4A4F57"));
                for (float x = 0.8f; x < cx - 1.1f; x += 0.45f)
                {
                    if (Random.value < 0.2f) continue;
                    float bh = Random.Range(0.18f, 0.32f);
                    VoxelKit.Cube("Munitions", t, new Vector3(x, y + 0.03f + bh / 2f, -W / 2f + 0.55f), new Vector3(0.36f, bh, 0.38f),
                                  VoxelKit.Hex(boxCol[Random.Range(0, boxCol.Length)]), false);
                }
            }
            // Côté nord : un présentoir de gilets, une cible de stand de tir et un panneau lumineux
            VoxelKit.Cube("Mannequin", t, new Vector3(2.2f, f + 0.9f, W / 2f - 0.9f), new Vector3(0.12f, 1.8f, 0.12f), VoxelKit.Hex("#30343C"));
            VoxelKit.Cube("Gilet", t, new Vector3(2.2f, f + 1.4f, W / 2f - 0.9f), new Vector3(0.45f, 0.6f, 0.3f), VoxelKit.Hex("#2F3B2A"), false);
            VoxelKit.Cube("Cible", t, new Vector3(4.2f, f + 1.9f, W / 2f - 0.33f), new Vector3(1.0f, 1.0f, 0.02f), VoxelKit.Hex("#F7F3EA"), false);
            VoxelKit.Cube("Cible", t, new Vector3(4.2f, f + 1.9f, W / 2f - 0.34f), new Vector3(0.6f, 0.6f, 0.02f), VoxelKit.Hex("#C8342F"), false);
            VoxelKit.Cube("Cible", t, new Vector3(4.2f, f + 1.9f, W / 2f - 0.35f), new Vector3(0.2f, 0.2f, 0.02f), VoxelKit.Hex("#F7F3EA"), false);
            VoxelKit.Cube("Banc", t, new Vector3(1.6f, f + 0.25f, W / 2f - 0.9f + 0.0f), new Vector3(0.4f, 0.5f, 0.5f), VoxelKit.Hex("#30343C"));

            // Éclairage : néons au plafond et une lampe qui éclaire toute la pièce
            for (int k = 0; k < 2; k++)
                VoxelKit.Cube("Plafonnier", t, new Vector3(2.2f + k * 3.6f, top - 0.05f, 0f), new Vector3(0.3f, 0.06f, W - 2.5f),
                              VoxelKit.Glow(VoxelKit.Hex("#FFF2D6"), 2.2f), false);
            var lampGo = new GameObject("Lumiere");
            lampGo.transform.SetParent(t, false);
            lampGo.transform.localPosition = new Vector3(D / 2f, top - 0.6f, 0f);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 11f;
            lamp.intensity = 2.2f;
            lamp.color = new Color(1f, 0.9f, 0.75f);
            lamp.shadows = LightShadows.None;

            // ---------- Le vendeur ----------
            var seller = NpcFactory.CreateRandom(root.TransformPoint(new Vector3(D - 1.5f, f, 0.2f)));
            seller.name = "Vendeur de l'armurerie";
            seller.transform.SetParent(t, true);
            seller.transform.rotation = Quaternion.LookRotation(Vector3.left);
            seller.Shopkeeper();

            // ---------- Zone d'interaction : devant le comptoir, face au vendeur ----------
            var zone = root.gameObject.AddComponent<ShopZone>();
            zone.kind = ShopKind.Armurerie;
            zone.title = "Armurerie Pan! Pan!";
            zone.prompt = "parler au vendeur";
            zone.door = root.TransformPoint(new Vector3(cx - 1.4f, f, 0.2f));
            zone.carSpot = new Vector3(fx - 4.15f, 0f, zc);
            Reserve(new Vector3(fx - 1.6f, 0, zc - W / 2f - 0.3f), new Vector3(fx, 0, zc + W / 2f + 0.3f), 0f);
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
            go.GetComponent<MeshRenderer>().sharedMaterial = VoxelKit.TextMat(labelFont);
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
