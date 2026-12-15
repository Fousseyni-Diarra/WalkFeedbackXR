# Guide des scripts — pour comprendre et présenter le projet

Ce guide explique chaque script avec des mots simples. Lis-le avec le code ouvert à côté
(`Assets/WalkFeedback/Scripts/`). À la fin, il y a les questions qu'on risque de te poser en entretien.

---

## 0. Les bases de Unity à connaître

- **GameObject** : un objet de la scène (un mur, la caméra, un objet vide qui porte des scripts).
- **Component** : une brique ajoutée à un GameObject (Transform, Renderer, ParticleSystem, ou un de nos scripts).
- **MonoBehaviour** : la classe de base de nos scripts. Elle permet à Unity d'appeler nos fonctions :
  - `Start()` : une fois, au lancement du jeu (on y prépare les références) ;
  - `Update()` : à chaque image, 60 à 100 fois par seconde (on y fait le travail) ;
  - `OnEnable()` / `OnDisable()` : quand le script s'active ou se désactive (on s'abonne ou se désabonne aux événements) ;
  - `OnDestroy()` : quand l'objet disparaît, par exemple à la fin du mode Play (on ferme les fichiers).
- **`[SerializeField]`** : rend une variable privée **visible et modifiable dans l'Inspector**. C'est comme ça qu'on règle la plage cible sans toucher au code.
- **`[Tooltip("...")]`** : le texte d'aide qui s'affiche quand on survole le réglage dans l'Inspector.
- **`Time.deltaTime`** : le temps écoulé depuis l'image précédente, en secondes.
- **Propriété `{ get; private set; }`** : une valeur que les autres scripts peuvent **lire** mais pas **modifier**.
- **`event`** : un moyen de prévenir d'autres scripts qu'il s'est passé quelque chose, sans les connaître. Ils s'« abonnent » avec `+=`.
- **`FindAnyObjectByType<T>()`** : cherche dans la scène un objet qui a le script T. On l'utilise si la référence n'a pas été remplie dans l'Inspector.

---

## 1. `WalkSpeedTracker.cs` : mesurer la vitesse

**Idée** : vitesse = distance parcourue ÷ temps écoulé.

1. On prend la position de la **tête** (la caméra) et on met `y = 0` : seul le déplacement **au sol** compte. Se baisser n'est pas marcher.
2. On ne mesure **pas à chaque image**, mais toutes les **0,1 s** (`sampleInterval`).
   - *Pourquoi ?* On l'a constaté au test : la position du casque n'est pas mise à jour à chaque image. Image par image, la vitesse sautait de 0 à 20 m/s. Mesurée sur 0,1 s, elle est stable.
3. Si la tête a sauté de plus d'**1 m** en 0,1 s (`maxJump`), c'est un reset ou une téléportation : on ignore ce saut.
4. On ajoute le pas à la **distance totale**.
5. **Lissage** : `Speed = Lerp(Speed, RawSpeed, elapsed / smoothingTime)`. On rapproche un peu la vitesse affichée de la vitesse mesurée à chaque fois, ce qui évite les à-coups.

Ce que le script fournit aux autres : `Speed`, `RawSpeed`, `Distance`, `HeadPosition`.

## 2. `SpeedFeedback.cs` : la plage cible, les couleurs, le son

1. **Écart à la plage** : 0 si `minSpeed ≤ vitesse ≤ maxSpeed`, sinon la distance à la borne la plus proche.
2. **Zone** :
   - `Stopped` : vitesse < 0,15 m/s (on n'alerte pas quelqu'un qui est arrêté) ;
   - `Ok` (vert) : dans la plage ;
   - `Warning` (orange) : hors plage de moins de `margin` (0,2 m/s) ;
   - `Bad` (rouge) : plus loin.
