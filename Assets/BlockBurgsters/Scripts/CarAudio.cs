using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Sons d'une voiture : moteur (qui monte en régime avec la vitesse),
    /// roulement des pneus, crissement pendant les dérapages, klaxon.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarAudio : MonoBehaviour
    {
        [Header("Moteur")]
        public float engineHz = 55f;          // note du moteur au ralenti (plus bas = plus gros moteur)
        public float engineRoughness = 0.3f;  // « grain » du moteur (une guimbarde fait plus de bruit)
        public float idlePitch = 0.8f;
        public float maxPitch = 2.4f;
        public float engineVolume = 0.55f;

        [Header("Klaxon")]
        public float hornLowHz = 400f, hornHighHz = 500f;

        CarController car;
        AudioSource engine, rolling, screech, horn;
        float engineLevel;   // 0 = coupé, 1 = allumé

        void Start()
        {
            car = GetComponent<CarController>();
            engine = SoundBank.AddLoop(gameObject, SoundBank.Engine(engineHz, engineRoughness), 0f, 5f, 90f);
            rolling = SoundBank.AddLoop(gameObject, SoundBank.Rolling(), 0f, 3f, 50f);
            screech = SoundBank.AddLoop(gameObject, SoundBank.Screech(), 0f, 5f, 110f);
            horn = SoundBank.AddLoop(gameObject, SoundBank.Horn(hornLowHz, hornHighHz), 0f, 6f, 140f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float speedRatio = Mathf.Clamp01(car.SpeedKmh / (car.maxSpeed * 3.6f));

            // Le moteur tourne quand quelqu'un est au volant, et s'éteint doucement sinon.
            engineLevel = Mathf.MoveTowards(engineLevel, car.HasDriver ? 1f : 0f, dt * (car.HasDriver ? 3f : 0.7f));
            float throttle = car.HasDriver ? Mathf.Abs(BBInput.Drive) : 0f;
            float targetPitch = idlePitch + speedRatio * (maxPitch - idlePitch) * 0.85f + throttle * 0.15f;
            if (car.IsBurningOut) targetPitch = maxPitch;  // on fait hurler le moteur
            engine.pitch = Mathf.Lerp(engine.pitch, targetPitch, dt * 4f);
            engine.volume = engineVolume * engineLevel * (0.55f + 0.45f * Mathf.Max(throttle, speedRatio));

            // Pneus
            rolling.volume = Mathf.Lerp(rolling.volume, Mathf.Clamp01(car.SpeedKmh / 60f) * 0.35f, dt * 5f);
            rolling.pitch = 0.8f + speedRatio * 0.6f;
            screech.volume = Mathf.Lerp(screech.volume, car.IsSkidding ? 0.45f : 0f, dt * (car.IsSkidding ? 12f : 6f));
            screech.pitch = 0.9f + speedRatio * 0.2f;

            // Klaxon (K au clavier, clic du stick droit à la manette)
            horn.volume = car.HasDriver && BBInput.Horn ? 0.5f : 0f;
        }
    }
}
