using System.Collections.Generic;
using UnityEngine;
using Hero = BlockBurgsters.CharacterFactory.Hero;

namespace BlockBurgsters
{
    /// <summary>
    /// Mode carrière : les missions de Dylan « Glitch » Ramos et de Victor Blockmann,
    /// et le passage de l'un à l'autre (depuis le téléphone).
    /// Chaque mission démarre sur un repère au sol (lettre D ou V sur la carte),
    /// puis enchaîne des objectifs : aller quelque part, voler une voiture, nettoyer un coin de rue,
    /// semer la police, braquer, voler… Réussie : argent + abonnés BlockTok. Ratée : on recommence au repère.
    /// </summary>
    public class Career : MonoBehaviour
    {
        public static Career I { get; private set; }

        // ---------- Progression (sauvegardée par SaveGame) ----------
        public static Hero Current = Hero.Dylan;
        public static int DoneDylan, DoneVictor;
        public static int Followers = 1200;
        public static int LastPostDay = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { I = null; Current = Hero.Dylan; DoneDylan = DoneVictor = 0; Followers = 1200; LastPostDay = -1; }

        public static string HeroName(Hero h) => h == Hero.Victor ? "Victor Blockmann" : "Dylan « Glitch » Ramos";
        public static int DoneOf(Hero h) => h == Hero.Victor ? DoneVictor : DoneDylan;

        // ---------- Définition des missions ----------
        class Step
        {
            public string text;
            public System.Func<Vector3?> where;      // repère (null : aucun)
            public float ring = 3f;
            public System.Func<bool> done;
            public System.Action onStart;
            public System.Func<string> fail;         // renvoie la raison de l'échec, sinon null
            public float limit;                      // secondes (0 : pas de chrono)
        }

        class Def
        {
            public string title, giver, intro, outro;
            public Hero hero;
            public int reward;
            public System.Func<Vector3> start;
            public System.Action build;
        }

        readonly List<Def> dylan = new List<Def>(), victor = new List<Def>();
        public static int CountOf(Hero h) => I == null ? 5 : (h == Hero.Victor ? I.victor.Count : I.dylan.Count);
        public static string TitleOf(Hero h, int k)
        {
            if (I == null) return "";
            var list = h == Hero.Victor ? I.victor : I.dylan;
            return k >= 0 && k < list.Count ? list[k].title : "";
        }

        // ---------- Mission en cours ----------
        Def active;
        readonly List<Step> steps = new List<Step>();
        int stepIdx;
        float stepTime, stayTime;
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly List<Pedestrian> enemies = new List<Pedestrian>();
        CarController targetCar;
        bool bankDone;
        bool armed;          // le joueur s'est éloigné du repère depuis la dernière mission (pas de redémarrage immédiat)
        public static bool InMission => I != null && I.active != null;
        public static string ActiveTitle => InMission ? I.active.title : null;
        public static string ObjectiveText => InMission && I.stepIdx < I.steps.Count ? I.steps[I.stepIdx].text : null;

        PlayerController pc;
        TrafficSystem ts;
        GameObject stepMarker, startMarker;
        Color startMarkerColor;

        // Messages à l'écran
        string bannerTitle, bannerSub; Color bannerColor; float bannerTime = -99f;
        string textFrom, textBody; float textTime = -99f;
        GUIStyle big, mid, small, obj;

        // Passage d'un personnage à l'autre
        readonly Dictionary<Hero, Vector3> lastPos = new Dictionary<Hero, Vector3>();
        float fade; int switchPhase; Hero switchTo;

        void Awake() { I = this; }

        void Start()
        {
            pc = FindFirstObjectByType<PlayerController>();
            ts = TrafficSystem.I;
            Robbery.Completed += OnRobbery;
            DefineMissions();
            // Victor a sa voiture de luxe garée devant sa tour
            Vector3 vd = VictorHome();
            var vcar = CarFactory.CreateSportsCar(CityTerrain.OnGround(CurbSpot(vd + new Vector3(0, 0, 7f), out float yaw), 0.6f), yaw, VoxelKit.Hex("#E0B23A"));
            vcar.name = "Fulmina dorée de Victor";
            // La dernière partie s'était arrêtée avec Victor
            if (Current == Hero.Victor && pc != null)
            {
                lastPos[Hero.Dylan] = pc.transform.position;
                pc.Rebody(Hero.Victor);
                pc.Respawn(CityTerrain.OnGround(vd, 0.1f));
            }
            RestorePlaces();
        }

