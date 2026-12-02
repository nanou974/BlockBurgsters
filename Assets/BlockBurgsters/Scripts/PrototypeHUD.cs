using UnityEngine;

namespace BlockBurgsters
{
    /// <summary>
    /// Affichage très simple pour le prototype : les touches, la vitesse,
    /// et un message quand une voiture est à portée. (Le vrai HUD viendra plus tard.)
    /// </summary>
    public class PrototypeHUD : MonoBehaviour
    {
        PlayerController player;
        GUIStyle box, big;
        bool showHelp = true;

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
        }

        void Update()
        {
            if (BBInput.HelpPressed) showHelp = !showHelp;
        }

        /// <summary>Niveau de recherche : 5 étoiles sous l'arme, pleines = recherché ; elles clignotent quand la police a perdu ta trace.</summary>
        void DrawWanted()
        {
            if (Wanted.Stars <= 0 && Time.time - Wanted.LastChangeTime > 3f) return;
            var star = StarIcon.Get();
            const float size = 30f, gap = 4f;
            float x0 = Screen.width - 16f - 5 * (size + gap), y = 112f;
            bool blink = !Wanted.SeenNow && Wanted.Stars > 0 && Mathf.Repeat(Time.time * 2f, 1f) < 0.45f;
            bool flash = Time.time - Wanted.LastChangeTime < 1.2f && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
            for (int i = 0; i < 5; i++)
            {
                Rect r = new Rect(x0 + i * (size + gap), y, size, size);
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, size, size), star);
                bool on = i < Wanted.Stars;
                GUI.color = !on ? new Color(1f, 1f, 1f, 0.22f)
                          : flash ? Color.white
                          : blink ? new Color(1f, 0.85f, 0.3f, 0.35f)
                          : new Color(1f, 0.82f, 0.2f);
                GUI.DrawTexture(r, star);
            }
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            if (box == null)
            {
                box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, richText = true };
                box.padding = new RectOffset(12, 12, 10, 10);
                box.normal.textColor = Color.white;
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
                big.normal.textColor = Color.white;
            }

            if (showHelp)
            {
                string help =
                    "<b>BlockBurgsters, prototype</b>\n" +
                    "ZQSD / WASD ou flèches : se déplacer\n" +
                    "Maj : courir      Espace : sauter\n" +
                    "Souris : tourner la caméra, molette : zoom\n" +
                    "E : monter dans une voiture / en descendre ; marcher vers une échelle pour la prendre\n" +
                    "E près d'une voiture qui circule : la voler (le conducteur n'est pas content !)\n" +
                    "Bagarre : clic gauche = coup de poing, clic droit = coup de pied (manette : X et RT)\n" +
                    "Armes : Tab maintenu + souris (ou 1-5) = roue des armes ; clic droit viser, clic gauche tirer\n" +
                    "Boutiques : E devant la porte (armurerie, garage) ; en voiture devant le garage : E = la ranger\n" +
                    "En pleine chute : Espace = parachute (avant = piquer, arrière = freiner, côtés = tourner)\n" +
                    "En voiture : Espace = frein à main, R = remettre sur ses roues, K = klaxon\n" +
                    "Hélico : Espace / Ctrl monter / descendre, Z / S avancer, Q / D tourner\n" +
                    "Avion : Espace gaz, Ctrl freins, Z piquer, S cabrer, Q / D s'incliner, flèches gauche / droite direction\n" +
                    "Avancer + reculer ensemble (RT + LT) : burn, tourner = pivoter sur place\n" +
                    "Échap : libérer la souris, clic : la reprendre\n" +
                    "H : cacher cette aide\n" +
                    "<b>Manette</b> : stick gauche bouger, stick droit caméra, B courir,\n" +
                    "A sauter / parachute / frein à main, Y voiture ou échelle, RT/LT accélérer/freiner\n" +
                    "(plus on appuie, plus ça accélère ou freine fort),\n" +
                    "X : coup de poing à pied / remettre sur ses roues en voiture, RT à pied : coup de pied,\n" +
                    "LB maintenu + stick droit : roue des armes, LT viser, RT tirer (arme à feu en main),\n" +
                    "Hélico : RT/LT monter/descendre, stick gauche avancer/tourner ; avion : RT gaz, LT freins, stick gauche manche, LB/RB direction\n" +
                    "clic stick droit klaxon, croix haut/bas zoom, Select : aide      F9 : effacer la sauvegarde\n" +
                    "M / Start : carte de la ville      F6 : avancer de 3 heures      F7 : changer la météo\n" +
                    "<b>P / croix droite : téléphone</b> (missions, BlockTok, banque, mécano, passer à Victor)\n" +
                    "Missions : marche dans le cercle D (Dylan) ou V (Victor) marqué sur la carte";
                GUI.Box(new Rect(16, 16, 680, 560), help, box);
            }

            if (player == null) return;

            // Argent du joueur, en haut à droite, avec le dernier gain qui clignote
            var money = new GUIStyle(big) { alignment = TextAnchor.MiddleRight, fontSize = 26 };
            money.normal.textColor = new Color(0.55f, 1f, 0.5f);
            GUI.Label(new Rect(Screen.width - 276, 12, 260, 40), "$ " + Wallet.Money.ToString("N0"), money);
            float since = Time.time - Wallet.LastGainTime;
            if (since < 2f)
            {
                var gain = new GUIStyle(money) { fontSize = 20 };
                gain.normal.textColor = new Color(0.55f, 1f, 0.5f, 1f - since / 2f);
                GUI.Label(new Rect(Screen.width - 276, 46 - since * 8f, 260, 30), "+$" + Wallet.LastGain, gain);
            }
            float lost = Time.time - Wallet.LastLossTime;
            if (lost < 2f)
            {
                var loss = new GUIStyle(money) { fontSize = 20 };
                loss.normal.textColor = new Color(1f, 0.4f, 0.4f, 1f - lost / 2f);
                GUI.Label(new Rect(Screen.width - 276, 46 + lost * 8f, 260, 30), "-$" + Wallet.LastLoss, loss);
            }
            DrawWanted();
            // Petit rappel discret à chaque sauvegarde automatique
            if (Time.unscaledTime - SaveGame.LastSaveTime < 1.6f && Time.timeSinceLevelLoad > 3f)
            {
                var sv = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, fontSize = 14, fontStyle = FontStyle.Bold };
                sv.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
                GUI.Label(new Rect(Screen.width - 220, Screen.height - 34, 200, 24), "Sauvegarde…", sv);
            }
            // Policier qui menotte le joueur : barre « arrestation »
            float arrest = Pedestrian.ArrestProgress;
            if (arrest > 0.02f && !PlayerHealth.Down)
            {
                float w = 260f, x = (Screen.width - w) / 2f, y = Screen.height * 0.62f;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(x - 3, y - 3, w + 6, 18), Texture2D.whiteTexture);
                GUI.color = new Color(0.35f, 0.65f, 1f);
                GUI.DrawTexture(new Rect(x, y, w * arrest, 12), Texture2D.whiteTexture);
                GUI.color = Color.white;
                var st = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                GUI.Label(new Rect(0, y - 30, Screen.width, 26), "Un policier te passe les menottes : cours !", st);
            }
            // Nage : réserve d'air (sous l'eau ou tant qu'elle n'est pas pleine)
            if (player.IsSwimming && !PlayerHealth.Down && player.Breath < 0.999f)
            {
                float w = 200f, x = (Screen.width - w) / 2f, y = Screen.height * 0.70f;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(x - 3, y - 3, w + 6, 16), Texture2D.whiteTexture);
                GUI.color = player.Breath > 0.25f ? new Color(0.55f, 0.9f, 1f) : new Color(1f, 0.4f, 0.4f);
                GUI.DrawTexture(new Rect(x, y, w * player.Breath, 10), Texture2D.whiteTexture);
                GUI.color = Color.white;
                var st = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
                GUI.Label(new Rect(0, y - 26, Screen.width, 24), player.Breath > 0f ? "Air" : "Tu te noies : remonte !", st);
            }
            if (ShopMenu.IsOpen) return;
            if (player.CurrentCar != null && player.NearbyGarage != null)
            {
                bool full = Inventory.Garage.Count >= Inventory.GarageSlots;
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          full ? $"Garage plein ({Inventory.GarageSlots}/{Inventory.GarageSlots}) : sors une voiture d'abord"
                               : $"Appuie sur E (Y) pour ranger la voiture au garage ({Inventory.Garage.Count}/{Inventory.GarageSlots})", big);
            }
            if (player.CurrentCar != null)
            {
                var v = player.CurrentCar;
                GUI.Label(new Rect(Screen.width - 260, Screen.height - 70, 240, 50),
                          Mathf.RoundToInt(v.SpeedKmh) + " km/h", big);
                if (v.IsAircraft)
                {
                    var info = new GUIStyle(big) { fontSize = 18, alignment = TextAnchor.MiddleRight };
                    string extra = v.kind == VehicleKind.Plane
                        ? $"Gaz {Mathf.RoundToInt(v.ThrottleLever * 100)} %"
                        : (v.EnginePower < 0.85f ? "Les pales accélèrent…" : "Prêt à décoller");
                    GUI.Label(new Rect(Screen.width - 420, Screen.height - 110, 400, 30),
                              $"Altitude {Mathf.RoundToInt(v.Altitude)} m    {extra}", info);
                    if (v.kind == VehicleKind.Plane && !v.Grounded && v.SpeedKmh < v.stallSpeed * 3.6f * 1.15f)
                    {
                        var warn = new GUIStyle(big);
                        warn.normal.textColor = new Color(1f, 0.35f, 0.35f);
                        GUI.Label(new Rect(0, 80, Screen.width, 40), "DÉCROCHAGE ! Pique et remets les gaz", warn);
                    }
                }
            }
            else if (player.NearbyShop != null)
            {
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          player.NearbyShop.prompt != null
                              ? "Appuie sur E (Y) pour " + player.NearbyShop.prompt + " : " + player.NearbyShop.title
                              : "Appuie sur E (Y) pour entrer : " + player.NearbyShop.title, big);
            }
            else if (player.NearbyCar != null)
            {
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          (player.NearbyCar.IsAI ? "Appuie sur E pour VOLER " : "Appuie sur E pour monter dans ") + player.NearbyCar.name, big);
            }
            else if (player.NearbyLadder != null)
            {
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          "Avance vers l'échelle (ou E / Y) pour la prendre", big);
            }
            else if (player.IsSwimming)
            {
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          player.IsUnderwater ? "Sous l'eau : lâche RB (Ctrl) pour remonter, Espace (A) pour remonter vite"
                                              : "Tu nages : Maj (B) pour nager vite, maintiens RB (Ctrl) pour plonger", big);
            }
            else if (player.IsHanging)
            {
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          "Agrippé : avant ou Espace pour te hisser, gauche / droite pour te décaler, arrière pour lâcher", big);
            }
            else if (player.IsClimbing)
            {
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          "Haut / bas pour grimper, Maj pour aller plus vite, Espace pour lâcher", big);
            }
            else if (player.CanOpenParachute)
            {
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          "Espace (manette : A) pour ouvrir le parachute !", big);
            }
        }
    }
}
