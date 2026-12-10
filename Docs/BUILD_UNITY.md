# Compilation dans Unity, tests et APK (Debian 13)

Ce document décrit ce qui a été réellement exécuté dans l'éditeur Unity sur le poste de développement (Debian 13, hors casque), avec les commandes pour le refaire. **Rien n'a été testé sur Quest 3** : la validation sur casque attend Noël ([NOEL.md](NOEL.md)).

## 1. Versions exactes (relevées le 10 décembre 2026)

| Élément | Version | Où c'est fixé |
|---|---|---|
| Éditeur Unity | **6000.3.29f1** (changeset `96d2fe17529c`), module Android (SDK, NDK, OpenJDK) | `ProjectSettings/ProjectVersion.txt` |
| Meta XR Core SDK | 210.0.0 | `Packages/manifest.json` (registre `npm.developer.oculus.com`) |
| Meta MR Utility Kit | 210.0.0 (dépend de Core 210.0.0 exactement) | idem |
| Unity OpenXR / Meta OpenXR | 1.16.1 / 2.3.2 | idem |
| URP | 17.3.0 | idem |
| XR Management / XR Hands / Composition Layers | 4.6.1 / 1.7.3 / 2.6.1 (dépendance) | idem / `packages-lock.json` |
| Input System / Test Framework | 1.20.1 / 1.6.0 | idem |

Le fichier `Packages/packages-lock.json` produit par l'import est versionné : il fige aussi les dépendances indirectes.

Remarque : Unity ne supporte officiellement que Ubuntu 22.04/24.04 et Meta que Windows/macOS. Sous Debian 13, l'éditeur fonctionne pour la compilation, les tests et le build Android. En revanche, la bibliothèque native **OVRPlugin n'existe pas pour l'éditeur Linux** : pas de Link ni de simulateur Meta. Voir le point 4.

## 2. Installer l'éditeur (une fois)

1. Unity CLI officiel, dans le dossier utilisateur, sans sudo : `curl -fsSL https://unity.com/install.sh | bash` (le script vérifie le SHA‑256 de ce qu'il télécharge).
2. Installer 6000.3.29f1 avec les modules Android (SDK/NDK et OpenJDK). Les licences du SDK/NDK Android et d'OpenJDK doivent être acceptées par le propriétaire du poste. Voir `unity --help` pour la syntaxe exacte de la version installée.
3. Se connecter et activer une licence Personal : `unity auth login`, puis `unity license activate --personal` (ou Unity Hub > Préférences > Licences).
4. Disque : environ 12 Go pour l'éditeur et Android, plusieurs Go pour `Library/`, et plusieurs Go pendant un build IL2CPP. Prévoir 25 Go libres.

## 3. Commandes reproductibles

Le chemin du projet **ne doit contenir aucun caractère non ASCII** pour le build Android, par exemple pas de « Vidéos » (voir le point 5).

```bash
U=~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity
P=/chemin/vers/Homeshoot          # sans accent
# 1. Import + configuration (URP, Android ARM64/IL2CPP/Vulkan, OpenXR + groupe Meta, symbole HOMESHOOT_META)
$U -batchmode -nographics -quit -projectPath $P -buildTarget Android \
   -executeMethod HomeShoot.EditorTools.HomeShootSetup.ConfigureCli -logFile hs-setup.log
# 2. Scène HomeShoot.unity générée par script
$U -batchmode -nographics -quit -projectPath $P -buildTarget Android \
   -executeMethod HomeShoot.EditorTools.HomeShootSceneBuilder.BuildCli -logFile hs-scene.log
# 3. Tests (ne pas mettre -quit avec -runTests)
$U -batchmode -nographics -projectPath $P -runTests -testPlatform EditMode -testResults editmode.xml -logFile hs-em.log
$U -batchmode -nographics -projectPath $P -runTests -testPlatform PlayMode -testResults playmode.xml -logFile hs-pm.log
# 4. APK de développement (code de sortie : 0 succès, 1 build en échec, 2 vérification en échec)
$U -batchmode -nographics -quit -projectPath $P -buildTarget Android \
   -executeMethod HomeShoot.EditorTools.HomeShootBuild.BuildDevApkCli -logFile hs-build.log
```

Tests de logique hors Unity (sans éditeur) : `WORK=/tmp/hscheck Tools/compile-check/run.sh`.

## 4. Résultats obtenus

| Niveau | Résultat |
|---|---|
| Tests de logique hors Unity (stubs, .NET 8) | 3 configurations compilent, **52/52** |
| Compilation dans Unity 6000.3.29f1 | OK après 2 corrections (`OpenXRFeature.nameUi` interne remplacé par `name` ; `using UnityEngine.InputSystem.Controls` dans les tests PlayMode). Aucun paquet non résolu. |
| `HomeShootSetup.ConfigureCli` | Toutes les lignes `[OK]`. La fonctionnalité OpenXR « Composition Layers Support » a été ajoutée : la validation OpenXR l'exige dès que le paquet Composition Layers est présent (dépendance Meta). |
| Tests EditMode dans Unity | **52/52** |
| Tests PlayMode dans Unity (simulation automatisée, 3 pièces : menus, tutoriel, déplacements, tirs, ennemis, collisions, vagues, pause, sauvegarde) | **9/9** |
| Essais interactifs à la main dans l'éditeur | **Non faits** : session sans écran. Seuls les tests automatisés ont joué la simulation. |
| Build APK | Voir le point 5. |
| Validation sur Quest 3 | Attend Noël. |

Corrections apportées grâce aux tests dans Unity :
- **Éditeur Linux** : MRUK crée seul un objet caché `MRUKGlobalContext` qui appelle OVRPlugin à chaque image, d'où `DllNotFoundException` sous Linux. `Assets/HomeShoot/Quest/LinuxEditorMrukGuard.cs` le désactive, uniquement sous `UNITY_EDITOR_LINUX`. Sur Quest et dans l'APK, rien ne change.
- **Simulation, tir** : l'arme visait un point fixe à 8 m et manquait de ~20 cm les cibles proches. Elle vise maintenant ce que touche le regard.
- **Simulation, salon** : le joueur apparaissait dans la marge de la table basse et ne pouvait plus bouger. Il apparaît maintenant au point libre le plus proche.

## 5. Limites restantes

- **Build Android et chemin avec accent** : les outils Android refusent un projet dont le chemin contient « é » (« Project path … contains non-ASCII characters »). Il faut placer le projet dans un chemin ASCII ou y accéder par un lien symbolique.
- Pas d'OVRPlugin sous l'éditeur Linux : la pièce d'exemple MRUK et tout ce qui passe par OVRPlugin ne peuvent pas tourner dans l'éditeur sous Debian. La simulation HomeShoot n'en dépend pas.
- `ProjectSettings/PackageManager.policy` n'est pas versionné : il peut dépendre du compte Unity.
- Tout ce qui figure dans la colonne « Reste à vérifier sur Quest 3 » de [NOEL.md](NOEL.md) reste à vérifier.
