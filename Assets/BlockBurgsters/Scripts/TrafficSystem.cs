using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// La vie de la ville : feux tricolores aux carrefours, voitures PNJ qui circulent
    /// (on roule à droite) et piétons PNJ qui font le tour des pâtés et traversent aux passages piétons.
    /// Les routes forment une grille : un carrefour tous les « Pitch » mètres.
    /// </summary>
    public class TrafficSystem : MonoBehaviour
    {
        public static TrafficSystem I { get; private set; }

        public const float Lane = 2.3f;          // distance entre le milieu de la route et le milieu d'une voie
        public const float Green = 10f, Yellow = 2.5f;
        public static float Cycle => 2f * (Green + Yellow);
        const float WalkInset = 2f;              // les piétons marchent à 2 m du bord du trottoir

        public int n;
        public float block, road;
        /// <summary>Distance moyenne entre deux carrefours (les rues ne sont pas toutes à la même distance : voir CityGrid).</summary>
        public float Pitch => CityGrid.AvgPitch;
        public float Total => CityGrid.Total;

        List<Rect> reserved;

        void Awake() { I = this; }

        public void Setup(int blocksPerSide, float blockSize, float roadWidth, List<Rect> reservedAreas)
        {
            I = this;
            n = blocksPerSide; block = blockSize; road = roadWidth;
            reserved = reservedAreas;
        }

        // ---------------- Grille des routes ----------------

        public Vector3 Node(Vector2Int k) => CityGrid.Node(k);
        public bool InGrid(Vector2Int k) => k.x >= 0 && k.y >= 0 && k.x <= n && k.y <= n;
        public static Vector3 Dir3(Vector2Int d) => new Vector3(d.x, 0f, d.y);
        /// <summary>La droite quand on roule dans la direction d (on roule à droite).</summary>
        public static Vector2Int Right(Vector2Int d) => new Vector2Int(d.y, -d.x);

        /// <summary>Direction réelle (à plat, unitaire) de la rue qui part du carrefour k vers k + d (diagonale comprise).</summary>
        public Vector3 SegDir(Vector2Int k, Vector2Int d)
        {
            if (!InGrid(k) || !InGrid(k + d)) return Dir3(d).normalized;
            Vector3 v = Node(k + d) - Node(k); v.y = 0f;
            return v.normalized;
        }
        /// <summary>La droite d'une direction (on roule à droite).</summary>
        public static Vector3 RightOf(Vector3 f) => new Vector3(f.z, 0f, -f.x);
        public static readonly Vector2Int[] AllDirs =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(-1, -1),
        };

        /// <summary>Le point (x, z) est-il sur un trottoir (dans un pâté de maisons) ?</summary>
        public bool OnSidewalk(float x, float z)
        {
            return CityGrid.InBlock(x, z);
        }

        /// <summary>Hauteur où poser les pieds d'un piéton (trottoir ou chaussée).</summary>
        public float FootHeight(float x, float z) => CityTerrain.Height(x, z) + (OnSidewalk(x, z) ? 0.15f : 0f);

        // ---------------- Feux ----------------

        public enum Light { Green, Yellow, Red }

        /// <summary>Feu vu par les voitures qui roulent le long de l'axe x (true) ou z (false).</summary>
        public static Light LightFor(bool alongX)
        {
            float t = Time.time % Cycle;
            if (!alongX) t = (t + Green + Yellow) % Cycle;
            return t < Green ? Light.Green : t < Green + Yellow ? Light.Yellow : Light.Red;
        }

        /// <summary>Un piéton peut-il s'engager sur un passage qui le fait marcher le long de x (ou de z) ?</summary>
        public static bool PedestrianMayCross(bool walkAlongX)
        {
            // On traverse en même temps que les voitures qui vont dans le même sens que nous,
            // et seulement au début du vert (pour avoir le temps d'arriver de l'autre côté).
            float t = Time.time % Cycle;
            if (!walkAlongX) t = (t + Green + Yellow) % Cycle;
            return t < Green - 4f;
        }

        public void BuildLights(Transform parent)
        {
            var root = new GameObject("FeuxTricolores").transform;
            root.SetParent(parent, false);
            var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            for (int i = 0; i <= n; i++)
            for (int j = 0; j <= n; j++)
            {
                var k = new Vector2Int(i, j);
                foreach (var d in dirs)
                {
                    // Un feu par route qui arrive au carrefour, à droite avant le carrefour
                    if (!InGrid(k - d)) continue;
                    Vector3 c = Node(k), f = Dir3(d), r = Dir3(Right(d));
                    float o = road / 2f + 0.8f;
                    Vector3 pole = c - f * o + r * o;
                    // Pas de feu au milieu d'une sortie d'échelle ou d'escalier
                    if (!OnSidewalk(pole.x, pole.z)) continue;
                    if (CityGrid.AvenueDistance(pole) < CityGrid.AvenueHalf + 1f) continue;   // pas au milieu de l'avenue
                    TrafficLightPole.Create(root, CityTerrain.OnGround(pole, 0.15f), f, r, o - Lane, d.x != 0);
                }
            }
        }

        // ---------------- Voitures PNJ ----------------

        public void SpawnCars(int count)
        {
            var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            var used = new List<Vector3>();
            for (int tries = 0; used.Count < count && tries < count * 30; tries++)
            {
                var k = new Vector2Int(Random.Range(0, n + 1), Random.Range(0, n + 1));
                var d = dirs[Random.Range(0, 4)];
                if (!InGrid(k + d)) continue;
                // Au milieu du tronçon, sur la voie de droite
                float along = Random.Range(0.3f, 0.7f);
                Vector3 p = Vector3.Lerp(Node(k), Node(k + d), along) + Dir3(Right(d)) * Lane;
                bool tooClose = false;
                foreach (var u in used) if ((u - p).sqrMagnitude < 14f * 14f) { tooClose = true; break; }
                if (tooClose) continue;
                // Pas sur les voitures du joueur garées au départ
                if (p.x < road + 2f && p.z < road + 30f) continue;
                used.Add(p);

                float yaw = Quaternion.LookRotation(Dir3(d)).eulerAngles.y;
                Vector3 pos = CityTerrain.OnGround(p, 0.6f);
                CarController car;
                Pedestrian driver;
                float r = Random.value;
                if (r < 0.25f)
                {
                    car = CarFactory.CreateTaxi(pos, yaw);
                    driver = NpcFactory.CreateSmiley(pos);
                }
                else
                {
                    Color body = Color.HSVToRGB(Random.value, Random.Range(0.35f, 0.75f), Random.Range(0.75f, 1f));
                    car = r < 0.55f ? CarFactory.CreateSportsCar(pos, yaw, body) : CarFactory.CreateOldCar(pos, yaw, body);
                    driver = NpcFactory.CreateRandom(pos);
                }
                car.name += " (PNJ)";
                var ai = car.gameObject.AddComponent<TrafficDriver>();
                ai.Init(this, driver);
            }
        }

        // ---------------- Piétons ----------------

        /// <summary>Un trajet de piéton d'un coin de pâté à un autre.</summary>
        public class WalkEdge
        {
            public int to;
            public List<Vector3> points = new List<Vector3>();   // sans le point de départ, avec l'arrivée
            public bool crossing;                                 // passage piéton (attendre le feu)
            public bool alongX;
        }

        public readonly List<Vector3> walkNodes = new List<Vector3>();
        public readonly List<List<WalkEdge>> walkEdges = new List<List<WalkEdge>>();

        int Corner(int i, int j, int c) => ((i * n) + j) * 4 + c;

        public void BuildWalkGraph()
        {
            walkNodes.Clear(); walkEdges.Clear();
            // Coins : 0 = (min,min), 1 = (max,min), 2 = (max,max), 3 = (min,max), à 2 m du bord
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                Vector3 c0 = CityGrid.Corner(i, j);
                float x0 = c0.x + WalkInset, z0 = c0.z + WalkInset;
                float x1 = c0.x + CityGrid.BlockW(i) - WalkInset, z1 = c0.z + CityGrid.BlockD(j) - WalkInset;
                walkNodes.Add(new Vector3(x0, 0, z0)); walkNodes.Add(new Vector3(x1, 0, z0));
                walkNodes.Add(new Vector3(x1, 0, z1)); walkNodes.Add(new Vector3(x0, 0, z1));
                for (int c = 0; c < 4; c++) walkEdges.Add(new List<WalkEdge>());
            }
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                // Le tour du pâté, dans les deux sens
                Vector3 center = CityGrid.BlockCenter(i, j);
                for (int c = 0; c < 4; c++)
                {
                    int a = Corner(i, j, c), b = Corner(i, j, (c + 1) % 4);
                    AddSide(a, b, center);
                    AddSide(b, a, center);
                }
                // Passages piétons vers les pâtés voisins
                if (i > 0)
                {
                    AddCrossing(Corner(i, j, 0), Corner(i - 1, j, 1), true);
                    AddCrossing(Corner(i, j, 3), Corner(i - 1, j, 2), true);
                }
                if (j > 0)
                {
                    AddCrossing(Corner(i, j, 0), Corner(i, j - 1, 3), false);
                    AddCrossing(Corner(i, j, 1), Corner(i, j - 1, 2), false);
                }
            }
        }

        void AddCrossing(int a, int b, bool alongX)
        {
            walkEdges[a].Add(new WalkEdge { to = b, crossing = true, alongX = alongX, points = { walkNodes[b] } });
            walkEdges[b].Add(new WalkEdge { to = a, crossing = true, alongX = alongX, points = { walkNodes[a] } });
        }

        /// <summary>Un côté du pâté, avec des détours autour des escaliers de secours et des échelles.</summary>
        void AddSide(int a, int b, Vector3 center)
        {
            Vector3 s = walkNodes[a], e = walkNodes[b];
            Vector3 u = (e - s).normalized;
            float len = (e - s).magnitude;
            // Vers la route : on s'éloigne du centre du pâté
            Vector3 o = Vector3.Cross(Vector3.up, u);
            if (Vector3.Dot((s + e) / 2f - center, o) < 0f) o = -o;

            var cuts = new List<Vector2>();
            foreach (var r in reserved)
            {
                float a0 = float.MaxValue, a1 = float.MinValue, o0 = float.MaxValue, o1 = float.MinValue;
                foreach (var p in new[] { new Vector3(r.xMin, 0, r.yMin), new Vector3(r.xMax, 0, r.yMin),
                                          new Vector3(r.xMin, 0, r.yMax), new Vector3(r.xMax, 0, r.yMax) })
                {
                    float pa = Vector3.Dot(p - s, u), po = Vector3.Dot(p - s, o);
                    a0 = Mathf.Min(a0, pa); a1 = Mathf.Max(a1, pa); o0 = Mathf.Min(o0, po); o1 = Mathf.Max(o1, po);
                }
                if (o0 < 0.4f && o1 > -0.4f && a1 > 0f && a0 < len) cuts.Add(new Vector2(a0, a1));
            }
            cuts.Sort((x, y) => x.x.CompareTo(y.x));
            var edge = new WalkEdge { to = b };
            foreach (var c in cuts)
            {
                float in0 = Mathf.Clamp(c.x - 0.8f, 0f, len), in1 = Mathf.Clamp(c.x - 0.1f, 0f, len);
                float out0 = Mathf.Clamp(c.y + 0.1f, 0f, len), out1 = Mathf.Clamp(c.y + 0.8f, 0f, len);
                edge.points.Add(s + u * in0);
                edge.points.Add(s + u * in1 + o * 1.1f);
                edge.points.Add(s + u * out0 + o * 1.1f);
                edge.points.Add(s + u * out1);
            }
            edge.points.Add(e);
            walkEdges[a].Add(edge);
        }

        public int NearestWalkNode(Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int k = 0; k < walkNodes.Count; k++)
            {
                float d = (walkNodes[k] - new Vector3(p.x, 0, p.z)).sqrMagnitude;
                if (d < bd) { bd = d; best = k; }
            }
            return best;
        }

        public void SpawnPedestrians(int count) => SpawnPedestrians(count, Vector3.zero, 0f);

        /// <summary>Fait apparaître des passants, à plus de minDist mètres du point avoid (hors de la vue du joueur).</summary>
        public void SpawnPedestrians(int count, Vector3 avoid, float minDist)
        {
            if (walkNodes.Count == 0) BuildWalkGraph();
            for (int k = 0; k < count; k++)
            {
                int a = Random.Range(0, walkNodes.Count);
                for (int t = 0; t < 20 && minDist > 0f && (walkNodes[a] - new Vector3(avoid.x, 0, avoid.z)).sqrMagnitude < minDist * minDist; t++)
                    a = Random.Range(0, walkNodes.Count);
                var edges = walkEdges[a];
                var e = edges[Random.Range(0, edges.Count)];
                if (e.crossing) e = edges[0];
                Vector3 p = Vector3.Lerp(walkNodes[a], e.points[0], Random.value);
                p.y = FootHeight(p.x, p.z);
                var ped = NpcFactory.CreateRandom(p);
                ped.StartWalking(this, a, e);
            }
        }
    }

    /// <summary>
    /// Un poteau de feu tricolore avec une potence au-dessus de la voie.
    /// Les lampes s'allument selon le cycle de TrafficSystem.
    /// </summary>
    public class TrafficLightPole : MonoBehaviour
    {
        bool alongX;
        Renderer red, amber, green;
        Material redOn, amberOn, greenOn, off;
        TrafficSystem.Light shown = (TrafficSystem.Light)(-1);

        public static void Create(Transform parent, Vector3 foot, Vector3 forward, Vector3 right, float armLen, bool alongX)
        {
            var go = new GameObject("Feu");
            go.transform.SetParent(parent, false);
            go.transform.position = foot;
            // On regarde vers les voitures qui arrivent ; la potence part vers la route (à gauche du poteau)
            go.transform.rotation = Quaternion.LookRotation(-forward);
            var t = go.transform;
            Color metal = VoxelKit.Hex("#2F333B");
            VoxelKit.Cube("Socle", t, new Vector3(0, 0.1f, 0), new Vector3(0.35f, 0.2f, 0.35f), metal);
            VoxelKit.Cube("Poteau", t, new Vector3(0, 2.6f, 0), new Vector3(0.16f, 5.2f, 0.16f), metal);
            // En regardant vers -forward, la route (vers -right) est à notre droite locale (+x)
            VoxelKit.Cube("Potence", t, new Vector3(armLen / 2f, 5.1f, 0), new Vector3(armLen, 0.12f, 0.12f), metal, false);
            var head = new GameObject("Tete").transform;
            head.SetParent(t, false);
            head.localPosition = new Vector3(armLen, 4.45f, 0);
            VoxelKit.Cube("Boitier", head, Vector3.zero, new Vector3(0.42f, 1.2f, 0.3f), VoxelKit.Hex("#1B1D24"), false);
            VoxelKit.Cube("Visiere", head, new Vector3(0, 0.62f, 0.12f), new Vector3(0.44f, 0.04f, 0.2f), VoxelKit.Hex("#1B1D24"), false);
            // Petit feu répétiteur à hauteur d'yeux sur le poteau
            var small = new GameObject("Repetiteur").transform;
            small.SetParent(t, false);
            small.localPosition = new Vector3(0, 2.6f, 0.12f);
            VoxelKit.Cube("Boitier", small, Vector3.zero, new Vector3(0.28f, 0.8f, 0.2f), VoxelKit.Hex("#1B1D24"), false);

            var tl = go.AddComponent<TrafficLightPole>();
            tl.alongX = alongX;
            tl.off = VoxelKit.Solid(VoxelKit.Hex("#33363D"));
            tl.redOn = VoxelKit.Glow(VoxelKit.Hex("#FF3030"), 3f);
            tl.amberOn = VoxelKit.Glow(VoxelKit.Hex("#FFB020"), 3f);
            tl.greenOn = VoxelKit.Glow(VoxelKit.Hex("#30FF7A"), 3f);
            tl.red = VoxelKit.Cube("Rouge", head, new Vector3(0, 0.36f, 0.16f), new Vector3(0.26f, 0.26f, 0.04f), tl.off, false).GetComponent<Renderer>();
            tl.amber = VoxelKit.Cube("Orange", head, new Vector3(0, 0f, 0.16f), new Vector3(0.26f, 0.26f, 0.04f), tl.off, false).GetComponent<Renderer>();
            tl.green = VoxelKit.Cube("Vert", head, new Vector3(0, -0.36f, 0.16f), new Vector3(0.26f, 0.26f, 0.04f), tl.off, false).GetComponent<Renderer>();
            // Le répétiteur partage les mêmes lampes (copies plus petites)
            tl.smallRed = VoxelKit.Cube("Rouge", small, new Vector3(0, 0.24f, 0.11f), new Vector3(0.18f, 0.18f, 0.03f), tl.off, false).GetComponent<Renderer>();
            tl.smallAmber = VoxelKit.Cube("Orange", small, new Vector3(0, 0f, 0.11f), new Vector3(0.18f, 0.18f, 0.03f), tl.off, false).GetComponent<Renderer>();
            tl.smallGreen = VoxelKit.Cube("Vert", small, new Vector3(0, -0.24f, 0.11f), new Vector3(0.18f, 0.18f, 0.03f), tl.off, false).GetComponent<Renderer>();

            var br = go.AddComponent<Breakable>();
            br.mass = 120f;
        }

        Renderer smallRed, smallAmber, smallGreen;

        void Update()
        {
            var s = TrafficSystem.LightFor(alongX);
            if (s == shown) return;
            shown = s;
            red.sharedMaterial = smallRed.sharedMaterial = s == TrafficSystem.Light.Red ? redOn : off;
            amber.sharedMaterial = smallAmber.sharedMaterial = s == TrafficSystem.Light.Yellow ? amberOn : off;
            green.sharedMaterial = smallGreen.sharedMaterial = s == TrafficSystem.Light.Green ? greenOn : off;
        }
    }
}
