using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>Le bus « Cubobus » de Blockburg : long, carré, bande de couleur de sa ligne (modèle original).</summary>
    public static partial class CarFactory
    {
        public static CarController CreateBus(Vector3 position, float yaw, Color? paint = null)
        {
            const float r = 0.5f, wx = 1.0f, wz = 2.7f, len = 8f, wid = 2.4f;
            var car = CreateBase("Cubobus (bus)", position, yaw, new Vector3(wid, 1.9f, len));
            Transform t = car.transform;
            Color body = VoxelKit.Hex("#F2F0EA"), stripe = paint ?? VoxelKit.Hex("#1FB5A8");
            Color glass = VoxelKit.Hex("#4E6E86"), dark = VoxelKit.Hex("#1B1D24"), grey = VoxelKit.Hex("#9AA0AA");
            float hl = len / 2f;

            // Caisse basse pleine, passages de roues
            LowerBody(t, 0.45f, 1.35f, hl, wz, r + 0.1f, wid, body, 0f, 0f);
            // Grandes vitres tout le long, montants, toit et climatisation
            GlassBox(t, "Vitres", 1.35f, 2.35f, -hl + 0.12f, hl - 0.05f, wid - 0.08f, glass);
            for (float z = -hl + 0.15f; z <= hl - 0.1f; z += 1.3f)
                foreach (float x in new[] { -wid / 2f + 0.03f, wid / 2f - 0.03f })
                    VoxelKit.Cube("Montant", t, new Vector3(x, 1.85f, z), new Vector3(0.08f, 1.0f, 0.1f), body, false);
            Box(t, "Toit", 2.35f, 2.55f, -hl, hl, wid, body);
            Box(t, "Clim", 2.55f, 2.75f, -1.2f, 1.0f, 1.4f, grey);
            // Bande de la ligne sur les flancs et le nez
            foreach (float x in new[] { -wid / 2f - 0.01f, wid / 2f + 0.01f })
                VoxelKit.Cube("Bande", t, new Vector3(x, 1.08f, 0f), new Vector3(0.02f, 0.22f, len - 0.2f), stripe, false);
            VoxelKit.Cube("Bande", t, new Vector3(0f, 1.08f, hl + 0.01f), new Vector3(wid - 0.2f, 0.22f, 0.02f), stripe, false);
            VoxelKit.Cube("Bande", t, new Vector3(0f, 2.45f, 0f), new Vector3(wid + 0.02f, 0.1f, len + 0.02f), stripe, false);
            // Girouette (panneau de destination lumineux) devant et derrière
            VoxelKit.Cube("Girouette", t, new Vector3(0f, 2.22f, hl + 0.02f), new Vector3(1.6f, 0.22f, 0.04f), VoxelKit.Glow(VoxelKit.Hex("#FFB43A"), 2.2f), false);
            VoxelKit.Cube("Girouette", t, new Vector3(0f, 2.22f, -hl - 0.02f), new Vector3(0.8f, 0.22f, 0.04f), VoxelKit.Glow(VoxelKit.Hex("#FFB43A"), 2.2f), false);
            // Portes vitrées côté trottoir (droite)
            foreach (float z in new[] { hl - 1.2f, -0.6f })
                VoxelKit.Cube("PorteBus", t, new Vector3(wid / 2f + 0.02f, 1.2f, z), new Vector3(0.03f, 1.5f, 1.0f), VoxelKit.Glass(VoxelKit.Hex("#2E3E4E"), 0.5f), false);
            // Pare-chocs, phares et feux
            VoxelKit.Cube("ParChocs", t, new Vector3(0f, 0.55f, hl + 0.06f), new Vector3(wid, 0.2f, 0.12f), dark, false);
            VoxelKit.Cube("ParChocs", t, new Vector3(0f, 0.55f, -hl - 0.06f), new Vector3(wid, 0.2f, 0.12f), dark, false);
            var head = VoxelKit.Glow(VoxelKit.Hex("#FFF6D0"), 2f);
            var tail = VoxelKit.Glow(VoxelKit.Hex("#FF2A3A"), 2f);
            foreach (float x in new[] { -0.85f, 0.85f })
            {
                VoxelKit.Cube("Phare", t, new Vector3(x, 0.8f, hl + 0.02f), new Vector3(0.36f, 0.18f, 0.04f), head, false);
                VoxelKit.Cube("Feu", t, new Vector3(x, 0.9f, -hl - 0.02f), new Vector3(0.24f, 0.3f, 0.04f), tail, false);
            }
            // Poste de conduite : volant (on voit le chauffeur à travers le pare-brise)
            var wheel = new GameObject("Volant").transform;
            wheel.SetParent(t, false);
            wheel.localPosition = new Vector3(-0.6f, 1.55f, hl - 0.45f);
            wheel.localRotation = Quaternion.Euler(-70f, 0f, 0f);
            VoxelKit.Cube("Jante", wheel, Vector3.zero, new Vector3(0.42f, 0.04f, 0.42f), dark, false);
            Door(t, -wid / 2f, 0.5f, 1.35f, hl - 1.6f, hl - 0.5f, body, grey);

            var c = Wheels(car, t, wx, wz, r, dark, grey);
            c.door = t.Find("Portiere");
            c.seatHip = new Vector3(-0.6f, 1.0f, hl - 1.05f);
            c.seatRecline = 5f;
            c.doorStand = new Vector3(-wid / 2f - 0.8f, 0f, hl - 1.0f);
            Springs(c, 5000f);
            var snd = car.AddComponent<CarAudio>();
            snd.idleClip = "moteur_vieux_ralenti"; snd.idleClipRpm = 780f;
            snd.driveClip = "moteur_vieux_regime"; snd.driveClipRpm = 1560f;
            snd.idleRpm = 650f; snd.maxRpm = 2400f; snd.gears = 5;
            snd.hornPitch = 0.6f; snd.engineHz = 32f; snd.engineRoughness = 0.5f;
            snd.hornLowHz = 220f; snd.hornHighHz = 280f;
            c.maxSpeed = 16f;        // ~58 km/h
            c.acceleration = 4.5f;
            c.steerAngle = 55f;
            c.grip = 7f;
            c.cameraDistance = 11f; c.cameraHeight = 2.6f;
            c.modelId = "bus"; c.paint = stripe;
            return c;
        }
    }

    /// <summary>
    /// Les transports en commun de Blockburg :
    /// - 2 lignes de bus « Cubobus » (ligne 1 Centre, ligne 2 Périphérique), 2 bus chacune, qui suivent leur boucle
    ///   et marquent l'arrêt aux abribus ;
    /// - le métro « BlocMétro » : 5 stations (bouches de métro avec le grand M néon) et un métro aérien
    ///   au sud de la ville, jusqu'à l'aérodrome, où une rame fait l'aller-retour.
    /// À un abribus ou une bouche de métro : Y / E pour voyager vers un autre arrêt (on paie son ticket, fondu au noir).
    /// </summary>
    public class Transit : MonoBehaviour
    {
        public static Transit I { get; private set; }
        public const int BusPrice = 5, MetroPrice = 8;

        public class Line
        {
            public string name;
            public Color color;
            public int a, b;          // la boucle passe par les carrefours a..b (en x et en z)
            public bool clockwise;
            public readonly List<Vector3> stops = new List<Vector3>();   // point d'arrêt sur la voie
        }

        public readonly List<Line> lines = new List<Line>();
        TrafficSystem ts;
        Transform root;

        // Voyage (fondu au noir)
        float fade; int phase; ShopZone travelTo; float travelHours; string travelMsg; float msgTime = -99f;
        GUIStyle big;

        void Awake() { I = this; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { I = null; }

        public void Build(Transform city, TrafficSystem system)
        {
            ts = system;
            root = new GameObject("Transports en commun").transform;
            root.SetParent(city, false);
            int n = ts.n;
            lines.Add(new Line { name = "Ligne 1 · Centre", color = VoxelKit.Hex("#1FB5A8"), a = 1, b = n - 1, clockwise = false });
            lines.Add(new Line { name = "Ligne 2 · Périphérique", color = VoxelKit.Hex("#FF8A1F"), a = 0, b = n, clockwise = true });
            string[] names1 = { "Centre Sud", "Centre Est", "Centre Nord", "Centre Ouest" };
            string[] names2 = { "Porte Sud", "Porte Est", "Porte Nord", "Porte Ouest" };
            for (int li = 0; li < lines.Count; li++)
            {
                var line = lines[li];
                var names = li == 0 ? names1 : names2;
                // Un arrêt au milieu de chaque côté de la boucle (sud, est, nord, ouest)
                int mid = (line.a + line.b) / 2;
                var sides = new (Vector2Int from, Vector2Int to)[]
                {
                    (new Vector2Int(mid, line.a), new Vector2Int(mid + 1, line.a)),   // sud
                    (new Vector2Int(line.b, mid), new Vector2Int(line.b, mid + 1)),   // est
                    (new Vector2Int(mid + 1, line.b), new Vector2Int(mid, line.b)),   // nord
                    (new Vector2Int(line.a, mid + 1), new Vector2Int(line.a, mid)),   // ouest
                };
                for (int s = 0; s < 4; s++)
                {
                    var (from, to) = sides[s];
                    if (line.clockwise) (from, to) = (to, from);
                    BuildStop(line, from, to, names[s] + $" ({line.name.Split('·')[0].Trim().ToLower()})");
                }
                // Deux bus par ligne, à l'opposé l'un de l'autre
                SpawnBus(line, sides[0]);
                SpawnBus(line, sides[2]);
            }
            BuildMetro(city);
        }

        // ---------------- Bus ----------------

        /// <summary>Direction à prendre au carrefour k pour rester sur la boucle de la ligne.</summary>
        public static Vector2Int? RouteFor(Line line, Vector2Int k)
        {
            int a = line.a, b = line.b, x = k.x, y = k.y;
            bool on = (x == a || x == b || y == a || y == b) && x >= a && x <= b && y >= a && y <= b;
            if (!on)
            {
                // Hors de la boucle : on la rejoint
                if (x < a) return new Vector2Int(1, 0);
                if (x > b) return new Vector2Int(-1, 0);
                if (y < a) return new Vector2Int(0, 1);
                if (y > b) return new Vector2Int(0, -1);
                return new Vector2Int(0, -1);
            }
            if (!line.clockwise)
            {
                if (y == a && x < b) return new Vector2Int(1, 0);
                if (x == b && y < b) return new Vector2Int(0, 1);
                if (y == b && x > a) return new Vector2Int(-1, 0);
                return new Vector2Int(0, -1);
            }
            if (y == a && x > a) return new Vector2Int(-1, 0);
            if (x == a && y < b) return new Vector2Int(0, 1);
            if (y == b && x < b) return new Vector2Int(1, 0);
            return new Vector2Int(0, -1);
        }

        void BuildStop(Line line, Vector2Int from, Vector2Int to, string name)
        {
            Vector2Int d = to - from;
            Vector3 f = TrafficSystem.Dir3(d), r = TrafficSystem.Dir3(TrafficSystem.Right(d));
            Vector3 a = ts.Node(from);
            float seg = (ts.Node(to) - a).magnitude;
            // Un peu après le carrefour (loin des portes des boutiques, qui sont au milieu des façades),
            // et jamais sur l'avenue en diagonale
            float frac = 0.34f;
            foreach (float fr in new[] { 0.34f, 0.62f, 0.5f, 0.75f })
            {
                Vector3 test = a + f * (seg * fr) + r * (ts.road / 2f + 1.7f);
                if (CityGrid.AvenueDistance(test) > CityGrid.AvenueHalf + 4f) { frac = fr; break; }
            }
            Vector3 lanePt = a + f * (seg * frac) + r * TrafficSystem.Lane;
            line.stops.Add(lanePt);
            Vector3 shelter = a + f * (seg * frac) + r * (ts.road / 2f + 1.7f);
            float y = CityTerrain.Height(shelter.x, shelter.z) + 0.15f;
            shelter.y = y;

            var go = new GameObject("Abribus " + name);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(shelter, Quaternion.LookRotation(-r));   // face à la rue
            var t = go.transform;
            Color metal = VoxelKit.Hex("#3C4250");
            var glassMat = VoxelKit.Glass(VoxelKit.Hex("#A8D8F0"), 0.35f);
            // Poteaux, vitre du fond, toit, banc
            foreach (float x in new[] { -1.4f, 1.4f })
            {
                VoxelKit.Cube("Poteau", t, new Vector3(x, 1.2f, -0.55f), new Vector3(0.08f, 2.4f, 0.08f), metal, false);
                VoxelKit.Cube("Poteau", t, new Vector3(x, 1.2f, 0.45f), new Vector3(0.08f, 2.4f, 0.08f), metal, false);
            }
            var back = VoxelKit.Cube("Vitre", t, new Vector3(0f, 1.25f, -0.55f), new Vector3(2.8f, 1.9f, 0.04f), glassMat, false);
            back.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            VoxelKit.Cube("Toit", t, new Vector3(0f, 2.45f, -0.05f), new Vector3(3.1f, 0.1f, 1.3f), metal, false);
            VoxelKit.Cube("ToitCouleur", t, new Vector3(0f, 2.52f, -0.05f), new Vector3(3.1f, 0.05f, 1.3f), line.color, false);
            VoxelKit.Cube("Banc", t, new Vector3(0f, 0.45f, -0.3f), new Vector3(2.2f, 0.08f, 0.4f), VoxelKit.Hex("#B5835A"), false);
            VoxelKit.Cube("PiedBanc", t, new Vector3(-0.9f, 0.22f, -0.3f), new Vector3(0.08f, 0.44f, 0.35f), metal, false);
            VoxelKit.Cube("PiedBanc", t, new Vector3(0.9f, 0.22f, -0.3f), new Vector3(0.08f, 0.44f, 0.35f), metal, false);
            // Plan lumineux de la ligne (affiche) et panneau « BUS » sur son mât
            VoxelKit.Cube("Plan", t, new Vector3(1.0f, 1.3f, -0.52f), new Vector3(0.7f, 1.0f, 0.03f), VoxelKit.Glow(VoxelKit.Hex("#F4F7FF"), 1.2f), false);
            VoxelKit.Cube("PlanLigne", t, new Vector3(1.0f, 1.5f, -0.5f), new Vector3(0.5f, 0.06f, 0.02f), line.color, false);
            VoxelKit.Cube("Mat", t, new Vector3(-1.8f, 1.5f, 0.4f), new Vector3(0.08f, 3f, 0.08f), metal, false);
            VoxelKit.Cube("PanneauBus", t, new Vector3(-1.8f, 2.9f, 0.4f), new Vector3(0.6f, 0.45f, 0.06f), VoxelKit.Glow(line.color, 1.6f), false);
            VoxelKit.Cube("PanneauBus", t, new Vector3(-1.8f, 2.9f, 0.44f), new Vector3(0.36f, 0.12f, 0.02f), Color.white, false);
            foreach (var rd in go.GetComponentsInChildren<Renderer>()) rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var zone = go.AddComponent<ShopZone>();
            zone.kind = ShopKind.ArretBus;
            zone.title = "Arrêt " + name;
            zone.door = shelter - r * 0.9f;
            zone.carSpot = lanePt;
        }

        void SpawnBus(Line line, (Vector2Int from, Vector2Int to) side)
        {
            var (from, to) = side;
            if (line.clockwise) (from, to) = (to, from);
            Vector2Int d = to - from;
            Vector3 f = TrafficSystem.Dir3(d), r = TrafficSystem.Dir3(TrafficSystem.Right(d));
            Vector3 p = ts.Node(from) + f * ((ts.Node(to) - ts.Node(from)).magnitude * 0.62f) + r * TrafficSystem.Lane;
            float yaw = Quaternion.LookRotation(f).eulerAngles.y;
            var bus = CarFactory.CreateBus(CityTerrain.OnGround(p, 0.8f), yaw, line.color);
            bus.name = "Cubobus " + line.name + " (PNJ)";
            var driver = NpcFactory.CreateRandom(p);
            var ai = bus.gameObject.AddComponent<TrafficDriver>();
            ai.noseOffset = 3.9f;
            ai.stopExtra = 2.8f;
            ai.route = (k, dir) => RouteFor(line, k);
            ai.cruiseSpeed = 9.5f;
            ai.Init(ts, driver);
            var bd = bus.gameObject.AddComponent<BusDriver>();
            bd.line = line;
        }

        // ---------------- Métro ----------------

        void BuildMetro(Transform city)
        {
            float total = ts.Total;
            Vector3 South(int bx, int bz, float dx) => CityGrid.Corner(bx, bz) + new Vector3(CityGrid.BlockW(bx) / 2f + dx, 0f, 1.5f);
            var stations = new List<(string name, Vector3 pos, Vector3 facing)>
            {
                ("Gare Centrale (parc)", South(2, 2, 7f), Vector3.back),
                ("Bloc-Sud-Ouest", South(0, 0, 7f), Vector3.back),
                ("Bloc-Nord-Est", South(ts.n - 1, ts.n - 1, 7f), Vector3.back),
                ("Bloc-Nord-Ouest", South(0, ts.n - 1, 7f), Vector3.back),
            };
            foreach (var s in stations) BuildEntrance(s.name, s.pos, s.facing);

            // Métro aérien au sud de la ville, jusqu'à l'aérodrome
            float z = -16f, x0 = -24f, x1 = total + 14f;
            float top = 0f;
            for (float x = x0; x <= x1; x += 4f) top = Mathf.Max(top, CityTerrain.Height(x, z));
            float deckY = top + 9f;
            var via = new GameObject("Métro aérien").transform;
            via.SetParent(root, false);
            Color concrete = VoxelKit.Hex("#B9B4AC"), rail = VoxelKit.Hex("#6E747E");
            VoxelKit.Cube("Tablier", via, new Vector3((x0 + x1) / 2f, deckY - 0.4f, z), new Vector3(x1 - x0 + 8f, 0.8f, 4.6f), concrete, true);
            foreach (float side in new[] { -0.75f, 0.75f })
                VoxelKit.Cube("Rail", via, new Vector3((x0 + x1) / 2f, deckY + 0.05f, z + side), new Vector3(x1 - x0 + 8f, 0.1f, 0.12f), rail, false);
            foreach (float side in new[] { -2.3f, 2.3f })
                VoxelKit.Cube("Parapet", via, new Vector3((x0 + x1) / 2f, deckY + 0.3f, z + side), new Vector3(x1 - x0 + 8f, 0.6f, 0.15f), concrete, false);
            for (float x = x0; x <= x1 + 0.1f; x += 14f)
            {
                bool onRoad = false;
                foreach (float rx in CoastRoads.SouthRoadsX) if (Mathf.Abs(x - rx) < CoastRoads.Half + 1.5f) onRoad = true;
                if (onRoad) continue;   // pas de pilier au milieu de la route qui passe dessous
                float g = CityTerrain.Height(x, z) - 1f;
                VoxelKit.Cube("Pilier", via, new Vector3(x, (g + deckY - 0.8f) / 2f, z), new Vector3(1.2f, deckY - 0.8f - g, 1.2f), concrete, true);
            }
            // Deux stations aériennes (quais + escalier) aux deux bouts
            BuildElevatedStation(via, new Vector3(x0 + 6f, deckY, z), "Porte Sud-Ouest (aérien)");
            BuildElevatedStation(via, new Vector3(x1 - 6f, deckY, z), "Aérodrome (aérien)");

            var train = new GameObject("Rame BlocMétro").AddComponent<MetroTrain>();
            train.transform.SetParent(root, false);
            train.Setup(new Vector3(x0 + 6f, deckY, z), new Vector3(x1 - 6f, deckY, z));
        }

        void BuildElevatedStation(Transform via, Vector3 deck, string name)
        {
            Color concrete = VoxelKit.Hex("#B9B4AC"), metal = VoxelKit.Hex("#3C4250");
            // Quai et auvent
            VoxelKit.Cube("Quai", via, deck + new Vector3(0f, -0.1f, 3.4f), new Vector3(14f, 0.6f, 2.4f), concrete, true);
            VoxelKit.Cube("Auvent", via, deck + new Vector3(0f, 3.4f, 3.4f), new Vector3(14f, 0.15f, 2.8f), metal, false);
            foreach (float x in new[] { -6f, 0f, 6f })
                VoxelKit.Cube("Poteau", via, deck + new Vector3(x, 1.7f, 4.4f), new Vector3(0.15f, 3.4f, 0.15f), metal, false);
            VoxelKit.Cube("Enseigne", via, deck + new Vector3(0f, 3.0f, 4.55f), new Vector3(4f, 0.6f, 0.08f), VoxelKit.Glow(VoxelKit.Hex("#FF3FA8"), 2.2f), false);
            // Cage d'escalier jusqu'au sol (côté ville), avec l'accès au métro en bas
            float g = CityTerrain.Height(deck.x, deck.z + 6.5f);
            float h = deck.y - g;
            VoxelKit.Cube("CageEscalier", via, new Vector3(deck.x, g + h / 2f, deck.z + 5.6f), new Vector3(3f, h, 2f), VoxelKit.Hex("#8E8A84"), true);
            BuildEntrance(name, new Vector3(deck.x, 0f, deck.z + 7.2f), Vector3.forward, false);
        }

        void BuildEntrance(string name, Vector3 pos, Vector3 facing, bool withPit = true)
        {
            pos.y = CityTerrain.Height(pos.x, pos.z) + (ts.OnSidewalk(pos.x, pos.z) ? 0.15f : 0f);
            var go = new GameObject("Métro " + name);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing));
            var t = go.transform;
            Color metal = VoxelKit.Hex("#2E7D5B");
            if (withPit)
            {
                // La bouche : trémie sombre, marches qui descendent, rambarde verte
                VoxelKit.Cube("Tremie", t, new Vector3(0f, 0.01f, -0.6f), new Vector3(1.8f, 0.02f, 2.6f), VoxelKit.Hex("#0E0F13"), false);
                for (int k = 0; k < 5; k++)
                    VoxelKit.Cube("Marche", t, new Vector3(0f, 0.015f, 0.4f - k * 0.45f), new Vector3(1.6f, 0.02f, 0.06f), VoxelKit.Hex("#4A4E57"), false);
                foreach (float x in new[] { -0.95f, 0.95f })
                    VoxelKit.Cube("Rambarde", t, new Vector3(x, 0.5f, -0.6f), new Vector3(0.06f, 1f, 2.6f), metal, false);
                VoxelKit.Cube("Rambarde", t, new Vector3(0f, 0.5f, -1.9f), new Vector3(1.96f, 1f, 0.06f), metal, false);
            }
            // Le grand « M » néon sur son mât
            VoxelKit.Cube("Mat", t, new Vector3(1.3f, 1.6f, 0.6f), new Vector3(0.1f, 3.2f, 0.1f), metal, false);
            var sign = new GameObject("M").transform;
            sign.SetParent(t, false);
            sign.localPosition = new Vector3(1.3f, 3.5f, 0.6f);
            VoxelKit.Cube("Fond", sign, Vector3.zero, new Vector3(0.8f, 0.8f, 0.1f), VoxelKit.Hex("#1B1D24"), false);
            var neon = VoxelKit.Glow(VoxelKit.Hex("#FFD23A"), 3f);
            foreach (var (x, y, w, h) in new[] { (-0.25f, 0f, 0.08f, 0.55f), (0.25f, 0f, 0.08f, 0.55f), (-0.12f, 0.13f, 0.2f, 0.07f), (0.12f, 0.13f, 0.2f, 0.07f), (0f, 0.05f, 0.07f, 0.14f) })
                foreach (float zz in new[] { 0.06f, -0.06f })
                    VoxelKit.Cube("Neon", sign, new Vector3(x, y, zz), new Vector3(w, h, 0.02f), neon, false);
            foreach (var rd in go.GetComponentsInChildren<Renderer>()) rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var zone = go.AddComponent<ShopZone>();
            zone.kind = ShopKind.Metro;
            zone.title = "BlocMétro · " + name;
            zone.door = pos + facing * 0.6f;
        }

        // ---------------- Voyager ----------------

        public static void TravelTo(ShopZone dest, bool metro)
        {
            if (I == null || I.phase != 0) return;
            I.travelTo = dest;
            I.travelHours = metro ? 0.2f : 0.35f;
            I.travelMsg = (metro ? "BlocMétro : terminus " : "Cubobus : ") + dest.title.Replace("BlocMétro · ", "").Replace("Arrêt ", "");
            I.phase = 1;
        }

        void Update()
        {
            if (phase == 1)
            {
                fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime * 2.5f);
                if (fade >= 1f)
                {
                    var pc = FindFirstObjectByType<PlayerController>();
                    if (pc != null && travelTo != null && pc.CurrentCar == null)
                        pc.Respawn(travelTo.door + Vector3.up * 0.1f);
                    if (DayNight.I != null) DayNight.I.Advance(travelHours);
                    msgTime = Time.time;
                    phase = 2;
                }
            }
            else if (phase == 2)
            {
                fade = Mathf.MoveTowards(fade, 0f, Time.unscaledDeltaTime * 1.5f);
                if (fade <= 0f) phase = 0;
            }
        }

        void OnGUI()
        {
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24, fontStyle = FontStyle.Bold };
                big.normal.textColor = Color.white;
            }
            if (fade > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (Time.time - msgTime < 3.5f) GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 40f), travelMsg, big);
        }
    }

    /// <summary>Le chauffeur de bus : il marque l'arrêt quelques secondes à chaque abribus de sa ligne.</summary>
    public class BusDriver : MonoBehaviour
    {
        public Transit.Line line;
        TrafficDriver td;
        CarController car;
        int lastStop = -1;
        float dwell = -1f;

        void Start() { td = GetComponent<TrafficDriver>(); car = GetComponent<CarController>(); }

        void FixedUpdate()
        {
            if (td == null || car == null || line == null || car.ai != td) { if (td != null) td.extraStop = 999f; return; }
            Vector3 pos = transform.position; pos.y = 0f;
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            float best = 999f; int bestIdx = -1;
            for (int k = 0; k < line.stops.Count; k++)
            {
                if (k == lastStop) continue;
                Vector3 d = line.stops[k] - pos; d.y = 0f;
                float ahead = Vector3.Dot(d, fwd);
                float side = (d - fwd * ahead).magnitude;
                if (ahead > -1.5f && ahead < 40f && side < 2.5f && ahead < best) { best = ahead; bestIdx = k; }
            }
            if (bestIdx < 0) { td.extraStop = 999f; return; }
            td.extraStop = Mathf.Max(0f, best);
            if (best < 1.2f && car.Velocity.magnitude < 0.6f)
            {
                if (dwell < 0f)
                {
                    dwell = 5f;
                    SoundBank.PlayAt(SoundBank.Door(true), transform.position + transform.right * 1.3f, 0.5f, 0.7f);
                }
                dwell -= Time.fixedDeltaTime;
                if (dwell <= 0f)
                {
                    lastStop = bestIdx;
                    dwell = -1f;
                    td.extraStop = 999f;
                    SoundBank.PlayAt(SoundBank.Door(false), transform.position + transform.right * 1.3f, 0.5f, 0.7f);
                }
            }
        }
    }

    /// <summary>Rame du métro aérien : 3 voitures qui font l'aller-retour entre les deux stations, avec une pause à quai.</summary>
    public class MetroTrain : MonoBehaviour
    {
        Vector3 a, b;
        float t, wait = 6f;
        int towards = 1;
        const float Speed = 16f;

        public void Setup(Vector3 from, Vector3 to)
        {
            a = from; b = to;
            transform.position = a;
            Color white = VoxelKit.Hex("#F4F2EE"), pink = VoxelKit.Hex("#FF3FA8"), dark = VoxelKit.Hex("#1B1D24");
            var windows = VoxelKit.Glow(VoxelKit.Hex("#CFE8FF"), 1.1f);
            for (int k = 0; k < 3; k++)
            {
                float x = (k - 1) * 9.4f;
                VoxelKit.Cube("Voiture", transform, new Vector3(x, 1.55f, 0f), new Vector3(9f, 2.5f, 2.6f), white, false);
                VoxelKit.Cube("Bande", transform, new Vector3(x, 0.75f, 0f), new Vector3(9.02f, 0.3f, 2.62f), pink, false);
                VoxelKit.Cube("Vitres", transform, new Vector3(x, 1.85f, 0f), new Vector3(8.2f, 0.8f, 2.64f), windows, false);
                VoxelKit.Cube("Toit", transform, new Vector3(x, 2.85f, 0f), new Vector3(8.6f, 0.1f, 2.4f), VoxelKit.Hex("#C9CCD3"), false);
                VoxelKit.Cube("Bogie", transform, new Vector3(x - 3f, 0.25f, 0f), new Vector3(2f, 0.4f, 1.8f), dark, false);
                VoxelKit.Cube("Bogie", transform, new Vector3(x + 3f, 0.25f, 0f), new Vector3(2f, 0.4f, 1.8f), dark, false);
            }
            foreach (float x in new[] { -14.2f, 14.2f })
                VoxelKit.Cube("Phare", transform, new Vector3(x, 1.1f, 0f), new Vector3(0.05f, 0.3f, 1.6f), VoxelKit.Glow(VoxelKit.Hex("#FFF6D0"), 2f), false);
        }

        void Update()
        {
            if (wait > 0f) { wait -= Time.deltaTime; return; }
            float len = Vector3.Distance(a, b);
            t += towards * Speed * Time.deltaTime / Mathf.Max(1f, len);
            if (t >= 1f) { t = 1f; towards = -1; wait = 8f; }
            if (t <= 0f) { t = 0f; towards = 1; wait = 8f; }
            // Démarrage et freinage en douceur
            float s = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(a, b, Mathf.Lerp(t, s, 0.6f));
        }
    }
}
