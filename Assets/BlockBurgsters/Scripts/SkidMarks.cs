using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Traces de gomme laissées par les pneus (burn, frein à main, dérapage).
    /// Chaque trace reste ~20 secondes, puis s'efface en douceur.
    /// </summary>
    public class SkidMarks : MonoBehaviour
    {
        public static float lifetime = 20f;     // durée de vie d'une trace (secondes)
        public static float fadeTime = 4f;      // durée de l'effacement à la fin
        public static int maxMarks = 1500;      // au-delà, les plus vieilles disparaissent

        struct Mark { public Renderer renderer; public float born; }

        static SkidMarks instance;
        static Material material;
        static readonly Color rubber = new Color(0.08f, 0.08f, 0.09f, 0.85f);
        readonly Queue<Mark> marks = new Queue<Mark>();
        MaterialPropertyBlock block;

        static SkidMarks Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameObject("Traces de pneus").AddComponent<SkidMarks>();
                    instance.block = new MaterialPropertyBlock();
                    material = VoxelKit.Glass(Color.black, rubber.a); // matériau transparent pour le fondu
                }
                return instance;
            }
        }

        /// <summary>Pose un morceau de trace entre deux points au sol.</summary>
        public static void AddSegment(Vector3 from, Vector3 to, float width)
        {
            Vector3 d = to - from;
            d.y = 0f;
            float length = d.magnitude;
            if (length < 0.02f) return;
            var self = Instance;

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.name = "Trace";
            go.transform.SetParent(self.transform, false);
            go.transform.position = (from + to) * 0.5f + Vector3.up * 0.012f;
            // Quad à plat, orienté dans le sens du mouvement
            go.transform.rotation = Quaternion.LookRotation(Vector3.down, d.normalized);
            go.transform.localScale = new Vector3(width, length + 0.03f, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            self.SetAlpha(r, rubber.a);

            self.marks.Enqueue(new Mark { renderer = r, born = Time.time });
            while (self.marks.Count > maxMarks) Destroy(self.marks.Dequeue().renderer.gameObject);
        }

        void SetAlpha(Renderer r, float a)
        {
            var c = rubber;
            c.a = a;
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }

        void Update()
        {
            float now = Time.time;
            // Les plus vieilles sont devant la file : on retire celles qui ont fini leur temps.
            while (marks.Count > 0 && now - marks.Peek().born > lifetime)
                Destroy(marks.Dequeue().renderer.gameObject);
            // Fondu des traces en fin de vie
            foreach (var m in marks)
            {
                float age = now - m.born;
                if (age < lifetime - fadeTime) break; // les suivantes sont plus jeunes
                SetAlpha(m.renderer, rubber.a * Mathf.Clamp01((lifetime - age) / fadeTime));
            }
        }
    }
}
