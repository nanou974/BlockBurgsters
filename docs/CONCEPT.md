# BlockBurgsters : document de concept

*Version 0.1, 29 novembre 2026. Issu du brainstorming initial.*

## 1. Le jeu en une phrase

Un jeu d'action en monde ouvert façon GTA, dans une ville moderne entièrement cubique, où deux crapules que tout oppose s'allient pour devenir les magnats de l'immobilier de Blockburg.

## 2. Les piliers

1. **Une ville cubique vivante** : l'esthétique voxel d'un jeu de blocs, appliquée à une métropole moderne avec voitures, police, boutiques et habitants.
2. **Bâtir son empire** : acheter des terrains, y faire construire, encaisser les revenus et voir la ville se transformer.
3. **La liberté d'un GTA** : conduire, voler, se battre, échapper à la police, enchaîner les combines légales ou non.
4. **La satire** : un regard moqueur sur les influenceurs, les réseaux sociaux, l'immobilier et la ville « connectée ».

## 3. Univers et ton

- **Blockburg** : une ville moderne fictive, qui ne copie aucune ville réelle. Une seule ville au lancement, d'autres zones viendront plus tard.
- **Ton** : satirique et décalé, dans l'esprit de GTA.
- **Cibles de la satire** :
  - les influenceurs et les réseaux sociaux (cible principale) ;
  - les taxis autonomes, robots de livraison et autres gadgets de la ville connectée ;
  - la spéculation immobilière et les promoteurs sans scrupules.
- **Supports de la satire** : un faux réseau social (nom de travail : *BlockTok*), des stations de radio, des panneaux publicitaires, des marques parodiques et des flash infos qui commentent les actions du joueur.

## 4. Les personnages

### Dylan « Glitch » Ramos, 24 ans, le petit escroc

Influenceur raté avec 312 abonnés, il enchaîne les petits boulots de livreur et les arnaques. Bavard, débrouillard, il rêve de célébrité.

- **Atouts** : il connaît la rue, les combines et les réseaux sociaux. Il a des bases en hacking et en codage.
- **Gameplay propre** : piratage de taxis autonomes, détournement de robots de livraison, faux comptes pour gonfler sa popularité.
- **Jauge de célébrité** : ses abonnés sur BlockTok mesurent sa notoriété. Plus il est connu, plus il débloque de missions et de contacts, mais plus la police le reconnaît vite.

### Victor Blockmann, 52 ans, le promoteur véreux

Héritier d'un empire immobilier qu'il a mené à la faillite, criblé de dettes auprès de gens dangereux. Cynique, élégant, prêt à tout pour garder les apparences.

- **Atouts** : il connaît les banquiers, les élus et les permis de construire.

### Pourquoi ils coopèrent

Victor a besoin de Dylan pour le sale boulot : vider des immeubles, faire pression sur des propriétaires. Dylan a besoin de Victor pour blanchir son argent et entrer dans le grand monde. Chacun profite de l'autre, et leur méfiance mutuelle nourrit l'histoire.

## 5. Les modes de jeu

| Mode | Description |
|---|---|
| **Carrière (solo)** | Histoire avec missions. Le joueur incarne les deux héros et passe de l'un à l'autre à tout moment ; certaines missions imposent le changement. |
| **Monde libre** | Bac à sable avec un avatar personnalisable. |
| **Écran scindé (plus tard)** | Deux joueurs sur un même PC, chacun incarne un des deux héros. |
| **Online (plus tard)** | Monde ouvert multijoueur avec autant de joueurs que possible par session. |

**But de la carrière** : devenir le magnat de l'immobilier de Blockburg, et millionnaire au passage.

## 6. Le monde

- **Carte générée procéduralement à l'avance** : la ville est créée par un générateur, puis figée et retravaillée si besoin. Tous les joueurs ont la même ville.
- **Pas de minage ni de destruction** : on ne casse pas les blocs, et rien n'abîme les bâtiments (ni explosions, ni accidents).
- **Cycle jour et nuit** et **météo variable** (pluie, brouillard, etc.).

