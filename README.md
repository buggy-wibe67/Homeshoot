# Home Shoot

Jeu de tir solo en réalité mixte pour **Meta Quest 3**, qui tourne entièrement sur le casque et utilise la pièce réelle du joueur comme terrain de jeu (passthrough + données de scène). Unity 6.3 LTS, URP, OpenXR, Meta XR Core SDK et MR Utility Kit.

- [Proposition technique, choix vérifiés et sources](Docs/PROPOSITION_TECHNIQUE.md)
- [Installation du projet, réglages, scène automatique](Docs/ETAPE1.md)
- [Mode simulation (clavier/souris), pièces fictives, zone jouable](Docs/SIMULATION.md)
- [Le jeu : règles, ennemis, score, difficulté, commandes](Docs/JEU.md)
- **[Essais de Noël sur Quest 3 : build APK, installation, parcours d'essai, liste de vérification](Docs/NOEL.md)**

Deux plateformes coexistent, choisies explicitement sur l'objet `HomeShoot` de la scène : **Simulation** (éditeur, clavier et souris, 3 pièces fictives ou pièce d'exemple MRUK) et **Quest** (passthrough, données de scène MRUK, manettes Touch).

État : le code compile hors Unity contre des stubs et la logique (géométrie, zone jouable, apparitions, chemins, sécurité, menus, règles du jeu) passe 52 tests automatiques. Il **n'a pas encore été compilé dans l'éditeur Unity, et rien n'a été testé sur Quest 3** (casque attendu à Noël).

Confidentialité : les données de la pièce restent sur le casque. Notre code ne fait aucun appel réseau. Seules les préférences et les zones interdites sont sauvegardées localement.
