using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Le relief de la ville : des collines douces (côtes et descentes d'environ 10° au plus).
    /// Tout le monde demande la hauteur du sol ici : routes, trottoirs, bâtiments, PNJ…
    /// Change Amplitude pour une ville plus ou moins vallonnée (0 = toute plate).
    /// </summary>
    public static class CityTerrain
    {
        public static float Amplitude = 1f;

        /// <summary>Hauteur du sol (route) au point (x, z), en mètres.</summary>
        public static float Height(float x, float z)
        {
            float h = Raw(x, z) + Island.Mountain(x, z);   // collines de la ville + massif de l'île
            h = Island.Gorge(x, z, h);                        // le ravin de l'Est et le plateau des Hauts
            h = Island.Flatten(x, z, h);                      // les petites villes et les villages, sur du plat
            h = Highways.Shape(x, z, h);                      // talus et tranchées des autoroutes
            if (flatZone.width > 0f)
            {
                // Zone aplanie (l'aérodrome) : le sol rejoint en douceur une hauteur constante
                float dx = Mathf.Max(flatZone.xMin - x, 0f, x - flatZone.xMax);
                float dz = Mathf.Max(flatZone.yMin - z, 0f, z - flatZone.yMax);
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                float w = 1f - Mathf.Clamp01(d / FlatBlend);
                w = w * w * (3f - 2f * w);
                h = Mathf.Lerp(h, flatHeight, w);
            }
            h = Mathf.Max(Island.Coast(x, z, h), Island.AirportHeight(x, z));      // plages, fond marin et île de l'aéroport
            return RoadGrade.Shape(x, z, h);                                       // terrassement des routes de l'île (pentes douces)
        }

        static float Raw(float x, float z)
        {
            float h = 2.6f * Mathf.Sin(x * 0.046f + 0.7f)
                    + 2.2f * Mathf.Sin(z * 0.052f + 1.9f)
                    + 1.1f * Mathf.Sin((x + z) * 0.031f + 0.3f);
            return h * Amplitude;
        }

        static Rect flatZone;
        static float flatHeight;
        const float FlatBlend = 25f;

        /// <summary>Aplanit le sol sur un rectangle (x, z) : pour la piste de l'aérodrome.</summary>
        public static void SetFlatZone(Rect zone)
        {
            flatZone = new Rect();
            flatHeight = Raw(zone.center.x, zone.center.y);
            flatZone = zone;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { flatZone = new Rect(); }

        public static float Height(Vector3 p) => Height(p.x, p.z);

        /// <summary>Le même point, posé sur le sol (+ un décalage vertical).</summary>
        public static Vector3 OnGround(Vector3 p, float offset = 0f)
        {
            p.y = Height(p.x, p.z) + offset;
            return p;
        }

        /// <summary>Direction « vers le haut » du sol (perpendiculaire à la pente).</summary>
        public static Vector3 Normal(float x, float z)
        {
            const float e = 0.5f;
            float dx = Height(x + e, z) - Height(x - e, z);
            float dz = Height(x, z + e) - Height(x, z - e);
            return new Vector3(-dx, 2f * e, -dz).normalized;
        }

        /// <summary>Rotation qui couche un objet plat sur la pente, tourné de yaw degrés.</summary>
        public static Quaternion Tilt(float x, float z, float yaw = 0f)
        {
            return Quaternion.FromToRotation(Vector3.up, Normal(x, z)) * Quaternion.Euler(0, yaw, 0);
        }

        /// <summary>Plus bas et plus haut point du sol sur un rectangle (x0,z0)-(x1,z1).</summary>
        public static void MinMax(float x0, float z0, float x1, float z1, out float min, out float max)
        {
            min = float.MaxValue; max = float.MinValue;
            for (int i = 0; i <= 4; i++)
            for (int j = 0; j <= 4; j++)
            {
                float h = Height(Mathf.Lerp(x0, x1, i / 4f), Mathf.Lerp(z0, z1, j / 4f));
                min = Mathf.Min(min, h); max = Mathf.Max(max, h);
            }
        }

        /// <summary>
        /// Fabrique une nappe qui suit le relief (route, herbe, dessus de trottoir), avec collision.
        /// offset : hauteur au-dessus du sol. skirt > 0 : ajoute des bords verticaux (bordure de trottoir)
        /// qui descendent de « skirt » mètres, avec le matériau skirtMat.
        /// </summary>
        public static GameObject Sheet(string name, Transform parent, float x0, float z0, float x1, float z1, float step,
                                       float offset, Material mat, bool collider, float skirt = 0f, Material skirtMat = null)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / step));
            int nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step));
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var top = new List<int>();
            for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = Mathf.Lerp(x0, x1, (float)i / nx), z = Mathf.Lerp(z0, z1, (float)j / nz);
                v.Add(new Vector3(x, Height(x, z) + offset, z));
                uv.Add(new Vector2(x, z));
            }
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                top.Add(a); top.Add(c); top.Add(b);
                top.Add(b); top.Add(c); top.Add(d);
            }

            var side = new List<int>();
            if (skirt > 0f)
            {
                // Les 4 bords, parcourus dans le sens qui fait regarder la face vers l'extérieur
                void Edge(Vector2 from, Vector2 to, int segments)
                {
                    for (int s = 0; s < segments; s++)
                    {
                        Vector2 p = Vector2.Lerp(from, to, (float)s / segments), q = Vector2.Lerp(from, to, (float)(s + 1) / segments);
                        int k = v.Count;
                        float hp = Height(p.x, p.y), hq = Height(q.x, q.y);
                        v.Add(new Vector3(p.x, hp + offset, p.y)); v.Add(new Vector3(q.x, hq + offset, q.y));
                        v.Add(new Vector3(p.x, hp + offset - skirt, p.y)); v.Add(new Vector3(q.x, hq + offset - skirt, q.y));
                        float len = (q - p).magnitude;
                        uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(len, 1)); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(len, 0));
                        side.Add(k); side.Add(k + 1); side.Add(k + 2);
                        side.Add(k + 1); side.Add(k + 3); side.Add(k + 2);
                    }
                }
                Edge(new Vector2(x0, z0), new Vector2(x1, z0), nx);   // côté sud (face vers -z)
                Edge(new Vector2(x1, z0), new Vector2(x1, z1), nz);   // est
                Edge(new Vector2(x1, z1), new Vector2(x0, z1), nx);   // nord
                Edge(new Vector2(x0, z1), new Vector2(x0, z0), nz);   // ouest
            }

            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = skirt > 0f ? 2 : 1;
            mesh.SetTriangles(top, 0);
            if (skirt > 0f) mesh.SetTriangles(side, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = skirt > 0f ? new[] { mat, skirtMat ?? mat } : new[] { mat };
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
            return go;
        }
    }
}
