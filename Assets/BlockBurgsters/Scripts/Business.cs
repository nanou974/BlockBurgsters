using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>Une propriété qu'on peut acheter : elle rapporte de l'argent chaque jour de jeu (à minuit).</summary>
    public class PropertyDef
    {
        public string id, name, desc;
        public int price, income;
    }

    /// <summary>Les propriétés de Blockburg (noms originaux) et celles que possède le joueur. Sauvegardé.</summary>
    public static class Properties
    {
        public static readonly List<PropertyDef> All = new List<PropertyDef>
        {
            new PropertyDef { id = "laverie", name = "Laverie « Mousse-Bloc »", desc = "Des machines qui tournent jour et nuit", price = 12000, income = 700 },
            new PropertyDef { id = "snack", name = "Snack « Le Cube »", desc = "Burgers carrés et frites en dés", price = 25000, income = 1500 },
            new PropertyDef { id = "club", name = "Club « Néon BlockTok »", desc = "La boîte où tous les influenceurs se montrent", price = 60000, income = 3800 },
            new PropertyDef { id = "tour", name = "Tour « Prestige Cubique »", desc = "Bureaux de luxe en plein centre", price = 150000, income = 9500 },
        };

        public static readonly HashSet<string> Owned = new HashSet<string>();
        public static PropertyDef Get(string id) => All.Find(p => p.id == id);
        public static int DailyIncome { get { int s = 0; foreach (var p in All) if (Owned.Contains(p.id)) s += p.income; return s; } }

        public static string LastIncomeText { get; private set; }
        public static float LastIncomeTime { get; private set; } = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Owned.Clear(); LastIncomeTime = -99f; DayNight.NewDay -= PayDay; DayNight.NewDay += PayDay; }

        public static bool Buy(string id)
        {
            var p = Get(id);
            if (p == null || Owned.Contains(id) || !Wallet.Spend(p.price)) return false;
            Owned.Add(id);
            RefreshSigns();
            SaveGame.Save();
            return true;
        }

        /// <summary>Minuit : chaque propriété verse sa recette.</summary>
        static void PayDay()
        {
            int total = DailyIncome;
            if (total <= 0) return;
            Wallet.Add(total);
            LastIncomeText = $"Recettes de tes propriétés : +${total:N0}";
            LastIncomeTime = Time.time;
            var clip = SoundBank.Rec("caisse");
            if (clip != null && Camera.main != null) SoundBank.PlayAt(clip, Camera.main.transform.position, 0.6f, 1f, 0f);
        }

        /// <summary>Panneaux « À VENDRE » / « À TOI » sur les façades.</summary>
        public static void RefreshSigns()
        {
            foreach (var z in ShopZone.All)
            {
                if (z.kind != ShopKind.Propriete) continue;
                bool mine = Owned.Contains(z.propId);
                if (z.forSale != null) z.forSale.SetActive(!mine);
                if (z.ownedSign != null) z.ownedSign.SetActive(mine);
            }
        }
    }

    /// <summary>
    /// Braquages façon GTA : à la supérette (petit butin) ou à la banque (gros coup).
    /// On lance le braquage depuis le menu, arme à feu en main, puis il faut rester sur place
    /// le temps que la caisse (ou le coffre) se vide… pendant que la police arrive.
    /// </summary>
    public class Robbery : MonoBehaviour
    {
        public static Robbery I { get; private set; }
        public static bool Active => I != null && I.zone != null;
        public static float Progress => Active ? Mathf.Clamp01(I.time / I.duration) : 0f;

        ShopZone zone;
        float time, duration;
        PlayerController player;
        string message; float messageTime = -99f; bool messageGood;
        GUIStyle big, small;
        readonly Dictionary<ShopZone, float> lastRobbed = new Dictionary<ShopZone, float>();

        /// <summary>Un braquage vient de réussir (pour les missions).</summary>
        public static event System.Action<ShopZone> Completed;

        void Awake() { I = this; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { I = null; Completed = null; }

        /// <summary>Remet le compteur à zéro (une mission a besoin de ce coffre tout de suite).</summary>
        public static void ClearCooldown(ShopZone z) { if (I != null && z != null) I.lastRobbed.Remove(z); }

        public static bool IsBank(ShopZone z) => z.kind == ShopKind.Banque;

        /// <summary>Heures de jeu avant de pouvoir rebraquer cet endroit (0 = possible).</summary>
        public static float CooldownLeft(ShopZone z)
        {
            if (I == null || !I.lastRobbed.TryGetValue(z, out float t) || DayNight.I == null) return 0f;
            float wait = IsBank(z) ? 48f : 24f;
            return Mathf.Max(0f, t + wait - DayNight.I.TotalHours);
        }

        public static bool CanStart(out string why)
        {
            var w = Inventory.CurrentDef;
            why = null;
            if (Active) { why = "Un braquage est déjà en cours"; return false; }
            if (!w.IsGun || w.thrown) { why = "Il faut une arme à feu en main (roue des armes : LB)"; return false; }
            return true;
        }

        public static void Begin(ShopZone z)
        {
            if (I == null) return;
            I.zone = z;
            I.time = 0f;
            I.duration = IsBank(z) ? 30f : 9f;
            if (I.player == null) I.player = FindFirstObjectByType<PlayerController>();
            // Le caissier appuie sur l'alarme : la police est prévenue
            Wanted.Set(Mathf.Max(Wanted.Stars, IsBank(z) ? 3 : 1), z.door);
            var radio = SoundBank.Rec("radio_police");
            if (radio != null) SoundBank.PlayAt(radio, z.door, 0.5f, 1f, 0f);
            Pedestrian.Gunshot(z.door, I.player != null ? I.player.transform : null);
            I.Say(IsBank(z) ? "BRAQUAGE ! Tiens bon le temps que le coffre s'ouvre…" : "BRAQUAGE ! Le caissier remplit le sac…", true);
        }

        void Say(string text, bool good) { message = text; messageGood = good; messageTime = Time.time; }

        void Update()
        {
            if (zone == null) return;
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            Vector3 d = player.transform.position - zone.door; d.y = 0f;
            if (PlayerHealth.Down || player.CurrentCar != null || d.magnitude > 10f)
            {
                Say("Braquage raté : tu es parti trop tôt !", false);
                zone = null;
                return;
            }
            time += Time.deltaTime;
            if (time < duration) return;

            // Butin !
            bool bank = IsBank(zone);
            int loot = bank ? Random.Range(12000, 20001) : Random.Range(400, 901);
            loot = loot / 10 * 10;
            Wallet.Add(loot);
            var clip = SoundBank.Rec("argent");
            if (clip != null) SoundBank.PlayAt(clip, player.transform.position, 0.9f, 1f, 0f);
            if (DayNight.I != null) lastRobbed[zone] = DayNight.I.TotalHours;
            Wanted.Set(Mathf.Max(Wanted.Stars, bank ? 4 : 2), zone.door);
            Say(bank ? $"Coffre vidé : +${loot:N0} ! Sème la police !" : $"Caisse vidée : +${loot:N0} ! File !", true);
            SaveGame.Save();
            var done = zone;
            zone = null;
            Completed?.Invoke(done);
        }

        void OnGUI()
        {
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24, fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
                small.normal.textColor = Color.white;
            }
            if (zone != null)
            {
                float w = 360f, x = (Screen.width - w) / 2f, y = 170f;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(x - 4, y - 4, w + 8, 22), Texture2D.whiteTexture);
                GUI.color = new Color(0.4f, 1f, 0.45f);
                GUI.DrawTexture(new Rect(x, y, w * Progress, 14), Texture2D.whiteTexture);
                GUI.color = Color.white;
                Vector3 d = player.transform.position - zone.door; d.y = 0f;
                GUI.Label(new Rect(0, y + 18, Screen.width, 24),
                          $"Reste près de la porte ({Mathf.CeilToInt(duration - time)} s)" + (d.magnitude > 7f ? "  — tu t'éloignes !" : ""), small);
            }
            if (Time.time - messageTime < 4f)
            {
                big.normal.textColor = messageGood ? new Color(0.5f, 1f, 0.55f) : new Color(1f, 0.45f, 0.45f);
                GUI.Label(new Rect(0, 120, Screen.width, 40), message, big);
            }
            if (Time.time - Properties.LastIncomeTime < 5f)
            {
                big.normal.textColor = new Color(0.55f, 1f, 0.5f);
                GUI.Label(new Rect(0, 210, Screen.width, 40), Properties.LastIncomeText, big);
            }
        }
    }
}
