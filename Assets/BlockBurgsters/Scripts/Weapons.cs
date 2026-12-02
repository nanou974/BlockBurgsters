using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>Fiche d'une arme : prix, dégâts, cadence… (modèles et noms originaux de Blockburg).</summary>
    public class WeaponDef
    {
        public string id, name, desc;
        public int price;             // prix de l'arme à l'armurerie
        public int ammoPrice, ammoPack;
        public float damage, fireDelay, range, spread;
        public int pellets = 1;       // plombs par tir (fusil à pompe)
        public bool melee, twoHanded, automatic;
        public bool scoped;           // lunette (fusil de précision)
        public bool rocket, thrown;   // lance-roquettes, grenades : projectiles qui explosent
        public float blast;           // rayon de l'explosion
        public string ammoName = "balles";
        public string sound;          // enregistrement dans Resources/Sons
        public bool IsGun => !melee;
    }

    public static class Weapons
    {
        public static readonly List<WeaponDef> All = new List<WeaponDef>
        {
            new WeaponDef { id = "poings", name = "Poings", desc = "Gratuit, toujours sur soi", melee = true },
            new WeaponDef { id = "couteau", name = "Couteau « Tranche-Bloc »", desc = "Discret et mortel au corps à corps", price = 90, melee = true, damage = 55f },
            new WeaponDef { id = "batte", name = "Batte « Cogne-Bloc »", desc = "Frappe plus fort que les poings", price = 150, melee = true, damage = 45f },
            new WeaponDef { id = "petoire", name = "Pistolet « Pétoire 9 »", desc = "Précis, coup par coup", price = 400, ammoPrice = 40, ammoPack = 60,
                            damage = 34f, fireDelay = 0.28f, range = 60f, spread = 0.6f, sound = "arme_pistolet" },
            new WeaponDef { id = "arrosoir", name = "Mitraillette « Arrosoir »", desc = "Tir en rafale, peu précise", price = 1200, ammoPrice = 90, ammoPack = 150,
                            damage = 16f, fireDelay = 0.085f, range = 45f, spread = 2.5f, automatic = true, twoHanded = true, sound = "arme_mitraillette" },
            new WeaponDef { id = "grosbruit", name = "Fusil à pompe « Gros Bruit »", desc = "Dévastateur de près", price = 900, ammoPrice = 80, ammoPack = 40,
                            damage = 14f, pellets = 8, fireDelay = 0.85f, range = 25f, spread = 6f, twoHanded = true, sound = "arme_pompe" },
            new WeaponDef { id = "pavepave", name = "Fusil d'assaut « Pavé-Pavé »", desc = "Rafales précises, longue portée", price = 2500, ammoPrice = 120, ammoPack = 150,
                            damage = 26f, fireDelay = 0.11f, range = 90f, spread = 1.2f, automatic = true, twoHanded = true, sound = "arme_fusil" },
            new WeaponDef { id = "longuevue", name = "Fusil de précision « Longue-Vue »", desc = "Lunette x6, une balle suffit", price = 3500, ammoPrice = 150, ammoPack = 25,
                            damage = 160f, fireDelay = 1.25f, range = 260f, spread = 0.03f, twoHanded = true, scoped = true, sound = "arme_sniper" },
            new WeaponDef { id = "grospetard", name = "Lance-roquettes « Gros Pétard »", desc = "Fait sauter les voitures", price = 6000, ammoPrice = 400, ammoPack = 8,
                            damage = 0f, fireDelay = 1.6f, range = 220f, spread = 0.4f, twoHanded = true, rocket = true, blast = 7f, sound = "roquette", ammoName = "roquettes" },
            new WeaponDef { id = "petardcube", name = "Grenades « Pétard-Cube »", desc = "À lancer, explose au bout de 3 s", price = 300, ammoPrice = 200, ammoPack = 10,
                            damage = 0f, fireDelay = 0.9f, range = 30f, thrown = true, blast = 6f, ammoName = "grenades" },
        };

        public static WeaponDef Get(string id) => All.Find(w => w.id == id) ?? All[0];
    }

    /// <summary>Ce que possède le joueur : armes, munitions, arme en main, voitures au garage. Sauvegardé.</summary>
    public static class Inventory
    {
        public static readonly HashSet<string> Owned = new HashSet<string> { "poings" };
        public static readonly Dictionary<string, int> Ammo = new Dictionary<string, int>();
        public static string Current = "poings";
        public static readonly List<string> Garage = new List<string>();   // "modele|couleur"
        public const int GarageSlots = 4;

        public static WeaponDef CurrentDef => Weapons.Get(Current);
        public static int AmmoOf(string id) => Ammo.TryGetValue(id, out int a) ? a : 0;

        public static void Give(string id)
        {
            Owned.Add(id);
            var w = Weapons.Get(id);
            if (w.IsGun) Ammo[id] = AmmoOf(id) + w.ammoPack;
            SaveGame.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Owned.Clear(); Owned.Add("poings");
            Ammo.Clear(); Current = "poings"; Garage.Clear();
        }
    }

    /// <summary>Sauvegarde (argent, armes, munitions, garage) dans les préférences du joueur.</summary>
    public static class SaveGame
    {
        const string Key = "bb_";
        public const int StartMoney = 500;

        public static void Load()
        {
            Wallet.Set(PlayerPrefs.GetInt(Key + "money", StartMoney));
            // Cadeau de test demandé par Gianny : 100 000 $ une seule fois, pour essayer toutes les armes
            if (PlayerPrefs.GetInt(Key + "cadeau_100k", 0) == 0)
            {
                Wallet.Set(Wallet.Money + 100000);
                PlayerPrefs.SetInt(Key + "cadeau_100k", 1);
                PlayerPrefs.SetInt(Key + "money", Wallet.Money);
                PlayerPrefs.Save();
            }
            Inventory.Owned.Clear(); Inventory.Owned.Add("poings");
            foreach (var id in PlayerPrefs.GetString(Key + "weapons", "").Split(','))
                if (id.Length > 0) Inventory.Owned.Add(id);
            Inventory.Ammo.Clear();
            foreach (var w in Weapons.All)
                if (w.IsGun) Inventory.Ammo[w.id] = PlayerPrefs.GetInt(Key + "ammo_" + w.id, 0);
            Inventory.Current = PlayerPrefs.GetString(Key + "current", "poings");
            if (!Inventory.Owned.Contains(Inventory.Current)) Inventory.Current = "poings";
            Inventory.Garage.Clear();
            foreach (var c in PlayerPrefs.GetString(Key + "garage", "").Split(';'))
                if (c.Length > 0) Inventory.Garage.Add(c);
            Properties.Owned.Clear();
            foreach (var id in PlayerPrefs.GetString(Key + "props", "").Split(','))
                if (id.Length > 0 && Properties.Get(id) != null) Properties.Owned.Add(id);
            Properties.RefreshSigns();
            Career.Current = PlayerPrefs.GetInt(Key + "hero", 0) == 1 ? CharacterFactory.Hero.Victor : CharacterFactory.Hero.Dylan;
            Career.DoneDylan = PlayerPrefs.GetInt(Key + "mis_d", 0);
            Career.DoneVictor = PlayerPrefs.GetInt(Key + "mis_v", 0);
            Career.Followers = PlayerPrefs.GetInt(Key + "fans", 1200);
            Career.LastPostDay = PlayerPrefs.GetInt(Key + "post", -1);
            Wardrobe.Load(PlayerPrefs.GetString(Key + "tenues", ""), PlayerPrefs.GetString(Key + "tenue_d", "d_base"), PlayerPrefs.GetString(Key + "tenue_v", "v_base"));
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(Key + "money", Wallet.Money);
            PlayerPrefs.SetString(Key + "weapons", string.Join(",", Inventory.Owned));
            foreach (var kv in Inventory.Ammo) PlayerPrefs.SetInt(Key + "ammo_" + kv.Key, kv.Value);
            PlayerPrefs.SetString(Key + "current", Inventory.Current);
            PlayerPrefs.SetString(Key + "garage", string.Join(";", Inventory.Garage));
            PlayerPrefs.SetString(Key + "props", string.Join(",", Properties.Owned));
            PlayerPrefs.SetInt(Key + "hero", Career.Current == CharacterFactory.Hero.Victor ? 1 : 0);
            PlayerPrefs.SetInt(Key + "mis_d", Career.DoneDylan);
            PlayerPrefs.SetInt(Key + "mis_v", Career.DoneVictor);
            PlayerPrefs.SetInt(Key + "fans", Career.Followers);
            PlayerPrefs.SetInt(Key + "post", Career.LastPostDay);
            PlayerPrefs.SetString(Key + "tenues", Wardrobe.OwnedList);
            PlayerPrefs.SetString(Key + "tenue_d", Wardrobe.WornDylan);
            PlayerPrefs.SetString(Key + "tenue_v", Wardrobe.WornVictor);
            SavePlace();
            if (DayNight.I != null)
            {
                PlayerPrefs.SetFloat(Key + "hour", DayNight.I.Hour);
                PlayerPrefs.SetInt(Key + "day", DayNight.I.Day);
            }
            PlayerPrefs.Save();
            dirty = false;
            LastSaveTime = Time.unscaledTime;
        }

        /// <summary>Moment de la dernière sauvegarde (pour l'icône « Sauvegarde… » du HUD).</summary>
        public static float LastSaveTime = -99f;

        // ---------- Où l'on était (point de départ de la prochaine partie) ----------

        static string HeroKey(CharacterFactory.Hero h) => h == CharacterFactory.Hero.Victor ? "pos_v" : "pos_d";
        static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        /// <summary>Retient l'endroit où se trouve le héros actif (et la voiture qu'il conduit), et celui de l'autre héros.</summary>
        static void SavePlace()
        {
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc == null || PlayerHealth.Down || pc.Busy) return;
            if (Career.InMission) return;   // en mission : on garde l'endroit d'avant
            var car = pc.CurrentCar;
            Vector3 p = car != null ? car.transform.position : pc.transform.position;
            float yaw = (car != null ? car.transform : pc.transform).eulerAngles.y;
            string model = car != null && car.modelId != null ? car.modelId : "";   // (hélico, avion, bateau compris : on les retrouve à la reprise)
            string paint = car != null ? ColorUtility.ToHtmlStringRGB(car.paint) : "";
            PlayerPrefs.SetString(Key + HeroKey(Career.Current), string.Format(Inv, "{0};{1};{2};{3};{4};{5}", p.x, p.y, p.z, yaw, model, paint));
            if (Career.I != null && Career.I.TryLastPos(Career.Current == CharacterFactory.Hero.Victor ? CharacterFactory.Hero.Dylan : CharacterFactory.Hero.Victor, out var other, out var oh))
                PlayerPrefs.SetString(Key + HeroKey(oh), string.Format(Inv, "{0};{1};{2};0;;", other.x, other.y, other.z));
        }

        /// <summary>L'endroit sauvegardé pour ce héros (car = modèle de la voiture qu'il conduisait, ou vide).</summary>
        public static bool TryPlace(CharacterFactory.Hero hero, out Vector3 pos, out float yaw, out string car, out Color paint)
        {
            pos = Vector3.zero; yaw = 0f; car = ""; paint = Color.white;
            var parts = PlayerPrefs.GetString(Key + HeroKey(hero), "").Split(';');
            if (parts.Length < 4) return false;
            if (!float.TryParse(parts[0], System.Globalization.NumberStyles.Float, Inv, out pos.x)) return false;
            if (!float.TryParse(parts[1], System.Globalization.NumberStyles.Float, Inv, out pos.y)) return false;
            if (!float.TryParse(parts[2], System.Globalization.NumberStyles.Float, Inv, out pos.z)) return false;
            float.TryParse(parts[3], System.Globalization.NumberStyles.Float, Inv, out yaw);
            if (parts.Length > 4) car = parts[4];
            if (parts.Length > 5 && parts[5].Length == 6) ColorUtility.TryParseHtmlString("#" + parts[5], out paint);
            return true;
        }

        public static bool TryTime(out float hour, out int day)
        {
            hour = PlayerPrefs.GetFloat(Key + "hour", -1f); day = PlayerPrefs.GetInt(Key + "day", 0);
            return hour >= 0f;
        }

        static bool dirty;
        public static void MarkDirty() { dirty = true; }
        public static bool Dirty => dirty;

        /// <summary>Tout remettre à zéro (touche F9 en jeu, ou menu BlockBurgsters > Effacer la sauvegarde).</summary>
        public static void Erase()
        {
            foreach (var k in new[] { "money", "weapons", "current", "garage", "props", "hero", "mis_d", "mis_v", "fans", "post", "tenues", "tenue_d", "tenue_v", "pos_d", "pos_v", "hour", "day" }) PlayerPrefs.DeleteKey(Key + k);
            foreach (var w in Weapons.All) PlayerPrefs.DeleteKey(Key + "ammo_" + w.id);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Fabrique les armes en micro-voxels (canon le long de +z, dessus vers +y).</summary>
    public static class WeaponModels
    {
        public static GameObject Build(string id, Transform parent)
        {
            var root = new GameObject("Arme_" + id).transform;
            root.SetParent(parent, false);
            Color metal = VoxelKit.Hex("#2A2D33"), grip = VoxelKit.Hex("#5A3A26"), steel = VoxelKit.Hex("#8C939E");
            switch (id)
            {
                case "batte":
                    VoxelKit.Cube("Manche", root, new Vector3(0, 0, 0.05f), new Vector3(0.05f, 0.05f, 0.3f), VoxelKit.Hex("#3A2A1C"), false);
                    VoxelKit.Cube("Batte", root, new Vector3(0, 0, 0.45f), new Vector3(0.08f, 0.08f, 0.55f), VoxelKit.Hex("#D9A066"), false);
                    VoxelKit.Cube("Bout", root, new Vector3(0, 0, 0.74f), new Vector3(0.1f, 0.1f, 0.1f), VoxelKit.Hex("#C98E55"), false);
                    break;
                case "couteau":
                    VoxelKit.Cube("Manche", root, new Vector3(0, 0, 0.02f), new Vector3(0.04f, 0.05f, 0.12f), VoxelKit.Hex("#1B1D24"), false);
                    VoxelKit.Cube("Garde", root, new Vector3(0, 0, 0.085f), new Vector3(0.05f, 0.08f, 0.015f), steel, false);
                    VoxelKit.Cube("Lame", root, new Vector3(0, 0.005f, 0.18f), new Vector3(0.012f, 0.045f, 0.18f), VoxelKit.Hex("#D9DCE2"), false, 0.9f);
                    break;
                case "pavepave":
                    VoxelKit.Cube("Poignee", root, new Vector3(0, -0.06f, -0.02f), new Vector3(0.05f, 0.12f, 0.06f), metal, false);
                    VoxelKit.Cube("Corps", root, new Vector3(0, 0.04f, 0.1f), new Vector3(0.07f, 0.1f, 0.4f), VoxelKit.Hex("#4A5240"), false);
                    VoxelKit.Cube("Chargeur", root, new Vector3(0, -0.11f, 0.14f), new Vector3(0.045f, 0.2f, 0.07f), metal, false);
                    VoxelKit.Cube("Canon", root, new Vector3(0, 0.05f, 0.42f), new Vector3(0.03f, 0.03f, 0.26f), steel, false);
                    VoxelKit.Cube("Crosse", root, new Vector3(0, 0.01f, -0.2f), new Vector3(0.05f, 0.1f, 0.22f), VoxelKit.Hex("#4A5240"), false);
                    VoxelKit.Cube("Viseur", root, new Vector3(0, 0.11f, 0.12f), new Vector3(0.03f, 0.04f, 0.1f), metal, false);
                    break;
                case "longuevue":
                    VoxelKit.Cube("Crosse", root, new Vector3(0, -0.01f, -0.22f), new Vector3(0.06f, 0.11f, 0.3f), grip, false);
                    VoxelKit.Cube("Boitier", root, new Vector3(0, 0.03f, 0.06f), new Vector3(0.06f, 0.08f, 0.28f), grip, false);
                    VoxelKit.Cube("Canon", root, new Vector3(0, 0.05f, 0.55f), new Vector3(0.03f, 0.03f, 0.7f), metal, false);
                    VoxelKit.Cube("Lunette", root, new Vector3(0, 0.13f, 0.08f), new Vector3(0.05f, 0.05f, 0.3f), metal, false);
                    VoxelKit.Cube("Verre", root, new Vector3(0, 0.13f, 0.235f), new Vector3(0.045f, 0.045f, 0.01f), VoxelKit.Glow(VoxelKit.Hex("#5CC8FF"), 1f), false);
                    break;
                case "grospetard":
                    VoxelKit.Cube("Tube", root, new Vector3(0, 0.1f, 0.15f), new Vector3(0.14f, 0.14f, 1.0f), VoxelKit.Hex("#5A6B3A"), false);
                    VoxelKit.Cube("Bouche", root, new Vector3(0, 0.1f, 0.66f), new Vector3(0.16f, 0.16f, 0.04f), metal, false);
                    VoxelKit.Cube("Poignee", root, new Vector3(0, -0.04f, 0f), new Vector3(0.05f, 0.13f, 0.06f), metal, false);
                    VoxelKit.Cube("Ogive", root, new Vector3(0, 0.1f, 0.72f), new Vector3(0.09f, 0.09f, 0.1f), VoxelKit.Hex("#E2401A"), false);
                    break;
                case "petardcube":
                    VoxelKit.Cube("Grenade", root, new Vector3(0, 0, 0.04f), Vector3.one * 0.1f, VoxelKit.Hex("#3E4A2E"), false);
                    VoxelKit.Cube("Goupille", root, new Vector3(0, 0.065f, 0.04f), new Vector3(0.03f, 0.03f, 0.03f), steel, false);
                    break;
                case "petoire":
                    VoxelKit.Cube("Crosse", root, new Vector3(0, -0.05f, -0.02f), new Vector3(0.05f, 0.13f, 0.07f), grip, false);
                    VoxelKit.Cube("Culasse", root, new Vector3(0, 0.04f, 0.06f), new Vector3(0.055f, 0.06f, 0.22f), metal, false);
                    VoxelKit.Cube("Canon", root, new Vector3(0, 0.04f, 0.19f), new Vector3(0.03f, 0.03f, 0.05f), steel, false);
                    break;
                case "arrosoir":
                    VoxelKit.Cube("Poignee", root, new Vector3(0, -0.06f, -0.02f), new Vector3(0.05f, 0.12f, 0.06f), metal, false);
                    VoxelKit.Cube("Corps", root, new Vector3(0, 0.04f, 0.08f), new Vector3(0.07f, 0.09f, 0.34f), metal, false);
                    VoxelKit.Cube("Chargeur", root, new Vector3(0, -0.1f, 0.12f), new Vector3(0.04f, 0.18f, 0.05f), steel, false);
                    VoxelKit.Cube("Canon", root, new Vector3(0, 0.05f, 0.3f), new Vector3(0.03f, 0.03f, 0.12f), steel, false);
                    VoxelKit.Cube("Crosse", root, new Vector3(0, 0.02f, -0.15f), new Vector3(0.04f, 0.06f, 0.18f), metal, false);
                    break;
                case "grosbruit":
                    VoxelKit.Cube("Crosse", root, new Vector3(0, -0.01f, -0.2f), new Vector3(0.06f, 0.1f, 0.26f), grip, false);
                    VoxelKit.Cube("Boitier", root, new Vector3(0, 0.03f, 0.03f), new Vector3(0.07f, 0.08f, 0.22f), metal, false);
                    VoxelKit.Cube("Canon", root, new Vector3(0, 0.05f, 0.38f), new Vector3(0.045f, 0.045f, 0.5f), steel, false);
                    VoxelKit.Cube("Pompe", root, new Vector3(0, 0f, 0.3f), new Vector3(0.06f, 0.05f, 0.18f), grip, false);
                    break;
            }
            return root.gameObject;
        }

        /// <summary>Distance du bout du canon par rapport à la main.</summary>
        public static float MuzzleZ(string id) => id switch
        {
            "grosbruit" => 0.64f, "arrosoir" => 0.37f, "pavepave" => 0.56f, "longuevue" => 0.9f, "grospetard" => 0.75f, "petardcube" => 0.05f,
            _ => 0.22f,
        };
    }
}
