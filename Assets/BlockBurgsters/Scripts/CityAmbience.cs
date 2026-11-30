using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Ambiance sonore de la ville : deux enregistrements de rue en boucle (fond de ville
    /// et circulation lointaine), joués partout pareil. Pas de klaxons ni de voitures
    /// imaginaires : ces sons viendront des vrais véhicules quand la ville aura des PNJ.
    /// </summary>
    public class CityAmbience : MonoBehaviour
    {
        public float backgroundVolume = 0.35f;
        public float trafficVolume = 0.25f;

        void Start()
        {
            var bg = SoundBank.Rec("ville_fond");
            var traffic = SoundBank.Rec("ville_circulation");
            if (bg == null && traffic == null) bg = SoundBank.TrafficRumble();   // son de secours
            if (bg != null) Play(bg, backgroundVolume);
            if (traffic != null) Play(traffic, trafficVolume);
        }

        void Play(AudioClip clip, float volume)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = volume;
            src.spatialBlend = 0f;   // son « d'ambiance », sans position
            src.Play();
            src.time = Random.Range(0f, clip.length * 0.9f);
        }
    }
}
