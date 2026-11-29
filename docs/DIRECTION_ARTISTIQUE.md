# BlockBurgsters : direction artistique

*Version 0.1, 29 novembre 2026. Issue des échanges sur l'apparence du jeu. Complète le [document de concept](CONCEPT.md).*

## 1. L'intention en une phrase

Une métropole moderne en blocs, propre et acidulée le jour, louche et néon la nuit, peuplée de personnages caricaturaux et de gadgets « connectés » un peu niais.

**Règle d'or** : le jeu doit être reconnaissable au premier coup d'œil comme un jeu « en blocs », sans jamais ressembler à Minecraft ni copier l'apparence de GTA.

## 2. Le style : un mélange de deux échelles

| Élément | Style | Pourquoi |
|---|---|---|
| **Bâtiments** (façades, toits, tours) | **Gros blocs texturés**, 1 bloc = 1 mètre | La ville se lit de loin comme une ville en blocs, et c'est très léger pour la carte graphique |
| **Tout ce qui est au niveau de la rue** : trottoirs, jardins, poteaux, mobilier urbain, véhicules, objets, personnages | **Micro-voxels en couleurs unies** (cubes de 10 à 25 cm, sans texture) | Des détails fins et un look « jouet » quand on est près du sol |

### Textures des bâtiments

- Matériaux modernes : béton, vitres, briques, bardage, métal.
- Style **« peint à plat »** : peu de détails, couleurs franches, en accord avec les micro-voxels unis.
- Résolution **32×32 ou 64×64** par face de bloc. Pas de pixel art granuleux en 16×16.
- La nuit, les fenêtres s'allument au hasard (texture émissive), pour une ville vivante à faible coût.

## 3. La palette et l'ambiance

| Moment | Ambiance | Couleurs dominantes |
|---|---|---|
| **Jour** | Une ville « trop parfaite », acidulée et saturée, comme une pub ou un fil d'influenceur | Façades pastel, ciel bleu vif, pubs criardes |
| **Nuit** | Le visage louche de Blockburg | Néons rose, cyan et violet, enseignes lumineuses, fenêtres allumées |

Le contraste jour propret / nuit trouble raconte le double visage de la ville et sert la satire.

## 4. Les personnages

### Principes communs

- Personnages **caricaturaux**, en micro-voxels comme le reste de la rue.
- Grosse tête et grosses mains, pour la lisibilité et l'humour.
- **Visage en « face » interchangeable** : sourire, colère, peur, surprise… Facile à animer et très expressif.
- Les deux héros doivent se reconnaître **à leur seule silhouette**.

### Victor Blockmann, le promoteur

- **Silhouette** : trapu, un peu ventru.
- **Tenue** : costume beige avec une chemisette, style « petit patron ».
- **Accessoire** : une tablette dorée hors de prix, qu'il n'a pas fini de payer.

### Dylan « Glitch » Ramos, l'escroc influenceur

- **Silhouette** : grand et maigre.
- **Tenue** : look geek, chemise à carreaux bien rentrée dans le pantalon, bretelles par-dessus.
- **Accessoire** : un téléphone fendu couvert de stickers.

### Les passants

- Mêmes proportions que les héros, avec des tenues qui évoquent les types satirisés : influenceurs, joggeurs connectés, cadres pressés, touristes, livreurs.

## 5. Les véhicules

- **De vraies belles voitures qui font envie** : sportives, supercars, berlines de luxe, SUV d'influenceurs.
- **À l'autre bout, des guimbardes attachantes** : petites populaires anciennes, utilitaires fatigués, à voler quand on n'a pas le temps de choisir.
- Style micro-voxel, un peu bombé et caricatural, avec des roues généreuses.
- **Modèles 100 % originaux** : inspirés de catégories (« la petite populaire des années 60 », « la supercar italienne »), jamais copiés de vraies voitures. **Marques parodiques** uniquement.

### Les gadgets de la ville connectée

