using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Banque de sons. Les vrais enregistrements (libres de droits, CC0) sont rangés dans
    /// Assets/BlockBurgsters/Resources/Sons et chargés par leur nom avec Rec("nom").
    /// S'il en manque un, on retombe sur un son fabriqué par programme (synthèse).
    /// Chaque son n'est chargé ou calculé qu'une fois puis gardé en mémoire.
    /// </summary>
    public static class SoundBank
    {
        const int SR = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static System.Random rng = new System.Random(1234);

        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float Saw(double phase) => (float)(2.0 * (phase - Math.Floor(phase + 0.5)));
        static float Square(double phase) => (phase - Math.Floor(phase)) < 0.5 ? 1f : -1f;
        const float TwoPi = Mathf.PI * 2f;

        /// <summary>Crée un clip à partir d'une fonction (i = index de l'échantillon), puis normalise le volume.</summary>
        static AudioClip Make(string name, float seconds, Func<int, float> sample, float peak = 0.9f)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            int n = Mathf.CeilToInt(seconds * SR);
            var data = new float[n];
            float max = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                data[i] = sample(i);
                max = Mathf.Max(max, Mathf.Abs(data[i]));
            }
            float k = peak / max;
            for (int i = 0; i < n; i++) data[i] *= k;
            c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            cache[name] = c;
            return c;
        }

        // ---------------- Enregistrements ----------------

        /// <summary>Charge un enregistrement de Resources/Sons (null s'il n'existe pas).</summary>
        public static AudioClip Rec(string name)
        {
            string key = "rec:" + name;
            if (cache.TryGetValue(key, out var c)) return c;
            c = Resources.Load<AudioClip>("Sons/" + name);
            cache[key] = c;
            return c;
        }

        /// <summary>L'enregistrement s'il existe, sinon le son de secours fabriqué par programme.</summary>
        public static AudioClip RecOr(string name, Func<AudioClip> fallback)
        {
            var c = Rec(name);
            return c != null ? c : fallback();
        }

        static List<AudioClip> steps;

        /// <summary>Un bruit de pas au hasard parmi les enregistrements pas_0, pas_1...</summary>
        public static AudioClip RandomStep()
        {
            if (steps == null)
            {
                steps = new List<AudioClip>();
                for (int i = 0; i < 16; i++)
                {
                    var c = Rec("pas_" + i);
                    if (c != null) steps.Add(c);
                }
            }
            return steps.Count > 0 ? steps[rng.Next(steps.Count)] : Step();
        }

        /// <summary>Bruit de portière (enregistré si possible).</summary>
        public static AudioClip Door(bool open) =>
            RecOr(open ? "portiere_ouvre" : "portiere_ferme", () => DoorSynth(open));

        /// <summary>Fondu de 10 ms au début et à la fin pour éviter les clics.</summary>
        static float Edge(int i, int n)
        {
            int f = SR / 100;
            return Mathf.Clamp01(Mathf.Min(i, n - 1 - i) / (float)f);
        }

        // ---------------- Véhicules ----------------

        /// <summary>Moteur au ralenti (boucle d'1 s). On le fait monter en régime en jouant sur le « pitch ».</summary>
        public static AudioClip Engine(float baseHz, float roughness)
        {
            float f = Mathf.Round(baseHz);          // nombre entier de cycles par seconde = boucle sans clic
            float lp = 0f;
            return Make("moteur" + f + roughness, 1f, i =>
            {
                double t = i / (double)SR;
                float saw = Saw(f * t);
                float sub = Mathf.Sin(TwoPi * (float)(f * 0.5 * t));
                float harm = Mathf.Sin(TwoPi * (float)(f * 2.0 * t)) * 0.3f;
                float firing = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Mathf.PI * (float)(f * 0.5 * t)));
                lp += 0.08f * (Noise() - lp);
                return (saw * 0.45f + sub * 0.4f + harm) * firing + lp * roughness;
            }, 0.7f);
        }

        /// <summary>Crissement de pneus (boucle).</summary>
        public static AudioClip Screech()
        {
            double phase = 0;
            float hp = 0f;
            return Make("crissement", 1f, i =>
            {
                float t = i / (float)SR;
                float freq = 1050f + 90f * Mathf.Sin(TwoPi * 6f * t) + 40f * Mathf.Sin(TwoPi * 13f * t);
                phase += freq / SR;
                float n = Noise();
                hp += 0.2f * (n - hp);
                return Mathf.Sin(TwoPi * (float)(phase - Math.Floor(phase))) * 0.6f + (n - hp) * 0.4f;
            }, 0.6f);
        }

        /// <summary>Roulement des pneus sur le bitume (boucle de bruit sourd).</summary>
        public static AudioClip Rolling()
        {
            float lp = 0f;
            int n = SR * 2;
            return Make("roulement", 2f, i =>
            {
                lp += 0.03f * (Noise() - lp);
                return lp * Edge(i, n);
            }, 0.6f);
        }

        /// <summary>Klaxon : deux notes carrées (boucle).</summary>
        public static AudioClip Horn(float lowHz = 400f, float highHz = 500f)
        {
            return Make("klaxon" + lowHz, 1f, i =>
            {
                double t = i / (double)SR;
                return (Square(lowHz * t) + Square(highHz * t)) * 0.5f;
            }, 0.5f);
        }

        // ---------------- Chocs ----------------

        public static AudioClip Thud()
        {
            float lp = 0f;
            return Make("choc", 0.35f, i =>
            {
                float t = i / (float)SR;
                lp += 0.15f * (Noise() - lp);
                return (lp * 0.8f + Mathf.Sin(TwoPi * 60f * t) * 0.6f) * Mathf.Exp(-t * 14f);
            });
        }

        /// <summary>Métal qui sonne (lampadaire qui tombe).</summary>
        public static AudioClip Clang()
        {
            float[] partials = { 523f, 1247f, 1873f, 2651f, 3320f };
            return Make("clang", 1.4f, i =>
            {
                float t = i / (float)SR;
                float s = 0f;
                for (int k = 0; k < partials.Length; k++)
                    s += Mathf.Sin(TwoPi * partials[k] * t) * Mathf.Exp(-t * (3f + k * 1.5f)) / (k + 1);
                return s + Noise() * Mathf.Exp(-t * 60f) * 0.5f;
            });
        }

        /// <summary>Jet d'eau sous pression (boucle).</summary>
        public static AudioClip Water()
        {
            float lp = 0f, lp2 = 0f;
            int n = SR * 2;
            return Make("eau", 2f, i =>
            {
                float x = Noise();
                lp += 0.5f * (x - lp);
                lp2 += 0.05f * (x - lp2);
                return (lp - lp2) * Edge(i, n);
            }, 0.5f);
        }

        // ---------------- Personnage ----------------

        public static AudioClip Step()
        {
            float lp = 0f;
            return Make("pas", 0.09f, i =>
            {
                float t = i / (float)SR;
                lp += 0.25f * (Noise() - lp);
                return lp * Mathf.Exp(-t * 45f);
            }, 0.5f);
        }

        static AudioClip DoorSynth(bool open)
        {
            float lp = 0f;
            return Make(open ? "porte_ouvre" : "porte_ferme", 0.25f, i =>
            {
                float t = i / (float)SR;
                lp += 0.2f * (Noise() - lp);
                float click = Noise() * Mathf.Exp(-t * 200f);
                float thunk = (lp + Mathf.Sin(TwoPi * (open ? 180f : 90f) * t)) * Mathf.Exp(-t * (open ? 30f : 18f));
                return click * 0.6f + thunk * (open ? 0.4f : 0.9f);
            });
        }

        // ---------------- Ville ----------------

        /// <summary>Rumeur de la circulation au loin (boucle de 4 s).</summary>
        public static AudioClip TrafficRumble()
        {
            float lp = 0f;
            int n = SR * 4;
            return Make("rumeur", 4f, i =>
            {
                float t = i / (float)SR;
                lp += 0.01f * (Noise() - lp);
                float swell = 0.7f + 0.3f * Mathf.Sin(TwoPi * 0.25f * t); // 1 vague par boucle
                return lp * swell * Edge(i, n);
            }, 0.6f);
        }

        /// <summary>Petit gazouillis d'oiseau.</summary>
        public static AudioClip Bird(int variant)
        {
            return Make("oiseau" + variant, 0.6f, i =>
            {
                float t = i / (float)SR;
                float s = 0f;
                for (int k = 0; k < 3 + variant; k++)
                {
                    float start = k * 0.15f, d = t - start;
                    if (d < 0f || d > 0.1f) continue;
                    float f = 2200f + variant * 400f + d * 15000f;
                    s += Mathf.Sin(TwoPi * f * d) * Mathf.Sin(Mathf.PI * d / 0.1f);
                }
                return s;
            }, 0.5f);
        }

        /// <summary>Klaxon lointain et impatient.</summary>
        public static AudioClip DistantHorn()
        {
            return Make("klaxon_loin", 0.9f, i =>
            {
                double t = i / (double)SR;
                bool on = (t < 0.25) || (t > 0.4 && t < 0.85);
                if (!on) return 0f;
                return (Square(330 * t) + Square(415 * t)) * 0.5f * Edge(i, (int)(0.9 * SR));
            }, 0.5f);
        }

        /// <summary>Voiture qui passe au loin (souffle qui monte puis descend).</summary>
        public static AudioClip CarPassBy()
        {
            float lp = 0f;
            return Make("voiture_passe", 2.5f, i =>
            {
                float t = i / (float)SR;
                lp += 0.04f * (Noise() - lp);
                float env = Mathf.Exp(-Mathf.Pow((t - 1.25f) / 0.45f, 2f));
                float hum = Mathf.Sin(TwoPi * (90f - (t - 1.25f) * 12f) * t) * 0.4f;
                return (lp + hum) * env;
            }, 0.6f);
        }

        // ---------------- Outils de lecture ----------------

        /// <summary>Joue un son ponctuel à une position, avec un réglage de distance adapté à la ville.</summary>
        public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f, float spatial = 1f)
        {
            var go = new GameObject("Son " + clip.name);
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.spatialBlend = spatial;
            src.minDistance = 4f;
            src.maxDistance = 120f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.dopplerLevel = 0f;
            src.Play();
            UnityEngine.Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        /// <summary>Ajoute une source sonore en boucle sur un objet.</summary>
        public static AudioSource AddLoop(GameObject host, AudioClip clip, float volume, float minDist = 4f, float maxDist = 80f)
        {
            var src = host.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = volume;
            src.spatialBlend = 1f;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.dopplerLevel = 0f;
            src.playOnAwake = false;
            src.Play();
            return src;
        }
    }
}
