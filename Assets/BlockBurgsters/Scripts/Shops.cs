using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    public enum ShopKind { Armurerie, Garage, Hopital, Police }

    /// <summary>Devant la porte d'une boutique : le joueur peut entrer (Y / E).</summary>
    public class ShopZone : MonoBehaviour
    {
        public static readonly List<ShopZone> All = new List<ShopZone>();

        public ShopKind kind;
        public string title;
        public Vector3 door;          // point devant la porte, sur le trottoir
        public Vector3 carSpot;       // garage : où sort la voiture (x, z ; la hauteur suit le sol)
        public float carYaw;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { All.Clear(); }

        /// <summary>La boutique devant laquelle on se tient (à pied).</summary>
        public static ShopZone Near(Vector3 p, float radius = 2.2f)
        {
            foreach (var z in All)
            {
                if (z.kind != ShopKind.Armurerie && z.kind != ShopKind.Garage) continue;   // pas de menu à l'hôpital ni au poste
                Vector3 d = z.door - p; d.y = 0f;
                if (d.magnitude < radius && Mathf.Abs(z.door.y - p.y) < 2f) return z;
            }
            return null;
        }

        /// <summary>Le garage devant lequel est garée une voiture.</summary>
        public static ShopZone GarageNear(Vector3 p, float radius = 6f)
        {
            foreach (var z in All)
            {
                if (z.kind != ShopKind.Garage) continue;
                Vector3 d = z.carSpot - p; d.y = 0f;
                if (d.magnitude < radius) return z;
            }
            return null;
        }

        /// <summary>Le premier bâtiment de ce type (hôpital, commissariat…).</summary>
        public static ShopZone Find(ShopKind kind)
        {
            foreach (var z in All) if (z.kind == kind) return z;
            return null;
        }

        public Vector3 CarSpotOnGround => CityTerrain.OnGround(carSpot, 0.6f);
    }

    /// <summary>
    /// Menu des boutiques (armurerie : acheter armes et munitions ; garage : sortir une voiture).
    /// Croix / stick gauche / flèches pour choisir, A / Entrée pour valider, B / E / Retour pour sortir.
    /// </summary>
    public class ShopMenu : MonoBehaviour
    {
        static ShopMenu inst;
        public static bool IsOpen => inst != null && inst.zone != null;
        /// <summary>Image où le menu s'est fermé (pour que la touche qui ferme ne fasse pas autre chose).</summary>
        public static int ClosedFrame { get; private set; } = -10;

        ShopZone zone;
        int sel, openFrame;
        string msg; float msgTime = -99f; bool msgBad;
        GUIStyle title, line, small;

        struct Item { public string label, right; public bool enabled; public System.Action act; public Color? swatch; }
        readonly List<Item> items = new List<Item>();

        void Awake() { inst = this; }

        public static void Open(ShopZone z)
        {
            if (inst == null) return;
            inst.zone = z;
            inst.sel = 0;
            inst.openFrame = Time.frameCount;
            inst.msgTime = -99f;
            SoundBank.PlayAt(SoundBank.Door(true), z.door + Vector3.up, 0.5f, 1f, 0f);
        }

        public static void Close()
        {
            if (inst == null || inst.zone == null) return;
            SoundBank.PlayAt(SoundBank.Door(false), inst.zone.door + Vector3.up, 0.5f, 1f, 0f);
            inst.zone = null;
            ClosedFrame = Time.frameCount;
            SaveGame.Save();
        }

        void Say(string text, bool bad) { msg = text; msgBad = bad; msgTime = Time.unscaledTime; }

        void Rebuild()
        {
            items.Clear();
            if (zone.kind == ShopKind.Armurerie)
            {
                foreach (var w in Weapons.All)
                {
                    if (w.id == "poings") continue;
                    var weapon = w;
                    if (!Inventory.Owned.Contains(w.id))
                        items.Add(new Item { label = "Acheter " + w.name, right = "$" + w.price, enabled = true, act = () => BuyWeapon(weapon) });
                    else if (w.IsGun)
                        items.Add(new Item { label = $"Recharge {w.name} (+{w.ammoPack} {w.ammoName}, tu en as {Inventory.AmmoOf(w.id)})",
                                             right = "$" + w.ammoPrice, enabled = true, act = () => BuyAmmo(weapon) });
                    else
                        items.Add(new Item { label = w.name + " (déjà à toi)", right = "", enabled = false });
                }
                float armor = PlayerHealth.I != null ? PlayerHealth.I.armor : 0f;
                items.Add(new Item { label = armor >= PlayerHealth.MaxArmor ? "Gilet pare-balles (déjà au complet)" : $"Gilet pare-balles (tu as {Mathf.RoundToInt(armor)} %)",
                                     right = "$" + ArmorPrice, enabled = armor < PlayerHealth.MaxArmor, act = BuyArmor });
            }
            else
            {
                for (int k = 0; k < Inventory.Garage.Count; k++)
                {
                    int index = k;
                    ParseCar(Inventory.Garage[k], out string model, out Color paint);
                    items.Add(new Item { label = "Sortir : " + ModelName(model), right = "", enabled = true, act = () => TakeCar(index), swatch = paint });
                }
            }
            items.Add(new Item { label = "Sortir de la boutique", right = "", enabled = true, act = Close });
        }

        void BuyWeapon(WeaponDef w)
        {
            if (!Wallet.Spend(w.price)) { Say("Pas assez d'argent !", true); return; }
            Inventory.Give(w.id);
            Inventory.Current = w.id;
            SaveGame.Save();
            PlayCash();
            Say(w.name + " achetée ! Elle est dans ta main (roue des armes : LB + stick droit).", false);
        }

        const int ArmorPrice = 250;

        void BuyArmor()
        {
            if (PlayerHealth.I == null) return;
            if (!Wallet.Spend(ArmorPrice)) { Say("Pas assez d'argent !", true); return; }
            PlayerHealth.I.AddArmor(PlayerHealth.MaxArmor);
            PlayCash();
            Say("Gilet pare-balles enfilé : il encaisse une bonne partie des balles.", false);
        }

        void BuyAmmo(WeaponDef w)
        {
            if (!Wallet.Spend(w.ammoPrice)) { Say("Pas assez d'argent !", true); return; }
            Inventory.Ammo[w.id] = Inventory.AmmoOf(w.id) + w.ammoPack;
            SaveGame.Save();
            PlayCash();
            var clip = SoundBank.Rec("arme_recharge");
            if (clip != null) SoundBank.PlayAt(clip, zone.door + Vector3.up, 0.6f, 1f, 0f);
            Say($"+{w.ammoPack} {w.ammoName} pour {w.name}.", false);
        }

        void PlayCash()
        {
            var clip = SoundBank.Rec("caisse");
            if (clip != null) SoundBank.PlayAt(clip, zone.door + Vector3.up, 0.8f, 1f, 0f);
        }

        void TakeCar(int index)
        {
            Vector3 spot = zone.CarSpotOnGround;
            Quaternion rot = Quaternion.Euler(0f, zone.carYaw, 0f);
            if (Physics.CheckBox(spot + Vector3.up * 1.2f, new Vector3(1.1f, 0.5f, 2.4f), rot, ~0, QueryTriggerInteraction.Ignore))
            {
                Say("La place devant le garage est occupée.", true);
                return;
            }
            ParseCar(Inventory.Garage[index], out string model, out Color paint);
            Inventory.Garage.RemoveAt(index);
            SaveGame.Save();
            SpawnCar(model, paint, spot, zone.carYaw);
            SoundBank.PlayAt(SoundBank.Door(true), spot, 0.6f, 0.7f);
            Close();
        }

        // ---------- Voitures du garage ----------

        public static string CarKey(CarController car) => (car.modelId ?? "fulmina") + "|" + ColorUtility.ToHtmlStringRGB(car.paint);

        public static void ParseCar(string key, out string model, out Color paint)
        {
            var parts = key.Split('|');
            model = parts[0];
            paint = Color.white;
            if (parts.Length > 1) ColorUtility.TryParseHtmlString("#" + parts[1], out paint);
        }

        public static string ModelName(string model) => model switch
        {
            "petoche" => "Pétoche (guimbarde)",
            "taxi" => "Taxi",
            "moto" => "Zigzag (moto)",
            "velo" => "Pédalo (vélo)",
            "police" => "Intercepteur (police)",
            _ => "Fulmina (sportive)",
        };

        public static CarController SpawnCar(string model, Color paint, Vector3 pos, float yaw)
        {
            switch (model)
            {
                case "taxi": return CarFactory.CreateTaxi(pos, yaw);
                case "petoche": return CarFactory.CreateOldCar(pos, yaw, paint);
                case "moto": return CarFactory.CreateMoto(pos, yaw, paint);
                case "velo": return CarFactory.CreateBicycle(pos, yaw, paint);
                case "police": return CarFactory.CreatePoliceCar(pos, yaw);
                default: return CarFactory.CreateSportsCar(pos, yaw, paint);
            }
        }

        // ---------- Boucle ----------

        void Update()
        {
            if (zone == null) return;
            Rebuild();
            if (Time.frameCount == openFrame) return;   // le Y qui a ouvert le menu ne le referme pas
            int move = BBInput.MenuMove;
            if (move != 0) sel = (sel + move + items.Count) % items.Count;
            sel = Mathf.Clamp(sel, 0, items.Count - 1);
            if (BBInput.MenuConfirm)
            {
                var it = items[sel];
                if (it.enabled) it.act?.Invoke();
            }
            else if (BBInput.MenuBack) Close();
        }

        void OnGUI()
        {
            if (zone == null) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                title.normal.textColor = Color.white;
                line = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleLeft, richText = true };
                small = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft, wordWrap = true };
                small.normal.textColor = new Color(0.8f, 0.82f, 0.9f);
            }
            float w = 780f, rowH = 34f;
            float h = 150f + items.Count * rowH;
            var r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = zone.kind == ShopKind.Garage ? new Color(0.13f, 0.9f, 1f) : new Color(1f, 0.31f, 0.37f);
            GUI.DrawTexture(new Rect(r.x, r.y, w, 5f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(r.x + 20, r.y + 12, w - 40, 36), zone.title, title);
            var money = new GUIStyle(title) { alignment = TextAnchor.MiddleRight, fontSize = 22 };
            money.normal.textColor = new Color(0.55f, 1f, 0.5f);
            GUI.Label(new Rect(r.x + 20, r.y + 12, w - 40, 36), "$ " + Wallet.Money.ToString("N0"), money);

            string sub = zone.kind == ShopKind.Garage
                ? $"Places : {Inventory.Garage.Count} / {Inventory.GarageSlots}. Pour ranger une voiture, gare-toi devant le rideau et appuie sur Y."
                : "Chaque arme achetée est livrée avec un chargeur.";
            GUI.Label(new Rect(r.x + 20, r.y + 50, w - 40, 40), sub, small);

            float y = r.y + 96;
            for (int k = 0; k < items.Count; k++)
            {
                var it = items[k];
                var row = new Rect(r.x + 12, y, w - 24, rowH - 4);
                if (k == sel)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.16f);
                    GUI.DrawTexture(row, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                float x = row.x + 12;
                if (it.swatch.HasValue)
                {
                    GUI.color = it.swatch.Value;
                    GUI.DrawTexture(new Rect(x, row.y + 7, 24, row.height - 14), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    x += 34;
                }
                line.normal.textColor = !it.enabled ? new Color(0.55f, 0.55f, 0.6f)
                                      : k == sel ? new Color(1f, 0.9f, 0.35f) : Color.white;
                GUI.Label(new Rect(x, row.y, row.width - 110, row.height), (k == sel ? "▶ " : "   ") + it.label, line);
                var right = new GUIStyle(line) { alignment = TextAnchor.MiddleRight };
                bool afford = it.right.StartsWith("$") && int.Parse(it.right.Substring(1)) <= Wallet.Money;
                right.normal.textColor = it.right.Length == 0 ? Color.white : afford ? new Color(0.55f, 1f, 0.5f) : new Color(1f, 0.45f, 0.45f);
                GUI.Label(new Rect(row.x, row.y, row.width - 12, row.height), it.right, right);
                y += rowH;
            }

            float since = Time.unscaledTime - msgTime;
            if (since < 3f)
            {
                var m = new GUIStyle(line) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                m.normal.textColor = msgBad ? new Color(1f, 0.4f, 0.4f) : new Color(0.55f, 1f, 0.5f);
                GUI.Label(new Rect(r.x, r.yMax - 50, w, 26), msg, m);
            }
            GUI.Label(new Rect(r.x + 20, r.yMax - 22, w - 40, 20),
                      "Croix / flèches : choisir    A / Entrée : valider    B / E : sortir", small);
        }
    }
}
