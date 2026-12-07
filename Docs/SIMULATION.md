# Mode simulation (éditeur, clavier et souris) et zone jouable

Ce mode permet de jouer et de tester tout le parcours dans l'éditeur Unity sans casque. Il **ne remplace pas** l'intégration Quest : les deux existent dans le même projet, et on choisit explicitement entre elles.

## Choisir la plateforme

Dans la scène `Assets/HomeShoot/Scenes/HomeShoot.unity`, sélectionnez l'objet **HomeShoot** (composant `HomeShootBootstrap`) :

| Champ | Effet |
|---|---|
| `Platform Mode` = **Auto** (défaut) | Simulation dans l'éditeur, Quest dans un APK Android avec les paquets Meta. |
| `Platform Mode` = **Simulation** | Force la simulation, y compris dans un APK (utile pour tester l'interface sur casque sans données de pièce). |
| `Platform Mode` = **Quest** | Force l'intégration Quest (passthrough, MRUK, manettes). Si les paquets Meta manquent, on revient à la simulation et un avertissement `[HomeShoot]` est journalisé. |
| `Simulated Room` | Pièce fictive de départ : **SmallRoom** (3,2 × 2,9 m, lit, bureau, armoire : peu de sol libre, mode sur place et drones), **LivingRoom** (5,5 × 4,2 m, canapé, table basse, meuble TV, rangement, lampe, plante, objet inconnu, porte, fenêtre), **IrregularRoom** (pièce en L avec îlot). |
| `Simulation Scenario` | **RoomAvailable**, **NoRoomData** (aucune pièce configurée) ou **PermissionDenied** (autorisation refusée). |
| `Use Mruk Sample Room` | Charge une pièce d'exemple fournie par le paquet MRUK (`MRUK.LoadSceneFromPrefab`), convertie par le même code que sur casque (`MrukRoomConverter`). C'est l'outil officiel de simulation adapté à Linux, puisque le Meta XR Simulator n'existe pas sous Linux. |

La ligne `[HomeShoot][Boot] Plateforme demandée …, utilisée …` dans la Console confirme le choix.

## Commandes en simulation

| Touche | Action | Équivalent manette |
|---|---|---|
| ZQSD / WASD | Marcher (bloqué par les murs et les meubles) | se déplacer physiquement |
| Clic droit maintenu + souris | Regarder | tête |
| Clic gauche | Tirer / viser le sol | gâchette droite |
| C | S'accroupir | — |
| Entrée ou Espace | A (valider) | A |
| Retour arrière | B (retour, annuler) | B |
| X / Y | X / Y | X / Y |
| Échap ou Tab | Menu / pause | Menu |
| Flèches | Naviguer dans les menus | joystick |
| F1 | HUD de performances | clic joystick gauche |
| R (menu principal) | Passer à la pièce fictive suivante | — |

Pour simuler des incidents :

| Touche | Incident simulé | Comportement attendu |
|---|---|---|
| T | Perte du suivi | Pause de sécurité ; reprise avec A après rétablissement (T de nouveau). |
| H | Casque retiré | Idem. |
| F | Menu système (perte du focus) | Idem. |
| L | Données de pièce perdues | Pause, puis rechargement de la pièce. |
| (sortir de la zone) | Hors de la zone jouable | Pause ; reprise automatique au retour. |

## Une seule chaîne de données

Toutes les sources (`SimulatedRoomSource`, `MrukSampleRoomSource`, `QuestRoomSource`) produisent le même `RoomModel` : sol (polygone), murs, obstacles (boîtes orientées avec catégorie), ouvertures (portes, fenêtres). Le gameplay ne lit **que** ce modèle. Les colliders et les visuels viennent tous de `RoomGeometryBuilder`. Ce qui marche en simulation passe donc par le même code que sur casque, mais **les données réelles du casque (échelle, alignement, formes des meubles) restent à vérifier sur Quest 3**.

## Zone jouable

Après la revue de la pièce, l'écran **Zone de jeu** affiche une grille de 25 cm :

- vert : libre ; jaune : marge (35 cm le long des murs, 20 cm autour des meubles) ; rouge : zone interdite ; aucun dessin : meuble ou hors pièce. Les meubles dont le bas est à plus de 50 cm du sol (étagères murales) ne bloquent pas le sol.
- **Gâchette sur le sol** : ajoute une zone interdite (cercle). **X** change le rayon (30, 50 ou 80 cm). **B** annule la dernière.
- **Y** bascule entre **déplacement dans la pièce** et **sur place** (le joueur reste dans un cercle de 75 cm ; les ennemis apparaissent au-delà de 1,65 m).
- **A** valide si la surface libre atteignable est suffisante (4 m² en mode pièce ; sinon le mode sur place est proposé).

Les zones interdites sont sauvegardées localement (`PlayerPrefs`), associées à une empreinte de la pièce (source, surface arrondie, nombres de murs et de meubles ; aucun identifiant du casque ni de la pièce).

**Placement manuel de secours** (pas d'autorisation, pas de pièce, ou choix du joueur) : un rectangle d'arène est posé devant le joueur, avec des murs invisibles. Joystick ou flèches : taille ; A : valider.

Contrôles automatiques (testés) : aucun point d'apparition dans un meuble, un mur ou une zone interdite ; chaque point est atteignable depuis le joueur (remplissage de la grille) ; distance minimale au joueur ; les chemins A* ne traversent ni meubles ni zones interdites ; les portails muraux évitent portes et fenêtres.

## Tests automatiques

- Dans Unity : *Window > General > Test Runner* > **EditMode** > *Run All* (assembly `HomeShoot.Tests.EditMode`).
- Hors Unity (ce que j'ai réellement exécuté) : `WORK=/tmp/hscheck Tools/compile-check/run.sh`. Le code est compilé contre des stubs (3 configurations), puis les tests NUnit tournent sur .NET 8, avec de vrais calculs vectoriels dans les stubs. Cela vérifie la logique, **pas** le comportement du moteur Unity (physique, rendu, entrées).
