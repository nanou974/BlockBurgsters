using System.Collections.Generic;
using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Les tenues des héros, vendues à la boutique de vêtements « Fringues Cubik ».
    /// Dylan : chemise (couleur + carreaux) et pantalon. Victor : costume, chemise et cravate.
    /// La tenue portée et les tenues achetées sont sauvegardées.
    /// </summary>
    public static class Wardrobe
    {
        public class Outfit
        {
            public string id, name;
            public int price;
            public CharacterFactory.Hero hero;
            public string main, accent, pants;   // Dylan : chemise, carreaux, pantalon ; Victor : costume, cravate, chemise
        }

        public static readonly List<Outfit> All = new List<Outfit>
        {
            new Outfit { id = "d_base", name = "Chemise à carreaux (la classique)", price = 0, hero = CharacterFactory.Hero.Dylan, main = "#3F6FD8", accent = "#D8443F", pants = "#2E3440" },
            new Outfit { id = "d_neon", name = "Chemise néon « BlockTok Star »", price = 150, hero = CharacterFactory.Hero.Dylan, main = "#FF4FD8", accent = "#22E8FF", pants = "#1B1D24" },
            new Outfit { id = "d_hack", name = "Tenue de hacker (noir et vert)", price = 220, hero = CharacterFactory.Hero.Dylan, main = "#1B1D24", accent = "#4CFF7A", pants = "#111317" },
            new Outfit { id = "d_plage", name = "Chemise de plage (mangue)", price = 120, hero = CharacterFactory.Hero.Dylan, main = "#FFD23F", accent = "#FF8A00", pants = "#E9E4D8" },
            new Outfit { id = "d_luxe", name = "Chemise de luxe (blanc et or)", price = 650, hero = CharacterFactory.Hero.Dylan, main = "#F7F3EA", accent = "#D9B24A", pants = "#3B2A20" },
            new Outfit { id = "v_base", name = "Costume beige (le classique)", price = 0, hero = CharacterFactory.Hero.Victor, main = "#D8C49A", accent = "#7A1E2C", pants = "#F7F4EC" },
            new Outfit { id = "v_nuit", name = "Costume bleu nuit", price = 450, hero = CharacterFactory.Hero.Victor, main = "#22325E", accent = "#C9CCD3", pants = "#F7F4EC" },
            new Outfit { id = "v_parrain", name = "Costume noir « Le Parrain »", price = 700, hero = CharacterFactory.Hero.Victor, main = "#1B1D24", accent = "#C8342F", pants = "#F7F4EC" },
            new Outfit { id = "v_golf", name = "Costume de golf (vert pomme)", price = 300, hero = CharacterFactory.Hero.Victor, main = "#6FB55E", accent = "#FFD23F", pants = "#F7F4EC" },
            new Outfit { id = "v_blanc", name = "Costume blanc de magnat", price = 1200, hero = CharacterFactory.Hero.Victor, main = "#F7F3EA", accent = "#FF5CD6", pants = "#FFE6F4" },
        };

        public static readonly HashSet<string> Owned = new HashSet<string> { "d_base", "v_base" };
        public static string WornDylan = "d_base", WornVictor = "v_base";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { Owned.Clear(); Owned.Add("d_base"); Owned.Add("v_base"); WornDylan = "d_base"; WornVictor = "v_base"; }

        public static Outfit Get(string id) { foreach (var o in All) if (o.id == id) return o; return null; }

        /// <summary>La tenue portée par ce héros.</summary>
        public static Outfit Worn(CharacterFactory.Hero hero) =>
            Get(hero == CharacterFactory.Hero.Victor ? WornVictor : WornDylan) ?? Get(hero == CharacterFactory.Hero.Victor ? "v_base" : "d_base");

        public static Color C(string hex) => VoxelKit.Hex(hex);

        /// <summary>Enfiler une tenue (déjà achetée) : le corps du joueur est reconstruit.</summary>
        public static void Wear(Outfit o)
        {
            if (o.hero == CharacterFactory.Hero.Victor) WornVictor = o.id; else WornDylan = o.id;
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc != null && Career.Current == o.hero) pc.Rebody(o.hero);
            SaveGame.Save();
        }

        public static void Load(string owned, string dylan, string victor)
        {
            ResetOnPlay();
            foreach (var id in owned.Split(',')) if (Get(id) != null) Owned.Add(id);
            if (Owned.Contains(dylan)) WornDylan = dylan;
            if (Owned.Contains(victor)) WornVictor = victor;
        }

        public static string OwnedList => string.Join(",", Owned);
    }
}
