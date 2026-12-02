using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Le port de Blockburg, au nord de l'île, entre le Pont du Port et l'A1 : une grande esplanade en béton
    /// gagnée sur la mer, un quai droit avec ses bollards, trois portiques à conteneurs, des piles de
    /// conteneurs colorés et un cargo amarré, le « BLOCK EXPRESS ». Une route descend de la Corniche
    /// jusqu'à la rue des quais. La forme du terrain est dans Island (PortWeight).
    /// </summary>
    public static class Port
    {
        static float A(float u) => Mathf.Lerp(Island.PortA0, Island.PortA1, u);
        /// <summary>Le point du port à l'angle a, à s mètres à l'intérieur de la côte (négatif : sur le quai gagné sur la mer).</summary>
        static Vector2 P(float a, float s) => Island.CoastPoint(a, s);
        static Vector2 Tangent(float a) => (P(a + 0.002f, 0f) - P(a - 0.002f, 0f)).normalized;

        static Vector2[] access = new Vector2[0], quayRoad = new Vector2[0];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { access = new Vector2[0]; quayRoad = new Vector2[0]; }

        public static void Plan()
        {
            if (!Island.Planned) return;
            // La route d'accès : de la Corniche (48 m à l'intérieur) jusqu'aux quais
            float a = A(0.12f);
            var acc = new List<Vector2>();
            for (int k = 0; k <= 12; k++) acc.Add(P(a, Mathf.Lerp(52f, 4f, k / 12f)));
            access = acc.ToArray();
            CoastRoads.Roads.Add((access, 5f));
            // La rue des quais, le long de l'esplanade
            var q = new List<Vector2>();
            for (int k = 0; k <= 40; k++) q.Add(P(A(Mathf.Lerp(0.07f, 0.93f, k / 40f)), 4f));
            quayRoad = q.ToArray();
            CoastRoads.Roads.Add((quayRoad, 5f));
            Districts.Labels.Add(("Port de Blockburg", P(A(0.5f), -10f)));
        }

        public static void Build(Transform parent)
        {
            if (!Island.Planned || access.Length == 0) return;
            var root = new GameObject("Port de Blockburg").transform;
            root.SetParent(parent, false);
            var rnd = new System.Random(58);
            float level = Island.PortLevel;

            Esplanade(root);
            Quay(root, level);

            // Trois portiques à conteneurs au bord du quai, tournés vers la mer
            foreach (float u in new[] { 0.3f, 0.5f, 0.7f }) Crane(root, A(u), level);
            Ship(root, A(0.5f), rnd);
            Containers(root, level, rnd);

            // Le panneau à l'entrée du port
            Vector2 e = access[2], d = (access[3] - access[2]).normalized, side = new Vector2(d.y, -d.x);
            Vector2 sp = e + side * 7f;
            float gy = CityTerrain.Height(sp.x, sp.y);
            float yaw = Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg;
            var sign = new GameObject("Panneau du port").transform;
            sign.SetParent(root, false);
            sign.SetPositionAndRotation(new Vector3(sp.x, gy, sp.y), Quaternion.Euler(0f, yaw, 0f));
            foreach (float x in new[] { -3.2f, 3.2f })
                VoxelKit.Cube("Poteau", sign, new Vector3(x, 1.6f, 0f), new Vector3(0.3f, 3.2f, 0.3f), VoxelKit.Hex("#3A3F48"));
            VoxelKit.Cube("Plaque", sign, new Vector3(0f, 3.6f, 0f), new Vector3(7.4f, 1.6f, 0.25f), VoxelKit.Hex("#1F4E8C"));
            Airfield.Label(sign, sign.position + sign.rotation * new Vector3(0f, 3.6f, 0.15f), "PORT DE BLOCKBURG", Color.white, 0.05f, yaw + 180f);
            Airfield.Label(sign, sign.position + sign.rotation * new Vector3(0f, 3.6f, -0.15f), "PORT DE BLOCKBURG", Color.white, 0.05f, yaw);
        }

        /// <summary>L'esplanade en béton (avec un collider, pour rouler bien à plat).</summary>
        static void Esplanade(Transform root)
        {
            const int NA = 70, NS = 14;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= NA; i++)
                for (int j = 0; j <= NS; j++)
                {
                    Vector2 p = P(A(i / (float)NA), Mathf.Lerp(-Island.QuayOut + 0.2f, Island.PortInner, j / (float)NS));
                    v.Add(new Vector3(p.x, CityTerrain.Height(p.x, p.y) + 0.06f, p.y)); uv.Add(p * 0.25f);
                }
            for (int i = 0; i < NA; i++)
                for (int j = 0; j < NS; j++)
                {
                    int a = i * (NS + 1) + j, b = a + NS + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b);
                    t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
            var mesh = new Mesh { name = "Esplanade du port" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            // Les triangles doivent regarder vers le haut
            mesh.RecalculateNormals();
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0f)
            {
                for (int k = 0; k < t.Count; k += 3) { int x = t[k]; t[k] = t[k + 1]; t[k + 1] = x; }
                mesh.SetTriangles(t, 0); mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            var go = new GameObject("Esplanade du port");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = VoxelKit.Solid(VoxelKit.Hex("#A7ABB2"), 0.1f);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
        }

        /// <summary>Le mur du quai (jusqu'au fond), sa bordure jaune et ses bollards, plus les deux côtés.</summary>
        static void Quay(Transform root, float level)
        {
            Color wall = VoxelKit.Hex("#7E838C"), edge = VoxelKit.Hex("#FFD23F"), bollard = VoxelKit.Hex("#2A2D33");
            float bottom = Island.SeaLevel - 9.5f, h = level + 0.3f - bottom;
            const int N = 36;
            for (int i = 0; i < N; i++)
            {
                Vector2 a = P(A(i / (float)N), -Island.QuayOut), b = P(A((i + 1) / (float)N), -Island.QuayOut);
                Vector2 m = (a + b) / 2f, dir = (b - a);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                var w = VoxelKit.Cube("Quai", root, new Vector3(m.x, bottom + h / 2f, m.y), new Vector3(1.4f, h, dir.magnitude + 0.3f), wall);
                w.transform.rotation = Quaternion.Euler(0f, yaw, 0f); w.isStatic = true;
                var e = VoxelKit.Cube("Bordure", root, new Vector3(m.x, level + 0.4f, m.y), new Vector3(1.5f, 0.2f, dir.magnitude + 0.3f), edge, false);
                e.transform.rotation = w.transform.rotation; e.isStatic = true;
                if (i % 2 == 0)
                {
                    Vector2 bp = Vector2.Lerp(a, b, 0.5f) + Island.Dir(A(i / (float)N)) * -1.6f;
                    VoxelKit.Cube("Bollard", root, new Vector3(bp.x, level + 0.5f, bp.y), new Vector3(0.5f, 0.8f, 0.5f), bollard).isStatic = true;
                }
            }
            // Les deux côtés de l'esplanade (de la plage jusqu'au bout du quai)
            foreach (float a in new[] { Island.PortA0, Island.PortA1 })
            {
                Vector2 p0 = P(a, -Island.QuayOut), p1 = P(a, 2f), m = (p0 + p1) / 2f, dir = p1 - p0;
                var w = VoxelKit.Cube("Quai", root, new Vector3(m.x, bottom + h / 2f, m.y), new Vector3(1.4f, h, dir.magnitude), wall);
                w.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0f); w.isStatic = true;
            }
        }

        /// <summary>Un portique à conteneurs : quatre pieds sur des rails, une poutre qui avance au-dessus de la mer.</summary>
        static void Crane(Transform root, float a, float level)
        {
            Vector2 p = P(a, -Island.QuayOut + 9f), outward = Island.Dir(a);
            var t = new GameObject("Portique").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(new Vector3(p.x, level, p.y), Quaternion.LookRotation(new Vector3(outward.x, 0f, outward.y)));
            Color red = VoxelKit.Hex("#D9452F"), white = VoxelKit.Hex("#F2F2EE"), dark = VoxelKit.Hex("#33363D");
            const float H = 26f;
            foreach (float x in new[] { -5f, 5f })
                foreach (float z in new[] { -6f, 6f })
                    VoxelKit.Cube("Pied", t, new Vector3(x, H / 2f, z), new Vector3(1f, H, 1f), red);
            foreach (float x in new[] { -5f, 5f })
            {
                VoxelKit.Cube("Traverse", t, new Vector3(x, 12f, 0f), new Vector3(0.7f, 0.7f, 12f), red, false);
                VoxelKit.Cube("Rail", t, new Vector3(x, 0.1f, 0f), new Vector3(0.4f, 0.2f, 16f), dark, false);
            }
            // La poutre : elle passe au-dessus du quai et avance de 32 m au-dessus du cargo
            VoxelKit.Cube("Poutre", t, new Vector3(-2.2f, H + 0.8f, 10f), new Vector3(1.4f, 1.6f, 50f), white, false);
            VoxelKit.Cube("Poutre", t, new Vector3(2.2f, H + 0.8f, 10f), new Vector3(1.4f, 1.6f, 50f), white, false);
            VoxelKit.Cube("Cabine", t, new Vector3(0f, H - 1.2f, 18f), new Vector3(3f, 2.2f, 3f), white, false);
            VoxelKit.Cube("Vitre", t, new Vector3(0f, H - 1.2f, 19.53f), new Vector3(2.4f, 1.2f, 0.05f), VoxelKit.Glow(VoxelKit.Hex("#BFE6FF"), 0.5f), false);
            VoxelKit.Cube("Machinerie", t, new Vector3(0f, H + 2.6f, -6f), new Vector3(9f, 3.4f, 6f), red, false);
            VoxelKit.Cube("Cable", t, new Vector3(0f, H - 8f, 24f), new Vector3(0.15f, 16f, 0.15f), dark, false);
            VoxelKit.Cube("Palonnier", t, new Vector3(0f, H - 16.4f, 24f), new Vector3(2.6f, 0.6f, 6.2f), VoxelKit.Hex("#FFD23F"), false);
            VoxelKit.Cube("Feu", t, new Vector3(0f, H + 1.9f, 35f), new Vector3(0.6f, 0.6f, 0.6f), VoxelKit.Glow(VoxelKit.Hex("#FF3B30"), 3f), false);
            t.gameObject.isStatic = true;
        }

        static readonly string[] Boxes = { "#D9452F", "#2F6FD9", "#2FA35A", "#F2B134", "#8E44AD", "#E67E22", "#1ABC9C", "#C0392B", "#7F8C8D", "#F0F0F0" };

        /// <summary>Le cargo « BLOCK EXPRESS », amarré le long du quai, chargé de conteneurs.</summary>
        static void Ship(Transform root, float a, System.Random rnd)
        {
            Vector2 tan = Tangent(a);
            Vector2 c = P(a, -Island.QuayOut - 11f);
            float sea = Island.SeaLevel;
            var t = new GameObject("Cargo BLOCK EXPRESS").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(new Vector3(c.x, sea, c.y), Quaternion.LookRotation(new Vector3(tan.x, 0f, tan.y)));
            // Ici : z = la longueur du navire, x = sa largeur (x < 0 : côté quai)
            const float L = 96f, W = 18f;
            Color hull = VoxelKit.Hex("#1F3A5F"), red = VoxelKit.Hex("#B03A2E"), white = VoxelKit.Hex("#F4F4F0");
            VoxelKit.Cube("Coque", t, new Vector3(0f, 1.5f, 0f), new Vector3(W, 9f, L), hull);
            VoxelKit.Cube("Carene", t, new Vector3(0f, -4f, 0f), new Vector3(W - 0.2f, 2.2f, L - 0.2f), red, false);
            VoxelKit.Cube("Proue", t, new Vector3(0f, 2f, L / 2f + 3f), new Vector3(W * 0.6f, 8f, 6f), hull);
            VoxelKit.Cube("Proue", t, new Vector3(0f, 2.5f, L / 2f + 6.5f), new Vector3(W * 0.3f, 7f, 3f), hull);
            VoxelKit.Cube("Pont", t, new Vector3(0f, 6.05f, 0f), new Vector3(W - 0.6f, 0.1f, L - 0.6f), VoxelKit.Hex("#6B5B4E"), false);
            // Le château à l'arrière, avec sa passerelle et sa cheminée
            VoxelKit.Cube("Chateau", t, new Vector3(0f, 12f, -L / 2f + 7f), new Vector3(W - 2f, 12f, 10f), white);
            VoxelKit.Cube("Passerelle", t, new Vector3(0f, 18.8f, -L / 2f + 7f), new Vector3(W + 2f, 1.6f, 6f), white);
            VoxelKit.Cube("Vitres", t, new Vector3(0f, 18.8f, -L / 2f + 10.03f), new Vector3(W + 1f, 0.8f, 0.05f), VoxelKit.Glow(VoxelKit.Hex("#9FD6FF"), 0.6f), false);
            VoxelKit.Cube("Cheminee", t, new Vector3(0f, 22f, -L / 2f + 4f), new Vector3(3f, 5f, 3f), red);
            // Les conteneurs sur le pont
            for (float z = -L / 2f + 16f; z < L / 2f - 6f; z += 6.6f)
            {
                int stacks = 2 + rnd.Next(3);
                for (int x = -2; x <= 2; x++)
                    for (int h = 0; h < stacks; h++)
                        VoxelKit.Cube("Conteneur", t, new Vector3(x * 2.6f, 7.4f + h * 2.6f, z), new Vector3(2.44f, 2.55f, 6.1f),
                                      VoxelKit.Hex(Boxes[rnd.Next(Boxes.Length)]), h == 0);
            }
            // Le nom, des deux côtés de la coque
            float yawSide = Quaternion.LookRotation(new Vector3(tan.x, 0f, tan.y)).eulerAngles.y;
            Airfield.Label(t, t.position + t.rotation * new Vector3(-W / 2f - 0.1f, 3.5f, 18f), "BLOCK EXPRESS", Color.white, 0.25f, yawSide + 90f);
            Airfield.Label(t, t.position + t.rotation * new Vector3(W / 2f + 0.1f, 3.5f, 18f), "BLOCK EXPRESS", Color.white, 0.25f, yawSide - 90f);
            t.gameObject.isStatic = true;
        }

        /// <summary>Des piles de conteneurs sur l'esplanade, en rangées, avec des allées pour circuler.</summary>
        static void Containers(Transform root, float level, System.Random rnd)
        {
            for (float s = -Island.QuayOut + 18f; s < -2f; s += 7.5f)
            {
                float r = Island.RadiusAt(A(0.5f)) - s, step = 7f / r;
                for (float a = Island.PortA0 + 12f / r; a < Island.PortA1 - 12f / r; a += step)
                {
                    if (rnd.NextDouble() < 0.18) continue;            // des trous, pour passer
                    Vector2 p = P(a, s), tan = Tangent(a);
                    if (Highways.Near(p, 8f)) continue;
                    if (CoastRoads.DistToPolyline(p, access) < 8f || CoastRoads.DistToPolyline(p, quayRoad) < 8f) continue;
                    int n = 1 + rnd.Next(4);
                    float yaw = Mathf.Atan2(tan.x, tan.y) * Mathf.Rad2Deg;   // le long des rangées
                    for (int h = 0; h < n; h++)
                    {
                        var box = VoxelKit.Cube("Conteneur", root, new Vector3(p.x, level + 1.33f + h * 2.6f, p.y), new Vector3(2.44f, 2.55f, 6.1f),
                                                VoxelKit.Hex(Boxes[rnd.Next(Boxes.Length)]));
                        box.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                        box.isStatic = true;
                    }
                }
            }
        }
    }
}
