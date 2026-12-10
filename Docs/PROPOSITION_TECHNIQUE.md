# Home Shoot — proposition technique

Jeu de tir solo en réalité mixte pour Meta Quest 3, exécuté entièrement sur le casque (APK Android autonome), qui utilise la pièce réelle du joueur comme terrain de jeu.

Documentation consultée le 6 décembre 2026. Les liens sont listés en fin de document.

## 1. Choix techniques (vérifiés dans la documentation officielle)

| Sujet | Choix | Pourquoi / source |
|---|---|---|
| Moteur | **Unity 6.3 LTS (6000.3.x)**, modèle « Universal 3D » (URP) | Meta exige au minimum Unity 6000.0.66f2 et recommande 6.1 ou plus [1][2]. La 6.3 est la LTS en cours, supportée jusqu'à décembre 2027 ; la 6.0 LTS n'est plus supportée depuis octobre 2026 [3]. Meta recommande le modèle Universal 3D [2]. |
| Fournisseur XR | **Unity OpenXR Plugin** + groupe de fonctionnalités **Meta XR** | Recommandé par Meta pour Unity 6 et les SDK v74+. L'Oculus XR Plugin est déprécié et sera retiré [2][4]. |
| SDK Meta | **Meta XR Core SDK** + **Meta XR MR Utility Kit (MRUK)**, dernière version (v209) | Le Core SDK fournit la caméra, le passthrough, les manettes et OVRScene. MRUK fournit le chargement de la pièce, les surfaces, les requêtes spatiales et les maillages [5][6]. Aucun paquet payant. |
| Passthrough | `OVRCameraRig` + `OVRManager` (Passthrough Support, Enable Passthrough) + `OVRPassthroughLayer`, sans skybox, fond de caméra transparent | Procédure officielle [7]. Le placement par défaut de la couche est *Underlay*, sous le contenu virtuel [8]. |
| Données de la pièce | `MRUK.LoadSceneFromDevice(requestSceneCaptureIfNoDataFound: false)` puis `MRUKRoom` et `MRUKAnchor` (libellés `SceneLabels`, `PlaneRect`, `VolumeBounds`) | API de référence [9][10][11]. Résultats d'échec explicites, par exemple `NoScenePermission`, `NoRoomsFound`, `FailureTooDark` [9]. |
| Configuration de l'espace | `OVRScene.RequestSpaceSetup()` | Ouvre la configuration système de l'espace. Elle fonctionne uniquement sur le casque, pas via Link [6][12]. |
| Autorisation | `com.oculus.permission.USE_SCENE`, demandée à l'exécution avec l'API Android de Unity, **après** une explication | Méthode documentée par Meta. Sans cette autorisation, MRUK renvoie `NoScenePermission`, et l'API de profondeur l'exige aussi [13]. |
| Visualisation et collisions | Composant MRUK `EffectMesh` : un par catégorie, filtré par `Labels`, avec `Colliders = true` | Il génère les maillages et les colliders des surfaces et des volumes [14]. Les colliders serviront aux tirs. |
| Placement des ennemis | `MRUKRoom.GenerateRandomPositionOnSurface`, `IsPositionInSceneVolume`, `IsPositionInRoom`, `Raycast` | Placement sur une surface compatible, hors des meubles et dans la pièce [10][15]. |
| Occultation par le réel | **Depth API** : `EnvironmentDepthManager` + shaders d'occultation (`SoftOcclusion` / `HardOcclusion`) | Elle demande Vulkan, Multiview, le passthrough, Scene Support et l'autorisation scène. Sous Unity 6, il faut `com.unity.xr.meta-openxr` 2.1+ [16]. Prévue à l'étape des robots. |
| Ancrage | « World lock » de MRUK (`EnableWorldLock`, activé par défaut) | Il garde le contenu aligné sur la pièce réelle [6]. |
| Pause de sécurité | Événements `OVRManager` : `TrackingLost`, `HMDUnmounted`, `InputFocusLost` (et leurs inverses) + `MRUK.RoomRemovedEvent` | Cycle de vie documenté. Meta indique qu'un jeu d'action solo peut se mettre entièrement en pause [17]. |
| Fréquence d'affichage | `OVRPlugin.systemDisplayFrequency`, 72 Hz par défaut, 90 Hz en option | Le Quest 3 accepte notamment 72, 80, 90, 96, 100 et 120 Hz [18]. |

