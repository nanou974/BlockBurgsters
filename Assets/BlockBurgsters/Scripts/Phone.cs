using System.Collections.Generic;
using UnityEngine;
using Hero = BlockBurgsters.CharacterFactory.Hero;

namespace BlockBurgsters
{
    /// <summary>
    /// Le téléphone (P, ou croix droite de la manette) : missions, BlockTok, banque, mécano,
    /// changement de personnage, et pour Dylan le logiciel « Glitch.exe » qui efface l'avis de recherche.
    /// Croix / flèches pour choisir, A / Entrée pour valider, B / Échap pour revenir.
    /// Pendant qu'il est ouvert, le personnage ne bouge plus (la caméra, si).
    /// </summary>
    public class Phone : MonoBehaviour
    {
        static bool open;
        static int closedFrame = -10;
        public static bool IsOpen => open;
        /// <summary>Le téléphone est ouvert (ou vient d'être rangé) : les commandes de jeu sont coupées.</summary>
        public static bool BlocksInput => open || Time.frameCount <= closedFrame + 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { open = false; closedFrame = -10; }

        enum App { Home = -1, Missions, BlockTok, Banque, Mecano, Perso, Glitch }

        struct Item { public string label, right; public bool enabled; public System.Action act; public Color icon; public string letter; }

        App app = App.Home;
        int sel, homeSel, openFrame;
        string msg; float msgTime = -99f; bool msgBad;
        float slide;          // 0 = rangé, 1 = sorti
        float nextHack;
        readonly List<Item> items = new List<Item>();
        readonly List<string> lines = new List<string>();
        PlayerController pc;
        GUIStyle head, line, row, hint, appTitle, letter;

        const int MechanicPrice = 150;
        const float HackCooldown = 120f;

