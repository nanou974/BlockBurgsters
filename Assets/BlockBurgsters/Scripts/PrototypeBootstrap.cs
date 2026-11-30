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
        [Tooltip("Nombre de pâtés de maisons de chaque côté (3 = 3x3).")]
        public int blocksPerSide = 3;
        public float blockSize = 32f;
        public float roadWidth = 10f;

        void Awake()
        {
            Random.InitState(seed);
            SetupLighting();
            var city = new GameObject("Blockburg").transform;
            new CityBuilder(city, blocksPerSide, blockSize, roadWidth).Build();

            var player = CharacterFactory.CreateDylan(new Vector3(roadWidth * 0.5f + 3f, 0.2f, roadWidth * 0.5f + 2f));

            // Deux voitures : une sportive et une guimbarde.
            CarFactory.CreateSportsCar(new Vector3(roadWidth * 0.5f + 3f, 0.05f, roadWidth * 0.5f + 9f), 0f);
            CarFactory.CreateOldCar(new Vector3(roadWidth * 0.5f + 3f, 0.05f, roadWidth * 0.5f + 17f), 0f);

            SetupCamera(player.transform);
            gameObject.AddComponent<PrototypeHUD>();
            gameObject.AddComponent<CityAmbience>();
        }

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
            camera.farClipPlane = 400f;
            camera.fieldOfView = 65f;
            var tpc = camera.GetComponent<ThirdPersonCamera>();
            if (tpc == null) tpc = camera.gameObject.AddComponent<ThirdPersonCamera>();
            tpc.target = target;
        }
    }
}