        /// <summary>On reprend là où l'on s'était arrêté (et dans la voiture qu'on conduisait, garée à côté).</summary>
        void RestorePlaces()
        {
            Hero other = Current == Hero.Victor ? Hero.Dylan : Hero.Victor;
            if (SaveGame.TryPlace(other, out var op, out _, out _, out _)) lastPos[other] = SafeSpot(op);
            if (pc == null || !SaveGame.TryPlace(Current, out var p, out float yaw, out string model, out Color paint)) return;
            bool air = model == "helico" || model == "avion";
            bool boat = model == "horsbord" || model == "jetski" || model == "yacht";
            // En vol (ou à pied en l'air) : on repart posé au sol, juste en dessous (ou sur la côte la plus proche)
            Vector3 at = air || p.y > CityTerrain.Height(p.x, p.z) + 6f ? GroundSpot(p, air ? 9f : 2f) : SafeSpot(p);
            if (!string.IsNullOrEmpty(model))
            {
                // Le véhicule est remis là où on l'a laissé, et le héros juste à côté, à pied
                Vector3 carPos = boat ? new Vector3(at.x, Island.SeaLevel - 0.4f, at.z)
                               : air ? at + Vector3.up * 0.4f : CityTerrain.OnGround(at, 0.6f);
                var car = ShopMenu.SpawnCar(model, paint, carPos, yaw);
                if (car != null)
                {
                    Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.left;
                    Vector3 foot = at + side * (air ? (model == "avion" ? 7f : 6.5f) : boat ? 3.5f : 2.6f);
                    at = air ? GroundSpot(foot, 1.5f) : SafeSpot(foot);
                }
            }
            pc.Respawn(at);
            pc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>
        /// Un endroit au sol (pas sur un toit, pas dans l'eau) le plus près possible de p, assez dégagé et plat
        /// sur « clear » mètres autour pour y poser un hélicoptère ou un avion. Au-dessus de la mer : la côte la plus proche.
        /// </summary>
        static Vector3 GroundSpot(Vector3 p, float clear)
        {
            Vector2 q = new Vector2(p.x, p.z);
            if (Island.InlandAny(q.x, q.y) < 25f)
                q = Island.AirInland(q.x, q.y) > Island.Inland(q.x, q.y) ? Island.AirShore(q, 40f) : Island.CoastPoint(Island.Angle(q.x, q.y), 40f);
            for (float r = 0f; r <= 200f; r += 8f)
            {
                int n = r < 1f ? 1 : Mathf.CeilToInt(2f * Mathf.PI * r / 8f);
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2f / n;
                    Vector2 c = q + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (Island.InlandAny(c.x, c.y) < 20f) continue;
                    if (Clear(c, clear, out float y)) return new Vector3(c.x, y + 0.2f, c.y);
                }
            }
            return SafeSpot(new Vector3(q.x, CityTerrain.Height(q.x, q.y), q.y));
        }

        /// <summary>Le sol est-il libre et à peu près plat autour de c (rien de construit dessus) ?</summary>
        static bool Clear(Vector2 c, float radius, out float y)
        {
            y = CityTerrain.Height(c.x, c.y);
            float lo = y, hi = y;
            for (int k = 0; k <= 8; k++)
            {
                Vector2 s = k == 0 ? c : c + new Vector2(Mathf.Cos(k * Mathf.PI / 4f), Mathf.Sin(k * Mathf.PI / 4f)) * radius;
                float g = CityTerrain.Height(s.x, s.y);
                if (!Physics.Raycast(new Vector3(s.x, g + 120f, s.y), Vector3.down, out RaycastHit hit, 130f, ~0, QueryTriggerInteraction.Ignore)) return false;
                if (hit.point.y > g + 0.8f) return false;    // un toit, un arbre, un mur…
                lo = Mathf.Min(lo, hit.point.y); hi = Mathf.Max(hi, hit.point.y);
            }
            y = Mathf.Max(y, hi);
            return hi - lo < radius * 0.25f;
        }

        /// <summary>Un endroit sûr : pas sous le sol, pas au fond de l'eau (on remonte à la surface).</summary>
        static Vector3 SafeSpot(Vector3 p)
        {
            float g = CityTerrain.Height(p.x, p.z);
            if (p.y < g + 0.1f || p.y > g + 200f) p.y = g + 0.2f;
            if (p.y < Island.SeaLevel - 1.4f) p.y = Island.SeaLevel - 1.4f;   // dans la mer : à la surface
            return p + Vector3.up * 0.1f;
        }

        /// <summary>Dernier endroit connu de ce héros (quand on joue l'autre).</summary>
        public bool TryLastPos(Hero h, out Vector3 pos, out Hero hero)
        {
            hero = h;
            return lastPos.TryGetValue(h, out pos);
        }

        void OnDestroy() { Robbery.Completed -= OnRobbery; }

        void OnRobbery(ShopZone z) { if (z != null && z.kind == ShopKind.Banque) bankDone = true; }

        /// <summary>La sauvegarde a été effacée (F9) : on revient à Dylan et on oublie la mission en cours.</summary>
        public void OnSaveReloaded()
        {
            if (active != null) EndMission(false, null);
            if (pc != null && pc.gameObject.name.StartsWith("Victor") && Current == Hero.Dylan) pc.Rebody(Hero.Dylan);
        }

        // =====================================================================
        //  Lieux de Blockburg
        // =====================================================================

        float Pitch => ts != null ? ts.Pitch : 42f;
        float Road => ts != null ? ts.road : 10f;
        float Block => ts != null ? ts.block : 32f;
        int N => ts != null ? ts.n : 5;

        static Vector3 Door(ShopKind k) { var z = ShopZone.Find(k); return z != null ? z.door : Vector3.zero; }
        static Vector3 Prop(string id)
        {
            foreach (var z in ShopZone.All) if (z.kind == ShopKind.Propriete && z.propId == id) return z.door;
            return Vector3.zero;
        }
        static ShopZone Bank => ShopZone.Find(ShopKind.Banque);
        static Vector3 Ground(Vector3 p) => new Vector3(p.x, CityTerrain.Height(p.x, p.z), p.z);