        void Update()
        {
            if (pc == null) pc = FindFirstObjectByType<PlayerController>();
            slide = Mathf.MoveTowards(slide, open ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (!open)
            {
                if (BBInput.PhonePressed && CanOpen()) Open();
                return;
            }
            if (PlayerHealth.Down || ShopMenu.IsOpen) { Close(); return; }
            Rebuild();
            if (Time.frameCount == openFrame) return;
            if (BBInput.PhonePressed) { Close(); return; }
            if (items.Count > 0)
            {
                int move = BBInput.MenuMove;
                if (move != 0) sel = (sel + move + items.Count) % items.Count;
                sel = Mathf.Clamp(sel, 0, items.Count - 1);
                if (BBInput.MenuConfirm) { var it = items[sel]; if (it.enabled) it.act?.Invoke(); return; }
            }
            if (BBInput.MenuBack)
            {
                if (app == App.Home) Close();
                else { app = App.Home; sel = homeSel; }
            }
        }

        bool CanOpen() => pc != null && !PlayerHealth.Down && !ShopMenu.IsOpen && !PlayerCombat.WheelOpen;

        void Open()
        {
            open = true;
            app = App.Home;
            sel = homeSel = 0;
            openFrame = Time.frameCount;
            msgTime = -99f;
        }

        void Close()
        {
            if (!open) return;
            open = false;
            closedFrame = Time.frameCount;
        }

        void Say(string text, bool bad) { msg = text; msgBad = bad; msgTime = Time.unscaledTime; }

        void Go(App a) { homeSel = sel; app = a; sel = 0; msgTime = -99f; }

        static string Plain(string s) => s == null ? "" : s.Replace("<b>", "").Replace("</b>", "");

        // ---------- Contenu des écrans ----------

        void Rebuild()
        {
            items.Clear();
            lines.Clear();
            switch (app)
            {
                case App.Home:
                    AddApp("Missions", "!", VoxelKit.Hex("#FFC93A"), () => Go(App.Missions));
                    AddApp("BlockTok", "♪", VoxelKit.Hex("#FF4FD8"), () => Go(App.BlockTok));
                    AddApp("Banque Cubique", "$", VoxelKit.Hex("#E8B020"), () => Go(App.Banque));
                    AddApp("Mécano (livraison)", "G", VoxelKit.Hex("#22C8E8"), () => Go(App.Mecano));
                    AddApp("Changer de personnage", Career.Current == Hero.Victor ? "D" : "V", Career.HeroColor(Career.Current == Hero.Victor ? Hero.Dylan : Hero.Victor), () => Go(App.Perso));
                    if (Career.Current == Hero.Dylan) AddApp("Glitch.exe", "</>", VoxelKit.Hex("#4CFF7A"), () => Go(App.Glitch));
                    break;

                case App.Missions: MissionsApp(); break;
                case App.BlockTok: BlockTokApp(); break;
                case App.Banque: BankApp(); break;
                case App.Mecano: MechanicApp(); break;
                case App.Perso: SwitchApp(); break;
                case App.Glitch: GlitchApp(); break;
            }
        }

        void AddApp(string label, string letter, Color c, System.Action act) =>
            items.Add(new Item { label = label, right = "", enabled = true, act = act, icon = c, letter = letter });

        void AddItem(string label, string right, bool enabled, System.Action act) =>
            items.Add(new Item { label = label, right = right, enabled = enabled, act = act });

        void MissionsApp()
        {
            var h = Career.Current;
            int done = Career.DoneOf(h), count = Career.CountOf(h);
            lines.Add($"<b>{Career.HeroName(h)}</b> : {done} / {count} missions");
            if (Career.InMission)
            {
                lines.Add($"En cours : <b>{Career.ActiveTitle}</b>");
                lines.Add("Objectif : " + Plain(Career.ObjectiveText));
                AddItem("Abandonner la mission", "", true, () => { Career.Abort(); Close(); });
            }
            else
            {
                string next = Career.NextTitle(h);
                if (next == null) lines.Add("Toutes les missions sont finies. Bravo !");
                else
                {
                    lines.Add($"Prochaine : <b>{next}</b> (cercle {(h == Hero.Victor ? "V" : "D")} sur la carte)");
                    bool can = Career.CanStartNow(out string why);
                    AddItem(can ? "Lancer la mission ici, maintenant" : "Lancer : " + why, "", can, () => { Close(); Career.StartNext(); });
                }
            }
            for (int k = 0; k < count; k++)
                AddItem((k < done ? "✓ " : k == done ? "▸ " : "· ") + Career.TitleOf(h, k), "", false, null);
        }

        static readonly string[] Feed =
        {
            "@KevKubik : Ma nouvelle Fulmina rose, 0 à 100 en 2,9 s 💅 #luxe",
            "@BlocInfo : Les taxis autonomes refusent toujours de prendre les piétons « trop carrés ».",
            "@MimiCube : Live depuis le Néon BlockTok ce soir, venez !! 🎶",
            "@RobotLivreur7 : Colis livré. Client absent. Colis lancé par la fenêtre.",
            "@PoliceBlockburg : Rappel : voler une voiture de police, c'est 2 étoiles. Minimum.",
            "@VictorBlockmann : Un bon investissement, c'est un voisin qui déménage. 🏢",
            "@BlockMétéo : Orages prévus. Rangez vos influenceurs à l'intérieur.",
            "@Cubards_officiel : Le coin nord-est, c'est chez nous. Point.",
            "@BanqueCubique : Notre coffre est 100 % inviolable. Venez vérifier ! (non)",
            "@SnackLeCube : Nouveau : les frites en dés de 1 cm³. Révolutionnaire.",
            "@GlitchRamos : Si ton wifi s'appelle « mot de passe : 1234 », ne t'étonne pas.",
            "@ClubNeon : Dress code ce soir : fluo ou rien.",
        };

        void BlockTokApp()
        {
            var h = Career.Current;
            lines.Add($"<b>@{(h == Hero.Victor ? "VictorBlockmann" : "GlitchRamos")}</b> · {Career.Followers:N0} abonnés");
            int day = DayNight.I != null ? DayNight.I.Day : 0;
            for (int k = 0; k < 4; k++) lines.Add(Feed[(day * 3 + k * 5 + Career.DoneDylan + Career.DoneVictor) % Feed.Length]);
            bool posted = Career.LastPostDay == day;
            AddItem(posted ? "Vidéo du jour déjà publiée (reviens demain)" : "Publier une vidéo (une par jour)", "", !posted, () =>
            {
                int fans = Random.Range(150, 700) * (h == Hero.Dylan ? 2 : 1);
                Career.Followers += fans;
                int pay = Mathf.Clamp(Career.Followers / 120, 40, 3000) / 10 * 10;
                Wallet.Add(pay);
                Career.LastPostDay = day;
                SaveGame.Save();
                Say($"+{fans:N0} abonnés, +${pay:N0} de pubs !", false);
            });
        }

        void BankApp()
        {
            lines.Add($"Solde : <b>${Wallet.Money:N0}</b>");
            lines.Add($"Recettes des propriétés : <b>${Properties.DailyIncome:N0}</b> par jour (à minuit)");
            int owned = 0;
            foreach (var p in Properties.All)
                if (Properties.Owned.Contains(p.id)) { lines.Add($"✓ {p.name} : +${p.income:N0}"); owned++; }
            if (owned == 0) lines.Add("Aucune propriété : achète-en une (repères $ roses).");
            lines.Add($"Garage : {Inventory.Garage.Count} / {Inventory.GarageSlots} véhicules");
        }

        void MechanicApp()
        {
            lines.Add($"Le mécano t'apporte un véhicule de ton garage et le gare au bord de la route, près de toi. <b>${MechanicPrice}</b>");
            if (Inventory.Garage.Count == 0) lines.Add("Ton garage est vide : gare une voiture devant le rideau du garage (G) et appuie sur Y / E.");
            bool onFoot = pc != null && pc.CurrentCar == null;
            if (!onFoot) lines.Add("Descends d'abord de ton véhicule.");
            for (int k = 0; k < Inventory.Garage.Count; k++)
            {
                int index = k;
                ShopMenu.ParseCar(Inventory.Garage[k], out string model, out _);
                AddItem("Livrer : " + ShopMenu.ModelName(model), "$" + MechanicPrice, onFoot && Wallet.Money >= MechanicPrice, () => Deliver(index));
            }
        }

        void Deliver(int index)
        {
            if (index >= Inventory.Garage.Count || Career.I == null) return;
            Vector3 me = pc.transform.position;
            Vector3 spot = Career.I.CurbSpot(me, out float yaw);
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 along = rot * Vector3.forward;
            bool found = false;
            foreach (float off in new[] { 0f, 7f, -7f, 14f, -14f })
            {
                Vector3 p = CityTerrain.OnGround(spot + along * off, 0.6f);
                if (Physics.CheckBox(p + Vector3.up * 1.2f, new Vector3(1.1f, 0.5f, 2.4f), rot, ~0, QueryTriggerInteraction.Ignore)) continue;
                spot = p; found = true; break;
            }
            if (!found) { Say("Pas de place libre ici : essaie un peu plus loin.", true); return; }
            if (!Wallet.Spend(MechanicPrice)) { Say("Pas assez d'argent !", true); return; }
            ShopMenu.ParseCar(Inventory.Garage[index], out string model, out Color paint);
            Inventory.Garage.RemoveAt(index);
            SaveGame.Save();
            ShopMenu.SpawnCar(model, paint, spot, yaw);
            SoundBank.PlayAt(SoundBank.Door(false), spot, 0.6f, 0.8f);
            Say(ShopMenu.ModelName(model) + " livrée au bord de la route !", false);
        }

        void SwitchApp()
        {
            bool can = Career.CanSwitch(out string why);
            lines.Add("Passe d'un personnage à l'autre. Chacun reprend là où tu l'avais laissé. L'argent et les armes sont partagés.");
            if (!can) lines.Add("<color=#FF8080>" + why + "</color>");
            foreach (Hero h in new[] { Hero.Dylan, Hero.Victor })
            {
                bool me = h == Career.Current;
                var hero = h;
                items.Add(new Item
                {
                    label = Career.HeroName(h) + (me ? " (c'est toi)" : ""),
                    right = $"{Career.DoneOf(h)}/{Career.CountOf(h)}",
                    enabled = !me && can,
                    act = () => { Close(); Career.SwitchTo(hero); },
                    icon = Career.HeroColor(h),
                    letter = h == Hero.Victor ? "V" : "D",
                });
            }
        }

        void GlitchApp()
        {
            int stars = Wanted.Stars;
            int price = 400 * stars;
            float wait = nextHack - Time.time;
            lines.Add("Pirate le fichier de la police de Blockburg et efface ton avis de recherche.");
            lines.Add(stars == 0 ? "Personne ne te cherche pour l'instant." : $"Avis de recherche : {stars} étoile{(stars > 1 ? "s" : "")}.");
            if (wait > 0f) lines.Add($"Le serveur de la police se méfie : réessaie dans {Mathf.CeilToInt(wait)} s.");
            AddItem("Effacer l'avis de recherche", stars > 0 ? "$" + price : "", stars > 0 && wait <= 0f && Wallet.Money >= price, () =>
            {
                if (!Wallet.Spend(price)) { Say("Pas assez d'argent !", true); return; }
                Wanted.Clear();
                nextHack = Time.time + HackCooldown;
                Say("Fichier effacé. La police ne sait plus qui tu es !", false);
            });
        }

        // ---------- Dessin ----------

        void OnGUI()
        {
            if (slide <= 0f) return;
            if (head == null)
            {
                head = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
                head.normal.textColor = Color.white;
                appTitle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
                appTitle.normal.textColor = Color.white;
                line = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, richText = true };
                line.normal.textColor = new Color(0.88f, 0.9f, 0.96f);
                row = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleLeft, richText = true, clipping = TextClipping.Clip };
                hint = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                hint.normal.textColor = new Color(0.7f, 0.72f, 0.8f);
                letter = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                letter.normal.textColor = Color.white;
            }
            float ease = 1f - (1f - slide) * (1f - slide);
            float w = 340f, h = Mathf.Min(600f, Screen.height - 40f);
            float x = Screen.width - w - 24f, y = Screen.height - (h + 20f) * ease;

