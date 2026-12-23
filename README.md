# WalkFeedback XR

Prototype Unity de **feedback visuel et sonore pour la marche en réalité virtuelle**.
L'utilisateur marche dans un couloir ou dans une maison meublée ; le système mesure sa vitesse à partir de la position de la tête,
la compare à une plage cible et l'incite à accélérer ou ralentir (couleurs, flux de particules, bips).
Chaque séance est enregistrée en CSV et analysée avec un script Python.

> ⚠️ **Testé uniquement dans le simulateur XR de Unity (clavier et souris), pas sur un vrai casque.**

![Vue du joueur au départ](Docs/vue_depart.png)

🎬 **Vidéo de la maison, niveau 3 (43 s)** : [Docs/demo_maison.mp4](Docs/demo_maison.mp4)
On y voit le parcours guidé dans toutes les pièces, les portes, les objets au sol, le chat et le robot aspirateur,
la table basse touchée volontairement, un passage trop rapide et le bilan avec le niveau conseillé.

🎬 **Vidéo du couloir (35 s)** : [Docs/demo_walkfeedback.mp4](Docs/demo_walkfeedback.mp4)
On y voit l'allure correcte (vert), trop rapide puis trop lente (rouge, bips, flux de particules),
le contournement de deux piliers, le passage sous la poutre, un pilier touché volontairement et le bilan à l'arrivée.
*Les deux vidéos ont été enregistrées dans le simulateur, avec un pilote automatique qui simule le clavier (Unity Recorder).*

## Deux scènes

| Scène | Contenu |
|---|---|
| `Corridor.unity` | Un couloir droit de 30 m avec quatre obstacles, pour tester l'allure. |
| `House.unity` | Une maison de 10 × 10 m (entrée, salon, cuisine, chambre, salle de bain) avec portes automatiques et meubles. Une ligne au sol guide une boucle d'environ 33 m dans toutes les pièces. |

![Le hall de la maison et la ligne de guidage](Docs/vue_maison.png)

*Capture prise pendant une visite faite par un pilote automatique, dans le simulateur.*

### Trois niveaux dans la maison

| Niveau | Contenu |
|---|---|
| 1. Calme | La maison seule. |
| 2. Encombrée | Des objets près du trajet : cartons, tabouret, sac, valise, panier à linge. |
| 3. Animée | En plus, un chat traverse le hall et un robot aspirateur tourne dans la cuisine. |

À l'arrivée, le bilan conseille un niveau : on monte avec au plus 1 contact et au moins 60 % du temps dans la plage cible ; on descend à partir de 4 contacts ou en dessous de 30 %. La touche **F** lance le niveau conseillé (ou, avant l'arrivée, le niveau suivant).

Test avec le pilote automatique : les trois niveaux ont été terminés à la suite sans contact, avec passage au niveau conseillé 1 → 2 → 3. La descente de niveau n'a pas été testée en jeu.

## Ce que fait le prototype