3. `Direction` vaut -1 si on est trop lent et +1 si on est trop rapide. Le HUD s'en sert pour dire « Accélère » ou « Ralentis ».
4. Quand la zone change, on déclenche l'événement **`ZoneChanged`** (le journal CSV l'écoute).
5. **Couleur** : `Color.Lerp` fait glisser doucement la couleur, puis on l'applique à la bande au sol (`_BaseColor` et `_EmissionColor`, pour qu'elle brille).
6. **Son** : dans le rouge, un bip par seconde. Les sons sont **fabriqués par le code** (`MakeBeep`) : une onde sinusoïdale, 440 Hz (grave, « accélère ») ou 880 Hz (aigu, « ralentis »), qui s'éteint progressivement. Aucun fichier audio n'est nécessaire.

## 3. `ParticleFlowController.cs` : le flux de particules

1. Le nuage de particules **suit l'utilisateur** le long du couloir, 2 m devant lui.
2. Flux voulu = `(vitesse cible − vitesse réelle) × gain`, limité à ±3 m/s, et seulement en orange ou en rouge.
   - Trop lent : flux **positif**, les particules partent vers l'avant (« suis-les »).
   - Trop rapide : flux **négatif**, elles arrivent vers toi, ce qui donne une impression de vitesse et incite à ralentir.
3. On applique ce flux à `velocityOverLifetime.z`, et la couleur de la zone à `startColor`.
4. Le système de particules est réglé en **World space** : une fois émises, les particules restent dans le monde et ne suivent pas la tête. C'est ce qui donne la sensation de défilement.

*À dire honnêtement* : c'est **inspiré** du principe de flux optique, mais l'effet sur la marche **n'a pas été mesuré** avec des participants.

## 4. `ObstacleZone.cs` : les obstacles

1. Le corps est modélisé comme un **cylindre** : rayon 0,25 m, du sol jusqu'au sommet de la tête (position des yeux + 0,1 m).
2. Pour chaque morceau d'obstacle, on prend sa boîte englobante (`Renderer.bounds`), puis :
   - **distance horizontale** entre la tête et la boîte : touché si elle est < 0,25 m ;
   - **chevauchement vertical** : le cylindre (0 → haut de la tête) croise-t-il la boîte en hauteur ?
   - Les deux sont vrais : **touché**, et l'obstacle devient rouge.
3. Quand la tête a dépassé l'arrière de l'obstacle, on envoie le résultat **une seule fois** avec l'événement **statique** `Passed`. Le HUD, la séance et le journal l'écoutent.
4. Pourquoi les **bounds** et pas la physique (colliders) ? Le joueur VR a son propre corps physique (CharacterController) : des colliders l'auraient bloqué ou poussé. Ici, on **détecte** le contact sans **empêcher** le mouvement, comme dans un vrai casque où l'on peut traverser un objet virtuel.

La poutre basse marche avec la même formule : si la tête reste haute, le cylindre la touche ; si on se baisse sous ~1,05 m, on passe.

## 5. `WalkSession.cs` : la séance

C'est une **machine à états** : `Waiting` (en attente), puis `Walking` (en marche), puis `Finished` (terminée).
- On passe en `Walking` quand la tête franchit la **ligne verte** (z = 2), et en `Finished` à la **ligne blanche** (z = 28).
- Pendant `Walking`, on cumule la durée, la distance et le **temps passé en vert**.
- Bilan : vitesse moyenne = distance ÷ durée, et % dans la plage = temps en vert ÷ durée.

## 6. `WalkHUD.cs` : l'affichage

- C'est un **Canvas en World Space**, enfant de la caméra, placé 1,2 m devant les yeux et légèrement plus bas.
  - *Pourquoi pas un Canvas en Screen Space ?* Dans un vrai casque, un affichage « collé à l'écran » ne fonctionne pas : il faut un panneau placé dans l'espace 3D.
- On écrit le texte à chaque image, avec des balises de **texte enrichi** (`<b>`, `<color>`, `<size>`) de TextMesh Pro.
- Les messages d'obstacle restent affichés 2 secondes.

## 7. `WalkLogger.cs` : le journal CSV