        Vector3 BlockCenter(int bx, int bz) => CityGrid.BlockCenter(bx, bz);
        Vector3 RoadNode(int i, int j) => CityGrid.Node(i, j);
        Vector3 AirfieldSpot => Airfield.Spot;
        Vector3 VictorStart() => VictorHome() + new Vector3(0f, 0f, -9f);
        Vector3 VictorHome() { Vector3 d = Prop("tour"); return d == Vector3.zero ? new Vector3(Road + 1.5f, 0f, Road + 20f) : d + new Vector3(-1.5f, 0f, 2.5f); }

        Vector3 Sidewalk(Vector3 near)
        {
            if (ts == null || ts.walkNodes.Count == 0) return near;
            var p = ts.walkNodes[ts.NearestWalkNode(near)];
            p.y = ts.FootHeight(p.x, p.z);
            return p;
        }

        /// <summary>Les coins de trottoir les plus proches d'un point (pour poster des voyous).</summary>
        List<Vector3> Corners(Vector3 near, int count)
        {
            var res = new List<Vector3>();
            if (ts == null) return res;
            var nodes = new List<Vector3>(ts.walkNodes);
            nodes.Sort((a, b) => (a - near).sqrMagnitude.CompareTo((b - near).sqrMagnitude));
            for (int k = 0; k < nodes.Count && res.Count < count; k++)
            {
                var p = nodes[k]; p.y = ts.FootHeight(p.x, p.z);
                res.Add(p);
            }
            return res;
        }

        /// <summary>Une place le long du trottoir, sur la route la plus proche (voiture garée, livraison du mécano).</summary>
        public Vector3 CurbSpot(Vector3 p, out float yaw)
        {
            float cx = CityGrid.X[CityGrid.NearestX(p.x)], cz = CityGrid.Z[CityGrid.NearestZ(p.z)];
            bool inCity = p.x > -5f && p.z > -5f && p.x < CityGrid.Total + 5f && p.z < CityGrid.Total + 5f;
            if (!inCity) { yaw = 0f; return p + new Vector3(4f, 0f, 0f); }
            if (Mathf.Abs(p.x - cx) < Mathf.Abs(p.z - cz))
            {
                // Rue nord-sud : on se gare côté est, nez au nord
                yaw = 0f;
                return new Vector3(cx + 3.9f, 0f, p.z);
            }
            yaw = 90f;   // rue est-ouest : côté sud, nez à l'est
            return new Vector3(p.x, 0f, cz - 3.9f);
        }

        // =====================================================================
        //  Les missions
        // =====================================================================

