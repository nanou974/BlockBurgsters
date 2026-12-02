# Prototype 1 : un quartier, un perso, des voitures

*Étape 1 du plan. Tout est fabriqué par programme avec des formes simples (placeholders) : on remplacera plus tard par de vrais modèles MagicaVoxel.*

## Ce que contient le prototype

- **Un quartier de 3 × 3 pâtés de maisons** : routes avec marquages, trottoirs, bâtiments en gros blocs texturés (1 bloc = 1 m, textures 32 × 32 « peintes à plat »), enseignes néon, un parc avec fontaine au centre.
- **Une ville plus grande** (étape 4) : 5 × 5 pâtés de maisons. Au centre-ville, des tours de 30 à 55 étages autour du parc ; en périphérie, des immeubles plus bas. Deux fois plus de voitures et de passants.
- **Le jour et la nuit** : une journée dure 24 minutes (1 minute = 1 heure). Le soleil se lève à 6 h et se couche à 18 h, avec une lumière orangée au lever et au coucher. La nuit est bleu nuit : la lune éclaire, les néons brillent plus fort, les fenêtres de la plupart des immeubles s'allument, et les phares de ta voiture éclairent la route. F6 avance l'heure de 3 heures.
- **La météo** change toute seule : beau, nuageux, pluie (routes et trottoirs mouillés qui brillent, brouillard), orage (éclairs et tonnerre). F7 change la météo.
- **Des logos sur les cartes** : chaque lieu a son petit dessin au lieu d'une lettre (pistolet = armurerie, t-shirt = vêtements, voiture = garage, lit = planque, panier = supérette, temple = banque, croix = clinique, étoile = commissariat, maison = propriété, bus, métro, avion = aéroport).
- **Des boutiques où l'on entre** : la supérette (rayons, frigos, caisse), la banque (marbre, guichets vitrés, porte du coffre) et la boutique de vêtements **Fringues Cubik** (portants, mannequins, cabine). On s'approche du comptoir et E / Y pour parler au caissier, au banquier ou à la vendeuse. Chez Fringues Cubik, on achète et on enfile des tenues (5 pour Dylan, 5 pour Victor), sauvegardées.
- **La minicarte** en bas à gauche : elle tourne avec la caméra et dézoome quand tu roules vite. On y voit les boutiques (G garage, A armurerie, H clinique, P commissariat), l'aéroport, les policiers qui clignotent et la zone de recherche rouge. L'heure et la météo sont affichées en haut. **M** (manette : Start) ouvre la grande carte de Blockburg avec sa légende.
- **Les bâtiments** (étape 5), tous repérés sur la carte :
  - **Ta planque** (logo lit, juste au nord du point de départ) : un vrai appartement. Une entrée (meuble à chaussures, porte-manteau), un grand salon ouvert sur la cuisine (îlot et tabourets, plaques, frigo), un coin bureau de hacker à trois écrans, une chambre et une salle de bains. E / Y au pied du lit pour dormir 6 heures (santé au maximum, impossible si la police te cherche) ou sauvegarder.
  - **Deux supérettes Bloc-Market 24/7** (S) : barre « Cubi-Choc » ($15, +40 santé) ou menu « Bloc-Burger » ($40, santé au maximum). Avec une arme à feu en main, tu peux **braquer la caisse** : reste 9 s près de la porte, le caissier remplit le sac ($400 à $900), mais il a déclenché l'alarme (1 étoile, puis 2). On ne peut pas rebraquer le même magasin avant 24 heures de jeu.
  - **La Banque Cubique** (B, au centre-ville) : le gros coup. Il faut tenir 30 s près de la porte avec 3 étoiles sur le dos ; le butin est de $12 000 à $20 000 et tu ressors avec 4 étoiles. Une fois toutes les 48 heures de jeu.
  - **Quatre propriétés à vendre** ($, panneau rouge « À VENDRE ») : laverie « Mousse-Bloc » ($12 000, +$700 par jour), snack « Le Cube » ($25 000, +$1 500), club « Néon BlockTok » ($60 000, +$3 800), tour « Prestige Cubique » ($150 000, +$9 500). Une fois achetée, le panneau devient vert « À TOI », et la recette tombe chaque jour à minuit. Les propriétés sont sauvegardées.
