using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Une échelle fixée contre un mur. Le personnage s'y accroche avec E (manette : Y),
    /// en bas comme en haut, et grimpe avec haut / bas. Arrivé en haut, il passe sur le toit tout seul.
    /// </summary>
    public class Ladder : MonoBehaviour
    {
        public static readonly List<Ladder> All = new List<Ladder>();

        public Vector3 wallBase;     // pied de l'échelle, contre le mur (monde)
        public Vector3 outward;      // direction qui sort du mur (à plat)
        public float bottomY;        // hauteur du sol (ou du palier) au pied de l'échelle
        public float topY;           // hauteur du toit où l'on arrive

        public const float StandOff = 0.6f;   // distance entre le mur et le centre du personnage quand il grimpe

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <summary>Position du personnage (ses pieds) sur l'échelle à une hauteur donnée.</summary>
        public Vector3 ClimbPoint(float y)
        {
            Vector3 p = wallBase + outward * StandOff;
            p.y = y;
            return p;
        }

        /// <summary>Endroit où le personnage pose les pieds sur le toit en arrivant en haut.</summary>
        public Vector3 RoofPoint => new Vector3(wallBase.x, topY, wallBase.z) - outward * 1.1f;

        /// <summary>Le personnage peut-il attraper l'échelle par le bas ?</summary>
        public bool CanGrabFromBottom(Vector3 feet)
        {
            if (feet.y < bottomY - 0.4f || feet.y > topY - 1.5f) return false;
            Vector3 d = feet - ClimbPoint(feet.y);
            d.y = 0f;
            return d.magnitude < 1.1f;
        }

        /// <summary>Le personnage peut-il attraper l'échelle par le haut (depuis le toit) ?</summary>
        public bool CanGrabFromTop(Vector3 feet)
        {
            if (Mathf.Abs(feet.y - topY) > 0.6f) return false;
            Vector3 edge = new Vector3(wallBase.x, topY, wallBase.z) - outward * 0.5f;
            Vector3 d = feet - edge;
            d.y = 0f;
            return d.magnitude < 1.3f;
        }

        public static Ladder FindGrabbable(Vector3 feet, out bool fromTop)
        {
            fromTop = false;
            foreach (var l in All)
            {
                if (l.CanGrabFromTop(feet)) { fromTop = true; return l; }
                if (l.CanGrabFromBottom(feet)) return l;
            }
            return null;
        }

        /// <summary>
        /// Fabrique une échelle (montants + barreaux en micro-voxels) contre un mur.
        /// wallPoint : pied de l'échelle au ras du mur ; outward : direction qui sort du mur.
        /// </summary>
        public static Ladder Create(Transform parent, Vector3 wallPoint, Vector3 outward, float bottomY, float topY)
        {
            outward.y = 0f; outward.Normalize();
            var go = new GameObject("Echelle");
            go.transform.SetParent(parent, true);
            go.transform.position = new Vector3(wallPoint.x, bottomY, wallPoint.z);
            go.transform.rotation = Quaternion.LookRotation(outward);
            go.isStatic = true;

            Color metal = VoxelKit.Hex("#4A505C");
            float h = topY - bottomY + 1.1f;   // les montants dépassent du toit pour s'y tenir
            foreach (float x in new[] { -0.26f, 0.26f })
                VoxelKit.Cube("Montant", go.transform, new Vector3(x, h / 2f, 0.28f), new Vector3(0.07f, h, 0.07f), metal, false);
            for (float y = 0.3f; y < topY - bottomY + 0.2f; y += 0.35f)
                VoxelKit.Cube("Barreau", go.transform, new Vector3(0, y, 0.28f), new Vector3(0.5f, 0.05f, 0.05f), metal, false);
            // Pattes de fixation dans le mur
            for (float y = 1f; y < topY - bottomY; y += 3f)
                foreach (float x in new[] { -0.26f, 0.26f })
                    VoxelKit.Cube("Patte", go.transform, new Vector3(x, y, 0.13f), new Vector3(0.05f, 0.05f, 0.26f), metal, false);

            var ladder = go.AddComponent<Ladder>();
            ladder.wallBase = new Vector3(wallPoint.x, bottomY, wallPoint.z);
            ladder.outward = outward;
            ladder.bottomY = bottomY;
            ladder.topY = topY;
            return ladder;
        }
    }
}