        void DefineMissions()
        {
            // ------------------------- DYLAN -------------------------
            dylan.Add(new Def
            {
                hero = Hero.Dylan, title = "Le Glitch fait le buzz", giver = "BlockTok Partenaires", reward = 1500,
                intro = "Salut Glitch ! Notre sponsor veut une vidéo qui décoiffe : un bolide à fond, puis un passage devant le parc. Les vues, c'est de l'argent !",
                outro = "Vidéo postée : 80 000 vues en une heure. Le sponsor paie !",
                start = () => Door(ShopKind.Planque),
                build = () =>
                {
                    Add(new Step { text = "Monte dans un véhicule (voiture ou moto).", done = () => pc.CurrentCar != null && !pc.CurrentCar.IsAircraft });
                    Add(new Step { text = "Pousse-le au-dessus de <b>130 km/h</b> pour la vidéo !", done = () => pc.CurrentCar != null && pc.CurrentCar.SpeedKmh > 130f });
                    Vector3 park = Vector3.Lerp(RoadNode(2, 2), RoadNode(3, 2), 0.5f);
                    Add(new Step { text = "Fonce devant le <b>parc</b> pour le plan final.", where = () => park, ring = 6f, done = () => Near(park, 7f) });
                },
            });
            dylan.Add(new Def
            {
                hero = Hero.Dylan, title = "Données sensibles", giver = "Inconnu (numéro masqué)", reward = 3000,
                intro = "J'ai entendu dire que tu craques n'importe quel wifi. La Tour Prestige Cubique a des secrets. Pirate leur borne, puis disparais.",
                outro = "Fichiers reçus. Ton paiement est arrivé. On se reparle, Glitch.",
                start = () => Door(ShopKind.Superette),
                build = () =>
                {
                    Vector3 tower = Prop("tour");
                    Add(new Step { text = "Va devant la <b>Tour Prestige Cubique</b>, à pied.", where = () => tower, ring = 2.5f, done = () => pc.CurrentCar == null && Near(tower, 3f) });
                    Add(new Step { text = "Piratage en cours… reste près de la porte !", where = () => tower, ring = 2.5f, done = () => Stay(tower, 4f, 8f) });
                    Add(new Step
                    {
                        text = "L'alarme a sonné : <b>sème la police</b> !",
                        onStart = () => Wanted.Set(Mathf.Max(Wanted.Stars, 2), tower),
                        done = () => Wanted.Stars == 0,
                    });
                },
            });
            dylan.Add(new Def
            {
                hero = Hero.Dylan, title = "La Fulmina de Kev Kubik", giver = "Mimi (BlockTok)", reward = 4000,
                intro = "Kev Kubik, l'influenceur, se moque de toi en live. Sa Fulmina rose est garée à l'autre bout de la ville… Ramène-la à ton garage, ça fera un super clash !",
                outro = "Clash du siècle : Kev Kubik pleure en direct. Tes abonnés adorent.",
                start = () => Door(ShopKind.Garage),
                build = () =>
                {
                    Vector3 spot = CurbSpot(Vector3.Lerp(RoadNode(4, 4), RoadNode(4, 5), 0.5f), out float yaw);
                    targetCar = CarFactory.CreateSportsCar(CityTerrain.OnGround(spot, 0.6f), yaw, VoxelKit.Hex("#FF5CD6"));
                    targetCar.name = "Fulmina de Kev Kubik";
                    Track(targetCar.gameObject, false);
                    Beacon(targetCar.transform, new Color(0.3f, 0.7f, 1f), 2.4f);
                    var garage = ShopZone.Find(ShopKind.Garage);
                    Vector3 home = garage != null ? garage.carSpot : Door(ShopKind.Garage);
                    System.Func<string> carLost = () => targetCar == null || targetCar.Wrecked ? "La Fulmina est détruite !" : null;
                    Add(new Step { text = "Trouve la <b>Fulmina rose</b> de Kev Kubik et monte dedans.", where = () => targetCar != null ? targetCar.transform.position : (Vector3?)null, ring = 0f, done = () => pc.CurrentCar == targetCar, fail = carLost });
                    Add(new Step { text = "Ramène-la devant <b>ton garage</b>.", where = () => home, ring = 4f, done = () => pc.CurrentCar == targetCar && Near(home, 6f), fail = carLost });
                },
            });
            dylan.Add(new Def
            {
                hero = Hero.Dylan, title = "Les Cubards", giver = "Mimi (BlockTok)", reward = 6000,
                intro = "Le gang des Cubards a vu ta vidéo avec Kev. Ils sont furieux et t'attendent au coin nord-est. Équipe-toi à l'armurerie avant d'y aller !",
                outro = "Les Cubards ne t'embêteront plus. Ton live de la bagarre bat des records.",
                start = () => Door(ShopKind.Armurerie),
                build = () =>
                {
                    Vector3 c = BlockCenter(4, 4);
                    SpawnGang(c, 5, true);
                    Add(new Step { text = "Va au coin des <b>Cubards</b> (nord-est).", where = () => c, ring = 0f, done = () => Near(c, 30f) || AnyAggro() });
                    Add(new Step { text = "Élimine les <b>Cubards</b>.", done = () => EnemiesLeft == 0 });
                    Add(new Step { text = "Bien joué. Maintenant, <b>sème la police</b>.", done = () => Wanted.Stars == 0 });
                },
            });
            dylan.Add(new Def
            {
                hero = Hero.Dylan, title = "Live dans les nuages", giver = "BlockTok Partenaires", reward = 10000,
                intro = "Glitch, tu es la star du mois ! Pour fêter ça : un live depuis le ciel. Prends un avion ou l'hélico à l'aéroport (sur son île, au nord-est), monte très haut, puis rase la Banque Cubique.",
                outro = "Le live le plus vu de l'histoire de BlockTok. Tu es une légende, Glitch !",
                start = () => AirfieldSpot + new Vector3(-12f, 0f, 0f),
                build = () =>
                {
                    Vector3 bank = Door(ShopKind.Banque);
                    Add(new Step { text = "Monte dans un <b>avion</b> ou un <b>hélicoptère</b> à l'aéroport.", where = () => AirfieldSpot, ring = 0f, done = () => pc.CurrentCar != null && pc.CurrentCar.IsAircraft });
                    Add(new Step { text = "Grimpe à <b>120 m</b> d'altitude.", done = () => pc.CurrentCar != null && pc.CurrentCar.IsAircraft && pc.CurrentCar.Altitude > 120f });
                    Add(new Step { text = "Fais un passage au-dessus de la <b>Banque Cubique</b>.", where = () => bank, ring = 0f, done = () => pc.CurrentCar != null && pc.CurrentCar.IsAircraft && Flat(pc.CurrentCar.transform.position - bank).magnitude < 30f });
                    Add(new Step { text = "Pose-toi où tu veux (ou saute en parachute !).", done = () => pc.CurrentCar == null ? !pc.ParachuteOpen && pc.transform.position.y - CityTerrain.Height(pc.transform.position) < 0.6f : pc.CurrentCar.Grounded && pc.CurrentCar.SpeedKmh < 8f });
                },
            });

            // ------------------------- VICTOR -------------------------
            victor.Add(new Def
            {
                hero = Hero.Victor, title = "Tournée d'inspection", giver = "Gloria (secrétaire)", reward = 2500,
                intro = "Monsieur Blockmann, vos futurs investissements vous attendent. Passez voir le snack « Le Cube » puis le club « Néon BlockTok », et revenez au bureau.",
                outro = "Rapport d'inspection classé. Les banquiers sont impressionnés.",
                start = () => VictorStart(),
                build = () =>
                {
                    Vector3 snack = Prop("snack"), club = Prop("club"), office = Prop("tour");
                    Add(new Step { text = "Passe devant le <b>snack « Le Cube »</b>.", where = () => snack, ring = 4f, done = () => Near(snack, 6f) });
                    Add(new Step { text = "Passe devant le <b>club « Néon BlockTok »</b>.", where = () => club, ring = 4f, done = () => Near(club, 6f) });
                    Add(new Step { text = "Reviens à ton bureau, à la <b>Tour Prestige</b>.", where = () => office, ring = 4f, done = () => Near(office, 6f) });
                },
            });
            victor.Add(new Def
            {
                hero = Hero.Victor, title = "Expulsion musclée", giver = "Gloria (secrétaire)", reward = 5000,
                intro = "Des voyous squattent devant le club « Néon BlockTok » et font fuir les clients. Un promoteur ne se laisse pas faire, Monsieur.",
                outro = "Le trottoir est libre. Le club peut rouvrir… et le prix de l'immeuble grimpe.",
                start = () => VictorStart(),
                build = () =>
                {
                    Vector3 club = Prop("club");
                    SpawnGang(club, 4, false);
                    Add(new Step { text = "Va devant le <b>club « Néon BlockTok »</b>.", where = () => club, ring = 0f, done = () => Near(club, 28f) || AnyAggro() });
                    Add(new Step { text = "Chasse les <b>squatteurs</b>.", done = () => EnemiesLeft == 0 });
                    Add(new Step { text = "<b>Sème la police</b> avant de rentrer.", done = () => Wanted.Stars == 0 });
                },
            });
            victor.Add(new Def
            {
                hero = Hero.Victor, title = "L'enveloppe", giver = "Commissaire Carré", reward = 4000,
                intro = "Blockmann… Votre permis de construire attend sur mon bureau. Apportez-moi « le dossier » au commissariat. Vous avez une minute.",
                outro = "Permis signé, tampon compris. Le commissaire vous a à la bonne.",
                start = () => VictorStart(),
                build = () =>
                {
                    Vector3 police = Door(ShopKind.Police);
                    Add(new Step { text = "Apporte l'enveloppe au <b>commissariat</b>, vite !", where = () => police, ring = 4f, limit = 75f, done = () => Near(police, 6f) });
                },
            });
            victor.Add(new Def
            {
                hero = Hero.Victor, title = "Le casse de la Banque Cubique", giver = "Le Banquier (numéro masqué)", reward = 8000,
                intro = "La banque refuse votre prêt ? Alors servez-vous. Le coffre est plein ce soir. Venez armé, et tenez bon jusqu'à ce qu'il s'ouvre.",
                outro = "Le coffre est vide, la banque ruinée… et c'est vous qui allez racheter ses murs.",
                start = () => Prop("laverie"),
                build = () =>
                {
                    bankDone = false;
                    Robbery.ClearCooldown(Bank);
                    Vector3 bank = Door(ShopKind.Banque);
                    Add(new Step { text = "Va à la <b>Banque Cubique</b> avec une arme à feu (roue des armes : LB).", where = () => bank, ring = 2.5f, done = () => Near(bank, 2.5f) || Robbery.Active });
                    Add(new Step { text = "Entre (Y / E) et choisis <b>BRAQUER LA BANQUE</b>, puis tiens bon.", where = () => bankDone || Robbery.Active ? (Vector3?)null : bank, ring = 2.5f, done = () => bankDone });
                    Add(new Step { text = "Le coffre est à toi : <b>sème la police</b> !", done = () => Wanted.Stars == 0 });
                },
            });
            victor.Add(new Def
            {
                hero = Hero.Victor, title = "Magnat de Blockburg", giver = "Gloria (secrétaire)", reward = 20000,
                intro = "Monsieur, la Tour Prestige Cubique est enfin à vendre : 150 000 $. Avec elle, vous possédez le centre-ville. Il vous faut de l'argent : missions, braquages, propriétés…",
                outro = "Vous possédez la Tour Prestige Cubique. Blockburg est à vous, Monsieur le Magnat !",
                start = () => VictorStart(),
                build = () =>
                {
                    Vector3 tower = Prop("tour");
                    Add(new Step { text = "Achète la <b>Tour Prestige Cubique</b> (150 000 $) : entre par sa porte.", where = () => Properties.Owned.Contains("tour") ? (Vector3?)null : tower, ring = 2.5f, done = () => Properties.Owned.Contains("tour") });
                },
            });
        }

