# WalkFeedback XR

Prototype Unity de **feedback visuel et sonore pour la marche en réalité virtuelle**.
L'utilisateur marche dans un couloir ; le système mesure sa vitesse à partir de la position de la tête,
la compare à une plage cible et l'incite à accélérer ou ralentir (couleurs, flux de particules, bips).
Chaque séance est enregistrée en CSV et analysée avec un script Python.

> ⚠️ **Testé uniquement dans le simulateur XR de Unity (clavier et souris), pas sur un vrai casque.**

![Vue du joueur au départ](Docs/vue_depart.png)

🎬 **Vidéo de démonstration (35 s)** : [Docs/demo_walkfeedback.mp4](Docs/demo_walkfeedback.mp4)
On y voit l'allure correcte (vert), trop rapide puis trop lente (rouge, bips, flux de particules),
le contournement de deux piliers, le passage sous la poutre, un pilier touché volontairement et le bilan à l'arrivée.
*La vidéo a été enregistrée dans le simulateur, avec un pilote automatique qui simule le clavier (Unity Recorder).*

## Ce que fait le prototype

| Fonction | Script | Détail |
|---|---|---|
| Mesure de la vitesse et de la distance | `WalkSpeedTracker.cs` | Déplacement de la tête au sol (x, z), mesuré toutes les 0,1 s puis lissé. Les sauts anormaux (reset) sont ignorés. |
| Plage cible et feedback couleur | `SpeedFeedback.cs` | Vert = dans la plage (0,9–1,3 m/s par défaut), orange = écart ≤ 0,2 m/s, rouge = au-delà. Une bande lumineuse au sol prend la couleur. |
| Son | `SpeedFeedback.cs` | Bip généré par le code dans la zone rouge : grave = « accélère », aigu = « ralentis ». |
| Flux de particules | `ParticleFlowController.cs` | Les particules partent vers l'avant si l'on est trop lent, arrivent vers l'utilisateur s'il est trop rapide, flottent s'il est dans la plage (idée inspirée du flux optique). |
| Obstacles | `ObstacleZone.cs` | Trois piliers à contourner et une poutre basse sous laquelle se baisser. Le corps est modélisé comme un cylindre du sol au sommet de la tête. Résultat : « franchi » ou « touché ». |
| Séance | `WalkSession.cs` | Départ à la ligne verte, arrivée à la ligne blanche. Bilan : durée, vitesse moyenne, % du temps dans la plage, obstacles. |
| Affichage tête haute | `WalkHUD.cs` | Panneau qui suit le regard : vitesse en couleur, consigne, distance, messages d'obstacle, bilan final. |
| Journal CSV | `WalkLogger.cs` | Un fichier par séance dans `SessionLogs/` : 10 lignes par seconde, plus une ligne par événement. |
| Outil de test | `SimulatorSpeedControl.cs` | Au clavier, on marche toujours à la même vitesse ; les touches 1 à 5 choisissent l'allure (0,5 à 1,8 m/s) pour tester chaque zone. |
| Analyse | `Analysis/plot_speed.py` | Courbe vitesse/temps avec la plage cible, les obstacles et le bilan. |

Exemple de courbe obtenue (séance de test dans le simulateur) :

![Exemple de courbe](Docs/exemple_courbe.png)

## Lancer le projet

1. Ouvrir le dossier avec **Unity 6.7 (6000.7.0f1)**.
2. Ouvrir la scène `Assets/Scenes/Corridor.unity`.
3. Utiliser l'onglet **Game** (pas « Simulator »), puis appuyer sur **Play** et cliquer dans l'image.

### Commandes du simulateur

Le simulateur lit la **position** des touches (disposition QWERTY). Sur un clavier **AZERTY** :

| Action | AZERTY | QWERTY |
|---|---|---|
| Avancer / reculer | Z / S | W / S |
| Gauche / droite | Q / D | A / D |
| Monter / se baisser | E / A | E / Q |
| Tourner la tête | flèches ou clic droit + souris | idem |
| Choisir l'allure | 1 à 5 (rangée du haut) | idem |
| Remettre au départ | R | R |

### Tracer une séance

```
pip install matplotlib
python Analysis/plot_speed.py
```

Le script prend le CSV le plus récent de `SessionLogs/` et enregistre une image PNG à côté.

## Format du CSV

`time_s, x, y, z, speed_mps, raw_speed_mps, distance_m, zone, target_min, target_max, margin, session, event`

- `zone` : `Stopped`, `Ok`, `Warning` ou `Bad`.
- `session` : `Waiting`, `Walking` ou `Finished`.
- `event` : vide pour une mesure, sinon `start`, `finish`, `zone:...` ou `obstacle:<nom>:franchi|touche`.

Un exemple est fourni : `Docs/exemple_seance.csv`.

## Limites

- **Pas de test sur casque** : seul le simulateur XR a été utilisé. Sur un vrai casque, la tête oscille à chaque pas ; le lissage devra sans doute être réglé.
- Au clavier, la vitesse est constante par palier (touches 1 à 5). Ce n'est pas une vraie démarche humaine.
- La vitesse est mesurée à la tête, pas aux pieds. Les obstacles à enjamber ne sont donc pas détectables : seuls des obstacles à contourner ou sous lesquels se baisser sont proposés.
- Le flux de particules n'a pas été évalué avec des participants : on ne sait pas s'il modifie vraiment la vitesse de marche.
- Le couloir est droit et court (30 m).

## Suites possibles

- Tester sur Meta Quest 3 ou Pico 4 avec de vrais participants, et comparer les conditions (sans feedback, couleur, particules, son).
- Mesurer la cadence (pas par minute) à partir de l'oscillation verticale de la tête.
- Ajouter un retour haptique dans les manettes.
- Passer en réalité augmentée (passthrough) pour se rapprocher du projet ARROW.

## Organisation

```
Assets/WalkFeedback/Scripts/   scripts C# du prototype
Assets/WalkFeedback/Materials/ matériaux (couloir, obstacles, bande, particules)
Assets/Scenes/Corridor.unity   la scène du prototype
Analysis/plot_speed.py         analyse Python
Docs/                          captures et exemple de séance
```

Outils : Unity 6.7, URP, XR Interaction Toolkit 3.7 (XR Origin + XR Interaction Simulator), Input System, TextMesh Pro, Python 3 + matplotlib.
