using UnityEngine;
using UnityEngine.Rendering;

namespace BlockBurgsters
{
    public enum Weather { Beau, Nuageux, Pluie, Orage }

    /// <summary>
    /// Cycle jour / nuit et météo de Blockburg :
    /// - une journée dure 24 minutes (1 minute réelle = 1 heure de jeu) ;
    /// - le jour est « acidulé », la nuit bleu nuit avec les néons qui éclatent et les fenêtres qui s'allument ;
    /// - le temps change de lui-même : beau, nuageux, pluie (routes mouillées qui brillent), orage (éclairs et tonnerre).
    /// Touches : F6 avance de 3 heures, F7 change la météo.
    /// </summary>
    public class DayNight : MonoBehaviour
    {
        public static DayNight I { get; private set; }

        [Tooltip("Heure de départ (0-24).")]
        public float startHour = 16.5f;
        [Tooltip("Durée d'une journée complète, en minutes réelles.")]
        public float dayMinutes = 24f;

        /// <summary>Heure du jeu (0..24).</summary>
        public float Hour { get; private set; }
        /// <summary>Nombre de jours écoulés depuis le début de la partie.</summary>
        public int Day { get; private set; }
        /// <summary>Heures de jeu écoulées depuis le début (pour les délais : braquages…).</summary>
        public float TotalHours => Day * 24f + Hour;
        /// <summary>Minuit : un nouveau jour commence (recettes des propriétés…).</summary>
        public static event System.Action NewDay;

        /// <summary>Faire passer le temps (dormir à la planque, F6).</summary>
        public void Advance(float hours)
        {
            Hour += hours;
            while (Hour >= 24f) { Hour -= 24f; Day++; nextWeatherHour -= 24f; NewDay?.Invoke(); }
        }
        /// <summary>0 = plein jour, 1 = pleine nuit.</summary>
        public float Night { get; private set; }
        public Weather Current { get; private set; } = Weather.Beau;
        public string Clock => $"{Mathf.FloorToInt(Hour):00}:{Mathf.FloorToInt((Hour % 1f) * 60f):00}";

        Light sun, moon;
        float cloud, rain;                 // 0..1, suivent la météo en douceur
        float nextWeatherHour;
        ParticleSystem rainFx;
        AudioSource rainSound;
        float nextThunder = -1f, flash;
        Light headlight;
        Material asphalt, sidewalk;

        // Palettes
        static readonly Color DaySky = Hex("#9CC8FF"), DayEq = Hex("#D9C8F0"), DayGround = Hex("#7A8CA8");
        static readonly Color NightSky = Hex("#26305A"), NightEq = Hex("#2E2450"), NightGround = Hex("#141828");
        static readonly Color DuskTint = Hex("#FF9A6B");
        static readonly Color DayFog = Hex("#CFE3FF"), NightFog = Hex("#151A33"), RainFog = Hex("#8E99AA");

        void Awake()
        {
            I = this;
            Hour = startHour;
            if (SaveGame.TryTime(out float h, out int d)) { Hour = Mathf.Repeat(h, 24f); Day = Mathf.Max(0, d); }   // on reprend à l'heure de la dernière partie
            nextWeatherHour = Hour + Random.Range(2f, 5f);
        }