| Fonction | Script | Détail |
|---|---|---|
| Mesure de la vitesse et de la distance | `WalkSpeedTracker.cs` | Déplacement de la tête au sol (x, z), mesuré toutes les 0,1 s puis lissé. Les sauts anormaux (reset) sont ignorés. |
| Analyse des pas | `StepDetector.cs` | Compte les pas à partir de l'oscillation verticale de la tête. Donne la cadence, la longueur de pas et l'irrégularité du rythme. |
| Plage cible et feedback couleur | `SpeedFeedback.cs` | Vert = dans la plage (0,9–1,3 m/s par défaut), orange = écart ≤ 0,2 m/s, rouge = au-delà. Une bande lumineuse au sol prend la couleur. |
| Son | `SpeedFeedback.cs` | Bip généré par le code dans la zone rouge : grave = « accélère », aigu = « ralentis ». |
| Flux de particules | `ParticleFlowController.cs` | Les particules partent vers l'avant si l'on est trop lent, arrivent vers l'utilisateur s'il est trop rapide, flottent s'il est dans la plage (idée inspirée du flux optique). |
| Obstacles | `ObstacleZone.cs` | Trois piliers à contourner et une poutre basse sous laquelle se baisser. Le corps est modélisé comme un cylindre du sol au sommet de la tête. Résultat : « franchi » ou « touché ». |
| Parcours guidé (maison) | `RouteGuide.cs` | Points à atteindre dans l'ordre. Une ligne au sol, colorée selon l'allure, montre le chemin. |
| Pièces (maison) | `RoomZone.cs`, `RoomTracker.cs` | Détecte la pièce où se trouve l'utilisateur ; la lampe de la pièce s'allume à son entrée. |
| Portes (maison) | `AutoDoor.cs` | S'ouvrent à l'approche et se referment ensuite. |
| Contacts (maison) | `FurnitureContact.cs` | Détecte et compte les contacts du corps avec les meubles et les murs ; le meuble touché devient rouge. |
| Niveaux (maison) | `ScenarioManager.cs` | Active les objets selon le niveau et calcule le niveau conseillé à l'arrivée. |
| Obstacles mobiles (maison) | `MovingObstacle.cs` | Déplace le chat et le robot de point en point, en boucle. |
| Séance | `WalkSession.cs` | Couloir : de la ligne verte à la ligne blanche. Maison : du premier au dernier point du parcours. Bilan : durée, vitesse moyenne, % du temps dans la plage, obstacles ou contacts. |
| Affichage tête haute | `WalkHUD.cs` | Panneau qui suit le regard : vitesse en couleur, consigne, distance, messages d'obstacle, bilan final. |
| Journal CSV | `WalkLogger.cs` | Un fichier par séance dans `SessionLogs/` : 10 lignes par seconde, plus une ligne par événement. |
| Outil de test | `SimulatorSpeedControl.cs` | Au clavier, on marche toujours à la même vitesse ; les touches 1 à 5 choisissent l'allure (0,5 à 1,8 m/s) pour tester chaque zone. Règle aussi la rotation aux flèches à 90°/s. |
| Analyse | `Analysis/plot_speed.py` | Courbe vitesse/temps avec la plage cible, les obstacles et le bilan. |
| Outil de test | `SimulatedGait.cs` | Au clavier, la tête n'oscille pas. Ce script simule l'oscillation et compte les vrais pas simulés, pour vérifier le détecteur. |
| Analyse des pas | `Analysis/plot_gait.py` | Cadence et longueur de chaque pas, moyennes et irrégularité. |
| Analyse (maison) | `Analysis/plot_house.py` | Trajet vu du dessus coloré selon l'allure, contacts, temps et vitesse par pièce. |

Exemple de courbe obtenue (séance de test dans le simulateur) :

![Exemple de courbe](Docs/exemple_courbe.png)

Exemple de plan obtenu dans la maison (niveau 3, pilote automatique, table basse touchée volontairement) :

![Exemple de plan](Docs/exemple_plan_maison.png)

Exemple d'analyse des pas (couloir, pilote automatique à 1,8 puis 1,1 puis 0,5 m/s, **oscillation de la tête simulée**) :

