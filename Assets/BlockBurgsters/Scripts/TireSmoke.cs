using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>Petit nuage de fumée en voxels qui monte, grossit et disparaît.</summary>
    public class TireSmoke : MonoBehaviour
    {
        float life, maxLife;
        Vector3 drift;

        public static void Spawn(Vector3 position) => Spawn(position, VoxelKit.Hex("#E6E6EA"), 1f);

        /// <summary>Fumée d'une couleur donnée (noire pour un moteur qui va lâcher), plus ou moins grosse.</summary>
        public static void Spawn(Vector3 position, Color color, float scale)
        {
            float size = Random.Range(0.25f, 0.45f) * scale;
            var go = VoxelKit.Cube("Fumee", null, position + Random.insideUnitSphere * 0.15f, Vector3.one * size,
                                   color, false);
            go.transform.rotation = Random.rotation;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var s = go.AddComponent<TireSmoke>();
            s.maxLife = Random.Range(0.8f, 1.4f);
            s.drift = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.6f, 1.2f), Random.Range(-0.5f, 0.5f));
        }

        void Update()
        {
            life += Time.deltaTime;
            transform.position += drift * Time.deltaTime;
            transform.localScale *= 1f + 1.2f * Time.deltaTime;
            // rétrécit à la fin pour disparaître sans transparence
            if (life > maxLife * 0.6f) transform.localScale *= 1f - 4f * Time.deltaTime;
            if (life > maxLife) Destroy(gameObject);
        }
    }
}
