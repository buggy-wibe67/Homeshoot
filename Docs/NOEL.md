# Essais de Noël sur Meta Quest 3

Ce document sert le jour où le casque arrive. **Rien n'a encore été testé sur Quest 3** : chaque ligne marquée « casque » ci‑dessous est une hypothèse à vérifier. Le projet compile dans Unity 6000.3.29f1 sous Debian 13, où les tests EditMode (52/52) et PlayMode de simulation (9/9) passent : voir [BUILD_UNITY.md](BUILD_UNITY.md).

## 1. Avant Noël (sans casque, sur Debian 13)

1. Préparer le projet : [ETAPE1.md](ETAPE1.md), sections 0 à 4 (Unity 6.3 LTS, Android, OpenXR « Meta XR », paquets Meta, menus HomeShoot 1 et 2).
   - Paquets Meta : le code a été écrit à partir de la documentation des versions 209 et 210. La version **210.0** du MR Utility Kit est la plus récente au 7 décembre 2026 ([page officielle](https://developers.meta.com/vr/downloads/package/meta-xr-mr-utility-kit-upm/)). Installez celle que propose le Package Manager et notez son numéro.
2. **Jouer en simulation** dans l'éditeur (Play) : voir [SIMULATION.md](SIMULATION.md) et [JEU.md](JEU.md). C'est le premier vrai test du moteur : rendu, physique, audio et entrées.
3. *Window > General > Test Runner > EditMode > Run All* : les 52 tests doivent passer dans Unity aussi.
4. Menu **HomeShoot > Diagnostic > Vérifier le projet pour le Quest** : aucune ligne `[ERREUR]`.
5. Menu **HomeShoot > Plateforme > Auto** (valeur par défaut) : simulation dans l'éditeur, Quest dans l'APK.
6. Menu **HomeShoot > 3. Construire l'APK de développement** → `Builds/HomeShoot-dev.apk`. Ou en ligne de commande, Unity fermé :
   ```bash
   ~/Unity/Hub/Editor/6000.3.*/Editor/Unity -batchmode -quit -projectPath ~/HomeShoot \
     -buildTarget Android -executeMethod HomeShoot.EditorTools.HomeShootBuild.BuildDevApkCli -logFile - | grep -E "HomeShoot|error"
   ```
   Le code de sortie vaut 0 en cas de succès, 2 si la vérification échoue, 1 si le build échoue.

Si l'un de ces points échoue, envoyez-moi les lignes rouges de la Console (ou la sortie de la commande) : je corrige sans attendre le casque.

## 2. Installer sur le casque (5 minutes)

1. Activez le mode développeur (application Meta Horizon > casque > *Developer Mode*), branchez le câble USB‑C, puis acceptez « Toujours autoriser cet ordinateur » dans le casque.
2. `adb devices` doit afficher le casque avec l'état `device`. Sous Debian, les règles udev et le groupe plugdev sont décrits dans [ETAPE1.md](ETAPE1.md).
3. `adb install -r Builds/HomeShoot-dev.apk`
4. Dans le casque : *Bibliothèque > Sources inconnues > Home Shoot*.
5. Journaux pendant l'essai, dans un autre terminal :
   ```bash
   adb logcat -s Unity | grep --line-buffered HomeShoot | tee homeshoot-noel.log
   ```
   Les lignes `[HomeShoot]` ne contiennent aucune donnée sensible : pas de coordonnées, d'images, d'identifiants de pièce ni d'informations de compte. On y trouve seulement des états, des nombres de murs et de meubles, des surfaces arrondies, la vague, le score et, toutes les 30 s, les performances (`[HomeShoot][Perf]`).

Pour remettre le jeu à zéro : `adb shell pm clear com.homeshoot.mrshooter` (efface les préférences, les records et les zones interdites). Pour retirer seulement l'autorisation : `adb shell pm revoke com.homeshoot.mrshooter com.oculus.permission.USE_SCENE`.

## 3. Parcours d'essai court (20 minutes)

| # | Faire | Attendu |
|---|---|---|
| N1 | Lancer | La pièce réelle s'affiche en couleur (passthrough). Le panneau « Home Shoot » est lisible à environ 1 m. |
| N2 | A, puis accepter l'autorisation | Chargement, puis « Pièce reconnue » avec les surfaces colorées sur les vrais murs et meubles. |
| N3 | Marcher autour des meubles | Les boîtes orange restent collées aux meubles réels. |
| N4 | A → zone de jeu : viser le sol, gâchette | Un cercle rouge apparaît là où vous visez. B l'annule, A valide. |
| N5 | Menu : Tutoriel | Les 4 étapes s'enchaînent. Le robot d'entraînement marche au sol, sans traverser de meuble. |
| N6 | Menu : Jouer (Normal) | Vagues annoncées. Les robots apparaissent sur des anneaux au sol, les portails sur des murs réels, les drones en l'air. |
| N7 | Se cacher derrière un meuble | Les projectiles s'écrasent sur le meuble. |
| N8 | Bouton Menu | Pause (le jeu se fige), puis Reprendre ou Recommencer. |
| N9 | Retirer le casque pendant une partie | Pause de sécurité. Au retour, A, puis le menu pause. |
| N10 | Sortir de la zone de jeu | Pause automatique, reprise au retour dans la zone. |
| N11 | Finir ou perdre une partie | Écran de fin, score et record. Le record est toujours là après avoir relancé l'application. |
| N12 | Refuser l'autorisation (après `pm revoke`) | Arène manuelle, et le jeu reste jouable. |

Pour chaque ligne, notez **OK**, **KO** ou ce que vous avez observé, et gardez `homeshoot-noel.log`.

## 4. Liste de vérification sur casque

**Autorisations**
- [ ] La fenêtre « données spatiales » apparaît seulement après l'écran d'explication.
- [ ] Un refus mène à l'arène manuelle, sans plantage.
- [ ] Sans configuration de l'espace, la configuration système s'ouvre et l'on revient dans le jeu.

**Échelle et alignement**
- [ ] Le sol virtuel est au niveau du vrai sol, à 2 cm près.
- [ ] Les murs et meubles sont à moins de 5 cm du réel, et ne glissent pas quand on marche.
- [ ] Les robots (environ 1 m) ont une taille crédible et marchent **sur** le sol.
- [ ] Les portails sont plaqués sur les murs, pas sur une porte ni une fenêtre.

**Occultation**
- [ ] Un robot derrière un meuble est masqué par le meuble (occulteurs statiques).
- [ ] La main ou une personne devant un robot le masque (profondeur dynamique, *Options > Occultation*). Sinon, notez s'il y a du scintillement ou des bords flous.
- [ ] Sans occultation par la profondeur, le jeu reste lisible.

**Collisions**
- [ ] Aucun robot ne traverse un meuble, un mur ou une zone interdite.
- [ ] Aucun drone ne traverse un mur ni ne vient au visage.
- [ ] Les projectiles s'arrêtent sur les meubles, et le tir du joueur aussi.
- [ ] Aucun ennemi n'apparaît dans un meuble.

**Commandes**
- [ ] La gâchette tire. Le laser part de l'avant de la manette, dans la bonne direction (angle de 30° à vérifier).
- [ ] A, B, X, Y, Menu et le joystick fonctionnent dans tous les menus.
- [ ] Mode gaucher : l'arme passe dans la main gauche.
- [ ] Les vibrations se déclenchent au tir, à la surchauffe et quand on est touché.
- [ ] Le HUD du poignet gauche (vie, score, vague) est lisible.

**Confort**
- [ ] Les projectiles sont visibles assez tôt pour être esquivés (Facile et Normal).
- [ ] Le voile rouge quand on est touché n'est pas désagréable.
- [ ] Le panneau des menus est à une distance confortable et ne suit pas la tête trop vite.
- [ ] Aucun mouvement de caméra imposé : le jeu ne bouge jamais la vue.
- [ ] La limite de sécurité du casque reste active et visible.
- [ ] Une partie complète (8 vagues, 10 à 15 minutes) se joue sans fatigue particulière.

**Performances** (`[HomeShoot][Perf]` dans le journal, ou le HUD activé par un clic du joystick gauche)
- [ ] 72 img/s stables au menu, au tutoriel et en vague 8.
- [ ] Moins de 5 « images lentes » par période de 30 s.
- [ ] Aucune saccade à l'apparition des ennemis ni pendant les explosions.
- [ ] Si tout va bien à 72 Hz, essayer 90 Hz dans les Options.

## 5. Tableau : fonctionnalité, ce qui est vérifié aujourd'hui, ce qui reste à vérifier sur casque

| Fonctionnalité | Vérifié aujourd'hui (automatique ou simulation) | Reste à vérifier sur Quest 3 |
|---|---|---|
| Choix Quest / Simulation | Compilé dans Unity ; simulation jouée par les tests PlayMode | Mode Auto bien résolu en Quest dans l'APK |
| Autorisation données spatiales | Scénarios simulés : refus, accord (tests) | Fenêtre système réelle, refus, nouvelle demande |
| Chargement de la pièce (MRUK) | Compilé contre les signatures relevées dans la doc | Chargement réel, conversion des murs, meubles et ouvertures, absence de pièce |
| Pièces fictives et une seule chaîne de données | 3 pièces cohérentes (tests) | — |
| Zone jouable, zones interdites, mode sur place | Grille, marges, validation, petite chambre, zones respectées (tests) | Visée du sol à la manette, alignement des cercles |
| Arène manuelle | Logique compilée | Placement devant le joueur, hauteur du sol |
| Apparitions | Jamais dans un meuble, atteignables, à distance (tests) | Lisibilité des anneaux et portails dans une vraie pièce |
| Robots (A*) | Chemins valides, postes de tir sûrs (tests) | Mouvement fluide, pas de traversée, échelle |
| Drones | Positions d'apparition valides (tests) | Trajets réels, distance au visage |
| Arme, surchauffe | Cadence et surchauffe (tests) | Direction du laser, vibrations, sensation |
| Projectiles, couverture | Collision avec le buste (tests) | Arrêt réel sur les colliders des meubles |
| Vagues, difficulté, score, record | Tests complets | Équilibrage, durée d'une partie |
| Menus, pause, reprise, redémarrage, tutoriel | Étapes du tutoriel et menus (tests) | Navigation au joystick, lisibilité |
| Pause de sécurité | Raisons et reprise (tests), touches T/H/F/L en simulation | Vrais événements : casque retiré, perte du suivi, menu système |
| Passthrough | — | Activation, fond transparent |
| Occultation (statique et profondeur) | Shaders écrits, non compilés par Unity | Compilation des shaders, rendu, coût en performances |
| Sons générés | Formes d'onde valides (tests) | Volume, spatialisation, absence de grésillement |
| Performances | — | 72 img/s, nombre de draw calls, saccades |
| Journaux [HomeShoot] | Relus : aucune donnée sensible | Présents dans logcat |
| Build APK | APK de développement construit sous Debian 13, contenu et manifeste vérifiés ([BUILD_UNITY.md](BUILD_UNITY.md)) | Installation, lancement, autorisation de scène réelle |

## 6. Points incertains, à regarder en premier en cas de problème

1. Les événements `OVRManager.TrackingLost`, `HMDUnmounted` et suivants sont utilisés comme statiques : à confirmer à la compilation.
2. Les macros d'occultation de Meta dans `HomeShootToonOccluded.shader` sont reconstruites d'après la documentation. Si le shader est en erreur, le jeu bascule sur le shader sans occultation, et le menu *Recréer les matériaux* le signale.
3. Le décalage de visée de 30° de la manette (`QuestPlayerRig`) est un réglage initial : il est à ajuster si le laser ne part pas dans l'axe.
4. `MRUK.SceneSettings` doit exister quand la scène est créée par le script.
5. `GameObject.CreatePrimitive` est utilisé à l'exécution, une fois par forme, pour récupérer les maillages intégrés. Les types de collider sont référencés par le code et ne devraient donc pas être retirés du build.
