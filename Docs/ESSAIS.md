# Essais : version ordinateur, installation sur Quest 3, journaux

Chaque build porte le commit dont il est issu :
- l'APK s'appelle `Builds/HomeShoot-dev-<commit>.apk` (copié aussi en `Builds/HomeShoot-dev.apk`) ;
- la version ordinateur est dans `Builds/PC-<commit>/` ;
- la première ligne du journal, `[HomeShoot][Boot] … build <commit>`, rappelle le commit.

Le suffixe `-modifie` signale un build fait avec des fichiers non validés : il ne sert pas de référence.
L'APK de référence (premier APK vérifié) est conservé dans `Builds/reference/`, avec son sha256.

## 1. Jouer sur l'ordinateur (simulation clavier/souris)

La version ordinateur est la même scène que l'APK. Sur ordinateur, elle choisit toujours la simulation : pièces fictives, pas de casque.

```bash
cd /home/ia/Homeshoot
./Builds/PC-<commit>/HomeShoot.x86_64 -screen-fullscreen 0 -screen-width 1280 -screen-height 720
```

| Action | Touche |
|---|---|
| Marcher | ZQSD (touches W A S D sur un clavier QWERTY) |
| Regarder | maintenir le clic droit et bouger la souris |
| Tirer (maintenir pour la surchauffe) | clic gauche |
| S'accroupir (s'abriter derrière un meuble) | C |
| Valider (bouton A) | Entrée ou Espace |
| Retour (bouton B) | Retour arrière |
| Boutons X et Y | X et Y |
| Pause / menu | Échap ou Tab |
| Naviguer dans les menus | flèches |
| HUD de performances | F1 |
| Pièce fictive suivante (au menu principal) | R |
| Incidents simulés | T : suivi perdu ou retrouvé · H : casque retiré ou remis · F : menu système · L : données de la pièce perdues |

Le parcours à essayer, environ 10 minutes, est le suivant.
1. Intro, autorisation, pièce reconnue (Retour arrière : étiquettes), zone de jeu : viser le sol et cliquer pour une zone interdite, puis Entrée.
2. Tutoriel complet : cibles, surchauffe, robot, pause puis reprise.
3. Partie : Échap, puis T deux fois pendant le menu pause. Le jeu doit rester figé. Ensuite « Recommencer ».
4. Se laisser battre, puis « Rejouer » : vague 1, vie pleine, score 0.
5. En partie, L : pause « données de la pièce indisponibles », puis Entrée pour recharger la pièce.
6. Au menu, R pour changer de pièce. Le menu propose aussi « Arène manuelle ».

Version construite et vérifiée au démarrage, sans écran : `Builds/PC-a38cdd7/HomeShoot.x86_64`. Le journal montre `[HomeShoot][Boot] Plateforme demandée Auto, utilisée Simulation … build a38cdd7`, puis l'écran d'intro.

Au démarrage, le journal contient quelques erreurs qui viennent des paquets Meta, absents sous Linux, et non du jeu. Elles n'apparaissent qu'une fois :
- « mr utility kit shared library is not supported on this platform » ;
- « OVRCameraRig is not present » ;
- « different serialization layout … Meta.AR*Feature ».

Le journal du jeu se trouve dans `~/.config/unity3d/HomeShoot/Home Shoot/Player.log`. Pour n'en voir que les lignes du jeu : `grep HomeShoot` sur ce fichier.

## 2. Installer l'APK sur le Quest 3 (Debian)

Une seule fois, préparer l'ordinateur et le casque (déjà décrit dans [ETAPE1.md](ETAPE1.md)) :
- installer adb ;
- activer le mode développeur du casque dans l'application Meta Horizon ;
- au premier branchement USB-C, accepter « Toujours autoriser depuis cet ordinateur » dans le casque.

Ensuite, à chaque nouvel APK :

```bash
cd /home/ia/Homeshoot
Tools/quest/hs-install.sh                       # le plus récent Builds/HomeShoot-dev-*.apk
Tools/quest/hs-install.sh Builds/reference/HomeShoot-dev-ref-61fc90a.apk   # ou un APK précis
```

Le script :
- vérifie adb et le casque ;
- affiche le sha256 de l'APK et le modèle du casque ;
- installe l'APK en gardant les records et les réglages ;
- lance le jeu.

Le jeu apparaît aussi dans *Bibliothèque > Sources inconnues*.

Quelques commandes de remise à zéro :
- Tout effacer (records, zones interdites, autorisation) : `adb shell pm clear com.homeshoot.mrshooter`.
- Retirer seulement l'autorisation « données spatiales » : `adb shell pm revoke com.homeshoot.mrshooter com.oculus.permission.USE_SCENE`.

## 3. Collecter les journaux [HomeShoot] pendant l'essai

Dans un second terminal, avant de lancer le jeu ou juste après :

```bash
Tools/quest/hs-logs.sh      # Ctrl+C à la fin de l'essai
```

Le script crée deux fichiers dans `logs-quest/` :
- `homeshoot-<date>.log` contient les lignes `[HomeShoot]` (états, pièce, sécurité, performances toutes les 30 s), les exceptions et l'en-tête casque/version. C'est ce fichier qu'il faut transmettre.
- `unity-<date>.log` contient le journal Unity complet, au cas où.

Les journaux ne contiennent ni images ni géométrie détaillée de la pièce. On y trouve seulement des compteurs : nombre de murs, de meubles, surfaces en m².

## 4. Ce qui reste à valider uniquement sur Quest 3

Rien de ce qui suit n'est validé par la simulation ni par les tests automatiques :
- les performances (images par seconde, ressenti) ;
- le confort ;
- la reconnaissance réelle de la pièce (MRUK) ;
- le passthrough et l'occultation ;
- les manettes et les vibrations ;
- la boîte d'autorisation du système.

Voir le tableau de [NOEL.md](NOEL.md).