        // ---------- Briques des missions ----------

        void Add(Step s) { steps.Add(s); }

        Vector3 Me => pc.CurrentCar != null ? pc.CurrentCar.transform.position : pc.transform.position;
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        bool Near(Vector3 p, float r) => Flat(Me - p).magnitude < r && Mathf.Abs(Me.y - p.y) < 8f;

        bool Stay(Vector3 p, float r, float seconds)
        {
            if (pc.CurrentCar == null && Near(p, r)) stayTime += Time.deltaTime; else stayTime = Mathf.Max(0f, stayTime - Time.deltaTime * 2f);
            return stayTime >= seconds;
        }

        int EnemiesLeft { get { int k = 0; foreach (var e in enemies) if (e != null && e.Alive) k++; return k; } }
        bool AnyAggro() { foreach (var e in enemies) if (e != null && e.Alive && e.Engaged) return true; return false; }

        void SpawnGang(Vector3 around, int count, bool withBoss)
        {
            var spots = Corners(around, count + 2);
            for (int k = 0; k < count && k < spots.Count; k++)
            {
                Vector3 p = spots[k] + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
                p.y = ts != null ? ts.FootHeight(p.x, p.z) : p.y;
                var ped = NpcFactory.CreateThug(p, withBoss && k == 0);
                enemies.Add(ped);
                Track(ped.gameObject, true);
                Beacon(ped.transform, new Color(1f, 0.2f, 0.2f), 2.3f);
            }
        }

        void Track(GameObject go, bool destroyOnEnd) { if (destroyOnEnd) spawned.Add(go); }

