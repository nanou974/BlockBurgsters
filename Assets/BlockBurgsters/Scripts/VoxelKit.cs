using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Boîte à outils pour fabriquer le monde en blocs par programme :
    /// matériaux de couleur unie, cubes (micro-voxels) et gros blocs texturés.
    /// </summary>
    public static class VoxelKit
    {
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        /// <summary>Matériaux lumineux et leur éclat de base (le cycle jour / nuit les fait briller plus fort la nuit).</summary>
        public static readonly List<(Material mat, Color emission)> GlowMaterials = new List<(Material, Color)>();
        /// <summary>Façades dont les fenêtres s'allument la nuit (couleur des fenêtres éclairées).</summary>
        public static readonly List<(Material mat, Color light)> LitFacades = new List<(Material, Color)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { materials.Clear(); GlowMaterials.Clear(); LitFacades.Clear(); }
        static Shader litShader;

        static Shader LitShader
        {
            get
            {
                if (litShader == null)
                {
                    // URP d'abord, puis le shader standard si le projet n'est pas en URP.
                    litShader = Shader.Find("Universal Render Pipeline/Lit");
                    if (litShader == null) litShader = Shader.Find("Standard");
                }
                return litShader;
            }
        }

        static Material NewMaterial(Color color, float smoothness)
        {
            var m = new Material(LitShader);
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        /// <summary>Matériau de couleur unie (partagé entre tous les objets de la même couleur).</summary>
        public static Material Solid(Color color, float smoothness = 0.15f)
        {
            string key = "s" + ColorUtility.ToHtmlStringRGBA(color) + smoothness.ToString("0.00");
            if (!materials.TryGetValue(key, out var m))
            {
                m = NewMaterial(color, smoothness);
                materials[key] = m;
            }
            return m;
        }

        /// <summary>Vitre semi-transparente (on voit le conducteur à travers).</summary>
        public static Material Glass(Color color, float alpha = 0.35f)
        {
            string key = "v" + ColorUtility.ToHtmlStringRGB(color) + alpha.ToString("0.00");
            if (!materials.TryGetValue(key, out var m))
            {
                color.a = alpha;
                m = NewMaterial(color, 0.95f);
                if (m.HasProperty("_Surface"))
                {
                    // URP : surface « Transparent »
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                else
                {
                    // Shader Standard : mode « Fade »
                    m.SetFloat("_Mode", 2f);
                    m.EnableKeyword("_ALPHABLEND_ON");
                }
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                materials[key] = m;
            }
            return m;
        }

        /// <summary>Matériau qui brille tout seul (phares, néons, lampadaires).</summary>
        static readonly System.Collections.Generic.Dictionary<Font, Material> textMats = new System.Collections.Generic.Dictionary<Font, Material>();
        /// <summary>
        /// Matériau des textes 3D (TextMesh) : comme celui de la police, mais caché derrière les objets
        /// (sinon un panneau se lit à travers les murs, et à l'envers de l'autre côté).
        /// </summary>
        public static Material TextMat(Font font)
        {
            if (font == null) return null;
            if (textMats.TryGetValue(font, out var m) && m != null) return m;
            m = new Material(font.material) { name = "Texte 3D" };
            m.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
            m.renderQueue = 3000;
            textMats[font] = m;
            return m;
        }

        public static Material Glow(Color color, float intensity = 2f)
        {
            string key = "g" + ColorUtility.ToHtmlStringRGBA(color) + intensity.ToString("0.0");
            if (!materials.TryGetValue(key, out var m))
            {
                m = NewMaterial(color, 0.5f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * intensity);
                materials[key] = m;
                GlowMaterials.Add((m, color * intensity));
            }
            return m;
        }

        /// <summary>Matériau de façade : une texture 32x32 répétée une fois par mètre.</summary>
        public static Material Facade(Color wall, Color window, int style)
        {
            string key = "f" + ColorUtility.ToHtmlStringRGB(wall) + ColorUtility.ToHtmlStringRGB(window) + style;
            if (!materials.TryGetValue(key, out var m))
            {
                m = NewMaterial(Color.white, 0.2f);
                var tex = FacadeTexture(wall, window, style);
                m.mainTexture = tex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                // La nuit, les fenêtres de ~2 immeubles sur 3 s'allument (lumière chaude ou bleutée d'écran)
                if (m.HasProperty("_EmissionMap") && Random.value < 0.7f)
                {
                    m.SetTexture("_EmissionMap", WindowMask(tex, window));
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    m.SetColor("_EmissionColor", Color.black);
                    LitFacades.Add((m, Random.value < 0.75f ? Hex("#FFD9A0") : Hex("#A8C8FF")));
                }
                materials[key] = m;
            }
            return m;
        }

        /// <summary>Masque blanc là où la texture de façade a la couleur de la vitre (pour l'éclairage de nuit).</summary>
        static Texture2D WindowMask(Texture2D facade, Color window)
        {
            var src = facade.GetPixels();
            var px = new Color[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                Color d = src[i] - window;
                bool glass = Mathf.Abs(d.r) + Mathf.Abs(d.g) + Mathf.Abs(d.b) < 0.02f;
                px[i] = glass ? Color.white : Color.black;
            }
            var mask = new Texture2D(facade.width, facade.height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            mask.SetPixels(px);
            mask.Apply();
            return mask;
        }

        /// <summary>
        /// Dessine un bloc de façade de 32x32 pixels, style « peint à plat ».
        /// style 0 : fenêtre carrée ; 1 : grande baie vitrée ; 2 : briques + petite fenêtre.
        /// </summary>
        static Texture2D FacadeTexture(Color wall, Color window, int style)
        {
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;      // pixels nets, look « bloc »
            tex.wrapMode = TextureWrapMode.Repeat;
            var px = new Color[S * S];
            Color wallDark = wall * 0.85f; wallDark.a = 1f;
            Color frame = Color.Lerp(wall, Color.white, 0.5f);
            Color glassLight = Color.Lerp(window, Color.white, 0.45f);

            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Color c = wall;
                // bord du bloc légèrement plus foncé pour qu'on « lise » les blocs
                if (x == 0 || y == 0) c = wallDark;

                switch (style)
                {
                    case 0:
                        if (x >= 8 && x < 24 && y >= 10 && y < 26)
                        {
                            c = (x == 8 || x == 23 || y == 10 || y == 25) ? frame : window;
                            if (x > 9 && x < 14 && y > 18 && y < 24) c = glassLight; // reflet
                        }
                        break;
                    case 1:
                        if (x >= 3 && x < 29 && y >= 6 && y < 29)
                        {
                            c = (y == 6 || y == 28) ? frame : window;
                            if (x - y > -6 && x - y < -1) c = glassLight;
                        }
                        break;
                    default:
                        bool mortar = (y % 6 == 0) || ((x + ((y / 6) % 2) * 6) % 12 == 0);
                        if (mortar) c = Color.Lerp(wall, Color.white, 0.35f);
                        if (x >= 11 && x < 21 && y >= 12 && y < 24)
                            c = (x == 11 || x == 20 || y == 12 || y == 23) ? frame : window;
                        break;
                }
                px[y * S + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Crée un cube de couleur unie. position = centre, size = taille en mètres.</summary>
        public static GameObject Cube(string name, Transform parent, Vector3 localPos, Vector3 size, Color color,
                                      bool collider = true, float smoothness = 0.15f)
        {
            return Cube(name, parent, localPos, size, Solid(color, smoothness), collider);
        }

        public static GameObject Cube(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat,
                                      bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>
        /// Gros bloc texturé (bâtiment) : une boîte dont la texture se répète
        /// une fois par mètre sur chaque face, quelle que soit la taille.
        /// position = centre de la base au sol.
        /// </summary>
        public static GameObject Block(string name, Transform parent, Vector3 basePos, Vector3 size, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = basePos + Vector3.up * size.y * 0.5f;
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        static Mesh BoxMesh(Vector3 s)
        {
            Vector3 h = s * 0.5f;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();

            // Une face = 4 sommets. right/up = axes de la face, w/hgt = taille en mètres.
            void Face(Vector3 center, Vector3 normal, Vector3 right, Vector3 up, float w, float hgt)
            {
                int i = v.Count;
                Vector3 r = right * (w * 0.5f), u = up * (hgt * 0.5f);
                v.Add(center - r - u); v.Add(center - r + u); v.Add(center + r + u); v.Add(center + r - u);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, hgt)); uv.Add(new Vector2(w, hgt)); uv.Add(new Vector2(w, 0));
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            Face(new Vector3(0, 0, -h.z), Vector3.back, Vector3.right, Vector3.up, s.x, s.y);
            Face(new Vector3(0, 0, h.z), Vector3.forward, Vector3.left, Vector3.up, s.x, s.y);
            Face(new Vector3(-h.x, 0, 0), Vector3.left, Vector3.back, Vector3.up, s.z, s.y);
            Face(new Vector3(h.x, 0, 0), Vector3.right, Vector3.forward, Vector3.up, s.z, s.y);
            Face(new Vector3(0, h.y, 0), Vector3.up, Vector3.right, Vector3.forward, s.x, s.z);
            Face(new Vector3(0, -h.y, 0), Vector3.down, Vector3.right, Vector3.back, s.x, s.z);

            var mesh = new Mesh { name = "Bloc" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
