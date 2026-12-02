using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    public enum ShopKind { Armurerie, Garage, Hopital, Police, Planque, Superette, Banque, Propriete, ArretBus, Metro, Vetements }

    /// <summary>Devant la porte d'une boutique : le joueur peut entrer (Y / E).</summary>
    public class ShopZone : MonoBehaviour
    {
        public static readonly List<ShopZone> All = new List<ShopZone>();

        public ShopKind kind;
        public string title;
        public string prompt;         // action affichée (« parler au vendeur ») ; sinon « entrer »
        public Vector3 door;          // point devant la porte, sur le trottoir
        public Vector3 carSpot;       // garage : où sort la voiture (x, z ; la hauteur suit le sol)
        public float carYaw;
        public string propId;               // propriété à vendre
        public GameObject forSale, ownedSign;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { All.Clear(); }

        /// <summary>La boutique devant laquelle on se tient (à pied).</summary>
        public static ShopZone Near(Vector3 p, float radius = 2.2f)
        {
            foreach (var z in All)
            {
                if (z.kind == ShopKind.Hopital || z.kind == ShopKind.Police) continue;   // pas de menu à l'hôpital ni au poste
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
    /// Le hall du garage : les voitures rangées (Inventory.Garage) y sont garées pour de vrai, une par place.
    /// Monte dans l'une d'elles et sors du garage : elle n'est plus rangée. Rentre une voiture dans l'allée
    /// et appuie sur E (Y) : elle va se garer à une place libre.
    /// </summary>
    public class GarageHall : MonoBehaviour
    {
        public static GarageHall I;
        public Vector3 center;
        public float leaveRadius = 10f;
        public Vector3[] bays = new Vector3[0];
        public float yaw = 270f;

        class Parked { public string key; public CarController car; public int bay; }
        readonly List<Parked> parked = new List<Parked>();
        float nextSync;

        void Awake() { if (I == null) I = this; }
        void OnDestroy() { if (I == this) I = null; }

        /// <summary>Cette voiture est-elle une des voitures garées dans le hall ?</summary>
        public static bool Holds(CarController car)
        {
            if (I == null || car == null) return false;
            foreach (var p in I.parked) if (p.car == car) return true;
            return false;
        }

        void Update()
        {
            if (Time.time < nextSync) return;
            nextSync = Time.time + 0.4f;
            Sync();
        }

        void Sync()
        {
            bool changed = false;
            // Voitures sorties du garage (ou détruites) : elles ne sont plus rangées
            for (int i = parked.Count - 1; i >= 0; i--)
            {
                var p = parked[i];
                bool gone = p.car == null || p.car.Wrecked;
                if (!gone)
                {
                    Vector3 d = p.car.transform.position - center; d.y = 0f;
                    gone = d.magnitude > leaveRadius;
                }
                if (!gone) continue;
                int idx = Inventory.Garage.IndexOf(p.key);
                if (idx >= 0) { Inventory.Garage.RemoveAt(idx); changed = true; }
                parked.RemoveAt(i);
            }
            if (changed) SaveGame.Save();

            // Les voitures rangées qui ne sont pas encore garées dans le hall (début de partie, voiture qu'on vient de ranger)
            var want = new Dictionary<string, int>();
            foreach (var key in Inventory.Garage) want[key] = (want.TryGetValue(key, out int c) ? c : 0) + 1;
            var have = new Dictionary<string, int>();
            for (int i = parked.Count - 1; i >= 0; i--)
            {
                var p = parked[i];
                int h = (have.TryGetValue(p.key, out int c) ? c : 0) + 1;
                want.TryGetValue(p.key, out int w);
                if (h > w && !p.car.HasDriver)
                {
                    // Plus dans l'inventaire (partie effacée…) : on la retire
                    Destroy(p.car.gameObject);
                    parked.RemoveAt(i);
                    continue;
                }
                have[p.key] = h;
            }
            foreach (var kv in want)
            {
                have.TryGetValue(kv.Key, out int h);
                for (int n = h; n < kv.Value; n++)
                {
                    int bay = FreeBay();
                    if (bay < 0) return;
                    ShopMenu.ParseCar(kv.Key, out string model, out Color paint);
                    var car = ShopMenu.SpawnCar(model, paint, bays[bay], yaw);
                    car.name = "Voiture rangée : " + ShopMenu.ModelName(model);
                    parked.Add(new Parked { key = kv.Key, car = car, bay = bay });
                }
            }
        }

        int FreeBay()
        {
            for (int b = 0; b < bays.Length; b++)
            {
                bool used = false;
                foreach (var p in parked) if (p.bay == b) { used = true; break; }
                if (used) continue;
                // Une voiture (la nôtre, garée de travers) occupe peut-être déjà la place
                if (Physics.CheckBox(bays[b] + Vector3.up * 0.6f, new Vector3(1.0f, 0.4f, 2.1f), Quaternion.Euler(0f, yaw, 0f), ~0, QueryTriggerInteraction.Ignore)) continue;
                return b;
            }
            return -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { I = null; }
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
            else if (zone.kind == ShopKind.Planque)
            {
                bool wanted = Wanted.Stars > 0;
                items.Add(new Item { label = wanted ? "Dormir (impossible : la police te cherche)" : "Dormir 6 heures (santé au maximum)", right = "", enabled = !wanted, act = Sleep });
                items.Add(new Item { label = "Sauvegarder la partie", right = "", enabled = true, act = () => { SaveGame.Save(); Say("Partie sauvegardée.", false); } });
            }
            else if (zone.kind == ShopKind.Superette)
            {
                var heal = PlayerHealth.I;
                bool full = heal == null || heal.health >= PlayerHealth.MaxHealth;
                items.Add(new Item { label = full ? "Barre « Cubi-Choc » (tu es en pleine forme)" : "Barre « Cubi-Choc » (+40 santé)", right = "$" + 15, enabled = !full, act = () => BuyFood(15, 40f) });
                items.Add(new Item { label = full ? "Menu « Bloc-Burger » (tu es en pleine forme)" : "Menu « Bloc-Burger » (santé au maximum)", right = "$" + 40, enabled = !full, act = () => BuyFood(40, 100f) });
                AddRobItem();
            }
            else if (zone.kind == ShopKind.Banque)
            {
                items.Add(new Item { label = "Consulter ton compte", right = "", enabled = true, act = () => Say($"Solde : ${Wallet.Money:N0}. Recettes de tes propriétés : ${Properties.DailyIncome:N0} par jour.", false) });
                AddRobItem();
            }
            else if (zone.kind == ShopKind.Vetements)
            {
                var hero = Career.Current;
                var worn = Wardrobe.Worn(hero);
                foreach (var o in Wardrobe.All)
                {
                    if (o.hero != hero) continue;
                    var outfit = o;
                    if (o == worn) items.Add(new Item { label = o.name + " (tu la portes)", right = "", enabled = false, swatch = Wardrobe.C(o.main) });
                    else if (Wardrobe.Owned.Contains(o.id)) items.Add(new Item { label = "Enfiler : " + o.name, right = "", enabled = true, act = () => WearOutfit(outfit), swatch = Wardrobe.C(o.main) });
                    else items.Add(new Item { label = "Acheter : " + o.name, right = "$" + o.price, enabled = true, act = () => BuyOutfit(outfit), swatch = Wardrobe.C(o.main) });
                }
            }
            else if (zone.kind == ShopKind.Propriete)
            {
                var p = Properties.Get(zone.propId);
                if (p != null)
                {
                    if (Properties.Owned.Contains(p.id))
                        items.Add(new Item { label = $"Tu possèdes {p.name} : +${p.income} chaque jour à minuit", right = "", enabled = false });
                    else
                        items.Add(new Item { label = $"Acheter {p.name} (rapporte ${p.income} / jour)", right = "$" + p.price, enabled = true, act = () => BuyProperty(p) });
                }
            }
            else if (zone.kind == ShopKind.ArretBus || zone.kind == ShopKind.Metro)
            {
                bool metro = zone.kind == ShopKind.Metro;
                int price = metro ? Transit.MetroPrice : Transit.BusPrice;
                bool wanted = Wanted.Stars > 0;
                foreach (var z in ShopZone.All)
                {
                    if (z == zone || z.kind != zone.kind) continue;
                    var dest = z;
                    string name = z.title.Replace("BlocMétro · ", "").Replace("Arrêt ", "");
                    items.Add(new Item { label = (wanted ? "(police à tes trousses) " : "Aller à : ") + name, right = "$" + price, enabled = !wanted,
                                         act = () => Travel(dest, metro, price) });
                }
            }
            else
            {
                for (int k = 0; k < Inventory.Garage.Count; k++)
                {
                    int index = k;
                    ParseCar(Inventory.Garage[k], out string model, out Color paint);
                    if (GarageHall.I != null)   // les voitures sont garées dans le hall : il suffit de monter dedans
                        items.Add(new Item { label = $"Place {k + 1} : " + ModelName(model), right = "", enabled = false, swatch = paint });
                    else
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

        void AddRobItem()
        {
            float wait = Robbery.CooldownLeft(zone);
            bool can = Robbery.CanStart(out string why) && wait <= 0f;
            string label = wait > 0f ? $"Braquer (déjà vidé, reviens dans {Mathf.CeilToInt(wait)} h)"
                         : why != null ? $"Braquer ({why})"
                         : zone.kind == ShopKind.Banque ? "BRAQUER LA BANQUE (30 s à tenir, 3 étoiles)" : "Braquer la caisse (9 s à tenir, la police arrive)";
            items.Add(new Item { label = label, right = "", enabled = can, act = () => { var z = zone; Close(); Robbery.Begin(z); } });
        }

        void Sleep()
        {
            if (DayNight.I != null) DayNight.I.Advance(6f);
            if (PlayerHealth.I != null) PlayerHealth.I.Heal(PlayerHealth.MaxHealth);
            SaveGame.Save();
            Say("Bien dormi ! Il est " + (DayNight.I != null ? DayNight.I.Clock : "plus tard") + ".", false);
        }

        void BuyFood(int price, float heal)
        {
            if (!Wallet.Spend(price)) { Say("Pas assez d'argent !", true); return; }
            if (PlayerHealth.I != null) PlayerHealth.I.Heal(heal);
            PlayCash();
            Say("Miam. Ça va mieux !", false);
        }

        void Travel(ShopZone dest, bool metro, int price)
        {
            if (Wanted.Stars > 0) { Say("Les contrôleurs t'attendent avec la police… Sème-la d'abord !", true); return; }
            if (!Wallet.Spend(price)) { Say("Pas assez d'argent pour le ticket !", true); return; }
            PlayCash();
            Close();
            Transit.TravelTo(dest, metro);
        }

        void BuyProperty(PropertyDef p)
        {
            if (!Properties.Buy(p.id)) { Say("Pas assez d'argent !", true); return; }
            PlayCash();
            Say($"{p.name} est à toi ! Elle rapporte ${p.income} chaque jour à minuit.", false);
        }

        void BuyOutfit(Wardrobe.Outfit o)
        {
            if (!Wallet.Spend(o.price)) { Say("Pas assez d'argent !", true); return; }
            Wardrobe.Owned.Add(o.id);
            PlayCash();
            Wardrobe.Wear(o);
            Say("Ça te va super bien ! (" + o.name + ")", false);
        }

        void WearOutfit(Wardrobe.Outfit o)
        {
            Wardrobe.Wear(o);
            Say("Tu as enfilé : " + o.name + ".", false);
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
            "bus" => "Cubobus (bus)",
            "horsbord" => "Requin (hors-bord)",
            "jetski" => "Ricochet (scooter des mers)",
            "yacht" => "Le Magnat (yacht)",
            "helico" => "Libellule (hélicoptère)",
            "avion" => "Albatros (avion)",
            _ => "Fulmina (sportive)",
        };

        public static CarController SpawnCar(string model, Color paint, Vector3 pos, float yaw)
        {
            var car = SpawnModel(model, paint, pos, yaw);
            if (car != null) car.theftReported = true;   // c'est la voiture du joueur : personne n'appelle la police
            return car;
        }

        static CarController SpawnModel(string model, Color paint, Vector3 pos, float yaw)
        {
            switch (model)
            {
                case "taxi": return CarFactory.CreateTaxi(pos, yaw);
                case "petoche": return CarFactory.CreateOldCar(pos, yaw, paint);
                case "moto": return CarFactory.CreateMoto(pos, yaw, paint);
                case "velo": return CarFactory.CreateBicycle(pos, yaw, paint);
                case "police": return CarFactory.CreatePoliceCar(pos, yaw);
                case "bus": return CarFactory.CreateBus(pos, yaw, paint);
                case "horsbord": return CarFactory.CreateSpeedboat(pos, yaw, paint);
                case "jetski": return CarFactory.CreateJetski(pos, yaw, paint);
                case "yacht": return CarFactory.CreateYacht(pos, yaw);
                case "helico": return CarFactory.CreateHeli(pos, yaw, paint);
                case "avion": return CarFactory.CreatePlane(pos, yaw);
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
            GUI.color = zone.kind switch
            {
                ShopKind.Garage => new Color(0.13f, 0.9f, 1f),
                ShopKind.Planque => new Color(0.4f, 1f, 0.5f),
                ShopKind.Superette => new Color(0.3f, 0.9f, 0.4f),
                ShopKind.Banque => new Color(1f, 0.82f, 0.3f),
                ShopKind.Vetements => new Color(0.7f, 0.42f, 1f),
                ShopKind.Propriete => new Color(1f, 0.55f, 0.9f),
                ShopKind.ArretBus => new Color(0.12f, 0.71f, 0.66f),
                ShopKind.Metro => new Color(1f, 0.82f, 0.23f),
                _ => new Color(1f, 0.31f, 0.37f),
            };
            GUI.DrawTexture(new Rect(r.x, r.y, w, 5f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(r.x + 20, r.y + 12, w - 40, 36), zone.title, title);
            var money = new GUIStyle(title) { alignment = TextAnchor.MiddleRight, fontSize = 22 };
            money.normal.textColor = new Color(0.55f, 1f, 0.5f);
            GUI.Label(new Rect(r.x + 20, r.y + 12, w - 40, 36), "$ " + Wallet.Money.ToString("N0"), money);

            string sub = zone.kind switch
            {
                ShopKind.Garage => $"Places : {Inventory.Garage.Count} / {Inventory.GarageSlots}. Monte dans une voiture pour partir avec. Pour en ranger une, entre en voiture dans l'allée et appuie sur E (Y).",
                ShopKind.Planque => "Ta planque : dormir fait passer le temps et remet ta santé au maximum.",
                ShopKind.Superette => "Le caissier : « Bienvenue au Bloc-Market ! Ouvert 24 h / 24. » (Il a un bouton d'alarme sous le comptoir…)",
                ShopKind.Banque => "Le banquier : « Bonjour, que puis-je pour vous ? » Le coffre est plein… et 4 étoiles à la sortie pour qui le braque.",
                ShopKind.Vetements => "La vendeuse : « Coucou ! Toute la collection est en rayon, ça va être canon sur toi. »",
                ShopKind.Propriete => Properties.Get(zone.propId)?.desc ?? "",
                ShopKind.ArretBus => $"Cubobus : ticket ${Transit.BusPrice}. Choisis ton arrêt (ou attends le bus et monte… à ta façon).",
                ShopKind.Metro => $"BlocMétro : ticket ${Transit.MetroPrice}. Rapide, propre, presque à l'heure.",
                _ => "Le vendeur : « Salut l'ami ! Chaque arme est livrée avec un chargeur. Pas de questions, pas de facture. »",
            };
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
