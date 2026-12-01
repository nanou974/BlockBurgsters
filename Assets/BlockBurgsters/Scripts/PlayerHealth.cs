using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Santé et gilet pare-balles du joueur, mort et arrestation (façon GTA) :
    /// - la santé remonte toute seule jusqu'à la moitié quand on ne prend plus de coups ;
    /// - le gilet encaisse une bonne partie des dégâts ;
    /// - à 0 : écran « HORS LIGNE », on se réveille à l'hôpital (frais médicaux) ;
    /// - arrêté par la police : écran « ARRÊTÉ », on ressort du commissariat (amende).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth I { get; private set; }

        public const float MaxHealth = 100f, MaxArmor = 100f;
        public float health = MaxHealth;
        public float armor;

        public bool Dead { get; private set; }
        public bool Busted { get; private set; }
        /// <summary>Mort ou arrêté : le joueur ne contrôle plus rien.</summary>
        public bool Incapacitated => Dead || Busted;
        /// <summary>Raccourci : le joueur est mort ou arrêté.</summary>
        public static bool Down => I != null && I.Incapacitated;
        public float LastDamageTime { get; private set; } = -99f;
        public string LastBill { get; private set; }
        public float BillTime { get; private set; } = -99f;

        PlayerController pc;
        AudioSource heart;
        float downTime;
        GUIStyle bigStyle, smallStyle;

        void Awake()
        {
            I = this;
            pc = GetComponent<PlayerController>();
        }

        void Start()
        {
            var clip = SoundBank.Rec("coeur");
            if (clip != null) heart = SoundBank.AddLoop(gameObject, clip, 0f, 1f, 5f);
            if (heart != null) heart.spatialBlend = 0f;
        }

        /// <summary>Le joueur prend des dégâts (balle, coup, explosion, chute, accident).</summary>
        public void Damage(float amount, Vector3 from)
        {
            if (Incapacitated || amount <= 0f) return;
            float absorbed = Mathf.Min(armor, amount * 0.7f);
            armor -= absorbed;
            amount -= absorbed;
            health -= amount;
            LastDamageTime = Time.time;
            if (health <= 0f) { health = 0f; Die(); }
        }

        public void AddArmor(float amount) { armor = Mathf.Min(MaxArmor, armor + amount); }
        public void Heal(float amount) { health = Mathf.Min(MaxHealth, health + amount); }

        void Die()
        {
            Dead = true;
            downTime = 0f;
            if (pc.CurrentCar != null) pc.EjectFromVehicle(false);
            pc.Collapse();
            var fall = SoundBank.Rec("chute_corps");
            if (fall != null) SoundBank.PlayAt(fall, transform.position, 0.8f, 1f, 0f);
            Time.timeScale = 0.4f;
            Pedestrian.Spectacle(transform.position, 25f);
        }

        /// <summary>Arrêté par un policier.</summary>
        public void Arrest()
        {
            if (Incapacitated) return;
            Busted = true;
            downTime = 0f;
            if (pc.CurrentCar != null) pc.EjectFromVehicle(false);
            pc.Kneel();
            var radio = SoundBank.Rec("radio_police");
            if (radio != null) SoundBank.PlayAt(radio, transform.position, 0.6f, 1f, 0f);
        }

        void Update()
        {
            if (Incapacitated)
            {
                downTime += Time.unscaledDeltaTime;
                if (Dead && downTime > 1.6f) Time.timeScale = Mathf.MoveTowards(Time.timeScale, 1f, Time.unscaledDeltaTime);
                if (downTime > 5f) Respawn();
                if (heart != null) heart.volume = 0f;
                return;
            }
            // La santé remonte toute seule jusqu'à la moitié
            if (Time.time - LastDamageTime > 5f && health < MaxHealth * 0.5f)
                health = Mathf.Min(MaxHealth * 0.5f, health + 3f * Time.deltaTime);
            if (heart != null)
                heart.volume = Mathf.MoveTowards(heart.volume, health < 25f ? 0.8f : 0f, Time.deltaTime);
        }

        void Respawn()
        {
            bool dead = Dead;
            Dead = Busted = false;
            Time.timeScale = 1f;
            int fee = Mathf.Min(dead ? 500 : 800, Mathf.RoundToInt(Wallet.Money * 0.1f));
            if (fee > 0) Wallet.Spend(fee);
            LastBill = dead ? $"Frais d'hôpital : -${fee}" : $"Amende : -${fee}";
            BillTime = Time.time;
            health = MaxHealth;
            if (dead) armor = 0f;
            Wanted.Clear();
            var zone = ShopZone.Find(dead ? ShopKind.Hopital : ShopKind.Police);
            Vector3 spot = zone != null ? zone.door + Vector3.left * 1.2f : transform.position;
            pc.Respawn(CityTerrain.OnGround(spot, 0.2f) + Vector3.up * 0.1f);
            SaveGame.Save();
        }

        void OnGUI()
        {
            if (bigStyle == null)
            {
                bigStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 72, fontStyle = FontStyle.Bold };
                smallStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
                smallStyle.normal.textColor = Color.white;
            }
            // Voile rouge quand on prend des coups ou que la santé est basse
            float hurt = Mathf.Clamp01(1f - (Time.time - LastDamageTime) / 0.6f) * 0.35f;
            if (health < 25f && !Incapacitated) hurt = Mathf.Max(hurt, (0.18f + 0.08f * Mathf.Sin(Time.time * 6f)) * (1f - health / 25f));
            if (hurt > 0.01f)
            {
                GUI.color = new Color(0.8f, 0f, 0f, hurt);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            if (Incapacitated)
            {
                float k = Mathf.Clamp01(downTime / 1.2f);
                GUI.color = new Color(0f, 0f, 0f, 0.55f * k);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                bigStyle.normal.textColor = Dead ? new Color(1f, 0.25f, 0.3f, k) : new Color(0.35f, 0.65f, 1f, k);
                GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 100), Dead ? "HORS LIGNE" : "ARRÊTÉ", bigStyle);
                smallStyle.normal.textColor = new Color(1f, 1f, 1f, k);
                GUI.Label(new Rect(0, Screen.height * 0.35f + 90, Screen.width, 40),
                          Dead ? "Ton dernier live s'est mal terminé… direction la clinique Sainte-Bloc." : "La police de Blockburg t'emmène au poste.", smallStyle);
            }
            else if (Time.time - BillTime < 5f && LastBill != null)
            {
                smallStyle.normal.textColor = new Color(1f, 0.5f, 0.5f);
                GUI.Label(new Rect(0, 140, Screen.width, 40), LastBill, smallStyle);
            }

            // Barres de santé (verte) et de gilet (bleue), en bas à gauche
            if (!Incapacitated)
            {
                float w = 220f, x = 20f, y = Screen.height - 46f;
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(new Rect(x - 4, y - 4, w + 8, armor > 0f ? 34 : 20), Texture2D.whiteTexture);
                GUI.color = health < 25f ? new Color(1f, 0.3f, 0.3f) : new Color(0.4f, 0.95f, 0.45f);
                GUI.DrawTexture(new Rect(x, y, w * health / MaxHealth, 12), Texture2D.whiteTexture);
                if (armor > 0f)
                {
                    GUI.color = new Color(0.35f, 0.7f, 1f);
                    GUI.DrawTexture(new Rect(x, y + 16, w * armor / MaxArmor, 10), Texture2D.whiteTexture);
                }
                GUI.color = Color.white;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { I = null; }
    }
}
