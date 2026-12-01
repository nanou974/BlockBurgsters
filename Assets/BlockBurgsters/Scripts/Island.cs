using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Blockburg est une île : une plage de sable tout autour, l'océan jusqu'à l'horizon,
    /// et quelques îlots au loin (palmiers, phare). Tomber à l'eau ramène sur la plage.
    /// </summary>
    public static class Island
    {
        public const float Margin = 100f;      // l'herbe s'arrête à 100 m de la ville
        public const float BeachWidth = 46f;   // largeur de la plage (jusqu'au fond de la mer)
        public static float SeaLevel { get; private set; } = -10f;
        public static float Total { get; private set; }
        public static Vector3 Center => new Vector3(Total / 2f, 0f, Total / 2f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { SeaLevel = -10f; }

        public static void Build(Transform parent, float total)
        {
            Total = total;
            // Le niveau de la mer : juste sous le point le plus bas de l'île (rien n'est inondé)
            float min = 999f;
            for (float x = -Margin; x <= total + Margin; x += 5f)
            for (float z = -Margin; z <= total + Margin; z += 5f)
                min = Mathf.Min(min, CityTerrain.Height(x, z));
            SeaLevel = min - 0.8f;

            var root = new GameObject("Ile et ocean").transform;
            root.SetParent(parent, false);
            BuildBeach(root, total);
            BuildOcean(root);
            BuildIslets(root);
            root.gameObject.AddComponent<Ocean>();
        }

        /// <summary>Distance du bord de l'herbe au large, irrégulière (criques et pointes).</summary>
        static float CoastWidth(float angle) =>
            BeachWidth + 9f * Mathf.Sin(angle * 3f + 0.8f) + 5f * Mathf.Sin(angle * 7f + 2.1f) + 3f * Mathf.Sin(angle * 13f);

        static void BuildBeach(Transform root, float total)
        {
            // Le bord de l'herbe, parcouru tout autour, tous les 3 m
            float a = -Margin, b = total + Margin;
            var edge = new List<Vector2>();
            void Side(Vector2 from, Vector2 to)
            {
                int n = Mathf.CeilToInt((to - from).magnitude / 3f);
                for (int s = 0; s < n; s++) edge.Add(Vector2.Lerp(from, to, (float)s / n));
            }
            Side(new Vector2(a, a), new Vector2(b, a));
            Side(new Vector2(b, a), new Vector2(b, b));
            Side(new Vector2(b, b), new Vector2(a, b));
            Side(new Vector2(a, b), new Vector2(a, a));

            const int Rows = 10;
            Vector2 c = new Vector2(total / 2f, total / 2f);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            foreach (var p in edge)
            {
                Vector2 dir = (p - c).normalized;
                float w = CoastWidth(Mathf.Atan2(dir.y, dir.x));
                float hIn = CityTerrain.Height(p.x, p.y) - 0.06f;
                for (int k = 0; k <= Rows; k++)
                {
                    float t = (float)k / Rows;
                    Vector2 q = p + dir * (w * t);
                    float h;
                    if (t < 0.62f) h = Mathf.Lerp(hIn, SeaLevel + 0.35f, Mathf.SmoothStep(0f, 1f, t / 0.62f));
                    else h = Mathf.Lerp(SeaLevel + 0.35f, SeaLevel - 4f, (t - 0.62f) / 0.38f);
                    v.Add(new Vector3(q.x, h, q.y));
                    uv.Add(q);
                }
            }
            var tris = new List<int>();
            int count = edge.Count;
            for (int i = 0; i < count; i++)
            {
                int i2 = (i + 1) % count;
                for (int k = 0; k < Rows; k++)
                {
                    int p0 = i * (Rows + 1) + k, p1 = p0 + 1, q0 = i2 * (Rows + 1) + k, q1 = q0 + 1;
                    Tri(v, tris, p0, p1, q0);
                    Tri(v, tris, p1, q1, q0);
                }
            }
            var mesh = new Mesh { name = "Plage", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("Plage");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = VoxelKit.Solid(VoxelKit.Hex("#F2DA94"), 0.1f);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            // Des transats, des parasols et des palmiers sur le sable
            var rnd = new System.Random(7);
            for (int i = 0; i < count; i += 9)
            {
                if (rnd.NextDouble() < 0.35) continue;
                Vector2 p = edge[i];
                Vector2 dir = (p - c).normalized;
                float w = CoastWidth(Mathf.Atan2(dir.y, dir.x));
                Vector2 q = p + dir * (w * (0.18f + 0.25f * (float)rnd.NextDouble()));
                float y = BeachHeight(q, p, dir, w);
                if (y < SeaLevel + 0.6f) continue;
                Vector3 at = new Vector3(q.x, y, q.y);
                if (rnd.NextDouble() < 0.55) Palm(root, at, (float)rnd.NextDouble() * 360f, 5f + (float)rnd.NextDouble() * 3f);
                else Parasol(root, at, (float)rnd.NextDouble() * 360f, rnd.Next(4));
            }
        }

        static float BeachHeight(Vector2 q, Vector2 edge, Vector2 dir, float w)
        {
            float t = Mathf.Clamp01(Vector2.Dot(q - edge, dir) / w);
            float hIn = CityTerrain.Height(edge.x, edge.y);
            return t < 0.62f ? Mathf.Lerp(hIn, SeaLevel + 0.35f, Mathf.SmoothStep(0f, 1f, t / 0.62f))
                             : Mathf.Lerp(SeaLevel + 0.35f, SeaLevel - 4f, (t - 0.62f) / 0.38f);
        }

        /// <summary>Ajoute un triangle dont la face regarde vers le haut.</summary>
        static void Tri(List<Vector3> v, List<int> tris, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (n.y >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); }
        }

        static GameObject Quad(Transform root, string name, float y, float size, Material mat)
        {
            var mesh = new Mesh { name = name };
            float h = size / 2f;
            Vector3 c = Center;
            mesh.vertices = new[] { c + new Vector3(-h, y, -h), c + new Vector3(-h, y, h), c + new Vector3(h, y, h), c + new Vector3(h, y, -h) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static void BuildOcean(Transform root)
        {
            // Le fond (sable mouillé, plus sombre) puis la surface turquoise, légèrement transparente près des plages
            var floor = Quad(root, "Fond marin", SeaLevel - 4.05f, 9000f, VoxelKit.Solid(VoxelKit.Hex("#2C7F8E"), 0.1f));
            floor.AddComponent<MeshCollider>().sharedMesh = floor.GetComponent<MeshFilter>().sharedMesh;   // un avion qui s'abîme en mer touche le fond
            var sea = Quad(root, "Ocean", SeaLevel, 9000f, VoxelKit.Glass(VoxelKit.Hex("#1EA6C8"), 0.82f));
            sea.GetComponent<MeshRenderer>().receiveShadows = true;
        }

        // ---------------- Îlots ----------------

        static void BuildIslets(Transform root)
        {
            Vector3 c = Center;
            // (angle en degrés, distance au centre, rayon, phare ?)
            var islets = new (float ang, float dist, float r, bool lighthouse)[]
            {
                (25f, 520f, 34f, true), (100f, 640f, 22f, false), (160f, 470f, 18f, false),
                (215f, 700f, 40f, false), (290f, 560f, 26f, false), (330f, 820f, 30f, false),
            };
            int seed = 11;
            foreach (var isl in islets)
            {
                float a = isl.ang * Mathf.Deg2Rad;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * isl.dist;
                Islet(root, p, isl.r, isl.lighthouse, seed++);
            }
        }

        static void Islet(Transform root, Vector3 center, float radius, bool lighthouse, int seed)
        {
            var rnd = new System.Random(seed);
            var t = new GameObject("Ilot").transform;
            t.SetParent(root, false);
            t.position = new Vector3(center.x, SeaLevel, center.z);
            Color sand = VoxelKit.Hex("#F2DA94"), grass = VoxelKit.Hex("#7DCB6A"), rock = VoxelKit.Hex("#9A9286");
            const float cell = 6f;
            // Gros blocs en gradins : sable au bord, herbe et rochers au sommet
            int layers = 4;
            var tops = new List<Vector3>();
            for (int l = 0; l < layers; l++)
            {
                float r = radius * (1f - l * 0.22f);
                float y0 = -4f + l * 2.2f, h = l == 0 ? 5f : 2.2f;
                for (float x = -r; x <= r; x += cell)
                for (float z = -r; z <= r; z += cell)
                {
                    float wob = 1f + 0.18f * Mathf.Sin(x * 0.21f + seed) * Mathf.Cos(z * 0.17f + seed);
                    if (new Vector2(x, z).magnitude > r * wob) continue;
                    Color col = l <= 1 ? sand : (l == layers - 1 && rnd.NextDouble() < 0.3 ? rock : grass);
                    VoxelKit.Cube("Bloc", t, new Vector3(x, y0 + h / 2f, z), new Vector3(cell, h, cell), col, false);
                    if (l == layers - 1 || (l == layers - 2 && rnd.NextDouble() < 0.25)) tops.Add(new Vector3(x, y0 + h, z));
                }
            }
            // Palmiers au sommet
            foreach (var top in tops)
                if (rnd.NextDouble() < 0.45) Palm(t, t.position + top, (float)rnd.NextDouble() * 360f, 6f + (float)rnd.NextDouble() * 4f, true);
            if (lighthouse && tops.Count > 0)
            {
                // Le phare de Blockburg : rayé rouge et blanc, lanterne qui brille la nuit
                Vector3 b = tops[tops.Count / 2];
                var ph = new GameObject("Phare").transform;
                ph.SetParent(t, false);
                ph.localPosition = b;
                for (int k = 0; k < 7; k++)
                    VoxelKit.Cube("Tour", ph, new Vector3(0f, 1.5f + k * 3f, 0f), new Vector3(4f - k * 0.25f, 3f, 4f - k * 0.25f),
                                  k % 2 == 0 ? VoxelKit.Hex("#F4F2EE") : VoxelKit.Hex("#E0383E"), false);
                VoxelKit.Cube("Balcon", ph, new Vector3(0f, 21.2f, 0f), new Vector3(3.6f, 0.4f, 3.6f), VoxelKit.Hex("#2E3440"), false);
                VoxelKit.Cube("Lanterne", ph, new Vector3(0f, 22.6f, 0f), new Vector3(2f, 2.4f, 2f), VoxelKit.Glow(VoxelKit.Hex("#FFE08A"), 3f), false);
                VoxelKit.Cube("Coupole", ph, new Vector3(0f, 24.2f, 0f), new Vector3(2.4f, 0.8f, 2.4f), VoxelKit.Hex("#E0383E"), false);
            }
            // Un seul lot de dessin pour tous les blocs de l'îlot
            StaticBatchingUtility.Combine(t.gameObject);
        }

        static void Palm(Transform parent, Vector3 at, float yaw, float height, bool isStatic = false)
        {
            var p = new GameObject("Palmier").transform;
            p.SetParent(parent, true);
            p.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Color trunk = VoxelKit.Hex("#A2764E"), leaf = VoxelKit.Hex("#3FAE4E"), leafDark = VoxelKit.Hex("#2E8C3E");
            int seg = Mathf.RoundToInt(height / 0.8f);
            float lean = 0f;
            for (int k = 0; k < seg; k++)
            {
                lean = 0.04f * k * k / seg;
                VoxelKit.Cube("Tronc", p, new Vector3(lean, 0.4f + k * 0.8f, 0f), new Vector3(0.45f, 0.82f, 0.45f), k % 2 == 0 ? trunk : VoxelKit.Hex("#8E6542"), false);
            }
            Vector3 top = new Vector3(lean, seg * 0.8f, 0f);
            for (int f = 0; f < 6; f++)
            {
                float a = f * 60f;
                var fr = new GameObject("Palme").transform;
                fr.SetParent(p, false);
                fr.localPosition = top;
                fr.localRotation = Quaternion.Euler(0f, a, 0f);
                VoxelKit.Cube("Feuille", fr, new Vector3(0f, 0.05f, 1.0f), new Vector3(0.7f, 0.15f, 2.0f), f % 2 == 0 ? leaf : leafDark, false);
                VoxelKit.Cube("Feuille", fr, new Vector3(0f, -0.35f, 2.2f), new Vector3(0.55f, 0.15f, 1.0f), f % 2 == 0 ? leaf : leafDark, false);
            }
            VoxelKit.Cube("Noix", p, top + new Vector3(0.25f, -0.3f, 0.2f), new Vector3(0.35f, 0.35f, 0.35f), VoxelKit.Hex("#5A3B22"), false);
            // Le tronc arrête les voitures (pas les feuilles)
            if (!isStatic)
            {
                var col = p.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, height / 2f, 0f);
                col.size = new Vector3(0.5f, height, 0.5f);
            }
        }

        static void Parasol(Transform parent, Vector3 at, float yaw, int colorIndex)
        {
            Color[] tops = { VoxelKit.Hex("#FF5C8A"), VoxelKit.Hex("#FFC93A"), VoxelKit.Hex("#3FB8FF"), VoxelKit.Hex("#7CE05A") };
            var p = new GameObject("Parasol").transform;
            p.SetParent(parent, true);
            p.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            VoxelKit.Cube("Mat", p, new Vector3(0f, 1.2f, 0f), new Vector3(0.08f, 2.4f, 0.08f), Color.white, false);
            VoxelKit.Cube("Toile", p, new Vector3(0f, 2.4f, 0f), new Vector3(2.4f, 0.12f, 2.4f), tops[colorIndex], false);
            VoxelKit.Cube("Toile", p, new Vector3(0f, 2.55f, 0f), new Vector3(1.4f, 0.12f, 1.4f), tops[colorIndex], false);
            VoxelKit.Cube("Serviette", p, new Vector3(0.9f, 0.03f, 0.3f), new Vector3(0.8f, 0.04f, 1.7f), tops[(colorIndex + 2) % 4], false);
            // Transat
            VoxelKit.Cube("Transat", p, new Vector3(-0.9f, 0.3f, 0f), new Vector3(0.6f, 0.08f, 1.4f), Color.white, false);
            var back = VoxelKit.Cube("Dossier", p, new Vector3(-0.9f, 0.55f, 0.75f), new Vector3(0.6f, 0.08f, 0.6f), Color.white, false);
            back.transform.localRotation = Quaternion.Euler(-50f, 0f, 0f);
        }
    }

    /// <summary>Tombé à l'eau ? On a bu la tasse : retour sur la plage la plus proche.</summary>
    public class Ocean : MonoBehaviour
    {
        PlayerController pc;
        float msgTime = -99f;
        GUIStyle big;

        void Update()
        {
            if (pc == null) { pc = FindFirstObjectByType<PlayerController>(); if (pc == null) return; }
            float sea = Island.SeaLevel;
            var car = pc.CurrentCar;
            float y = car != null ? car.transform.position.y + 0.6f : pc.transform.position.y;
            if (y > sea - 0.9f) return;
            if (car != null) pc.EjectFromVehicle(false);
            // Le point de la plage le plus proche, sur le sable au sec
            Vector3 p = pc.transform.position;
            float a = -Island.Margin + 2f, b = Island.Total + Island.Margin - 2f;
            Vector3 shore = new Vector3(Mathf.Clamp(p.x, a, b), 0f, Mathf.Clamp(p.z, a, b));
            pc.Respawn(CityTerrain.OnGround(shore, 0.2f));
            msgTime = Time.time;
        }

        void OnGUI()
        {
            if (Time.time - msgTime > 3f) return;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 26, fontStyle = FontStyle.Bold };
                big.normal.textColor = new Color(0.6f, 0.9f, 1f);
            }
            GUI.Label(new Rect(0, Screen.height * 0.22f, Screen.width, 40f), "Glouglou… tu as bu la tasse ! Retour sur la plage.", big);
        }
    }
}
