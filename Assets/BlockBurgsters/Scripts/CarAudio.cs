using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Sons d'une voiture, à partir de vrais enregistrements :
    /// - moteur : deux boucles (ralenti et en charge) mélangées selon le régime (tours/minute),
    ///   avec une boîte de vitesses simulée (le régime chute à chaque passage de rapport) ;
    /// - roulement des pneus sur la route, crissement pendant les dérapages, klaxon.
    /// Si un enregistrement manque, on retombe sur les sons de synthèse.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarAudio : MonoBehaviour
    {
        [Header("Moteur (enregistrements dans Resources/Sons)")]
        public string idleClip = "moteur_sport_ralenti";
        public string driveClip = "moteur_sport_regime";
        public float idleClipRpm = 900f;     // régime auquel la boucle « ralenti » a été enregistrée
        public float driveClipRpm = 2000f;   // régime auquel la boucle « en charge » a été enregistrée
        public float idleRpm = 900f;
        public float maxRpm = 5200f;
        public int gears = 5;
        public float engineVolume = 0.6f;

        [Header("Klaxon")]
        public float hornPitch = 1f;

        [Header("Sons de secours (synthèse)")]
        public float engineHz = 55f;
        public float engineRoughness = 0.3f;
        public float hornLowHz = 400f, hornHighHz = 500f;

        CarController car;
        AudioSource idle, drive, rolling, screech, horn;
        float engineLevel;   // 0 = coupé, 1 = allumé
        float rpm;
        bool recorded;

        public float Rpm => rpm;

        void Start()
        {
            car = GetComponent<CarController>();
            var idleRec = SoundBank.Rec(idleClip);
            var driveRec = SoundBank.Rec(driveClip);
            recorded = idleRec != null && driveRec != null;
            if (!recorded)
            {
                // Pas d'enregistrement : un seul son de synthèse pour les deux couches.
                idleRec = driveRec = SoundBank.Engine(engineHz, engineRoughness);
                idleClipRpm = driveClipRpm = idleRpm;
            }
            idle = SoundBank.AddLoop(gameObject, idleRec, 0f, 5f, 90f);
            drive = SoundBank.AddLoop(gameObject, driveRec, 0f, 6f, 110f);
            drive.time = Random.Range(0f, driveRec.length * 0.9f);   // deux voitures ne sonnent pas en même temps

            rolling = SoundBank.AddLoop(gameObject, SoundBank.RecOr("pneus_roulement", SoundBank.Rolling), 0f, 3f, 50f);
            rolling.time = Random.Range(0f, rolling.clip.length * 0.9f);
            screech = SoundBank.AddLoop(gameObject, SoundBank.RecOr("pneus_crissement", SoundBank.Screech), 0f, 6f, 120f);
            horn = SoundBank.AddLoop(gameObject, SoundBank.RecOr("klaxon", () => SoundBank.Horn(hornLowHz, hornHighHz)), 0f, 6f, 140f);
            horn.pitch = hornPitch;
            rpm = idleRpm;
        }

        /// <summary>Régime visé selon la vitesse, avec des rapports de boîte.</summary>
        float TargetRpm(float speedRatio, float throttle)
        {
            if (car.IsBurningOut)
                return maxRpm * (0.9f + 0.05f * Mathf.Sin(Time.time * 9f));   // le moteur hurle

            float span = 1f / gears;
            int g = Mathf.Min(Mathf.FloorToInt(speedRatio / span), gears - 1);
            float within = Mathf.Clamp01((speedRatio - g * span) / span);
            // En 1re on part du ralenti, aux rapports suivants on repart à ~45 % du régime max.
            float low = g == 0 ? 0f : 0.45f;
            float frac = Mathf.Lerp(low, 1f, within);
            float r = Mathf.Lerp(idleRpm, maxRpm, frac);
            // À l'arrêt, l'accélérateur fait monter un peu le régime.
            if (speedRatio < 0.05f) r = Mathf.Max(r, Mathf.Lerp(idleRpm, maxRpm * 0.45f, throttle));
            return r;
        }

        void Update()
        {
            // Sécurité : si le code a été rechargé en pleine partie, on recrée les sources sonores.
            if (idle == null || drive == null) { Start(); if (idle == null) return; }
            float dt = Time.deltaTime;
            float speedRatio = Mathf.Clamp01(car.SpeedKmh / (car.maxSpeed * 3.6f));

            // Le moteur tourne quand quelqu'un est au volant, et s'éteint doucement sinon.
            engineLevel = Mathf.MoveTowards(engineLevel, car.HasDriver ? 1f : 0f, dt * (car.HasDriver ? 3f : 0.7f));
            float throttle = car.HasDriver ? Mathf.Clamp01(Mathf.Abs(BBInput.Drive)) : 0f;

            float target = car.HasDriver ? TargetRpm(speedRatio, throttle) : idleRpm;
            // Le régime monte vite et redescend un peu plus lentement (passages de rapports).
            rpm = Mathf.Lerp(rpm, target, dt * (target > rpm ? 5f : 8f));

            // Les deux couches suivent le régime ; on passe de l'une à l'autre en fondu.
            idle.pitch = Mathf.Clamp(rpm / idleClipRpm, 0.5f, 3f);
            drive.pitch = Mathf.Clamp(rpm / driveClipRpm, 0.4f, 3f);
            float mix = Mathf.InverseLerp(idleRpm * 1.05f, Mathf.Max(driveClipRpm, idleRpm * 1.6f), rpm);
            float load = Mathf.Lerp(0.65f, 1f, Mathf.Max(throttle, car.IsBurningOut ? 1f : 0f));   // pied levé = plus doux
            idle.volume = engineVolume * engineLevel * Mathf.Cos(mix * Mathf.PI * 0.5f);
            drive.volume = engineVolume * engineLevel * Mathf.Sin(mix * Mathf.PI * 0.5f) * load;

            // Pneus
            rolling.volume = Mathf.Lerp(rolling.volume, Mathf.Clamp01(car.SpeedKmh / 80f) * 0.5f, dt * 5f);
            rolling.pitch = 0.85f + speedRatio * 0.35f;
            screech.volume = Mathf.Lerp(screech.volume, car.IsSkidding ? 0.6f : 0f, dt * (car.IsSkidding ? 12f : 6f));
            screech.pitch = 0.95f + speedRatio * 0.1f;

            // Klaxon (K au clavier, clic du stick droit à la manette)
            horn.volume = car.HasDriver && BBInput.Horn ? 0.6f : 0f;
        }
    }
}
