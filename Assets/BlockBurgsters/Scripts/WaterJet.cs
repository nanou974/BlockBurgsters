using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Geyser d'une bouche d'incendie cassée : une colonne d'eau qui monte,
    /// des gouttes (micro-voxels) qui retombent tout autour, une flaque qui s'étale
    /// et le bruit du jet. Disparaît quand la bouche d'incendie est réparée.
    /// </summary>
    public class WaterJet : MonoBehaviour
    {
        public float height = 6f;          // hauteur de la colonne
        public float spray = 3.5f;         // rayon d'arrosage autour
        public int dropsPerSecond = 70;

        struct Drop { public Transform t; public Vector3 v; }
        readonly List<Drop> drops = new List<Drop>();
        readonly Stack<Transform> pool = new Stack<Transform>();
        Transform column, puddle;
        float groundY, spawnAcc, puddleSize;
        Material waterMat, dropMat;

        public static WaterJet Create(Vector3 groundPoint)
        {
            var go = new GameObject("Geyser");
            go.transform.position = groundPoint;
            return go.AddComponent<WaterJet>();
        }

        void Start()
        {
            groundY = transform.position.y;
            waterMat = VoxelKit.Glass(VoxelKit.Hex("#8FD8FF"), 0.55f);
            dropMat = VoxelKit.Solid(VoxelKit.Hex("#BFEAFF"), 0.9f);

            column = VoxelKit.Cube("Colonne", transform, new Vector3(0, height / 2, 0), new Vector3(0.35f, height, 0.35f), waterMat, false).transform;
            column.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            puddle = VoxelKit.Cube("Flaque", transform, new Vector3(0, 0.015f, 0), new Vector3(0.1f, 0.01f, 0.1f),
                                   VoxelKit.Glass(VoxelKit.Hex("#4A86B8"), 0.5f), false).transform;

            SoundBank.AddLoop(gameObject, SoundBank.Water(), 0.5f, 4f, 60f);
        }

        void Update()
        {
            float dt = Time.deltaTime;

            // La colonne « bouillonne »
            float wobble = 1f + 0.15f * Mathf.Sin(Time.time * 17f) + 0.1f * Mathf.Sin(Time.time * 29f);
            float h = height * (0.92f + 0.08f * Mathf.Sin(Time.time * 5f));
            column.localScale = new Vector3(0.35f * wobble, h, 0.35f * wobble);
            column.localPosition = new Vector3(0, h / 2, 0);

            // Nouvelles gouttes, lancées depuis le haut de la colonne
            spawnAcc += dropsPerSecond * dt;
            while (spawnAcc >= 1f)
            {
                spawnAcc -= 1f;
                var t = pool.Count > 0 ? pool.Pop() : VoxelKit.Cube("Goutte", transform, Vector3.zero, Vector3.one * 0.12f, dropMat, false).transform;
                t.gameObject.SetActive(true);
                t.position = transform.position + Vector3.up * h * Random.Range(0.7f, 1f);
                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(0.3f, 1f);
                drops.Add(new Drop { t = t, v = new Vector3(dir.x * spray * 0.9f, Random.Range(0.5f, 3f), dir.y * spray * 0.9f) });
            }

            // Les gouttes retombent ; arrivées au sol, elles retournent dans la réserve
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.v += Physics.gravity * dt;
                d.t.position += d.v * dt;
                if (d.t.position.y <= groundY)
                {
                    d.t.gameObject.SetActive(false);
                    pool.Push(d.t);
                    drops.RemoveAt(i);
                    continue;
                }
                drops[i] = d;
            }

            // La flaque grandit jusqu'à couvrir la zone arrosée
            puddleSize = Mathf.MoveTowards(puddleSize, spray * 2.2f, dt * 0.6f);
            puddle.localScale = new Vector3(puddleSize, 0.01f, puddleSize);
        }
    }
}