- **Une ville vallonnée** : routes, trottoirs et bâtiments suivent des collines douces (côtes et descentes jusqu'à environ 10°). Réglage *Hills* sur *Prototype Bootstrap* : 0 = ville plate, 2 = très vallonnée.
- **De la circulation** : une dizaine de voitures PNJ (couleurs au hasard, et des taxis jaunes conduits par un smiley) roulent à droite, tournent au hasard aux carrefours, respectent les feux tricolores, freinent derrière les autres voitures et devant les piétons, et klaxonnent quand on leur bloque la route.
- **On peut voler une voiture** : E (manette : Y) près d'une voiture qui circule. Elle s'arrête, Dylan ouvre la portière, le conducteur est jeté sur la chaussée… et il n'est pas content.
- **Des passants qui ont du caractère** : ils font le tour des pâtés, traversent aux passages piétons quand leur feu le permet, regardent leur téléphone. *Calme* (se retourne au klaxon), *Pressé* (marche vite, en costume, s'énerve), *Peureux* (sweat à capuche, s'enfuit au moindre klaxon), *Râleur* (cheveux gris, moustache, montre le poing), *Influenceur* (fluo, lunettes de soleil, selfies à tout bout de champ). Tout le monde saute sur le côté quand une voiture fonce sur lui ; renversé, on vole, on se relève, et on est furieux (point d'exclamation rouge) ou terrifié.
- **La bagarre** : coup de poing (manette : X, souris : clic gauche, en alternant les deux bras) et coup de pied (manette : RT à pied, souris : clic droit). Un coup de pied ou trois coups de poing envoient un passant au tapis. Chacun réagit à sa façon : le râleur (et parfois le pressé) se défend et rend les coups, les autres s'enfuient ou s'énervent ; autour, le peureux détale et l'influenceur sort son téléphone pour filmer. Frapper une voiture la secoue, et le conducteur PNJ klaxonne.
- **Des coups qui ressemblent à des coups** : animation du corps entier en trois temps (armer, frapper, revenir en garde). Direct du gauche / du droit avec rotation du buste et petit élan, coup de pied de face (genou armé puis jambe détendue, buste en arrière), secousse de caméra quand ça touche. Visée automatique sur le passant le plus proche devant soi. Sur un passant à terre (ou un corps), le poing devient un coup de poing accroupi et le pied un écrasement du talon ; le corps tressaute sous les coups.
- **Des passants qu'on peut percuter** : ils marchent moins vite et ont un temps de réaction (plus long s'ils regardent leur téléphone, et le peureux reste parfois tétanisé). À vitesse modérée ils ont le temps de sauter de côté, lancé à fond ils n'ont aucune chance.
- **Les passants ont une santé** : à force de coups (ou percutés à plus de ~60 km/h), ils meurent et sèment leur argent en liasses de billets qui tournent au sol. On les ramasse en passant dessus, à pied ou en voiture ; le total s'affiche en haut à droite. Le corps disparaît au bout de 30 s quand on s'est éloigné, et un nouveau passant apparaît ailleurs.
- **Les passants ne traversent plus les murs** : ils contournent bâtiments, voitures et bancs quand ils fuient, se battent ou reprennent leur chemin.
- **Monter en voiture de plus loin** : E / Y marche jusqu'à 3 m de la carrosserie.
- **Les passants filment tout** : bagarre, accident, passant renversé ou tué… ceux qui sont autour sortent leur smartphone pour filmer. Les influenceurs (et quelques autres) lancent un direct sur BlockTok : pastille rouge « LIVE » au-dessus de la tête, dos à la scène pour être dans le cadre, une main qui parle au public.
- **Les accidents violents tuent les conducteurs PNJ** : au-delà d'un choc d'environ 55 km/h, le conducteur s'affaisse sur le volant, la voiture s'arrête et le klaxon reste parfois coincé. On peut voler la voiture : le corps tombe sur la chaussée et sème son argent.
- **Une moto et un vélo** garés derrière les voitures de Dylan. La **Zigzag** (moto carénée cyan, ~150 km/h) et le **Pédalo** (vélo jaune à panier, ~40 km/h, on voit Dylan pédaler) se conduisent comme une voiture, penchent dans les virages et vont au garage.
- **L'aéroport international de Blockburg**, sur sa grande **île** plate au nord-est (on y va par le pont de l'**A1** ou par le **Pont du Port**) : une piste de 460 m avec balises, un tarmac, l'aérogare vitrée, un hangar, une tour de contrôle, une manche à air et une hélisurface. Deux avions **Albatros** (aile haute, hélice) et un hélicoptère **Libellule**. S'ils sont détruits, ils reviennent 20 s plus tard quand tu es loin.
- **L'hélicoptère** : les pales mettent ~3 s à prendre leur vitesse. RT (Espace) pour monter, LT (Ctrl) pour descendre, stick gauche en avant pour avancer (il penche), à gauche / à droite pour tourner. Sans pilote, il tombe en autorotation.
- **L'avion** (pilotage façon GTA V) : **RT** (Espace) = gaz, **LT** (Ctrl) = freins / réduire. **Stick gauche** (Z/S, Q/D) : avant = piquer, arrière = cabrer, gauche / droite = s'incliner, et l'avion incliné vire tout seul. **LB / RB** (flèches gauche / droite) = gouverne de direction. Stick lâché, l'avion se remet à plat tout seul et garde une vitesse de croisière. Décollage : gaz à fond sur la piste, puis tirer le stick vers soi au-delà de ~95 km/h. Atterrissage : arriver doucement nez à plat, puis LT pour freiner (seule la vitesse de descente compte au contact du sol). La caméra se replace toujours derrière l'appareil.
- **Parkour sur les toits** : en courant (Maj / stick enfoncé), le saut va plus haut et plus loin (environ 6 m) : assez pour passer d'un toit à l'autre au-dessus d'une ruelle. En l'air face à un mur, on s'agrippe tout seul au rebord s'il est à portée de mains. Suspendu : avant ou Espace pour se hisser, gauche / droite pour se décaler le long du rebord, arrière ou E pour lâcher. Ça marche aussi pour grimper sur un muret ou un toit bas depuis la rue.
- **Sauvegarde automatique** : la partie se sauvegarde toute seule (5 s après chaque changement, et au moins toutes les 20 s, plus quand on quitte ou qu'on change de fenêtre ; « Sauvegarde… » s'affiche en bas à droite). Elle retient aussi **l'endroit où tu étais** (pour Dylan et pour Victor), l'heure et le jour : la partie suivante reprend là. Si tu conduisais, ta voiture est garée là, toi juste à côté. En mission, c'est l'endroit d'avant la mission qui est gardé. F9 efface tout.
- **Nager** : dès qu'on n'a plus pied dans la mer, on nage en surface (crawl, Maj / B pour nager vite). Maintiens **RB** (clavier : Ctrl ou C) pour plonger ; lâche pour remonter doucement, Espace / A pour remonter vite. Sous l'eau, tout devient bleu-vert et une barre d'**air** (25 s d'apnée) se vide : à zéro, on se noie petit à petit. Une voiture qui coule t'éjecte et tu nages. Trop loin au large (plus de 600 m de la côte), un pêcheur te ramène sur la plage.
- **Sauter en vol** : Y (E) dans un avion ou un hélicoptère en l'air, et on saute… puis A / Espace pour ouvrir le parachute. Un appareil qui s'écrase explose (boule de feu, débris, souffle qui renverse passants et voitures) et l'épave brûle un moment.
- **Un compteur d'argent sauvegardé** : en haut à droite, avec « +$ » en vert quand on gagne et « -$ » en rouge quand on paie. On démarre avec $500. L'argent, les armes, les munitions et les voitures du garage sont sauvegardés (toutes les 5 s et en quittant) et retrouvés à la partie suivante. F9 en jeu, ou le menu *BlockBurgsters > Effacer la sauvegarde*, remet tout à zéro.
- **La roue des armes** : LB maintenu (clavier : Tab) ouvre une roue avec les armes qu'on possède, et le temps ralentit. On choisit avec le stick droit (souris, ou touches 1 à 5) et on relâche LB pour prendre l'arme en main.
- **Les armes** (modèles originaux de Blockburg) : batte « Cogne-Bloc » ($150, frappe avec X comme un coup de poing mais aussi fort qu'un coup de pied), pistolet « Pétoire 9 » ($400, coup par coup), fusil à pompe « Gros Bruit » ($900, 8 plombs, dévastateur de près), mitraillette « Arrosoir » ($1 200, en rafale). Avec une arme à feu, LT (clic droit) vise par-dessus l'épaule avec un réticule, et RT (clic gauche) tire. Sans viser, on tire à la hanche et l'arme vise toute seule le passant le plus proche devant soi, mais moins précisément. Balles traçantes, flamme au bout du canon, vrais enregistrements de coups de feu, clic quand le chargeur est vide. Au coup de feu, les passants détalent (quelques influenceurs filment de loin) ; une balle dans une voiture PNJ peut tuer son conducteur.
- **L'arsenal complet** (étape 3) :
  - **Couteau « Tranche-Bloc »** ($90) : se manie comme la batte (X), deux coups suffisent.
  - **Fusil d'assaut « Pavé-Pavé »** ($2 500) : rafales précises et longue portée.
  - **Fusil de précision « Longue-Vue »** ($3 500) : en visée (LT), la lunette zoome très fort, la visée ralentit pour être précise, et une balle suffit.
  - **Lance-roquettes « Gros Pétard »** ($6 000, 2 roquettes) : la roquette file avec une traînée de fumée et explose au premier contact.
  - **Grenades « Pétard-Cube »** ($300 les 3) : RT les lance en cloche vers l'endroit visé ; elles rebondissent et explosent au bout de 3 s (voyant rouge qui clignote de plus en plus vite).
- **Les véhicules s'abîment** : balles, gros chocs et explosions les endommagent. Fumée grise, puis noire ; à bout, le moteur prend feu et la voiture saute 4 s plus tard (sors vite !). Une explosion abîme les véhicules autour : réaction en chaîne possible. Les avions et hélicoptères explosent tout de suite.
- **Deux armureries « Pan! Pan! »** : de vraies boutiques où l'on entre (porte ouverte côté ouest, au coin sud-est et au coin nord-ouest du quartier). Dedans : carrelage en damier, étagères de munitions, râtelier d'armes et le vendeur derrière son comptoir. Approche-toi du comptoir et appuie sur E / Y pour parler au vendeur : ça ouvre le menu : acheter une arme (livrée avec un chargeur) ou des munitions. Croix / flèches pour choisir, A / Entrée pour acheter, B / E pour sortir.
- **Le garage de Dylan** : au premier pâté, juste à côté du point de départ (rideau relevé, enseigne bleue). C'est un grand hall où l'on entre à pied ou en voiture. Sol en béton, deux établis, des servantes d'atelier, un compresseur. Les voitures rangées y sont garées pour de vrai, sur 4 places numérotées : monte dans l'une d'elles et sors, elle n'est plus rangée. Pour en ranger une, entre en voiture dans l'allée et appuie sur E / Y : elle va se garer à une place libre (couleur gardée, même une voiture volée). Le petit bureau à l'entrée affiche la liste.
- **La santé de Dylan** : barre verte en bas à gauche (et bleue pour le gilet pare-balles). Coups, balles, explosions, accidents violents, voiture qui te fauche, chute de plus de ~4 m : tout fait mal. L'écran rougit quand tu prends un coup, et sous 25 % le cœur bat fort. La santé remonte toute seule jusqu'à la moitié si tu ne prends plus de coups.
- **« HORS LIGNE »** : à 0, Dylan s'effondre, le temps ralentit, et il se réveille devant la **clinique Sainte-Bloc** (croix rouge, au nord du quartier) avec des frais médicaux (10 % de ton argent, $500 maximum). Le gilet est perdu.
- **Le gilet pare-balles** : $250 à l'armurerie. Il encaisse 70 % des dégâts jusqu'à être usé.
- **La police et les étoiles de recherche** (en haut à droite, sous l'argent) : tuer un passant, tirer en ville, provoquer une explosion = recherché. Frapper un passant ne compte que si un policier te voit. **Voler une voiture ne rend pas recherché**, sauf si un policier te voit, ou si c'est une voiture chère et rare (la sportive Fulmina, un hélico, un avion) : son propriétaire appelle la police et l'étoile arrive quelques secondes plus tard (5 s s'il était au volant, 8 s pour une voiture garée). Les voitures sorties de ton garage ne comptent jamais. Vu par un policier : c'est immédiat ; vu seulement par des passants, ils appellent la police et l'étoile arrive 3 s plus tard. Agresser un policier = 2 étoiles, en tuer un = 3 étoiles (puis une de plus à chaque fois), voler une voiture de police = 2 étoiles.
  - **1 étoile** : une voiture de police arrive, sirène et gyrophares. Les policiers descendent et courent t'arrêter : s'ils restent collés à toi un instant (barre bleue « menottes »), c'est **« ARRÊTÉ »** et tu ressors du **commissariat** (à l'est du quartier) avec une amende (10 %, $800 maximum).
  - **Les renforts partent du commissariat** (à l'est du quartier, loin de ta planque) et traversent la ville jusqu'à toi : ils n'apparaissent plus à côté de toi ni sur un toit. Si tu es juste à côté du poste, ils arrivent d'une rue à plus de 90 m.
  - **Code de conduite** : les policiers roulent au plus vite à ~105 km/h (Intercepteur moins nerveux, 115 km/h maximum), se calent derrière ta voiture au lieu de te percuter, ralentissent en approchant et pilent devant un piéton ou devant toi à pied. Ils s'arrêtent à ~20 m pour descendre.
  - **2 étoiles** : ils dégainent et tirent. **3 étoiles** : plus de voitures, et un **hélicoptère de police** tourne au-dessus de toi avec son projecteur. **4 étoiles** : un tireur d'élite dans l'hélico, et ils tirent depuis la voiture. Jusqu'à 4 voitures à 5 étoiles.
  - **Semer la police** : sors du cercle de recherche autour du dernier endroit où l'on t'a vu, et cache-toi. Les étoiles clignotent quand la police ne te voit plus ; reste hors de vue : les étoiles **baissent une à une** (une étoile de moins toutes les 6,5 à 12,5 s selon le niveau). L'hélicoptère ne te voit que s'il a une ligne de vue (sous un pont ou à l'intérieur, il te perd). Après un braquage, la police n'apparaît pas à la porte : elle part du commissariat.
  - Les voitures de police (**Intercepteur**, blanc et bleu marine) peuvent être volées et rangées au garage. Les policiers repartent en voiture si tu t'enfuis en voiture.
- **Des bruitages de bagarre enregistrés** : coup dans le vide, coup au visage, coup sur un obstacle.
- **Du mobilier urbain en micro-voxels** : lampadaires et arbres en alternance tous les 4 m, potelets aux coins, bancs, bouches d'incendie, passages piétons à chaque carrefour.
- **La sensation de vitesse** : en voiture, le champ de vision s'élargit, la caméra recule, tremble légèrement à haute vitesse, et un flou de mouvement apparaît (réglages sur *Main Camera > Third Person Camera*).
- **Des traces de gomme** sur la route pendant un burn, un coup de frein à main à plus de 30 km/h ou un dérapage. Elles restent une vingtaine de secondes puis s'effacent.
- **Monter sur les toits** : chaque immeuble a une échelle ou un escalier de secours en zigzag (paliers à chaque étage, garde-corps) sur une façade côté rue. On prend une échelle en marchant vers elle (ou avec E / Y) : en bas face au mur, ou en haut en avançant vers le bord du toit au-dessus d'elle ; on grimpe avec haut / bas (Maj ou B pour aller plus vite), et on passe sur le toit tout seul en arrivant en haut. Espace / A pour lâcher.
- **Un parachute** : en pleine chute, Espace (manette : A) ouvre une voile. On la pilote comme un parapente : stick en avant pour piquer (descendre et avancer plus vite), en arrière pour freiner (descendre très lentement), à gauche / à droite pour tourner.
- **Des gâchettes progressives** : à la manette, l'accélération, la vitesse maximale et le freinage dépendent de l'appui sur RT et LT (RT à moitié = mi-vitesse).
- **Des objets cassables** : une voiture lancée à plus de 15 km/h renverse les lampadaires (20 km/h pour les bouches d'incendie) sans s'arrêter. Une bouche d'incendie cassée crache un geyser qui arrose les alentours. Tout est réparé quand on s'éloigne d'environ deux pâtés de maisons. Les arbres et les bâtiments restent solides.
- **Du son à partir de vrais enregistrements libres de droits (CC0)** : moteur à deux couches avec boîte de vitesses simulée, roulement et crissement des pneus, klaxon, portières, pas sur le bitume, ambiance de ville (voir [SONS.md](SONS.md)). Les chocs, le métal des lampadaires et le jet d'eau sont encore fabriqués par programme.
- **Dylan « Glitch » Ramos** (version provisoire) : grand, maigre, chemise à carreaux, bretelles, lunettes.
- **Victor Blockmann** : petit, trapu et ventru, costume beige trois pièces, cravate bordeaux, montre en or, moustache et cigare. Sa Fulmina dorée est garée devant la Tour Prestige Cubique.
- **Le téléphone** (P, ou croix droite de la manette) : pendant qu'il est ouvert, le personnage s'arrête. Applications :
  - **Missions** : où en est la carrière, lancer la prochaine mission tout de suite, ou abandonner celle en cours ;
  - **BlockTok** : le fil d'actualité satirique, et une vidéo à publier chaque jour de jeu (abonnés + argent des pubs) ;
  - **Banque Cubique** : solde, recettes par jour, propriétés possédées ;
  - **Mécano** : fait livrer une voiture de ton garage au bord de la route, près de toi ($150) ;
  - **Changer de personnage** : passer de Dylan à Victor (fondu au noir). Chacun reprend là où on l'avait laissé ; argent et armes partagés. Impossible en mission, avec la police aux trousses ou en voiture ;
  - **Glitch.exe** (Dylan seulement) : efface l'avis de recherche ($400 par étoile, une fois toutes les 2 minutes).
- **Le mode carrière : 10 missions** (5 pour chaque personnage), qu'on lance en marchant dans le cercle **D** (bleu, Dylan) ou **V** (doré, Victor) marqué sur la carte. L'objectif s'affiche en bas de l'écran, le donneur de mission envoie un SMS, et le point jaune sur la carte montre où aller. Mort, arrêté, voiture détruite ou chrono dépassé : mission échouée, on recommence au cercle.
  - Dylan : *Le Glitch fait le buzz* (vitesse), *Données sensibles* (piratage puis semer la police), *La Fulmina de Kev Kubik* (voler une voiture et la ramener au garage), *Les Cubards* (fusillade contre un gang), *Live dans les nuages* (avion ou hélico, 120 m d'altitude, passage au-dessus de la banque).
  - Victor : *Tournée d'inspection*, *Expulsion musclée* (squatteurs armés), *L'enveloppe* (75 s pour atteindre le commissariat), *Le casse de la Banque Cubique*, *Magnat de Blockburg* (acheter la Tour Prestige Cubique, 150 000 $).
- **Le gang des Cubards** : des voyous à bandana rouge qui gardent leur coin de rue et tirent dès qu'ils te repèrent (le chef a un bandana jaune et un pistolet doré).
- **Un plan de rues irrégulier** : comme à New York ou Chicago, c'est une grille, mais les rues ne sont pas toutes à la même distance : petits pâtés serrés et grands îlots se mélangent (voir `CityGrid.cs`). Une grande **avenue en diagonale**, « Bloc-Broadway », traverse l'île d'une plage à l'autre : elle coupe la grille par des carrefours en étoile, laisse des petites places triangulaires, et les voitures PNJ l'empruntent aussi.
- **Minicarte tournante** (comme dans GTA V) : ta flèche pointe toujours vers le haut et c'est la carte qui tourne avec la caméra. Le **N** au bord indique le nord. La grande carte (M) reste orientée nord en haut et montre toute l'île.
- **Une île façon La Réunion** : un contour ovale et découpé (criques, caps), des plages de sable tout autour, un massif au centre (le **Piton des Blocs**, plus de 100 m) avec un second sommet, des crêtes, des rochers et des palmiers. La ville est sur la côte nord. L'océan s'étend jusqu'à l'horizon, avec six îlots au large (dont un avec un phare). On peut nager et plonger dans la mer.
- **Des voies de toutes sortes en ville** : le **Boulevard des Influenceurs** (la rue est-ouest du milieu) a un terre-plein central avec palmiers et fleurs ; entre les immeubles, des **ruelles** pavées de 4 m (bennes, cartons, flaques, tags, guirlande d'ampoules), dont certaines sont des **impasses** fermées par un mur et d'autres des **passages couverts** sous une passerelle (on peut marcher dessus). Hors de la ville, des **chemins de terre** (piquets en bois, panneau au départ) montent du belvédère au sommet, traversent les collines vers le second piton et descendent vers la côte sud ; ils apparaissent en pointillés marron sur la carte.
- **Les routes de l'île** : la **Corniche** suit toute la côte ; deux routes sinueuses la relient à la ville (ouest et nord), avec un **rond-point** (statue du *Grand Influenceur*) et deux **impasses de pavillons** ; une **route en lacets** grimpe du sud de la ville vers un **belvédère** sur les pentes du Piton .
- **Les autoroutes**, toutes en **2 × 2 voies de la même largeur** (16 m), avec un muret au milieu, des lampadaires et des panneaux bleus :
  - **le Périphérique**, une boucle autour du centre-ville, à ~40 m de ses bords. Échangeurs (4 bretelles) : **Porte de l'Ouest** (route de l'ouest), **Porte du Nord** (route du nord), **Porte des Contreforts** (rue des Contreforts, au sud). Il passe sur des ponts au-dessus des autres routes (rue du quartier Ouest, route en lacets, route de l'Est) ;
  - **l'A1**, qui fait le tour de l'île : elle part du Périphérique (échangeur Ouest, au sud-ouest de la ville), descend la côte ouest, passe à côté de **Pointe-aux-Blocs** (échangeur avec la route des Cubières), longe la côte sud jusqu'à **Bloc-Plage** (échangeur), franchit l'embouchure du ravin, remonte à **Saint-Cube-les-Bains** (échangeur), traverse les **Hauts de l'Est** (échangeur), passe le **ravin de l'Est** sur un grand viaduc, rejoint le Périphérique (échangeur Est) puis file vers l'**aéroport** sur un long pont au-dessus de la mer ;
  - **le Pont du Port**, qui part de la Corniche au nord de la ville et rejoint la pointe ouest de l'île de l'aéroport.
- **La marina**, sur la côte nord-ouest, tout près du centre-ville : une longue jetée en bois, des pontons, la capitainerie, et des **bateaux à piloter** : le hors-bord **Requin** (~100 km/h), le scooter des mers **Ricochet** et le yacht **Le Magnat**. On les pilote comme une voiture (accélérer, freiner/reculer, tourner) ; ils dansent sur les vagues et glissent dans les virages. On peut monter à bord depuis le ponton ou en nageant (E / Y), et en descendant on pose le pied sur le ponton s'il y en a un, sinon on saute à l'eau.
- **Les Jardins du Piton**, le quartier riche, au pied de la montagne côté ville (rue des Contreforts, ses deux allées et le bas de la route en lacets) : de grandes villas modernes blanches à toits plats, baies vitrées, garage, piscine et transats, haie tout autour, portail entre deux piliers à lanternes dorées, palmiers.
- **La zone industrielle**, au nord de la ville : entrepôts à quais de chargement et toits en sheds, silos à grain.
- **Le port de Blockburg**, au nord, entre le Pont du Port et l'A1 : une esplanade en béton gagnée sur la mer, un quai avec ses bollards, trois portiques à conteneurs, des piles de conteneurs, et le cargo **BLOCK EXPRESS** amarré. Une route descend de la Corniche jusqu'à la rue des quais. Les noms des quartiers sont écrits sur la grande carte.
  Les bretelles longent l'autoroute puis descendent jusqu'à la route croisée. Le terrain est remodelé autour des autoroutes (talus, tranchées) ; elles passent sur piles au-dessus des creux, des routes et de la mer.
- **Le ravin de l'Est** : une gorge nord-sud avec une rivière au fond, entre l'aérodrome et le plateau des Hauts de l'Est. Elle s'ouvre sur la mer à ses deux bouts.
- **Les quartiers autour de la ville** : plus on s'éloigne du centre-ville, moins c'est dense. Tout près, de petits immeubles de 4 à 9 étages avec hall vitré et balcons ; un peu plus loin, des immeubles bas et des pavillons ; loin, des pavillons puis quelques **villas** avec piscine. Quatre quartiers : **Ouest** (au bout de la rue du sud-ouest), **Nord** (de part et d'autre de la route du nord), **les Contreforts** (au sud, vers le massif) et **les Hauts de l'Est** (sur le plateau, au bout de l'autoroute). Lampadaires le long des rues.
- **Deux petites villes** : **Pointe-aux-Blocs** au sud-ouest et **Saint-Cube-les-Bains** au sud-est. Chacune a 3 × 3 rues, des immeubles de 4-5 étages autour d'une **place** (fontaine, bancs, mairie avec son horloge et son drapeau), puis des pavillons et quelques villas en périphérie. Elles sont posées sur un terrain aplani, comme des bourgs de La Réunion.
- **Trois villages** entre les villes : **Les Cubières** (dans la montagne, à l'ouest), **Bloc-Plage** (sur la côte sud) et **Le Hameau du Ravin** (près du ravin de l'Est). Une rue, une traverse, une petite place avec chapelle, et des maisons. Panneaux « Bienvenue » à l'entrée de chaque ville et village, et leurs noms sur la grande carte (M).
- **Routes de campagne** : Route des Cubières (Les Cubières → échangeur de l'A1 → Pointe-aux-Blocs), Route du Ravin (Contreforts → Hameau du Ravin → est de la ville, sous le Périphérique), Route de Saint-Cube (Hauts de l'Est → Saint-Cube-les-Bains → côte est). Bloc-Plage et Saint-Cube ont une route d'accès jusqu'à leur échangeur de l'A1.
- **La montagne** : seulement quelques **chalets** (bois, toit pentu, balcon, tas de bois), à 95 m au moins les uns des autres, le long de la route en lacets et des chemins. **Neige** au-dessus de ~84 m (sommet du Piton des Blocs), visible aussi sur la carte.
- **Les transports en commun** :
  - **Bus Cubobus** : 2 lignes (ligne 1 *Centre*, bande turquoise, boucle autour du centre ; ligne 2 *Périphérique*, bande orange, tour de la ville), 2 bus par ligne conduits par des PNJ. Ils suivent leur boucle et marquent l'arrêt 5 secondes à chaque abribus (4 arrêts par ligne, repère **Bu** sur la carte).
  - **BlocMétro** : 4 bouches de métro en ville (grand **M** néon jaune, repère **M**) et un **métro aérien** au sud de la ville, de la Porte Sud-Ouest à l'est de la ville, où une rame de 3 voitures fait l'aller-retour.
  - **Voyager** : devant un abribus ou une bouche de métro, Y / E ouvre la liste des destinations. Ticket 5 $ (bus) ou 8 $ (métro), fondu au noir, et le temps passe un peu. Impossible avec la police aux trousses.
  - On peut aussi voler un bus (comme une voiture) : lent, lourd, mais il pousse tout.
- **Deux voitures originales** : la **Fulmina** (sportive rose, ~130 km/h) et la **Pétoche** (guimbarde vert pomme, ~70 km/h).
- **Monter et descendre « pour de vrai »** : Dylan marche jusqu'à la portière, l'ouvre, s'assoit au volant (visible à travers les vitres) et la referme. Pour descendre, la voiture s'arrête d'abord.
- **Caméra à la 3e personne** qui tourne à la souris ou au stick droit et évite les murs. Avec la manette, elle revient toute seule derrière la voiture (ou derrière le personnage quand il marche) moins d'une seconde après avoir lâché le stick. Avec la souris, elle reste où on l'a mise.

## Les touches

| Touche | Action |
|---|---|
| ZQSD (AZERTY), WASD (QWERTY) ou flèches | Se déplacer / conduire |
| Maj | Courir |
| Espace | Sauter (à pied), frein à main (en voiture) |
| E | Monter dans une voiture proche / en descendre |
| R | Remettre la voiture sur ses roues |
| K | Klaxon |
| Avancer + reculer en même temps | **Burn** : la voiture reste sur place, les pneus fument, et en tournant elle pivote autour de ses roues avant (c'est l'arrière qui balaie) |
| Souris / molette | Tourner la caméra / zoomer |
| Tab maintenu + souris (ou 1 à 5) | Roue des armes |
| Clic droit / clic gauche | Viser / tirer (arme à feu en main) ; sinon coup de pied / coup de poing |
| E dans une boutique | Parler au vendeur (armurerie), dormir (planque), voir ses voitures (garage) ; en voiture dans le garage : ranger la voiture |
| F9 | Effacer la sauvegarde |
| Échap / clic | Libérer / reprendre la souris |
| H | Cacher l'aide à l'écran |
| P | Téléphone (flèches pour choisir, Entrée pour valider, Échap pour revenir) |

### À la manette (Xbox, PlayStation ou compatible)

| Bouton | Action |
|---|---|
| Stick gauche | Se déplacer / diriger la voiture |
| Stick droit | Tourner la caméra (elle se recentre quand on le lâche) |
| B (rond sur PlayStation) ou clic du stick gauche | Courir |
| A (croix) | Sauter, frein à main en voiture |
| Y (triangle) | Monter dans une voiture / en descendre |
| RT / LT (R2 / L2) | Accélérer / freiner et marche arrière (les deux ensemble : burn) |
| X (carré) | Coup de poing / batte à pied ; remettre la voiture sur ses roues |
| LB maintenu + stick droit | Roue des armes (relâcher LB pour prendre l'arme) |
| LT / RT à pied (L2 / R2) | Viser / tirer avec une arme à feu (sans arme : RT = coup de pied) |
| Y devant une boutique | Entrer ; dans le menu : croix pour choisir, A pour valider, B pour sortir |
| Clic du stick droit | Klaxon |
| Croix directionnelle haut / bas | Zoomer / dézoomer |
| Select (Share) | Cacher l'aide |
| Croix directionnelle droite | Téléphone (croix haut / bas pour choisir, A pour valider, B pour revenir) |

Branche la manette **avant** d'appuyer sur Play. Le clavier et la manette marchent en même temps.

## Lancer le prototype

1. Ouvre le projet **BlockBurgsters** dans Unity Hub (Unity 6000.0, modèle *Universal 3D*).
2. Au premier lancement, la scène `Assets/BlockBurgsters/Scenes/Prototype.unity` se crée et s'ouvre toute seule. Sinon : menu **BlockBurgsters > Ouvrir la scène du prototype**.
3. Appuie sur **Play** (le triangle en haut au centre).
4. Clique dans la fenêtre *Game* pour capturer la souris.

## Régler le jeu sans coder

Pendant le Play, clique sur un objet dans la fenêtre **Hierarchy** (à gauche) : ses réglages apparaissent dans l'**Inspector** (à droite). Tu peux les changer en direct :

- **Dylan (joueur)** > *Player Controller* : vitesse de marche, de course, hauteur du saut.
- **Fulmina** ou **Petoche** > *Car Controller* : vitesse max, accélération, braquage, adhérence (*Grip*).
- **Main Camera** > *Third Person Camera* : distance, sensibilité de la souris.
- **Prototype** > *Prototype Bootstrap* : change le *Seed* pour générer un autre quartier, *Hills* pour la hauteur des collines, *Npc Cars* et *Npc Pedestrians* pour le nombre de voitures et de passants (à faire hors Play).
- Une voiture PNJ > *Traffic Driver* : vitesse de croisière, vitesse dans les virages, patience avant de klaxonner.

Attention : les changements faits **pendant** le Play sont annulés quand tu l'arrêtes. Note les valeurs qui te plaisent et dis-les moi, je les fixerai dans le code.

## Les fichiers

Tout est dans `Assets/BlockBurgsters/` :

| Fichier | Rôle |
|---|---|
| `Scripts/PrototypeBootstrap.cs` | Lance tout au Play : lumière, quartier, perso, voitures, caméra |
| `Scripts/CityBuilder.cs` | Fabrique le quartier |
| `Scripts/VoxelKit.cs` | Outils : cubes de couleur, gros blocs texturés, textures de façade |
| `Scripts/CharacterFactory.cs` | Fabrique Dylan en micro-voxels |
| `Scripts/CarFactory.cs` | Fabrique les deux voitures |
| `Scripts/PlayerController.cs` | Marche, course, saut, monter / descendre de voiture |
| `Scripts/SoundBank.cs` | Chargement des enregistrements (`Resources/Sons`) et sons de secours fabriqués par programme |
| `Scripts/CarAudio.cs` | Moteur (régime, rapports), pneus, klaxon d'une voiture |
| `Scripts/CityAmbience.cs` | Ambiance sonore de la ville |
| `Scripts/WaterJet.cs` | Geyser des bouches d'incendie cassées |
| `Scripts/SkidMarks.cs` | Traces de gomme qui s'effacent après 20 s |
| `Scripts/TireSmoke.cs` | Fumée des pneus pendant un burn |
| `Scripts/Breakable.cs` | Objets qui se renversent quand une voiture les percute |
| `Scripts/CarController.cs` | Conduite arcade avec suspension simple |
| `Scripts/ThirdPersonCamera.cs` | Caméra 3e personne |
| `Scripts/Ladder.cs` | Échelles : où s'accrocher, fabrication |
| `Scripts/FireEscape.cs` | Escaliers de secours en zigzag |
| `Scripts/CityTerrain.cs` | Le relief (hauteur du sol partout) et les nappes de route / trottoir / herbe |
| `Scripts/TrafficSystem.cs` | Feux tricolores, grille des voies, chemins des piétons, apparition des PNJ |
| `Scripts/TrafficDriver.cs` | Pilote automatique d'une voiture PNJ |
| `Scripts/NpcFactory.cs` | Fabrique les passants (silhouettes, tenues, coiffures, caractère) et le smiley des taxis |
| `Scripts/Pedestrian.cs` | Comportement d'un passant : marche, téléphone, fuite, colère, chute |
| `Scripts/VehicleFactory.cs` | Fabrique la moto, le vélo, l'hélicoptère et l'avion, et leur son en boucle |
| `Scripts/Airfield.cs` | L'aéroport (sur son île) et les emplacements où les appareils réapparaissent |
| `Scripts/Boats.cs` | Les bateaux : hors-bord Requin, scooter des mers Ricochet, yacht Le Magnat |
| `Scripts/Marina.cs` | La marina : jetée, pontons, bateaux amarrés, capitainerie |
| `Scripts/Port.cs` | Le port de Blockburg : esplanade, quai, portiques, conteneurs et cargo |
| `Scripts/Highways.cs` | Les autoroutes : Périphérique, A1, Pont du Port, échangeurs, ponts, talus et tranchées |
| `Scripts/Explosion.cs` | Explosions (boule de feu, souffle, dégâts) et feux d'épave |
| `Scripts/Weapons.cs` | Fiches des armes, inventaire du joueur, sauvegarde, modèles voxel des armes |
| `Scripts/PlayerCombat.cs` | Roue des armes, arme en main, visée et tir |
| `Scripts/Shops.cs` | Zones des boutiques et menus de l'armurerie et du garage |
| `Scripts/MoneyPickup.cs` | Porte-monnaie et liasses de billets à ramasser |
| `Scripts/PlayerHealth.cs` | Santé, gilet, « HORS LIGNE », « ARRÊTÉ », réveil à la clinique ou au commissariat |
| `Scripts/Wanted.cs` | Étoiles de recherche, renforts de police, pilotes des voitures et de l'hélico de police |
| `Scripts/PedestrianCop.cs` | Les policiers à pied : arrestation, tirs |
| `Scripts/PoliceFactory.cs` | Voiture et hélicoptère de police |
| `Scripts/Projectiles.cs` | Roquettes et grenades |
| `Scripts/DayNight.cs` | Cycle jour / nuit, météo, pluie, orage, phares |
| `Scripts/MiniMap.cs` | Minicarte et grande carte |
| `Scripts/Business.cs` | Propriétés (achat, recettes à minuit) et braquages |
| `Scripts/Career.cs` | Missions de Dylan et Victor, repères de mission, changement de personnage |
| `Scripts/Phone.cs` | Le téléphone et ses applications |
| `Scripts/CityGrid.cs` | Le plan des rues : position de chaque rue, taille de chaque pâté |
| `Scripts/CoastRoads.cs` | La Corniche, le rond-point et sa statue, les impasses de pavillons |
| `Scripts/Island.cs` | L'île : plage, océan, îlots au loin, phare, la mer (voiture qui coule, retour sur la plage si on s'éloigne trop au large) |
| `Scripts/Transit.cs` | Bus Cubobus, lignes et abribus, BlocMétro (bouches, métro aérien, rame), voyages |
| `Scripts/PedestrianThug.cs` | Les voyous armés des missions (gang des Cubards) |
| `Scripts/PrototypeHUD.cs` | Aide à l'écran et compteur de vitesse |
| `Scripts/BBInput.cs` | Lecture clavier / souris (ancien et nouveau système d'entrées) |
| `Editor/PrototypeSceneSetup.cs` | Crée la scène et le menu *BlockBurgsters* |

## Prochaines idées (étape 2)

Ville générée plus grande, police avec étoiles de recherche, argent, cycle jour / nuit avec néons.

## Menu du jeu (Échap / Start)

- Le jeu se met en pause. LB / RB (ou Page préc. / suiv.) changent d'onglet.
- **Carte** : toute l'île, zoom (molette, gâchettes). Cliquer un point, ou choisir une destination dans la liste (armurerie, garage, planque, hôpital, banque, métro, aéroport, quartiers, villes, mission…), active le **GPS** : itinéraire violet par les routes et les autoroutes, sur la minicarte et la grande carte. Clic droit / X / Suppr efface l'itinéraire. La touche M ouvre directement la carte.
- **Visée et caméra** : sensibilités séparées souris / manette pour la caméra, la visée et la lunette ; inversion de l'axe vertical ; zone morte ; champ de vision.
- **Vidéo** : qualité, résolution, plein écran, synchro verticale, limite d'images, échelle de rendu.
- **Touches** : chaque action se change au clavier et à la manette (on clique la case puis on appuie sur la nouvelle touche).
- Tout est enregistré sur le PC (PlayerPrefs, clés `bb.`).

## Rues et stationnement

- Rues de la ville de 14 m (deux voies et une file de stationnement de chaque côté), autoroutes de 22 m.
- Places peintes le long d'environ la moitié des trottoirs, allées des maisons, parking de la marina : des voitures garées apparaissent autour du joueur (130 m) et peuvent être volées.