        /// <summary>Petit cube lumineux qui flotte au-dessus d'une cible (voiture à voler, ennemi).</summary>
        void Beacon(Transform t, Color c, float height)
        {
            var b = VoxelKit.Cube("Repère", t, new Vector3(0f, height, 0f), Vector3.one * 0.3f, VoxelKit.Glow(c, 4f), false);
            b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.AddComponent<Spin>();
            beacons.Add(b);
        }
        readonly List<GameObject> beacons = new List<GameObject>();

        // =====================================================================
        //  Démarrage, déroulement, fin
        // =====================================================================

        Def NextFor(Hero h)
        {
            var list = h == Hero.Victor ? victor : dylan;
            int k = DoneOf(h);
            return k < list.Count ? list[k] : null;
        }

        public static bool CanStartNow(out string why)
        {
            why = null;
            if (I == null) { why = "Pas de carrière"; return false; }
            if (InMission) { why = "Une mission est déjà en cours"; return false; }
            if (I.NextFor(Current) == null) { why = "Toutes les missions de " + (Current == Hero.Victor ? "Victor" : "Dylan") + " sont finies !"; return false; }
            if (Wanted.Stars > 0) { why = "Sème d'abord la police"; return false; }
            if (PlayerHealth.Down) { why = "Pas maintenant"; return false; }
            return true;
        }

        /// <summary>Nom de la prochaine mission du personnage (ou null).</summary>
        public static string NextTitle(Hero h) => I != null ? I.NextFor(h)?.title : null;

        public static void StartNext() { if (CanStartNow(out _)) I.Begin(I.NextFor(Current)); }

        void Begin(Def d)
        {
            active = d;
            steps.Clear();
            enemies.Clear();
            targetCar = null;
            stepIdx = 0; stepTime = 0f; stayTime = 0f;
            d.build();
            Banner(d.title.ToUpper(), HeroName(d.hero), new Color(1f, 0.85f, 0.3f));
            Text(d.giver, d.intro);
            if (steps.Count > 0) steps[0].onStart?.Invoke();
        }

        /// <summary>Abandon depuis le téléphone.</summary>
        public static void Abort() { if (InMission) I.EndMission(false, "Mission abandonnée."); }

        void EndMission(bool success, string reason)
        {
            var d = active;
            active = null;
            steps.Clear();
            armed = false;
            foreach (var b in beacons) if (b != null) Destroy(b);
            beacons.Clear();
            // Les ennemis encore debout s'en vont ; la voiture volée reste au joueur
            foreach (var go in spawned) if (go != null) { var ped = go.GetComponent<Pedestrian>(); if (ped == null || ped.Alive) Destroy(go); }
            spawned.Clear();
            enemies.Clear();
            if (!success && targetCar != null && pc.CurrentCar != targetCar && !targetCar.Wrecked) Destroy(targetCar.gameObject);
            targetCar = null;
            if (d == null) return;
            if (success)
            {
                if (d.hero == Hero.Victor) DoneVictor++; else DoneDylan++;
                Wallet.Add(d.reward);
                int fans = Random.Range(800, 2500) * (d.hero == Hero.Dylan ? 3 : 1);
                Followers += fans;
                Banner("MISSION RÉUSSIE", $"+${d.reward:N0}   ·   +{fans:N0} abonnés BlockTok", new Color(0.45f, 1f, 0.5f));
                Text(d.giver, d.outro);
                var clip = SoundBank.Rec("argent");
                if (clip != null) SoundBank.PlayAt(clip, pc.transform.position, 0.9f, 1f, 0f);
                SaveGame.Save();
            }
            else Banner("MISSION ÉCHOUÉE", reason ?? "", new Color(1f, 0.4f, 0.4f));
        }

        void Update()
        {
            if (pc == null) { pc = FindFirstObjectByType<PlayerController>(); if (pc == null) return; }
            UpdateSwitch();
            UpdateStartMarker();
            if (active == null) { SetStepMarker(null, 0f); return; }

            // Échecs généraux
            var h = PlayerHealth.I;
            if (h != null && h.Incapacitated) { EndMission(false, h.Busted ? "Tu t'es fait arrêter." : "Tu es tombé au combat."); return; }

            // Les repères des ennemis tombés disparaissent
            for (int k = beacons.Count - 1; k >= 0; k--)
            {
                var b = beacons[k];
                if (b == null) { beacons.RemoveAt(k); continue; }
                var ped = b.GetComponentInParent<Pedestrian>();
                if (ped != null && !ped.Alive) { Destroy(b); beacons.RemoveAt(k); }
            }

            if (stepIdx >= steps.Count) { EndMission(true, null); return; }
            var s = steps[stepIdx];
            stepTime += Time.deltaTime;
            string why = s.fail?.Invoke();
            if (why != null) { EndMission(false, why); return; }
            if (s.limit > 0f && stepTime > s.limit) { EndMission(false, "Trop tard !"); return; }
            SetStepMarker(s.where?.Invoke(), s.ring);
            if (s.done != null && s.done())
            {
                stepIdx++; stepTime = 0f; stayTime = 0f;
                if (stepIdx >= steps.Count) { EndMission(true, null); return; }
                steps[stepIdx].onStart?.Invoke();
                var clip = SoundBank.Rec("caisse");
                if (clip != null) SoundBank.PlayAt(clip, pc.transform.position, 0.25f, 1.6f, 0f);
            }
        }

        // ---------- Repères au sol ----------