1. Au `Start`, on crée `SessionLogs/walk_AAAAMMJJ_HHMMSS.csv` et on écrit l'en-tête.
2. 10 fois par seconde, une ligne de mesure, avec une colonne `event` vide.
3. À chaque événement (départ, arrivée, changement de zone, obstacle), une ligne immédiate avec `Flush()`, pour ne rien perdre en cas d'arrêt brutal.
4. `CultureInfo.InvariantCulture` : les nombres sont écrits avec un **point** (`1.25`) et non une virgule, sinon le CSV serait cassé (la virgule sépare déjà les colonnes).
5. `OnDestroy` ferme proprement le fichier.

## 8. `SimulatorSpeedControl.cs` : l'outil de test

Au clavier, on avance soit à vitesse fixe, soit pas du tout. Pour tester les zones, les touches **1 à 5** règlent la vitesse du simulateur :
`bodyTranslateMultiplier = vitesse voulue ÷ translateZSpeed` (0,2 m/s de base). C'est un **outil de test**, pas une fonction pour l'utilisateur final.

## 9. `Analysis/plot_speed.py` : l'analyse

1. Lit le CSV avec `csv.DictReader` et sépare les **mesures** des **événements**.
2. Calcule le bilan **entre le départ et l'arrivée**.
3. Trace : les zones verte et orange (`axhspan`), la vitesse brute (gris) et lissée (noir), les obstacles en lignes verticales (vert ou rouge), et la distance dans un second graphique.
4. Enregistre un PNG à côté du CSV.

---

## Refaire la scène à la main (résumé)

1. **Couloir** : des cubes (GameObject > 3D Object > Cube) mis à l'échelle. Sol 10 × 0,1 × 40, murs 0,1 × 2,5 × 30.
2. **Joueur** : glisser `XR Origin (XR Rig)` et `XR Interaction Simulator` (dans `Assets/Samples/XR Interaction Toolkit/3.7.0/`).
3. **Système** : un GameObject vide `WalkFeedback`, avec `WalkSpeedTracker`, `SpeedFeedback` (ajoute un AudioSource), `WalkSession`, `WalkLogger` et `SimulatorSpeedControl`. Remplir les références dans l'Inspector.
4. **Bande au sol** : un cube fin `GuideStrip`, glissé dans la liste `Colored Renderers` de `SpeedFeedback`.
5. **Obstacles** : un GameObject vide par obstacle avec `ObstacleZone`, et un cube enfant comme forme.
6. **Particules** : GameObject > Effects > Particle System. Mettre Simulation Space = World, activer Velocity over Lifetime et Noise, Shape = Box, puis ajouter `ParticleFlowController`.
7. **HUD** : un Canvas (Render Mode = World Space) en enfant de la Main Camera, échelle 0,0009, avec deux textes TextMeshPro, puis ajouter `WalkHUD`.

---

## Questions probables en entretien

- **Pourquoi mesurer la vitesse à la tête ?** Parce que c'est le seul point suivi partout (casques autonomes, HoloLens). Limite : la tête oscille à chaque pas, d'où le lissage.
- **Pourquoi lisser ?** Sans lissage, la valeur saute, et le feedback clignoterait et gênerait l'utilisateur. Le compromis : plus on lisse, plus le feedback réagit tard.
- **Pourquoi une zone orange ?** Pour un feedback **gradué** : prévenir avant d'alerter, et ne pas stresser l'utilisateur pour un petit écart.
- **Comment as-tu testé ?** Dans le simulateur XR, en choisissant l'allure avec les touches 1 à 5, en contournant les obstacles et en vérifiant le CSV et la courbe. Il n'y a pas eu de test sur casque.
- **Que ferais-tu ensuite ?** Un test sur Quest 3 avec des participants, en comparant les conditions (sans feedback, couleur, particules, son), et la cadence de pas à partir de l'oscillation de la tête.
- **Un problème rencontré ?** Trois : le joueur tombait du sol (la tête traverse les murs, comme en vraie VR, donc on a agrandi le sol) ; le clavier AZERTY (l'Input System lit la position des touches) ; et la vitesse bruitée image par image (corrigée par une mesure toutes les 0,1 s).
