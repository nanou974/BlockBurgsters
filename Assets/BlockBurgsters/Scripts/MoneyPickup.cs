using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>Le portefeuille du joueur.</summary>
    public static class Wallet
    {
        public static int Money { get; private set; }
        public static int LastGain { get; private set; }
        public static float LastGainTime { get; private set; } = -99f;

        public static int LastLoss { get; private set; }
        public static float LastLossTime { get; private set; } = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Money = 0; LastGain = 0; LastGainTime = -99f; LastLossTime = -99f; }

        public static void Set(int amount) { Money = Mathf.Max(0, amount); }

        /// <summary>Payer : renvoie false (et ne paie rien) s'il n'y a pas assez d'argent.</summary>
        public static bool Spend(int amount)
        {
            if (amount > Money) return false;
            Money -= amount;
            LastLoss = amount;
            LastLossTime = Time.time;
            SaveGame.Save();
            return true;
        }

        public static void Add(int amount)
        {
            Money += amount;
            SaveGame.MarkDirty();
            // Plusieurs liasses ramassées d'affilée : on additionne le « +$ » affiché
            LastGain = Time.time - LastGainTime < 1.5f ? LastGain + amount : amount;
            LastGainTime = Time.time;
        }
    }

    /// <summary>
    /// Une liasse de billets verts en micro-voxels, posée au sol, qui tourne sur elle-même.
    /// Il suffit de passer dessus (à pied ou en voiture) pour la ramasser.
    /// </summary>
    public class MoneyPickup : MonoBehaviour
    {
        public int amount;
        float born, baseY;
        Transform visual;
        static PlayerController player;

        public static MoneyPickup Spawn(Vector3 ground, int amount)
        {
            var go = new GameObject("Billets ($" + amount + ")");
            go.transform.position = ground;
            var m = go.AddComponent<MoneyPickup>();
            m.amount = amount;
            m.born = Time.time;
            m.baseY = ground.y;
            m.visual = new GameObject("Liasse").transform;
            m.visual.SetParent(go.transform, false);
            Color bill = VoxelKit.Hex("#5FBF5A"), dark = VoxelKit.Hex("#3E8C3B"), band = VoxelKit.Hex("#F2E6B8");
            int layers = Mathf.Clamp(amount / 20 + 1, 1, 5);
            for (int i = 0; i < layers; i++)
                VoxelKit.Cube("Billet", m.visual, new Vector3(0, 0.03f + i * 0.045f, 0), new Vector3(0.36f, 0.04f, 0.18f), i % 2 == 0 ? bill : dark, false);
            VoxelKit.Cube("Bande", m.visual, new Vector3(0, 0.02f + layers * 0.0225f, 0), new Vector3(0.07f, layers * 0.045f + 0.02f, 0.19f), band, false);
            VoxelKit.Cube("Dollar", m.visual, new Vector3(0, 0.05f + layers * 0.045f, 0), new Vector3(0.05f, 0.01f, 0.1f), VoxelKit.Glow(VoxelKit.Hex("#B8FFB0"), 1.2f), false);
            return m;
        }

        void Update()
        {
            float t = Time.time - born;
            // Tourne et flotte un peu au-dessus du sol pour qu'on la remarque
            visual.localRotation = Quaternion.Euler(0, t * 120f, 0);
            transform.position = new Vector3(transform.position.x, baseY + 0.15f + Mathf.Sin(t * 3f) * 0.06f, transform.position.z);

            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player != null && t > 0.4f)
            {
                Vector3 who = player.CurrentCar != null ? player.CurrentCar.transform.position : player.transform.position;
                Vector3 d = who - transform.position;
                float reach = player.CurrentCar != null ? 2.2f : 1.3f;
                if (Mathf.Abs(d.y) < 2f && new Vector2(d.x, d.z).magnitude < reach)
                {
                    Wallet.Add(amount);
                    var clip = SoundBank.Rec("argent");
                    if (clip != null) SoundBank.PlayAt(clip, transform.position, 0.7f, Random.Range(0.95f, 1.1f), 0f);
                    Destroy(gameObject);
                    return;
                }
            }
            if (t > 90f) Destroy(gameObject);   // personne ne l'a ramassée : un passant l'a prise
        }
    }
}