## 7. Les systèmes

### 7.1 Construction et immobilier

1. Le joueur achète un terrain.
2. Il choisit un plan de construction.
3. Le bâtiment se construit petit à petit, de façon visible, en **jours de jeu** :

| Bâtiment | Durée |
|---|---|
| Maison | 1 jour |
| Immeuble d'appartements | 3 jours |
| Building / tour | 5 à 6 jours |

- **Revenus** : chaque bien rapporte de l'argent en proportion de sa taille et de son type.
- *À préciser* : durée d'un jour de jeu, liste des types de biens (logements, boutiques, bureaux, commerces illégaux), gestion éventuelle (entretien, locataires).

### 7.2 Déplacements

- À pied : marche, course.
- Véhicules : voitures et autres véhicules du monde.
- Dans les airs : jetpacks et véhicules aériens.
- Petits véhicules électriques fabriqués par le joueur : vélo, trottinette, scooter, etc.

### 7.3 Crafting

Limité à deux familles d'objets :
- les **armes** ;
- les **petits véhicules électriques**.

### 7.4 Police et recherche

- Niveaux de recherche inspirés de GTA V (système à étoiles).
- Mort ou arrestation comme dans GTA : on réapparaît à l'hôpital ou au commissariat, en perdant de l'argent.

### 7.5 Économie

- Argent, propriétés, boutiques.
- Activités légales et illégales.
- Le free-to-play est le modèle de départ.

### 7.6 Progression

Des compétences qui s'améliorent avec la pratique, comme dans GTA (conduite, tir, endurance, etc.), en plus de l'argent et des biens.

### 7.7 Téléphone et tablette

Deux appareils dans le jeu, qui se passent la main automatiquement :

| Appareil | Applis |
|---|---|
| **Téléphone** | Appels : taxis, missions, contacts, livraisons |
| **Tablette** | Internet, banque, réseaux sociaux, immobilier |

Si le joueur ouvre une appli « tablette » depuis le téléphone (par exemple la banque), elle s'ouvre sur la tablette, et inversement.

## 8. Caméra, commandes et réglages

- **Caméra** : troisième personne par défaut, première personne en option.
- **Commandes** : clavier/souris et manettes, entièrement configurables, avec le choix du périphérique pour chaque joueur (utile pour l'écran scindé).
- **Violence** : modérée par défaut. Un niveau plus élevé peut être activé dans les réglages, avec une notice d'information.

## 9. Technique

- **Moteur** : Unity, en C#. Il est accessible aux débutants, très bien documenté et léger pour un style cubique.
- **Plateforme** : PC.
- **Multijoueur** : à traiter en dernier (solution envisagée : Netcode for GameObjects d'Unity).
- **Équipe** : un développeur seul, débutant en programmation, accompagné par Claude.

## 10. Plan de développement

| Étape | Contenu | Objectif |
|---|---|---|
| **1. Prototype** | Un quartier cubique, un personnage qui marche, court et conduit une voiture | Valider les bases et apprendre Unity |
| **2. La ville** | Génération de Blockburg, police et niveaux de recherche, argent | Avoir un monde ouvert jouable |
| **3. L'empire** | Achat de terrains, plans, construction progressive, revenus | Le cœur du jeu |
| **4. La carrière** | Les deux héros, le changement de personnage, les premières missions | L'histoire |
| **5. Multijoueur** | Écran scindé, puis Online | Jouer à plusieurs |

## 11. Questions ouvertes

- Durée d'un jour de jeu en minutes réelles.
- Liste des bâtiments et des commerces (dont les activités illégales).
- Scénario détaillé de la carrière et antagonistes (maire, créanciers de Victor, rivaux).
- Style graphique précis : taille des cubes, textures, palette de couleurs.
- Musique et radios.
- Contenu du free-to-play : comment le jeu se finance-t-il, s'il le faut ?
- Vérification du nom *BlockBurgsters* auprès des marques déposées (INPI, EUIPO), sur Steam et pour les noms de domaine.
