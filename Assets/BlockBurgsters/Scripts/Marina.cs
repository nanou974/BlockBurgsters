using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// La marina de Blockburg, sur la côte nord-ouest, à deux pas du centre-ville : une longue jetée en bois
    /// qui part de la plage, des pontons de chaque côté, un ponton en T au bout, des hors-bord, des
    /// scooters des mers et un yacht amarrés (on peut les piloter), et la capitainerie sur la plage.
    /// Une route descend de la Corniche jusqu'à la jetée.
    /// </summary>
    public static class Marina
    {
        const float A0 = 104f * Mathf.Deg2Rad, A1 = 116f * Mathf.Deg2Rad, Mid = 110f * Mathf.Deg2Rad;
        const float PierOut = -72f, PierIn = 12f, PierHalf = 1.8f;
        static Vector2 P(float a, float s) => Island.CoastPoint(a, s);

        static Vector2 root, outward, tangent;
        static Vector2[] access = new Vector2[0];
        static bool planned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { planned = false; access = new Vector2[0]; }

        /// <summary>Le point de la marina à « along » m de la plage (vers le large) et « side » m sur le côté.</summary>
        static Vector2 At(float along, float side) => root + outward * along + tangent * side;

        public static void Plan()
        {
            planned = false;
            if (!Island.Planned) return;
            root = P(Mid, 0f);
            outward = (P(Mid, -10f) - root).normalized;
            tangent = new Vector2(-outward.y, outward.x);
            // La route de la Corniche jusqu'au pied de la jetée (un peu sur le côté)
            var acc = new List<Vector2>();
            for (int k = 0; k <= 12; k++) acc.Add(At(Mathf.Lerp(-54f, -PierIn - 2f, k / 12f), -9f));
            access = acc.ToArray();
            CoastRoads.Roads.Add((access, 5f));
            CoastRoads.Circles.Add((access[access.Length - 1], 9f));   // le parking au pied de la jetée
            Districts.Labels.Add(("Marina", At(40f, 0f)));
            planned = true;
        }

        /// <summary>Près de la marina (pour ne pas y planter de palmier ni de parasol) ?</summary>
        public static bool Near(Vector2 p)
        {
            if (!planned) return false;
            Vector2 d = p - root;
            float along = Vector2.Dot(d, outward), side = Vector2.Dot(d, tangent);
            return along > -40f && along < -PierOut + 12f && Mathf.Abs(side) < 30f;
        }

        public static void Build(Transform parent)
        {
            if (!planned) return;
            var t = new GameObject("Marina").transform;
            t.SetParent(parent, false);
            float sea = Island.SeaLevel, deck = sea + 1.0f;
            Color wood = VoxelKit.Hex("#B98A5A"), woodDark = VoxelKit.Hex("#8A6440"), post = VoxelKit.Hex("#5E4632");
            float yaw = Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg;

            // La jetée principale : des tronçons de 4 m (sur la plage, ils suivent le sable)
            for (float a = -PierIn; a < -PierOut; a += 4f)
            {
                Vector2 c = At(a + 2f, 0f);
                float top = Mathf.Max(deck, CityTerrain.Height(c.x, c.y) + 0.2f);
                Plank(t, c, yaw, new Vector3(PierHalf * 2f, 0.3f, 4.05f), top, wood);
                if (Mathf.RoundToInt(a) % 8 == 0)
                    foreach (float sd in new[] { -PierHalf, PierHalf })
                    {
                        Vector2 q = At(a + 2f, sd);
                        Post(t, q, top, post);
                    }
            }
            // Les pontons de chaque côté, tous les 14 m, et les bateaux amarrés entre eux
            var rnd = new System.Random(59);
            int slot = 0;
            for (float a = 14f; a < -PierOut - 10f; a += 14f, slot++)
                foreach (float sd in new[] { -1f, 1f })
                {
                    Vector2 c = At(a, sd * (PierHalf + 5f));
                    Plank(t, c, yaw + 90f, new Vector3(1.4f, 0.25f, 10f), deck, woodDark);
                    Post(t, At(a, sd * (PierHalf + 9.6f)), deck, post);
                    Cleat(t, At(a + 0.9f, sd * (PierHalf + 4f)), deck);
                    // Un bateau le long du ponton (côté large), pointé vers l'extérieur
                    Vector2 bp = At(a + 3.4f, sd * (PierHalf + 5.5f));
                    float byaw = yaw + 90f * sd;
                    int kind = (slot + (sd > 0 ? 1 : 0)) % 3;
                    if (rnd.NextDouble() < 0.15) continue;
                    Moor(t, kind, bp, byaw, rnd);
                }
            // Le ponton en T au bout de la jetée, avec le yacht
            Vector2 head = At(-PierOut + 1.5f, 0f);
            Plank(t, head, yaw + 90f, new Vector3(3f, 0.3f, 34f), deck, wood);
            foreach (float sd in new[] { -16f, -8f, 0f, 8f, 16f }) Post(t, At(-PierOut + 3f, sd), deck, post);
            Vector2 yp = At(-PierOut + 6.2f, 0f);
            VehicleSpawnPoint.Create(t, () => CarFactory.CreateYacht(new Vector3(yp.x, sea - 0.6f, yp.y), yaw + 90f), new Vector3(yp.x, sea, yp.y));
            // Des bouées qui balisent l'entrée
            foreach (float sd in new[] { -22f, 22f })
            {
                Vector2 b = At(-PierOut + 14f, sd);
                VoxelKit.Cube("Bouee", t, new Vector3(b.x, sea + 0.4f, b.y), new Vector3(0.8f, 1.2f, 0.8f), VoxelKit.Hex(sd < 0 ? "#E8324A" : "#2FA35A"));
                VoxelKit.Cube("Feu", t, new Vector3(b.x, sea + 1.15f, b.y), new Vector3(0.3f, 0.3f, 0.3f), VoxelKit.Glow(VoxelKit.Hex(sd < 0 ? "#FF3B30" : "#3BFF6A"), 3f), false);
            }
            Capitainerie(t, yaw);
            // Le parking au pied de la jetée
            ParkedCars.Lot(access[access.Length - 1], 9f, (access[access.Length - 2] - access[access.Length - 1]).normalized, 61);
        }

        static void Plank(Transform t, Vector2 c, float yaw, Vector3 size, float top, Color col)
        {
            var g = VoxelKit.Cube("Ponton", t, new Vector3(c.x, top - size.y / 2f, c.y), size, col);
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            g.isStatic = true;
        }

        static void Post(Transform t, Vector2 q, float top, Color col)
        {
            float bottom = Mathf.Min(CityTerrain.Height(q.x, q.y), Island.SeaLevel - 1f) - 0.5f;
            float h = top + 0.6f - bottom;
            VoxelKit.Cube("Pieu", t, new Vector3(q.x, bottom + h / 2f, q.y), new Vector3(0.35f, h, 0.35f), col).isStatic = true;
        }

        static void Cleat(Transform t, Vector2 q, float top)
            => VoxelKit.Cube("Taquet", t, new Vector3(q.x, top + 0.1f, q.y), new Vector3(0.4f, 0.2f, 0.2f), VoxelKit.Hex("#C9CED6"), false).isStatic = true;

        static readonly string[] Paints = { "#E8324A", "#2F6FD9", "#1ABC9C", "#F2B134", "#8E44AD", "#FF7A2F" };

        static void Moor(Transform t, int kind, Vector2 p, float yaw, System.Random rnd)
        {
            float sea = Island.SeaLevel;
            Color paint = VoxelKit.Hex(Paints[rnd.Next(Paints.Length)]);
            Vector3 spot = new Vector3(p.x, sea, p.y);
            if (kind == 2)
                VehicleSpawnPoint.Create(t, () => CarFactory.CreateJetski(new Vector3(p.x, sea - 0.25f, p.y), yaw, paint), spot);
            else
                VehicleSpawnPoint.Create(t, () => CarFactory.CreateSpeedboat(new Vector3(p.x, sea - 0.35f, p.y), yaw, paint), spot);
        }

        /// <summary>La capitainerie : petit bâtiment blanc à toit bleu, sa vigie vitrée, son mât à drapeaux.</summary>
        static void Capitainerie(Transform root, float yaw)
        {
            Vector2 c = At(-24f, 16f);
            CityTerrain.MinMax(c.x - 5f, c.y - 5f, c.x + 5f, c.y + 5f, out float gMin, out float gMax);
            var t = new GameObject("Capitainerie").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(new Vector3(c.x, gMin - 0.3f, c.y), Quaternion.Euler(0f, yaw, 0f));   // +z regarde la mer
            float up = gMax - gMin + 0.3f;
            Color white = VoxelKit.Hex("#F6F4EE"), blue = VoxelKit.Hex("#2F6FD9");
            VoxelKit.Cube("Socle", t, new Vector3(0f, up / 2f, 0f), new Vector3(10f, up, 8f), VoxelKit.Hex("#D9D2C2"));
            VoxelKit.Cube("Bureau", t, new Vector3(0f, up + 1.6f, 0f), new Vector3(9f, 3.2f, 7f), white);
            VoxelKit.Cube("Toit", t, new Vector3(0f, up + 3.35f, 0f), new Vector3(9.6f, 0.3f, 7.6f), blue, false);
            VoxelKit.Cube("Vigie", t, new Vector3(2f, up + 4.6f, 1f), new Vector3(3.4f, 2.2f, 3.4f), VoxelKit.Glass(VoxelKit.Hex("#6FB2E0"), 0.45f));
            VoxelKit.Cube("Toit vigie", t, new Vector3(2f, up + 5.85f, 1f), new Vector3(3.8f, 0.3f, 3.8f), blue, false);
            VoxelKit.Cube("Baie", t, new Vector3(-1f, up + 1.8f, 3.53f), new Vector3(6f, 1.6f, 0.05f), VoxelKit.Glow(VoxelKit.Hex("#FFE6B0"), 0.6f), false);
            VoxelKit.Cube("Porte", t, new Vector3(3f, up + 1.1f, 3.53f), new Vector3(1.2f, 2.2f, 0.05f), VoxelKit.Hex("#2E3138"), false);
            VoxelKit.Cube("Mat", t, new Vector3(-5.5f, up + 4f, 3f), new Vector3(0.2f, 8f, 0.2f), white);
            VoxelKit.Cube("Drapeau", t, new Vector3(-4.8f, up + 7.4f, 3f), new Vector3(1.4f, 0.9f, 0.05f), VoxelKit.Hex("#FF4FA3"), false);
            Airfield.Label(t, t.position + t.rotation * new Vector3(-1f, up + 2.9f, 3.6f), "MARINA DE BLOCKBURG", blue, 0.035f, yaw + 180f);
        }
    }
}