- **Taxis autonomes** : au volant, un **smiley 3D en micro-voxels** qui change d'expression (content en temps normal, paniqué quand Dylan pirate le taxi).
- **Robots livreurs** : petites boîtes à roulettes avec des **yeux LED**, un peu niaises.

## 6. La lumière et la météo

- **Rendu** : URP (Universal Render Pipeline) d'Unity, gratuit et adapté aux PC moyens.
- **Jour** : lumière douce et chaude, **ombres légèrement colorées** (bleutées plutôt que noires) pour garder le côté jouet.
- **Nuit** : la lumière vient des néons, des enseignes et des fenêtres.
- **Pluie** : routes brillantes qui reflètent les néons.
- **Brouillard** : masque les zones lointaines, pour l'ambiance et pour les performances.

## 7. L'interface

### Téléphone et tablette

- Affichés en **objets 3D tenus en main** : téléphone en bas à droite, tablette au centre de l'écran.
- Interface **façon réseau social**, très lisse et colorée. Le contraste volontaire entre une appli ultra-moderne et un monde en blocs renforce la satire.
- Chaque héros a son propre modèle (voir section 4).

### Affichage en jeu (HUD)

- **Minimal**, il s'efface quand on ne s'en sert pas.
- **En bas à gauche** : mini-carte ronde.
- **En haut à droite** : étoiles de recherche, argent, abonnés BlockTok de Dylan.
- **Police** : arrondie, épaisse et moderne (pas de pixels), gratuite via Google Fonts.

## 8. Le logo (principe)

- Une **mini-carte de Blockburg** d'où **sort un building**.
- **Au-dessus**, le titre :
  - « **Block** » en gros blocs texturés 3D ;
  - « **Burgsters** » en néon rose et cyan.
- Une **petite couronne posée sur le B**, pour l'idée du magnat.

### Logo provisoire

<p align="center">
  <img src="images/logo.png" alt="Logo provisoire BlockBurgsters" width="400">
</p>

Version provisoire validée par Gianny (générée avec NanoBanana). Les déclinaisons et les couleurs exactes restent à finaliser.

Déclinaison ronde avec liseré doré (fond transparent autour du cercle), pratique pour les icônes et avatars :

<p align="center">
  <img src="images/logo-rond.png" alt="Logo rond BlockBurgsters" width="300">
</p>

## 9. Performances

**Cible** : un PC moyen (carte graphique d'environ 5 ans), en 1080p à 60 images par seconde.

- Les objets lointains passent en version simplifiée, puis disparaissent dans le brouillard.
- Les bâtiments sont regroupés par quartier pour être dessinés en une seule fois.
- Le nombre de voitures et de piétons est limité autour du joueur.
- Trois réglages graphiques : bas, moyen, élevé.

## 10. Les outils, tous gratuits

| Outil | Usage |
|---|---|
| **MagicaVoxel** | Modéliser les micro-voxels : véhicules, objets, mobilier urbain, personnages |
| **Krita** (ou Aseprite compilé soi-même) | Dessiner les textures des bâtiments |
| **Blender** | Préparer et animer les personnages si besoin |
| **Mixamo** | Animations toutes prêtes (marche, course, saut…) |
| **Google Fonts** | Polices de l'interface |

## 11. Références visuelles

Pour l'esprit, jamais pour copier :

- **Crossy Road** : la lisibilité « jouet ».
- **Teardown** : la finesse des micro-voxels.
- **Cloudpunk** : la ville néon de nuit.
- **La pub et les réseaux sociaux** : les couleurs acidulées et l'interface lisse.

## 12. Questions ouvertes

- Palette précise avec codes couleur (à définir lors du prototype).
- Taille exacte des micro-voxels (10, 15 ou 25 cm) selon le rendu en jeu.
- Nombre de tenues et de visages des passants.
- Design détaillé du logo (fil dédié).
- Apparence des quartiers (centre d'affaires, quartiers populaires, zone portuaire…), à voir avec la génération de la ville.