## 2. Ce que fournit l'API, ce qui doit être confirmé, et les limites

**Fourni par les API de scène (si le joueur a fait la configuration de l'espace) :**
- Sol, plafond et murs (y compris les murs « invisibles » et intérieurs) sous forme de plans avec un contour.
- Portes et fenêtres sous forme de cadres (`DOOR_FRAME`, `WINDOW_FRAME`).
- Meubles sous forme de boîtes avec un libellé : `TABLE`, `COUCH`, `STORAGE`, `BED`, `SCREEN`, `LAMP`, `PLANT`, `WALL_ART`, `OTHER`.
- Un maillage global de la pièce (`GLOBAL_MESH`), plus fin mais sans sémantique.

**À confirmer ou à placer à la main par le joueur :**
- Les objets `UNKNOWN`, en violet, marqués « à confirmer ».
- Les meubles absents de la configuration de l'espace : le jeu ne peut pas les deviner.
- La zone jouable : elle est estimée automatiquement, puis ajustée par le joueur (étape 3).
- Les zones interdites : escaliers, objets fragiles, passages (étape 3).
- Sans aucune donnée : arène manuelle (mode simplifié).

**Limites assumées :**
- Les données datent de la **dernière configuration de l'espace**. Un meuble déplacé ensuite n'est pas mis à jour : il faut relancer la configuration (bouton X).
- **Les personnes, les animaux et les objets mobiles ne sont pas détectés** par les données de scène. Seule la Depth API voit l'environnement en temps réel, et uniquement pour l'occultation visuelle.
- Les boîtes des meubles sont des approximations. Le maillage global est plus précis mais plus coûteux.
- Une porte reconnue n'autorise **jamais** à la traverser. Le jeu ne fera pas sortir le joueur de la pièce.
- Le jeu ne remplace pas la limite de sécurité système du casque, qui reste active.

## 3. Architecture

```
Assets/HomeShoot/
  Runtime/             assembly HomeShoot.Runtime, sans aucune dépendance Meta
    Core/              bootstrap, plateformes (IPlatform, Simulation), réglages locaux, journaux [HomeShoot], palette
    Room/              RoomModel (format unique), pièces fictives, source simulée, géométrie (colliders + visuels)
    PlayArea/          grille jouable, zones interdites, chemins A*, points d'apparition, validation
    Player/            IPlayerRig et joueur simulé clavier/souris
    Safety/            pause de sécurité (suivi, casque retiré, focus, pièce perdue, hors zone)
    UI/, Diagnostics/  panneau flottant, menus, texte 3D, HUD de performances
    Game/              GameFlow : parcours de configuration, menus, partie
  Quest/               intégration casque sous #if HOMESHOOT_META : QuestPlatform, QuestRoomSource (MRUK),
                       MrukRoomConverter, QuestPlayerRig (OVRInput), ScenePermission
  Shaders/             toon, toon occulté par la profondeur, couleurs de sommets, occulteur de profondeur
  Editor/              réglages Android, création de scène et de matériaux, symbole HOMESHOOT_META
  Tests/EditMode/      tests NUnit de la logique
```

Le jeu lit uniquement `RoomModel`. Seules `Quest/` et les sources de pièce parlent à MRUK. Le mode simulation et l'arène manuelle remplissent le même modèle. Les déplacements des ennemis utilisent une grille et A* calculés à partir de ce modèle, plutôt qu'un NavMesh : la grille se reconstruit instantanément quand le joueur ajoute une zone interdite, et elle se teste hors Unity.

## 4. Performances

- Fréquence cible : **72 Hz, soit 13,9 ms par image** (90 Hz = 11,1 ms en option, à décider après mesure).
- Budget de départ à valider sur casque : moins de 100 draw calls, environ 150 000 triangles visibles, aucune allocation par image en jeu. **Ce sont nos objectifs internes, pas des chiffres Meta.**
- Pools d'ennemis et de projectiles, effets en particules simples, matériaux Unlit, ombres coupées.
- Outils : HUD intégré (clic du joystick gauche) et OVR Metrics Tool sur le casque.

## 5. Confidentialité

Toutes les données de la pièce sont traitées localement. Notre code ne contient aucun appel réseau (les SDK tiers gardent leur propre comportement ; à revoir avant toute publication). Aucune image, aucun maillage ni aucune donnée de cartographie n'est envoyé ou sauvegardé par le jeu. Seuls les réglages (`PlayerPrefs`) sont stockés sur le casque.

## 6. Feuille de route

| Étape | Contenu | État |
|---|---|---|
| 1 | Passthrough | **livrée (à vérifier sur casque)** |
| 2 | Chargement et visualisation des surfaces, parcours d'autorisation et de configuration de l'espace, pause de sécurité, HUD | **livrée (à vérifier sur casque)** |
| 3 | Validation de la zone jouable (ajustement, zones interdites, mode sur place) et mode simplifié avec arène manuelle | à faire |
| 4 | Un robot qui apparaît sur le sol, hors des meubles, avec occultation (Depth API) | à faire |
| 5 | Arme aux manettes, tirs avec effets visuels et sonores, destruction | à faire |
| 6 | Collisions des tirs avec la géométrie connue, couverture derrière les meubles | à faire |
| 7 | Vagues, score, points de vie, fin de partie, bouton Recommencer, menu | à faire |
| Plus tard | Drones, portails muraux, contournement d'obstacles (NavMesh), plusieurs pièces (évolution séparée) | — |

## Sources

1. Unity development requirements — https://developers.meta.com/vr/documentation/unity/unity-development-requirements/
2. Set up Unity for XR development — https://developers.meta.com/horizon/documentation/unity/unity-project-setup/
3. Unity 6 releases (LTS) — https://unity.com/releases/unity-6-releases
4. Meta XR Core SDK v209, notes de version (fournisseur Oculus XR déprécié) — https://developers.meta.com/vr/downloads/package/meta-xr-core-sdk/209.0/
5. Meta XR MR Utility Kit (UPM) v209 — https://developers.meta.com/vr/downloads/package/meta-xr-mr-utility-kit-upm/209.0/
6. MRUK — Get started — https://developers.meta.com/vr/documentation/unity/unity-mr-utility-kit-gs/ et Manage scene data — https://developers.meta.com/horizon/documentation/unity/unity-mr-utility-kit-manage-scene-data/
7. Get started with Passthrough — https://developers.meta.com/horizon/documentation/unity/unity-passthrough-gs/
8. Référence OVRPassthroughLayer — https://developers.meta.com/horizon/reference/unity/v205/class_o_v_r_passthrough_layer
9. Référence MRUK (v209) — https://developers.meta.com/vr/reference/mruk/v209/class_meta_x_r_m_r_utility_kit_m_r_u_k
10. Référence MRUKRoom (v209) — https://developers.meta.com/vr/reference/mruk/v209/class_meta_x_r_m_r_utility_kit_m_r_u_k_room
11. Référence MRUKAnchor — https://developers.meta.com/horizon/reference/mruk/v85/class_meta_x_r_m_r_utility_kit_m_r_u_k_anchor/
12. Référence OVRScene (v209) — https://developers.meta.com/vr/reference/unity/v209/class_o_v_r_scene
13. Spatial data permission — https://developers.meta.com/horizon/documentation/unity/unity-spatial-data-perm/
14. Référence EffectMesh — https://developers.meta.com/horizon/reference/mruk/v85/class_meta_x_r_m_r_utility_kit_effect_mesh/
15. MRUK — Content placement — https://developers.meta.com/horizon/documentation/unity/unity-mr-utility-kit-content-placement
16. Depth API — occlusions, get started — https://developers.meta.com/horizon/documentation/unity/unity-depthapi-occlusions-get-started
17. Application lifecycle — https://developers.meta.com/horizon/documentation/unity/unity-lifecycle/ ; référence OVRManager — https://developers.meta.com/vr/reference/unity/v207/class_o_v_r_manager/
18. Set display refresh rate — https://developers.meta.com/horizon/documentation/unity/unity-set-disp-freq/
19. Set up your device (mode développeur) — https://developers.meta.com/horizon/documentation/unity/unity-env-device-setup/
