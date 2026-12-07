# Le jeu : règles, commandes, réglages

## Déroulement

1. **Menu principal** (après la vérification de la pièce et la validation de la zone de jeu) : *Jouer*, *Tutoriel*, *Difficulté*, *Mode* (sur place ou déplacements), *Modifier la zone de jeu*, *Recharger / changer de pièce*, *Arène manuelle*, *Options*. Le record de la difficulté choisie est affiché.
2. **Tutoriel** (conseillé au premier lancement, environ 2 minutes, sans perte de vie) :
   1. détruire 3 cibles vertes ;
   2. faire surchauffer l'arme ;
   3. vaincre un robot d'entraînement (esquiver, se mettre à couvert derrière un meuble ou détruire ses projectiles) ;
   4. ouvrir la pause puis reprendre.
3. **Partie** : 8 vagues. Chaque vague est annoncée (« Vague 3 / 8 »). Chaque apparition est annoncée elle aussi : anneau rouge au sol pour un robot, éclair pour un drone, portail violet sur un mur réel pour un robot qui en sort. Une vague terminée rend 1 point de vie. La partie est gagnée après la vague 8 et perdue quand la vie tombe à 0.
4. **Fin de partie** : score, record, ennemis détruits, précision, puis *Rejouer* ou *Menu principal*.

## Ennemis

| Ennemi | Comportement |
|---|---|
| Robot (environ 1 m) | Se déplace au sol sur la grille de la pièce (A*), en contournant meubles et zones interdites. Choisit un poste de tir avec vue sur le joueur. **Son œil grossit et un son de charge retentit avant chaque tir.** Change souvent de place après un tir. Ne s'approche jamais à moins de 1,1 m du joueur. |
| Robot de portail | Même robot, qui sort d'un portail ouvert sur un mur réel (à partir de la vague 4, si un mur assez dégagé existe, loin des portes et fenêtres). |
| Drone | Vole entre 1 m du sol et le plafond, à 1,7–3,4 m du joueur. Chaque trajet est vérifié contre les murs et les meubles, et ne passe jamais à moins de 1,1 m de la tête. Il ralentit pendant sa visée. Dans une pièce encombrée sans sol libre, **les robots sont remplacés par des drones**, qui peuvent alors s'approcher jusqu'à 1 m. |

Les projectiles ennemis sont **lents** (2,2 à 3,8 m/s selon la difficulté), lumineux, et visent le buste. Ils sont **arrêtés par les murs et les meubles** : on peut se mettre à couvert. On peut aussi les détruire en tirant dessus (+25 points).

## Arme

- Tir instantané tant que la gâchette est tenue (environ 6 tirs par seconde), portée de 12 m.
- **Surchauffe** après environ 2 s de tir continu : barre rouge clignotante sur l'arme et mot « SURCHAUFFE » au poignet. L'arme repart quand elle a refroidi.
- Laser de visée (désactivable), vibration à chaque tir (désactivable).

## Score

| Action | Points (multipliés par 0,75 en Facile, 1 en Normal, 1,5 en Difficile) |
|---|---|
| Robot | 100 × enchaînement |
| Drone | 150 × enchaînement |
| Projectile détruit | 25 |
| Vague terminée | 250 × numéro de vague, +500 sans dégâts |
| Victoire | 500 par point de vie restant |

L'**enchaînement** monte de ×1 à ×4 si les destructions se suivent à moins de 3 s d'écart.

## Difficulté

| | Facile | Normal | Difficile |
|---|---|---|---|
| Vie | 6 | 5 | 4 |
| Vitesse des projectiles | 2,2 m/s | 3,0 m/s | 3,8 m/s |
| Avertissement avant un tir | 1,0 s | 0,75 s | 0,55 s |
| Résistance des ennemis | ×0,8 | ×1 | ×1,25 |
| Ennemis simultanés (part du maximum de la pièce) | 60 % | 80 % | 100 % |

Le **maximum d'ennemis simultanés** dépend de la surface libre réellement mesurée : de 2 à 8 en mode pièce, et de 2 à 5 en mode sur place. Après chaque coup reçu, le joueur est invulnérable pendant 1 s, ce qui évite les rafales injustes.

## Commandes

| Action | Quest 3 (manettes Touch) | Simulation (clavier/souris) |
|---|---|---|
| Viser / tirer | main dominante / gâchette | souris (clic droit maintenu pour tourner la tête) / clic gauche |
| Valider | A | Entrée ou Espace |
| Retour | B | Retour arrière |
| Pause / reprise | bouton Menu (manette gauche) | Échap ou Tab |
| Naviguer dans les menus | joystick | flèches |
| HUD de performances | clic du joystick gauche | F1 |
| HUD de jeu (vie, score, vague) | tourner le poignet de l'autre main | en bas à gauche de la vue |

Gaucher : *Options > Gaucher* place l'arme dans la main gauche.

## Sauvegardé localement (PlayerPrefs)

Difficulté, mode, volume, laser, gaucher, vibrations, occultation, fréquence d'affichage, tutoriel fait, records par difficulté et zones interdites par pièce. Rien n'est envoyé.

## Graphismes et sons

Tout est construit en formes simples (cubes, sphères, cylindres) avec 4 petits shaders du projet, et tous les sons sont générés par le code au démarrage. Il n'y a aucun asset externe ni payant.

## Ce qui est vérifié automatiquement

`Tools/compile-check/run.sh` vérifie la compilation (3 configurations) et lance les tests NUnit de `Assets/HomeShoot/Tests/EditMode` :
- difficultés cohérentes ;
- vagues croissantes et toujours sous la capacité de la pièce ;
- pas de portail sans mur utilisable ;
- ordre d'apparition des ennemis ;
- cadence et surchauffe de l'arme ;
- vie et invulnérabilité ;
- score et enchaînements ;
- record ;
- étapes du tutoriel ;
- collision projectile / buste ;
- sons valides (pas de saturation ni de clic) ;
- postes de tir des robots sûrs et atteignables ;
- petite chambre jouable avec des drones ;
- zones interdites respectées par les drones.

Ces tests **ne vérifient pas** le moteur : le rendu, la physique d'Unity, l'audio réel et les entrées ne sont vérifiés ni dans l'éditeur Unity ni sur casque.
