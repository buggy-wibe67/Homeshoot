# Installation du projet et étape 1 — passthrough, chargement et visualisation de la pièce

> **Mise à jour (PR 2)** : la scène s'appelle désormais `HomeShoot.unity` (menu *HomeShoot > 2. Créer la scène*), les scripts ont été réorganisés (`Runtime/`, `Quest/`) et un mode simulation a été ajouté : voir [SIMULATION.md](SIMULATION.md). Les sections 0 à 3 et 5 restent valables.

Objectif : lancer l'application sur le Quest 3, voir sa pièce réelle, passer le parcours d'autorisation et de configuration de l'espace, puis voir les surfaces reconnues colorées et étiquetées, avec un résumé et des avertissements.

## Ce qui a été vérifié, et ce qui reste à vérifier

| Élément | État |
|---|---|
| Signatures des API Meta et Unity utilisées | Relevées dans la documentation officielle (voir `PROPOSITION_TECHNIQUE.md`). |
| Compilation C# | Le code compile **hors Unity**, contre des stubs reprenant ces signatures (`Tools/compile-check/run.sh`), dans 3 configurations : casque, éditeur, et éditeur sans paquets Meta. |
| Compilation dans l'éditeur Unity | **Non faite** : aucun éditeur Unity dans mon environnement. |
| Fonctionnement sur Quest 3 | **Non testé.** Tout le tableau « Procédure de test » reste à vérifier. |
| Points incertains, à surveiller en priorité | (1) Les événements `OVRManager.TrackingLost`, etc. sont utilisés en statique, comme les cite la page sur le cycle de vie, mais la page de référence ne le précise pas. (2) `MRUK.SceneSettings` non nul après `AddComponent<MRUK>()`. (3) Rendu des matériaux URP transparents par-dessus le passthrough. (4) Nom du prefab `OVRCameraRig` dans le Core SDK v209. (5) Rendu de la police intégrée `LegacyRuntime.ttf` sur le casque. |

## 0. Prérequis

- **Unity Hub + Unity 6.3 LTS (6000.3.x)** avec les modules *Android Build Support*, *OpenJDK* et *Android SDK & NDK Tools*.
- **Quest 3 en mode développeur** : application mobile Meta Horizon > casque > *Headset Settings* > *Developer Mode*. Il faut un compte développeur Meta vérifié. Branchez un câble USB‑C de données et acceptez « Always allow from this computer » dans le casque. Source : https://developers.meta.com/horizon/documentation/unity/unity-env-device-setup/
- **Une configuration de l'espace faite dans le casque** (Paramètres > Environnement / Espace physique > Configuration de l'espace), ou pas, pour tester le parcours « aucune pièce ».

### Poste de développement : Debian 13

