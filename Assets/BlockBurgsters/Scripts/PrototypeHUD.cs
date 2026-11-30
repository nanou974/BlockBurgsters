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
                    "Avancer + reculer ensemble (RT + LT) : burn, tourner = pivoter sur place\n" +
                    "Échap : libérer la souris, clic : la reprendre\n" +
                    "H : cacher cette aide\n" +
                    "<b>Manette</b> : stick gauche bouger, stick droit caméra, B courir,\n" +
                    "A sauter / parachute / frein à main, Y voiture ou échelle, RT/LT accélérer/freiner\n" +
                    "(plus on appuie, plus ça accélère ou freine fort),\n" +
                    "X : coup de poing à pied / remettre sur ses roues en voiture, RT à pied : coup de pied,\n" +
                    "LB maintenu + stick droit : roue des armes, LT viser, RT tirer (arme à feu en main),\n" +
                    "clic stick droit klaxon, croix haut/bas zoom, Select : aide      F9 : effacer la sauvegarde";
                GUI.Box(new Rect(16, 16, 640, 430), help, box);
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
                GUI.Label(new Rect(Screen.width - 260, Screen.height - 70, 240, 50),
                          Mathf.RoundToInt(player.CurrentCar.SpeedKmh) + " km/h", big);
            }
            else if (player.NearbyShop != null)
            {
                GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40),
                          "Appuie sur E (Y) pour entrer : " + player.NearbyShop.title, big);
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