        void UpdateStartMarker()
        {
            var next = active == null && switchPhase == 0 ? NextFor(Current) : null;
            if (next == null) { if (startMarker != null) startMarker.SetActive(false); return; }
            Vector3 p = next.start();
            Color c = HeroColor(Current);
            if (startMarker == null || startMarkerColor != c)
            {
                if (startMarker != null) Destroy(startMarker);
                startMarker = MissionMarker.Create(c, 1.6f);
                startMarkerColor = c;
            }
            startMarker.SetActive(true);
            startMarker.transform.position = Ground(p);
            float d = Flat(Me - p).magnitude;
            float trigger = pc.CurrentCar != null ? 4f : 1.8f;
            if (d > trigger + 1.5f) armed = true;   // il faut d'abord sortir du cercle (pas de relance immédiate)
            if (armed && d < trigger && Wanted.Stars == 0 && !PlayerHealth.Down && !Phone.IsOpen)
                Begin(next);
        }

        void SetStepMarker(Vector3? p, float ring)
        {
            if (p == null) { if (stepMarker != null) stepMarker.SetActive(false); return; }
            if (stepMarker == null) stepMarker = MissionMarker.Create(new Color(1f, 0.82f, 0.2f), 1f);
            stepMarker.SetActive(true);
            stepMarker.transform.position = Ground(p.Value);
            stepMarker.GetComponent<MissionMarker>().radius = ring > 0f ? ring : 1.2f;
        }

        public static Color HeroColor(Hero h) => h == Hero.Victor ? VoxelKit.Hex("#E0B23A") : VoxelKit.Hex("#3F8CFF");

        /// <summary>Points à afficher sur la minicarte et la grande carte.</summary>
        public static void CollectBlips(List<(Vector3 pos, Color color, string letter, float size)> into)
        {
            into.Clear();
            if (I == null) return;
            if (I.active == null)
            {
                foreach (Hero h in new[] { Hero.Dylan, Hero.Victor })
                {
                    var d = I.NextFor(h);
                    if (d == null) continue;
                    Color c = HeroColor(h);
                    if (h != Current) c = Color.Lerp(c, Color.gray, 0.6f);
                    into.Add((d.start(), c, h == Hero.Victor ? "V" : "D", 1.2f));
                }
                return;
            }
            Color red = new Color(1f, 0.2f, 0.25f);
            foreach (var e in I.enemies) if (e != null && e.Alive) into.Add((e.transform.position, red, "", 0.6f));
            if (I.targetCar != null && I.pc.CurrentCar != I.targetCar) into.Add((I.targetCar.transform.position, new Color(0.3f, 0.7f, 1f), "", 0.8f));
            if (I.stepIdx < I.steps.Count)
            {
                var w = I.steps[I.stepIdx].where?.Invoke();
                if (w != null) into.Add((w.Value, new Color(1f, 0.85f, 0.2f), "", 1f));
            }
        }

        // =====================================================================
        //  Passage de Dylan à Victor (depuis le téléphone)
        // =====================================================================

        public static bool CanSwitch(out string why)
        {
            why = null;
            if (I == null || I.pc == null) { why = "…"; return false; }
            if (InMission) { why = "Termine (ou abandonne) d'abord ta mission"; return false; }
            if (Wanted.Stars > 0) { why = "Impossible avec la police aux trousses"; return false; }
            if (I.pc.CurrentCar != null) { why = "Descends d'abord du véhicule"; return false; }
            if (PlayerHealth.Down || I.pc.Busy || I.pc.IsClimbing || I.pc.ParachuteOpen) { why = "Pas maintenant"; return false; }
            if (I.switchPhase != 0) { why = "Changement en cours"; return false; }
            return true;
        }

        public static void SwitchTo(Hero h)
        {
            if (h == Current || !CanSwitch(out _)) return;
            I.switchTo = h;
            I.switchPhase = 1;
        }

        void UpdateSwitch()
        {
            if (switchPhase == 1)
            {
                fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime * 2.2f);
                if (fade >= 1f)
                {
                    lastPos[Current] = pc.transform.position;
                    Current = switchTo;
                    pc.Rebody(Current);
                    Vector3 to = lastPos.TryGetValue(Current, out var p) ? p : (Current == Hero.Victor ? VictorHome() : Sidewalk(new Vector3(Road + 1.5f, 0f, Road + 6f)));
                    pc.Respawn(CityTerrain.OnGround(to, 0.1f));
                    armed = false;
                    SaveGame.Save();
                    switchPhase = 2;
                }
            }
            else if (switchPhase == 2)
            {
                fade = Mathf.MoveTowards(fade, 0f, Time.unscaledDeltaTime * 1.6f);
                if (fade <= 0f)
                {
                    switchPhase = 0;
                    Banner(HeroName(Current).ToUpper(), Current == Hero.Victor ? "Promoteur immobilier (très) ambitieux" : "Hacker, influenceur, petit escroc", HeroColor(Current));
                }
            }
        }

        // =====================================================================
        //  Affichage
        // =====================================================================

        void Banner(string title, string sub, Color c) { bannerTitle = title; bannerSub = sub; bannerColor = c; bannerTime = Time.time; }
        void Text(string from, string body) { textFrom = from; textBody = body; textTime = Time.time; }

