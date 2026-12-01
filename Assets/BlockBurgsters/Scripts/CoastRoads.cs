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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Roads.Clear(); Circles.Clear(); SouthRoadsX.Clear(); }

        static Material asphalt;

        /// <summary>Calcule les tracés (avant le métro aérien, qui évite les routes).</summary>
        public static void Plan()
        {
            Roads.Clear(); Circles.Clear(); SouthRoadsX.Clear();
            float total = CityGrid.Total;
            Vector2 c = new Vector2(total / 2f, total / 2f);
            float a = total / 2f + Island.Margin - 15f;

            // La Corniche : un carré aux coins très arrondis (super-ellipse), qui ondule un peu
            var ring = new List<Vector2>();
            int count = 220;
            for (int k = 0; k <= count; k++)
            {
                float t = k / (float)count * Mathf.PI * 2f;
                float cx = Mathf.Cos(t), sz = Mathf.Sin(t);
                Vector2 p = new Vector2(Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 2f / 6f), Mathf.Sign(sz) * Mathf.Pow(Mathf.Abs(sz), 2f / 6f)) * a;
                Vector2 dir = p.normalized;
                p += dir * (4f * Mathf.Sin(t * 5f + 1f) - 3f);
                ring.Add(c + p);
            }
            Roads.Add((ring.ToArray(), Half));

            int n = CityGrid.N;
            // Routes vers la ville : sud (rue du milieu), ouest et nord
            float sx = CityGrid.X[Mathf.Min(2, n)], wz = CityGrid.Z[Mathf.Min(3, n)], nx = CityGrid.X[Mathf.Min(3, n)];
            Vector2 south = OnRing(ring, p => p.y < c.y, p => Mathf.Abs(p.x - sx));
            Vector2 west = OnRing(ring, p => p.x < c.x, p => Mathf.Abs(p.y - wz));
            Vector2 north = OnRing(ring, p => p.y > c.y, p => Mathf.Abs(p.x - nx));
            Roads.Add((new[] { new Vector2(sx, 0f), new Vector2(sx, south.y) }, Half));
            Roads.Add((new[] { new Vector2(0f, wz), new Vector2(west.x, wz) }, Half));
            Roads.Add((new[] { new Vector2(nx, total), new Vector2(nx, north.y) }, Half));
            SouthRoadsX.Add(sx);
            Circles.Add((new Vector2(sx, south.y), 14f));   // le rond-point

            // Deux impasses de pavillons, avec une raquette de demi-tour au bout
            float iz = Mathf.Lerp(CityGrid.Z[Mathf.Min(3, n)], total, 0.6f);
            Vector2 w0 = OnRing(ring, p => p.x < c.x, p => Mathf.Abs(p.y - iz));
            Roads.Add((new[] { new Vector2(w0.x, iz), new Vector2(-26f, iz) }, 3.5f));
            Circles.Add((new Vector2(-26f, iz), 8f));
            float ix = Mathf.Lerp(0f, CityGrid.X[1], 0.5f);
            Vector2 n0 = OnRing(ring, p => p.y > c.y, p => Mathf.Abs(p.x - ix));
            Roads.Add((new[] { new Vector2(ix, n0.y), new Vector2(ix, total + 26f) }, 3.5f));
            Circles.Add((new Vector2(ix, total + 26f), 8f));
        }

        static Vector2 OnRing(List<Vector2> ring, System.Func<Vector2, bool> side, System.Func<Vector2, float> score)
        {
            Vector2 best = ring[0]; float b = float.MaxValue;
            foreach (var p in ring) if (side(p) && score(p) < b) { b = score(p); best = p; }
            return best;
        }

        public static void Build(Transform city)
        {
            if (Roads.Count == 0) Plan();
            var root = new GameObject("Corniche et impasses").transform;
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

            // Le rond-point : terre-plein en herbe et statue
            var rp = Circles[0];
            Statue(root, rp.c);
            // Les pavillons des impasses
            Houses(root, Roads[4].pts[0], Roads[4].pts[1], 11);
            Houses(root, Roads[5].pts[0], Roads[5].pts[1], 23);
            // Panneaux « Impasse »
            DeadEndSign(root, Roads[4].pts[0], Roads[4].pts[1]);
            DeadEndSign(root, Roads[5].pts[0], Roads[5].pts[1]);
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

        static void House(Transform parent, Vector2 at, float yaw, Color wall, Color roof, System.Random rnd)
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