            // Coque et écran
            GUI.color = new Color(0.05f, 0.05f, 0.07f, 0.97f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            var scr = new Rect(x + 10f, y + 26f, w - 20f, h - 52f);
            Color tint = Career.HeroColor(Career.Current);
            GUI.color = Color.Lerp(new Color(0.09f, 0.1f, 0.15f), tint, 0.12f);
            GUI.DrawTexture(scr, Texture2D.whiteTexture);
            GUI.color = new Color(0.2f, 0.2f, 0.24f);
            GUI.DrawTexture(new Rect(x + w / 2f - 30f, y + 10f, 60f, 6f), Texture2D.whiteTexture);   // haut-parleur
            GUI.DrawTexture(new Rect(x + w / 2f - 22f, y + h - 18f, 44f, 8f), Texture2D.whiteTexture); // bouton
            GUI.color = Color.white;

            // Barre d'état : heure, réseau, argent
            string clock = DayNight.I != null ? DayNight.I.Clock : "--:--";
            GUI.Label(new Rect(scr.x + 8f, scr.y + 4f, 120f, 18f), clock, head);
            var right = new GUIStyle(head) { alignment = TextAnchor.UpperRight };
            right.normal.textColor = new Color(0.55f, 1f, 0.5f);
            GUI.Label(new Rect(scr.x, scr.y + 4f, scr.width - 8f, 18f), "BlockNet 5G   $" + Wallet.Money.ToString("N0"), right);

            float cy = scr.y + 28f;
            string title = app switch
            {
                App.Missions => "Missions", App.BlockTok => "BlockTok", App.Banque => "Banque Cubique",
                App.Mecano => "Mécano", App.Perso => "Personnages", App.Glitch => "Glitch.exe",
                _ => Career.Current == Hero.Victor ? "Victor" : "Dylan",
            };
            GUI.color = tint;
            GUI.DrawTexture(new Rect(scr.x, cy, 4f, 26f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(scr.x + 12f, cy, scr.width - 20f, 28f), title, appTitle);
            cy += 34f;

            float tw = scr.width - 20f;
            foreach (var l in lines)
            {
                var c = new GUIContent(l);
                float lh = line.CalcHeight(c, tw);
                if (cy + lh > scr.yMax - 60f) break;
                GUI.Label(new Rect(scr.x + 10f, cy, tw, lh), c, line);
                cy += lh + 3f;
            }
            if (lines.Count > 0) cy += 6f;

            bool home = app == App.Home;
            float rh = home ? 46f : 30f;
            for (int k = 0; k < items.Count; k++)
            {
                var it = items[k];
                var r = new Rect(scr.x + 6f, cy, scr.width - 12f, rh - 4f);
                if (r.yMax > scr.yMax - 44f) break;
                if (k == sel && (it.enabled || it.act != null || home))
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.14f);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                }
                float tx = r.x + 8f;
                if (it.letter != null)
                {
                    float s = rh - 14f;
                    GUI.color = it.icon;
                    GUI.DrawTexture(new Rect(tx, r.y + (r.height - s) / 2f, s, s), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(tx, r.y + (r.height - s) / 2f, s, s), it.letter, letter);
                    tx += s + 10f;
                }
                GUI.color = Color.white;
                row.normal.textColor = !it.enabled ? new Color(0.6f, 0.62f, 0.68f) : k == sel ? new Color(1f, 0.9f, 0.35f) : Color.white;
                row.fontSize = home ? 17 : 15;
                GUI.Label(new Rect(tx, r.y, r.xMax - tx - 56f, r.height), it.label, row);
                if (!string.IsNullOrEmpty(it.right))
                {
                    var rr = new GUIStyle(row) { alignment = TextAnchor.MiddleRight };
                    GUI.Label(new Rect(r.x, r.y, r.width - 6f, r.height), it.right, rr);
                }
                cy += rh;
            }

            if (Time.unscaledTime - msgTime < 3.5f)
            {
                var m = new GUIStyle(line) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                m.normal.textColor = msgBad ? new Color(1f, 0.45f, 0.45f) : new Color(0.55f, 1f, 0.5f);
                GUI.Label(new Rect(scr.x + 6f, scr.yMax - 62f, scr.width - 12f, 36f), msg, m);
            }
            GUI.Label(new Rect(scr.x + 4f, scr.yMax - 26f, scr.width - 8f, 24f),
                      home ? "Croix / flèches : choisir   A / Entrée : ouvrir   B / P : ranger" : "A / Entrée : valider   B / Échap : retour", hint);
        }
    }
}
