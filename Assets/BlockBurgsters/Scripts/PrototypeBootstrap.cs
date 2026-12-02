using UnityEngine;
using UnityEngine.Rendering;

namespace BlockBurgsters
{
    /// <summary>
    /// Construit tout le prototype au lancement du jeu (bouton Play) :
    /// le quartier, le soleil, le personnage, les voitures et la caméra.
    /// Mets ce script sur un objet vide de la scène, c'est tout.
    /// </summary>
    public class PrototypeBootstrap : MonoBehaviour
    {
        [Header("Quartier")]
        [Tooltip("Change ce nombre pour obtenir un autre quartier.")]
        public int seed = 2026;
        [Tooltip("Nombre de pâtés de maisons de chaque côté (5 = 5x5). Centre-ville en tours, quartiers plus bas autour.")]
        public int citySize = 5;
        int blocksPerSide => Mathf.Max(3, citySize);
        public float blockSize = 32f;
        public float roadWidth = 10f;
        [Tooltip("Hauteur des collines (0 = ville plate, 1 = normal, 2 = très vallonné).")]
        [Range(0f, 2f)] public float hills = 1f;

        [Header("Habitants")]
        public int npcCars = 22;
        public int npcPedestrians = 55;

        void Awake()
        {
            Random.InitState(seed);
            roadWidth = Mathf.Max(roadWidth, 14f);   // des rues larges : deux voies et une file de stationnement de chaque côté
            GameSettings.Load();   // sensibilités, vidéo, touches
            SaveGame.Load();   // argent, armes, munitions et voitures du garage de la dernière partie
            SetupLighting();
            var city = new GameObject("Blockburg").transform;
            CityTerrain.Amplitude = hills;
            float pitch = blockSize + roadWidth;
            float total = blocksPerSide * pitch + roadWidth;
            CityGrid.Setup(blocksPerSide, blockSize, roadWidth);   // les rues (pâtés de tailles variées)
            Island.Plan(total, hills);   // le contour de l'île, la mer et le massif (avant de construire quoi que ce soit)
            CoastRoads.Plan();           // les routes hors de la ville (pour ne rien poser dessus)
            var builder = new CityBuilder(city, blocksPerSide, blockSize, roadWidth);
            builder.Build();
            ParkedCars.CityCurbs(city, roadWidth);   // les places de stationnement le long des trottoirs
            Island.Build(city, total);   // la plage, l'océan et les îlots au loin
            Properties.RefreshSigns();   // panneaux « À VENDRE » / « À TOI »
            gameObject.AddComponent<Robbery>();

            // Dylan sur le trottoir, ses deux voitures garées le long du trottoir (hors de la voie des PNJ)
            Vector3 spawn = new Vector3(roadWidth + 1.5f, 0f, roadWidth + 6f);
            var player = CharacterFactory.CreateDylan(CityTerrain.OnGround(spawn, 0.4f));
            float parkX = roadWidth - ParkedCars.BayOffset;     // dans la file de stationnement
            CarFactory.CreateSportsCar(CityTerrain.OnGround(new Vector3(parkX, 0f, roadWidth + 4f), 0.6f), 0f);
            CarFactory.CreateOldCar(CityTerrain.OnGround(new Vector3(parkX, 0f, roadWidth + 12f), 0.6f), 0f);
            // …sa moto et son vélo un peu plus loin
            CarFactory.CreateMoto(CityTerrain.OnGround(new Vector3(parkX + 0.4f, 0f, roadWidth + 25f), 0.6f), 0f);   // (après le garage, pour ne pas bloquer son entrée)
            CarFactory.CreateBicycle(CityTerrain.OnGround(new Vector3(parkX + 0.5f, 0f, roadWidth + 28f), 0.6f), 0f);

            // L'aéroport, sur son île au nord-est : avions et hélicoptère
            Airfield.Build(city);
            CoastRoads.Build(city);   // la Corniche autour de l'île, le rond-point, les impasses

            // La vie de la ville : feux, voitures PNJ, passants
            var traffic = gameObject.AddComponent<TrafficSystem>();
            traffic.Setup(blocksPerSide, blockSize, roadWidth, builder.Reserved);
            traffic.BuildLights(city);
            traffic.BuildWalkGraph();
            traffic.SpawnCars(npcCars);
            gameObject.AddComponent<Transit>().Build(city, traffic);   // bus, abribus, métro
            traffic.SpawnPedestrians(npcPedestrians);

            SetupCamera(player.transform);
            gameObject.AddComponent<PrototypeHUD>();
            gameObject.AddComponent<ShopMenu>();
            gameObject.AddComponent<PoliceManager>();
            gameObject.AddComponent<CityAmbience>();
            gameObject.AddComponent<DayNight>();
            gameObject.AddComponent<MiniMap>();
            gameObject.AddComponent<Career>();   // missions de Dylan et Victor, changement de personnage
            gameObject.AddComponent<Phone>();
            gameObject.AddComponent<GameMenu>();
            gameObject.AddComponent<ParkedCars>();   // les voitures garées apparaissent autour du joueur
        }

        float nextSave;

        void Update()
        {
            // Sauvegarde automatique : 5 s après un changement, et de toute façon toutes les 20 s (avec l'endroit où l'on est)
            if (Time.unscaledTime > nextSave && (SaveGame.Dirty || Time.unscaledTime - SaveGame.LastSaveTime > 20f))
            {
                nextSave = Time.unscaledTime + 5f;
                SaveGame.Save();
            }
            // F9 : recommencer à zéro (argent de départ, aucune arme, garage vide)
            if (BBInput.ErasePressed)
            {
                SaveGame.Erase();
                SaveGame.Load();
                if (Career.I != null) Career.I.OnSaveReloaded();
            }
        }

        void OnApplicationQuit() { SaveGame.Save(); }
        void OnApplicationPause(bool paused) { if (paused) SaveGame.Save(); }
        void OnApplicationFocus(bool focus) { if (!focus && Time.timeSinceLevelLoad > 5f) SaveGame.Save(); }

        void SetupLighting()
        {
            // Soleil chaud de fin d'après-midi
            var sun = FindFirstObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional)
            {
                sun = new GameObject("Soleil").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.color = VoxelKit.Hex("#FFF1DC");
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            // Lumière ambiante bleutée : des ombres colorées plutôt que noires (voir la DA).
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = VoxelKit.Hex("#9CC8FF");
            RenderSettings.ambientEquatorColor = VoxelKit.Hex("#D9C8F0");
            RenderSettings.ambientGroundColor = VoxelKit.Hex("#7A8CA8");

            // Brouillard léger pour la profondeur
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = VoxelKit.Hex("#CFE3FF");
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 220f;
        }

        void SetupCamera(Transform target)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                camera = new GameObject("Main Camera").AddComponent<Camera>();
                camera.tag = "MainCamera";
                camera.gameObject.AddComponent<AudioListener>();
            }
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2500f;   // on voit les îlots et l'horizon
            camera.fieldOfView = 65f;
            var tpc = camera.GetComponent<ThirdPersonCamera>();
            if (tpc == null) tpc = camera.gameObject.AddComponent<ThirdPersonCamera>();
            tpc.target = target;
        }
    }
}