- **Unity sous Linux** : Unity 6.3 ne prend officiellement en charge que **Ubuntu 22.04 et 24.04** (x64, bureau GNOME sur X11 ou Wayland, pilote Nvidia propriétaire ou AMD Mesa) [Unity 6.3, configuration requise](https://docs.unity.com/en-us/engine/6000.3/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements). Debian 13 n'est donc pas officiellement pris en charge, mais il est proche d'Ubuntu et devrait fonctionner avec GNOME. Si l'éditeur plante au démarrage, essayez d'abord une session **GNOME sur X11**.
- **Meta sous Linux** : Meta ne liste que Windows 10+ et macOS comme postes de développement [Meta, configuration requise](https://developers.meta.com/vr/documentation/unity/unity-development-requirements/). Conséquences : pas de Meta Horizon Link (aucun test en Play Mode avec le casque), pas de Meta XR Simulator et pas de Meta Quest Developer Hub. **Chaque essai passe par la compilation d'un APK installé sur le casque.** Le Project Setup Tool et l'import des paquets fonctionnent dans l'éditeur, mais cette combinaison reste à confirmer chez vous.
- **Unity Hub** : installez-le depuis le dépôt apt officiel de Unity (instructions de la page de téléchargement de Unity Hub pour Linux). Ajoutez ensuite les modules *Android Build Support*, *OpenJDK* et *Android SDK & NDK Tools* à l'éditeur 6.3 LTS.
- **adb et accès USB au casque** :
  ```bash
  sudo apt install adb android-sdk-platform-tools-common   # adb + règles udev Android
  sudo usermod -aG plugdev "$USER"                          # puis se déconnecter/reconnecter
  adb devices                                               # doit afficher le casque comme "device"
  ```
  Si le casque reste « unauthorized », remettez le casque, acceptez « Always allow from this computer », puis relancez `adb kill-server && adb devices`. Si `adb devices` n'affiche rien, ajoutez une règle udev pour l'identifiant USB du casque (vendeur visible avec `lsusb`).
- **Builds plus rapides** : avec *Build And Run*, Unity installe et lance l'APK directement. Gardez le casque branché en USB pendant les essais.

## 1. Créer le projet Unity et récupérer le code

1. Dans Unity Hub : *New project*, modèle **Universal 3D**, nom `HomeShoot`. Ouvrez-le une fois, puis fermez Unity.
2. Dans un terminal, dans le dossier du projet :
   ```bash
   git init
   git remote add origin https://github.com/buggy-wibe67/Homeshoot.git
   git fetch origin
   git checkout -t origin/claude/project-thread-rfu8p0   # ou origin/main une fois la PR fusionnée
   ```
   Cela ajoute `Assets/HomeShoot`, `Docs`, `Tools`, `README.md` et `.gitignore` sans toucher aux fichiers du modèle.
3. Rouvrez le projet. Le message suivant dans la Console est **normal** : `[HomeShoot] Paquets Meta manquants…`. Le code Meta ne se compile pas tant que le symbole `HOMESHOOT_META` est absent.

## 2. Plateforme et OpenXR

1. *File > Build Profiles* > **Meta Quest** > *Switch Platform*. Installez `com.unity.xr.openxr` si Unity le propose.
2. *Edit > Project Settings > XR Plug-in Management* > onglet **Android** : cochez **OpenXR**.
3. *XR Plug-in Management > OpenXR* > onglet Android > *OpenXR Feature Groups* : cochez **Meta XR**, puis activez *Meta XR Feature*, *Meta XR Foveation* et *Meta XR Subsampled Layout*.

## 3. Paquets Meta

*Window > Package Management > Package Manager* > **+** > *Install package by name* : `com.meta.xr.mrutilitykit`. Le Core SDK est installé comme dépendance. Vous pouvez aussi passer par l'Asset Store : « Meta XR MR Utility Kit » puis *My Assets*. Acceptez « Enable Meta XR Feature Set » si Unity le propose.

Après la recompilation, la Console doit afficher `[HomeShoot] Ajout de HOMESHOOT_META pour Android`. Sinon, utilisez le menu *HomeShoot > Diagnostic > Resynchroniser HOMESHOOT_META*.

## 4. Réglages automatiques et scène

1. Menu **HomeShoot > 1. Appliquer les réglages Android (Quest 3)** : IL2CPP, ARM64, Vulkan, espace colorimétrique linéaire, identifiant `com.homeshoot.mrshooter`.
2. **Project Setup Tool** de Meta (menu *Meta > Tools* ou *Window > Meta* selon la version) : *Fix All*, puis *Apply All*. Il fait référence pour les autres réglages (API Android minimale, Multiview, etc.).
3. Menu **HomeShoot > 2. Créer la scène**. Cela crée `Assets/HomeShoot/Scenes/HomeShoot.unity`, les matériaux et la palette (`Assets/HomeShoot/Generated/`), et met la scène en première position du build. Un rapport s'affiche (prefab de caméra trouvé, pièce d'exemple MRUK trouvée, shader d'occultation valide ou non).
4. Sélectionnez `QuestRig/OVRCameraRig` et, dans le composant **OVRManager**, vérifiez :
   - *Quest Features > General > Passthrough Support* = **Required**
   - *Quest Features > General > Scene Support* = **Required**
   - *Permission Requests On Startup > Scene* = **décoché** (le jeu la demande lui-même, après une explication)
5. *Meta > Tools > Update AndroidManifest.xml*. Le manifeste doit contenir `com.oculus.permission.USE_SCENE`.
6. Relancez le Project Setup Tool jusqu'à ce qu'il ne reste aucun avertissement rouge.

Contenu de la scène générée :

| Objet | Rôle |
|---|---|
| `HomeShoot` | `HomeShootBootstrap` : choix de la plateforme (Auto, Quest, Simulation), pièce fictive, scénario. |
| `QuestRig` (inactif au départ) | `OVRCameraRig` (fond transparent), `OVRPassthroughLayer`, `EnvironmentDepthManager`. Activé seulement en mode Quest. |
| `MRUK` | Chargement de la pièce, *Load Scene On Startup* désactivé (le jeu le lance après l'autorisation). |
| `Directional Light` | Éclairage des ennemis et des visuels. |

## 5. Compiler et installer

- Casque branché : *File > Build Profiles > Meta Quest* > *Run Device* = votre Quest 3 > **Build And Run**.
- Ou : *Build* vers `HomeShoot.apk`, puis `adb install -r HomeShoot.apk`. L'application apparaît dans *Bibliothèque > Sources inconnues*.
- Journaux : `adb logcat -s Unity | grep HomeShoot`

## 6. Procédure de test sur casque

> Cette procédure décrit l'étape 1. Elle est remplacée par la procédure des essais de Noël : [NOEL.md](NOEL.md). Les commandes ont changé : voir l'aide affichée dans chaque panneau.

| # | Action | Résultat attendu |
|---|---|---|
| T1 | Lancer l'application | La pièce réelle s'affiche en couleur (passthrough) et un panneau lisible apparaît à environ 1,1 m : « Home Shoot — préparation de la pièce ». |
| T2 | Tourner la tête de plus de 30° | Le panneau se recentre doucement devant vous. |
| T3 | A, puis A sur l'écran d'autorisation | La fenêtre système « données spatiales » s'affiche. Après acceptation : « Chargement de la pièce… ». |
| T4 | Refuser l'autorisation (pour la réinitialiser : `adb shell pm revoke com.homeshoot.mrshooter com.oculus.permission.USE_SCENE`) | Écran « Mode simplifié ». A relance la demande. |
| T5 | Sans configuration de l'espace (effacée dans les paramètres du casque) | Écran « Aucune pièce configurée ». A ouvre la configuration système. Une fois celle-ci terminée, la pièce se charge. |
| T6 | Avec une pièce configurée | Sol vert, murs bleus, meubles orange, portes rouges étiquetées « Porte (ne pas traverser) ». Le résumé (nombres de murs et de meubles, surface du sol) correspond à la réalité. |
| T7 | Marcher autour des meubles | Les boîtes restent alignées sur les meubles réels, à quelques centimètres près. |
| T8 | B / Y | B masque ou affiche les surfaces, Y masque ou affiche les étiquettes. |
| T9 | A sur « Surfaces reconnues » | Écran « Espace accepté ». Sans sol, la validation est refusée avec un message. |
| T10 | X | Ouvre la configuration de l'espace (changement de pièce), puis recharge la pièce. |
| T11 | Retirer le casque, puis le remettre | « Pause de sécurité — Casque retiré », puis « Le suivi est revenu… [A] Reprendre ». |
| T12 | Masquer les caméras du casque avec les mains, ou ouvrir le menu système (bouton Meta) | Pause de sécurité. La reprise demande A une fois la cause disparue. |
| T13 | Clic du joystick gauche | HUD de performances : environ 72 img/s, temps moyen sous 13,9 ms. Notez la « pire image ». |
| T14 | Pièce sombre | Message « Pièce trop sombre… » si le casque renvoie cette erreur. |

Merci de noter pour chaque test : OK, KO ou comportement observé, ainsi que les lignes `[HomeShoot]` du logcat en cas de KO.

## 7. Après le premier test réussi

Commitez `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/` et les fichiers `.meta` générés. Le projet devient ainsi reproductible tel quel.