        void Start()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional && sun == null) sun = l;
            if (sun != null) RenderSettings.sun = sun;
            // Copie du ciel pour pouvoir l'assombrir la nuit sans toucher au fichier d'origine
            if (RenderSettings.skybox != null) RenderSettings.skybox = new Material(RenderSettings.skybox);
            moon = new GameObject("Lune").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Hex("#8FA8FF");
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.5f;
            moon.transform.rotation = Quaternion.Euler(55f, 140f, 0f);
            asphalt = VoxelKit.Solid(Hex("#4A4E57"), 0.3f);
            sidewalk = VoxelKit.Solid(Hex("#C9CCD3"));
            BuildRain();
        }

        static Color Hex(string h) => VoxelKit.Hex(h);

        void Update()
        {
            if (BBInput.TimeSkipPressed) Advance(3f);
            if (BBInput.WeatherPressed) SetWeather((Weather)(((int)Current + 1) % 4));

            Advance(Time.deltaTime * 24f / (dayMinutes * 60f));
            if (Hour >= nextWeatherHour) RandomWeather();

            // Météo en douceur
            float wantCloud = Current == Weather.Beau ? 0f : Current == Weather.Nuageux ? 0.6f : 1f;
            float wantRain = Current == Weather.Pluie ? 0.7f : Current == Weather.Orage ? 1f : 0f;
            cloud = Mathf.MoveTowards(cloud, wantCloud, Time.deltaTime * 0.05f);
            rain = Mathf.MoveTowards(rain, wantRain, Time.deltaTime * 0.06f);

            // Soleil : se lève à 6 h, au zénith à midi, se couche à 18 h
            float angle = (Hour - 6f) / 24f * 360f;
            float elev = Mathf.Sin(angle * Mathf.Deg2Rad);            // >0 le jour
            Night = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.22f, elev));
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(elev) / 0.3f) * (1f - cloud * 0.7f);   // lumière orangée au lever / coucher

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(0f, -35f, 0f) * Quaternion.Euler(angle, 0f, 0f);
                sun.intensity = Mathf.Clamp01(elev * 4f) * 1.3f * (1f - cloud * 0.55f);
                sun.color = Color.Lerp(Hex("#FFF1DC"), Hex("#FFB070"), dusk);
                sun.shadowStrength = 0.75f * (1f - cloud * 0.6f);
                sun.enabled = sun.intensity > 0.01f;
            }
            moon.intensity = Night * 0.32f * (1f - cloud * 0.5f);
            moon.enabled = moon.intensity > 0.01f;

            // Lumière ambiante et brouillard
            float grey = cloud * 0.5f;
            Color sky = Color.Lerp(Color.Lerp(DaySky, Hex("#AEB6C4"), grey), NightSky, Night);
            sky = Color.Lerp(sky, DuskTint, dusk * 0.25f);
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(DayEq, Hex("#B9BCC6"), grey), NightEq, Night);
            RenderSettings.ambientGroundColor = Color.Lerp(DayGround, NightGround, Night);
            Color fog = Color.Lerp(Color.Lerp(DayFog, RainFog, Mathf.Max(grey, rain * 0.8f)), NightFog, Night);
            RenderSettings.fogColor = Color.Lerp(fog, DuskTint, dusk * 0.2f);
            // Brouillard lointain : on voit l'océan et les îlots jusqu'à l'horizon (moins la nuit et sous la pluie)
            RenderSettings.fogStartDistance = Mathf.Lerp(140f, 25f, rain);
            RenderSettings.fogEndDistance = Mathf.Lerp(1400f, 160f, Mathf.Max(rain, Night * 0.45f));
            // Sous l'eau : tout devient bleu-vert et on ne voit pas loin
            var camNow = Camera.main;
            if (camNow != null && camNow.transform.position.y < Island.SeaLevel - 0.05f)
            {
                RenderSettings.fogColor = Color.Lerp(Hex("#1C8FA6"), Hex("#06222E"), Night * 0.8f);
                RenderSettings.fogStartDistance = 0f;
                RenderSettings.fogEndDistance = 38f;
            }
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(1.3f, 0.5f, Night) * (1f - cloud * 0.35f) + flash * 2f);

            // Néons plus éclatants la nuit, fenêtres allumées
            float glow = 1f + Night * 1.2f;
            foreach (var (mat, e) in VoxelKit.GlowMaterials)
                if (mat != null) mat.SetColor("_EmissionColor", e * glow);
            foreach (var (mat, c) in VoxelKit.LitFacades)
                if (mat != null) mat.SetColor("_EmissionColor", c * (Night * 1.4f));

            // Routes mouillées qui brillent sous la pluie
            float wet = Mathf.Clamp01(rain * 1.3f);
            if (asphalt != null) asphalt.SetFloat("_Smoothness", Mathf.Lerp(0.3f, 0.85f, wet));
            if (sidewalk != null) sidewalk.SetFloat("_Smoothness", Mathf.Lerp(0.15f, 0.6f, wet));

            UpdateRain();
            UpdateThunder();
            UpdateHeadlight();
        }

        public void SetWeather(Weather w)
        {
            Current = w;
            nextWeatherHour = Hour + Random.Range(3f, 6f);
            if (nextWeatherHour >= 24f) nextWeatherHour -= 24f;
        }

        void RandomWeather()
        {
            float r = Random.value;
            SetWeather(r < 0.5f ? Weather.Beau : r < 0.75f ? Weather.Nuageux : r < 0.93f ? Weather.Pluie : Weather.Orage);
        }

        // ---------- Pluie ----------

        void BuildRain()
        {
            var go = new GameObject("Pluie");
            rainFx = go.AddComponent<ParticleSystem>();
            rainFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rainFx.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 0f;
            main.startSize = 0.03f;
            main.maxParticles = 6000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.75f, 0.82f, 0.95f, 0.55f);
            main.gravityModifier = 0f;
            var vel = rainFx.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-22f);
            vel.z = new ParticleSystem.MinMaxCurve(0.5f);
            var shape = rainFx.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 1f, 50f);
            var emission = rainFx.emission;
            emission.rateOverTime = 0f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.04f;
            rend.lengthScale = 1f;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rainFx.Play();

            var clip = SoundBank.Rec("pluie");
            if (clip != null)
            {
                rainSound = SoundBank.AddLoop(gameObject, clip, 0f, 1f, 5f);
                rainSound.spatialBlend = 0f;
            }
        }

        void UpdateRain()
        {
            var cam = Camera.main;
            if (cam == null || rainFx == null) return;
            rainFx.transform.position = cam.transform.position + Vector3.up * 16f + cam.transform.forward * 8f;
            var emission = rainFx.emission;
            emission.rateOverTime = rain * 5000f;
            if (rainSound != null) rainSound.volume = rain * 0.7f;
        }

        // ---------- Orage ----------

        void UpdateThunder()
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
            if (Current != Weather.Orage || rain < 0.6f) { nextThunder = -1f; return; }
            if (nextThunder < 0f) nextThunder = Time.time + Random.Range(6f, 15f);
            if (Time.time < nextThunder) return;
            nextThunder = Time.time + Random.Range(8f, 22f);
            flash = 1f;
            StartCoroutine(Lightning());
        }

        System.Collections.IEnumerator Lightning()
        {
            // Double éclair, puis le tonnerre qui arrive un peu après
            var l = new GameObject("Eclair").AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = Hex("#DDE6FF");
            l.shadows = LightShadows.None;
            l.transform.rotation = Quaternion.Euler(70f, Random.Range(0f, 360f), 0f);
            for (int k = 0; k < 2; k++)
            {
                l.intensity = 2.2f;
                yield return new WaitForSeconds(0.07f);
                l.intensity = 0f;
                yield return new WaitForSeconds(0.09f);
            }
            Destroy(l.gameObject);
            yield return new WaitForSeconds(Random.Range(0.4f, 1.8f));
            var clip = SoundBank.Rec(Random.value < 0.5f ? "tonnerre" : "tonnerre_2") ?? SoundBank.Rec("tonnerre");
            if (clip != null && Camera.main != null) SoundBank.PlayAt(clip, Camera.main.transform.position, 0.9f, Random.Range(0.9f, 1.05f), 0f);
        }

        // ---------- Phares la nuit (voiture du joueur) ----------

        void UpdateHeadlight()
        {
            var pc = FindPlayer();
            var car = pc != null ? pc.CurrentCar : null;
            bool on = car != null && !car.IsAircraft && car.kind != VehicleKind.Bicycle && (Night > 0.4f || rain > 0.5f);
            if (headlight != null && (!on || headlight.transform.parent != car.transform)) { Destroy(headlight.gameObject); headlight = null; }
            if (on && headlight == null)
            {
                headlight = new GameObject("Phares").AddComponent<Light>();
                headlight.transform.SetParent(car.transform, false);
                headlight.transform.localPosition = new Vector3(0f, 0.9f, 2.2f);
                headlight.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                headlight.type = LightType.Spot;
                headlight.range = 45f;
                headlight.spotAngle = 70f;
                headlight.intensity = 18f;
                headlight.color = Hex("#FFF4DC");
                headlight.shadows = LightShadows.None;
            }
        }

        PlayerController player;
        PlayerController FindPlayer()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            return player;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { I = null; }
    }
}
