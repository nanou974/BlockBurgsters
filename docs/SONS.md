# Sons du jeu

Les sons sont de **vrais enregistrements** pris sur [Freesound](https://freesound.org), tous sous licence
**CC0** (domaine public). On peut les utiliser, les modifier et les vendre dans le jeu sans rien demander ni
citer personne. On cite quand même leurs auteurs ici, par politesse.

Les fichiers prêts à l'emploi sont dans `Assets/BlockBurgsters/Resources/Sons/`. Le jeu les charge par leur
nom (`SoundBank.Rec("nom")`). S'il en manque un, il utilise un son de secours fabriqué par programme.

| Fichier du jeu | Utilisation | Enregistrement d'origine | Auteur |
|---|---|---|---|
| `moteur_sport_ralenti` | Fulmina, moteur au ralenti | [car idle (Mini Cooper 1.6 L)](https://freesound.org/s/269771/) | seth-m |
| `moteur_sport_regime` | Fulmina, moteur en charge | [Sedan engine loop](https://freesound.org/s/748027/) | Dmitry_mansurev64 |
| `moteur_vieux_ralenti` | Pétoche, ralenti | [Motor Loop (diesel van)](https://freesound.org/s/325808/) | soundjoao |
| `moteur_vieux_regime` | Pétoche, en charge | [Motor Loop 2 (diesel van)](https://freesound.org/s/325810/) | soundjoao |
| `pneus_crissement` | Dérapages, burns, frein à main | [Chrysler LHS tire squeal 04](https://freesound.org/s/71739/) | audible-edge |
| `pneus_roulement` | Bruit de la route qui défile | [In Car Driving with Open Window](https://freesound.org/s/50911/) | RutgerMuller |
| `klaxon` | Klaxon (plus aigu sur la Fulmina, plus grave sur la Pétoche) | [CarHorn_Takes](https://freesound.org/s/719428/) | BaggoNotes |
| `portiere_ouvre`, `portiere_ferme` | Portières | [car_door_open](https://freesound.org/s/369050/), [car_door_close](https://freesound.org/s/369051/) | AndrewAlexander |
| `pas_0` à `pas_7` | Pas du personnage | [Walking on pavement](https://freesound.org/s/244310/) | JohnsonBrandEditing |
| `ville_fond` | Fond sonore de la ville | [CityNoise_Soft_48k](https://freesound.org/s/444660/) | MirkaElina |
| `ville_circulation` | Circulation au loin | [Background traffic noise](https://freesound.org/s/700948/) | Froey_ |
| `arme_pistolet` | Pistolet « Pétoire 9 » | [Freesound 427592](https://freesound.org/s/427592/) | michorvath |
| `arme_mitraillette` | Mitraillette « Arrosoir » (tir d'AR15) | [Freesound 427598](https://freesound.org/s/427598/) | michorvath |
| `arme_pompe` | Fusil à pompe « Gros Bruit » | [Freesound 427595](https://freesound.org/s/427595/) | michorvath |
| `arme_vide`, `arme_recharge` | Clic de chargeur vide, rechargement | [Freesound 396331](https://freesound.org/s/396331/) | nioczkus |
| `coup_air` | Coup dans le vide | [Freesound 201216](https://freesound.org/s/201216/) | pasdepoisson |
| `coup_poing` | Coup qui porte (corps, obstacle) | [Freesound 94778](https://freesound.org/s/94778/) | taylorsyoung |
| `coup_visage` | Coup au visage | [Freesound 460509](https://freesound.org/s/460509/) | florianreichelt |
| `caisse` | Tiroir-caisse de l'armurerie | [Freesound 209578](https://freesound.org/s/209578/) | Zott820 |
| `argent` | Ramasser une liasse de billets | [Freesound 146723](https://freesound.org/s/146723/) | Leszek_Szary |
| `helico` | Pales de l'hélicoptère | [Freesound 187678](https://freesound.org/s/187678/) | qubodup |
| `avion` | Moteur de l'avion à hélice | [Freesound 440163](https://freesound.org/s/440163/) | Mozfoo |
| `moto_ralenti`, `moto_regime` | Moteur de la moto | [Freesound 119455](https://freesound.org/s/119455/) | lmbubec |
| `velo_roulement` | Roue libre du vélo | [Freesound 274481](https://freesound.org/s/274481/) | yurkobb |
| `velo_sonnette` | Sonnette du vélo | [Freesound 330956](https://freesound.org/s/330956/) | nikiforov5000 |
| `sirene_police` | Sirène de police | [Freesound 268221](https://freesound.org/s/268221/) | szpury |
| `explosion` | Explosion | [Freesound 235968](https://freesound.org/s/235968/) | tommccann |
| `explosion_2` | Explosion (2) | [Freesound 136765](https://freesound.org/s/136765/) | mitchelk |
| `roquette` | Départ de roquette | [Freesound 182794](https://freesound.org/s/182794/) | qubodup |
| `couteau` | Coup de couteau | [Freesound 471097](https://freesound.org/s/471097/) | spycrah |
| `coeur` | Battements de cœur (santé basse) | [Freesound 273150](https://freesound.org/s/273150/) | michorvath |
| `feu` | Feu qui brûle | [Freesound 249418](https://freesound.org/s/249418/) | midimagician |
| `radio_police` | Radio de police | [Freesound 527781](https://freesound.org/s/527781/) | D.jones |
| `arme_fusil` | Fusil d'assaut | [Freesound 160590](https://freesound.org/s/160590/) | Keatonmcq |
| `arme_sniper` | Fusil de précision | [Freesound 163460](https://freesound.org/s/163460/) | LeMudCrab |
| `chute_corps` | Chute d'un corps | [Freesound 417994](https://freesound.org/s/417994/) | DylanTheFish |

## Comment le moteur est rendu réaliste

Chaque voiture a deux boucles enregistrées : une au ralenti et une en charge. Le jeu calcule un régime
(tours/minute) à partir de la vitesse, avec une boîte de vitesses simulée : 6 rapports pour la Fulmina, 4 pour
la Pétoche. À chaque passage de rapport, le régime retombe. Les deux boucles sont accélérées ou ralenties
selon ce régime et se mélangent en fondu. On règle tout ça dans le composant **CarAudio** de chaque voiture
(`idleRpm`, `maxRpm`, `gears`...).
| `pluie` | Pluie et orage (boucle) | [Raining In the City Ambience](https://freesound.org/s/607228/) | RyanKingArt |
| `tonnerre`, `tonnerre_2` | Coups de tonnerre pendant l'orage | [Loud Thunder sounds.](https://freesound.org/s/620529/) | Rvgerxini |

## Préparation

Les boucles ont été découpées et fondues (pour ne pas entendre de « clic » quand elles recommencent), puis leur
volume a été égalisé, avec un petit script Python et ffmpeg. Pour remplacer un son, il suffit de déposer un
fichier `.ogg` ou `.wav` du même nom dans `Resources/Sons`.
