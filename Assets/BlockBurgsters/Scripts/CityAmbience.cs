using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Ambiance sonore de la ville : rumeur de la circulation en fond,
    /// et de temps en temps un klaxon lointain, une voiture qui passe, des oiseaux.
    /// </summary>
    public class CityAmbience : MonoBehaviour
    {
        public float rumbleVolume = 0.22f;
        public Vector2 eventDelay = new Vector2(2.5f, 7f);   // secondes entre deux sons d'ambiance

        AudioSource rumble;
        float nextEvent;
        Transform listener;

        void Start()
        {
            rumble = gameObject.AddComponent<AudioSource>();
            rumble.clip = SoundBank.TrafficRumble();
            rumble.loop = true;
            rumble.volume = rumbleVolume;
            rumble.spatialBlend = 0f;   // partout pareil (son « d'ambiance »)
            rumble.Play();
            nextEvent = Time.time + 2f;
        }

        void Update()
        {
            if (listener == null)
            {
                var l = FindFirstObjectByType<AudioListener>();
                if (l == null) return;
                listener = l.transform;
            }
            if (Time.time < nextEvent) return;
            nextEvent = Time.time + Random.Range(eventDelay.x, eventDelay.y);

            // Un son quelque part autour du joueur
            Vector2 dir = Random.insideUnitCircle.normalized;
            float r = Random.value;
            if (r < 0.35f)
            {
                Vector3 p = listener.position + new Vector3(dir.x, 0, dir.y) * Random.Range(10f, 25f) + Vector3.up * 4f;
                SoundBank.PlayAt(SoundBank.Bird(Random.Range(0, 3)), p, 0.35f, Random.Range(0.9f, 1.2f));
            }
            else if (r < 0.65f)
            {
                Vector3 p = listener.position + new Vector3(dir.x, 0, dir.y) * Random.Range(30f, 60f);
                SoundBank.PlayAt(SoundBank.DistantHorn(), p, 0.5f, Random.Range(0.85f, 1.15f));
            }
            else
            {
                Vector3 p = listener.position + new Vector3(dir.x, 0, dir.y) * Random.Range(20f, 40f);
                SoundBank.PlayAt(SoundBank.CarPassBy(), p, 0.7f, Random.Range(0.8f, 1.2f));
            }
        }
    }
}
