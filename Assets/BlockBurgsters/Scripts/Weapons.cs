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
        public string sound;          // enregistrement dans Resources/Sons
        public bool IsGun => !melee;
    }

    public static class Weapons
    {
        public static readonly List<WeaponDef> All = new List<WeaponDef>
        {
            new WeaponDef { id = "poings", name = "Poings", desc = "Gratuit, toujours sur soi", melee = true },
            new WeaponDef { id = "batte", name = "Batte « Cogne-Bloc »", desc = "Frappe plus fort que les poings", price = 150, melee = true, damage = 45f },
            new WeaponDef { id = "petoire", name = "Pistolet « Pétoire 9 »", desc = "Précis, coup par coup", price = 400, ammoPrice = 40, ammoPack = 12,
                            damage = 34f, fireDelay = 0.28f, range = 60f, spread = 0.6f, sound = "arme_pistolet" },
            new WeaponDef { id = "arrosoir", name = "Mitraillette « Arrosoir »", desc = "Tir en rafale, peu précise", price = 1200, ammoPrice = 90, ammoPack = 30,
                            damage = 16f, fireDelay = 0.085f, range = 45f, spread = 2.5f, automatic = true, twoHanded = true, sound = "arme_mitraillette" },
            new WeaponDef { id = "grosbruit", name = "Fusil à pompe « Gros Bruit »", desc = "Dévastateur de près", price = 900, ammoPrice = 80, ammoPack = 8,
                            damage = 14f, pellets = 8, fireDelay = 0.85f, range = 25f, spread = 6f, twoHanded = true, sound = "arme_pompe" },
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
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(Key + "money", Wallet.Money);
            PlayerPrefs.SetString(Key + "weapons", string.Join(",", Inventory.Owned));
            foreach (var kv in Inventory.Ammo) PlayerPrefs.SetInt(Key + "ammo_" + kv.Key, kv.Value);
            PlayerPrefs.SetString(Key + "current", Inventory.Current);
            PlayerPrefs.SetString(Key + "garage", string.Join(";", Inventory.Garage));
            PlayerPrefs.Save();
            dirty = false;
        }

        static bool dirty;
        public static void MarkDirty() { dirty = true; }
        public static bool Dirty => dirty;

        /// <summary>Tout remettre à zéro (touche F9 en jeu, ou menu BlockBurgsters > Effacer la sauvegarde).</summary>
        public static void Erase()
        {
            foreach (var k in new[] { "money", "weapons", "current", "garage" }) PlayerPrefs.DeleteKey(Key + k);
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
        public static float MuzzleZ(string id) => id == "grosbruit" ? 0.64f : id == "arrosoir" ? 0.37f : 0.22f;
    }
}