![Exemple d'analyse des pas](Docs/exemple_pas.png)

Vérification du détecteur sur cette oscillation simulée : 40 pas détectés pour 40 simulés dans le couloir, 47 pour 47 dans la maison.

## Lancer le projet

1. Ouvrir le dossier avec **Unity 6.7 (6000.7.0f1)**.
2. Ouvrir la scène `Assets/Scenes/House.unity` ou `Assets/Scenes/Corridor.unity`.
3. Utiliser l'onglet **Game** (pas « Simulator »), puis appuyer sur **Play** et cliquer dans l'image. Une résolution de 1280 × 720 suffit ; en 2560 × 1440, le jeu ralentit beaucoup sur un PC sans carte graphique dédiée.

### Commandes du simulateur

Le simulateur lit la **position** des touches (disposition QWERTY). Sur un clavier **AZERTY** :

| Action | AZERTY | QWERTY |
|---|---|---|
| Avancer / reculer | Z / S | W / S |
| Gauche / droite | Q / D | A / D |
| Monter / se baisser | E / A | E / Q |
| Tourner la tête | flèches ou clic droit + souris | idem |
| Choisir l'allure | 1 à 5 (rangée du haut) | idem |
| Changer de niveau (maison) | F | F |
| Remettre au départ | R | R |

### Tracer une séance

```
pip install matplotlib
python Analysis/plot_speed.py    # courbe de vitesse
python Analysis/plot_house.py    # plan du trajet (séances dans la maison)
python Analysis/plot_gait.py     # cadence et longueur des pas
```

Chaque script prend la séance la plus récente de `SessionLogs/` et enregistre une image PNG à côté.

## Format du CSV

`time_s, x, y, z, speed_mps, raw_speed_mps, distance_m, zone, target_min, target_max, margin, session, event, room, steps, cadence_spm, step_length_m, level`

- `zone` : `Stopped`, `Ok`, `Warning` ou `Bad`.
- `session` : `Waiting`, `Walking` ou `Finished`.
- `event` : vide pour une mesure, sinon `start`, `finish`, `zone:...`, `obstacle:<nom>:franchi|touche`, `contact:<nom>`, `room:<pièce>`, `checkpoint:<point>` ou `step` (un pas).
- `room` : la pièce de la maison (vide dans le couloir).
- `level` : le niveau de la maison, 1 à 3 (vide dans le couloir).

Un exemple est fourni : `Docs/exemple_seance.csv` (ancienne séance du couloir, sans les colonnes ajoutées ensuite, de `room` à `level`).

## Limites

- **Pas de test sur casque** : seul le simulateur XR a été utilisé. Sur un vrai casque, la tête oscille à chaque pas ; le lissage devra sans doute être réglé.
- Au clavier, la vitesse est constante par palier (touches 1 à 5). Ce n'est pas une vraie démarche humaine.
- Le détecteur de pas n'a été vérifié que sur une oscillation simulée et régulière. Ses seuils devront être réglés sur de vraies marches. La longueur d'un pas isolé est approximative (la distance est mesurée toutes les 0,1 s) ; la moyenne est plus fiable.
- La vitesse est mesurée à la tête, pas aux pieds. Les obstacles à enjamber ne sont donc pas détectables : seuls des obstacles à contourner ou sous lesquels se baisser sont proposés.
- Le flux de particules n'a pas été évalué avec des participants : on ne sait pas s'il modifie vraiment la vitesse de marche.
- Dans la maison, les contacts sont détectés mais n'arrêtent pas l'utilisateur : on peut traverser un mur ou un meuble. Les portes ne comptent pas comme des contacts.
- Les seuils du niveau conseillé sont des choix de départ, pas des valeurs validées. Le chat et le robot suivent un trajet fixe et ne réagissent pas à l'utilisateur.
- Le plan des pièces est écrit en dur dans `plot_house.py` : il faut le modifier si l'on change la maison.

## Suites possibles

- Tester sur Meta Quest 3 ou Pico 4 avec de vrais participants, et comparer les conditions (sans feedback, couleur, particules, son).
- Ajouter une double tâche (marcher en cherchant un objet ou en répondant à une consigne).
- Ajouter des profils et un suivi des progrès entre les séances.
- Ajouter un retour haptique dans les manettes.
- Passer en réalité augmentée (passthrough) pour se rapprocher du projet ARROW.

## Organisation

```
Assets/WalkFeedback/Scripts/   scripts C# du prototype
Assets/WalkFeedback/Materials/ matériaux (couloir, maison, bande, particules)
Assets/Scenes/                 les scènes Corridor et House
Analysis/                      analyse Python (plot_speed.py, plot_house.py, plot_gait.py)
Docs/                          guide des scripts, vidéos, captures et exemple de séance
```

Outils : Unity 6.7, URP, XR Interaction Toolkit 3.7 (XR Origin + XR Interaction Simulator), Input System, TextMesh Pro, Python 3 + matplotlib.