        void OnGUI()
        {
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 40, fontStyle = FontStyle.Bold };
                mid = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
                mid.normal.textColor = Color.white;
                small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, richText = true };
                small.normal.textColor = Color.white;
                obj = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 21, richText = true, wordWrap = true };
                obj.normal.textColor = Color.white;
            }

            // Fondu au noir pendant le changement de personnage
            if (fade > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (ShopMenu.IsOpen) return;

            // Grand titre (début, réussite, échec)
            float since = Time.time - bannerTime;
            if (since < 4.5f)
            {
                float a = Mathf.Clamp01(Mathf.Min(since * 4f, (4.5f - since) * 2f));
                GUI.color = new Color(0f, 0f, 0f, 0.55f * a);
                GUI.DrawTexture(new Rect(0, Screen.height * 0.28f - 8f, Screen.width, 90f), Texture2D.whiteTexture);
                big.normal.textColor = new Color(bannerColor.r, bannerColor.g, bannerColor.b, a);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, Screen.height * 0.28f, Screen.width, 46f), bannerTitle, big);
                mid.normal.textColor = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(0, Screen.height * 0.28f + 46f, Screen.width, 28f), bannerSub, mid);
            }

            // SMS du donneur de mission (en haut à droite)
            float ts2 = Time.time - textTime;
            if (ts2 < 11f && !Phone.IsOpen)
            {
                var r = new Rect(Screen.width - 400f, 90f, 380f, 120f);
                GUI.color = new Color(0.08f, 0.09f, 0.12f, 0.88f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.85f, 0.3f);
                GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x + 14f, r.y + 8f, r.width - 24f, 22f), "<b>✉ " + textFrom + "</b>", small);
                GUI.Label(new Rect(r.x + 14f, r.y + 30f, r.width - 24f, r.height - 34f), textBody, small);
            }

            // Objectif en bas de l'écran
            if (active != null && stepIdx < steps.Count && !PlayerHealth.Down)
            {
                var s = steps[stepIdx];
                string t = s.text;
                if (s.limit > 0f) t += $"   <color=#FF6A6A><b>{Mathf.CeilToInt(Mathf.Max(0f, s.limit - stepTime))} s</b></color>";
                if (enemies.Count > 0 && EnemiesLeft > 0 && t.Contains("limine") | t.Contains("hasse")) t += $"   ({EnemiesLeft} restants)";
                if (stayTime > 0f && t.Contains("Piratage")) t += $"   {Mathf.RoundToInt(Mathf.Clamp01(stayTime / 8f) * 100f)} %";
                var r = new Rect(Screen.width * 0.2f, Screen.height - 130f, Screen.width * 0.6f, 56f);
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(r, t, obj);
            }
            else if (active == null && startMarker != null && startMarker.activeSelf)
            {
                // Près d'un repère de mission
                var next = NextFor(Current);
                if (next != null && Flat(Me - next.start()).magnitude < 14f)
                {
                    string t = Wanted.Stars > 0 ? "Sème la police pour lancer la mission."
                             : !armed ? $"Mission « <b>{next.title}</b> » : sors du cercle puis reviens-y pour la lancer."
                             : $"Mission « <b>{next.title}</b> » : avance dans le cercle.";
                    var r = new Rect(Screen.width * 0.2f, Screen.height - 130f, Screen.width * 0.6f, 40f);
                    GUI.color = new Color(0f, 0f, 0f, 0.5f);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(r, t, obj);
                }
            }
        }
    }

    /// <summary>Cercle lumineux au sol + flèche qui flotte : le repère d'une mission.</summary>
    public class MissionMarker : MonoBehaviour
    {
        public float radius = 1.6f;
        Transform ring, arrow;

        public static GameObject Create(Color c, float radius)
        {
            var go = new GameObject("Repère de mission");
            var m = go.AddComponent<MissionMarker>();
            m.radius = radius;
            var mat = VoxelKit.Glow(c, 3f);
            m.ring = new GameObject("Cercle").transform;
            m.ring.SetParent(go.transform, false);
            const int n = 18;
            for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.PI * 2f / n;
                var seg = VoxelKit.Cube("Arc", m.ring, new Vector3(Mathf.Cos(a), 0.06f, Mathf.Sin(a)), new Vector3(0.36f, 0.08f, 0.1f), mat, false);
                seg.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
            }
            m.arrow = new GameObject("Fleche").transform;
            m.arrow.SetParent(go.transform, false);
            var l = VoxelKit.Cube("Gauche", m.arrow, new Vector3(-0.17f, 0.17f, 0f), new Vector3(0.14f, 0.55f, 0.14f), mat, false);
            l.transform.localRotation = Quaternion.Euler(0f, 0f, 40f);
            var r = VoxelKit.Cube("Droite", m.arrow, new Vector3(0.17f, 0.17f, 0f), new Vector3(0.14f, 0.55f, 0.14f), mat, false);
            r.transform.localRotation = Quaternion.Euler(0f, 0f, -40f);
            foreach (var rd in go.GetComponentsInChildren<Renderer>()) rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        void Update()
        {
            float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 4f);
            ring.localScale = new Vector3(radius * pulse, 1f, radius * pulse);
            ring.localRotation = Quaternion.Euler(0f, Time.time * 20f, 0f);
            arrow.localPosition = new Vector3(0f, 2.4f + 0.25f * Mathf.Sin(Time.time * 3f), 0f);
            arrow.localRotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
        }
    }

    /// <summary>Fait tourner un petit repère sur lui-même.</summary>
    public class Spin : MonoBehaviour
    {
        void Update() { transform.localRotation = Quaternion.Euler(45f, Time.time * 120f, 45f); }
    }
}
