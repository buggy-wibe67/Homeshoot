#!/usr/bin/env bash
# HomeShoot — installation de l'APK sur le Quest 3 depuis Debian (adb).
# Usage : Tools/quest/hs-install.sh [chemin/vers/HomeShoot-dev-<commit>.apk]
#   sans argument : le plus récent Builds/HomeShoot-dev-*.apk
# Ce que fait le script : vérifie adb et le casque, affiche le sha256 et le commit de l'APK,
# installe (adb install -r, les records et réglages sont conservés), puis lance le jeu.
set -euo pipefail
PKG=com.homeshoot.mrshooter
ACT=com.unity3d.player.UnityPlayerGameActivity
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"

APK="${1:-}"
if [[ -z "$APK" ]]; then
  APK="$(ls -t "$ROOT"/Builds/HomeShoot-dev-*.apk 2>/dev/null | head -1 || true)"
fi
[[ -n "$APK" && -f "$APK" ]] || { echo "APK introuvable. Donnez son chemin : $0 Builds/HomeShoot-dev-<commit>.apk" >&2; exit 1; }

command -v adb >/dev/null || { echo "adb absent : sudo apt install adb android-sdk-platform-tools-common (voir Docs/ETAPE1.md)" >&2; exit 1; }

echo "APK    : $APK"
echo "Taille : $(stat -c %s "$APK") octets"
echo "sha256 : $(sha256sum "$APK" | cut -d' ' -f1)"

adb start-server >/dev/null
STATE="$(adb get-state 2>/dev/null || true)"
if [[ "$STATE" != "device" ]]; then
  echo "Casque non prêt (état : ${STATE:-aucun})." >&2
  echo "  - casque allumé, branché en USB-C, mode développeur activé dans l'appli Meta Horizon ;" >&2
  echo "  - mettez le casque et acceptez « Toujours autoriser depuis cet ordinateur » ;" >&2
  echo "  - puis : adb kill-server && adb devices" >&2
  adb devices >&2
  exit 1
fi
MODEL="$(adb shell getprop ro.product.model | tr -d '\r')"
echo "Casque : $MODEL (Horizon OS $(adb shell getprop ro.build.version.incremental | tr -d '\r'))"
[[ "$MODEL" == *"Quest 3"* ]] || echo "ATTENTION : ce n'est pas un Quest 3 ; le jeu n'a été préparé que pour le Quest 3."

echo "Installation…"
adb install -r "$APK"
echo "Lancement… (mettez le casque)"
adb shell am start -n "$PKG/$ACT" >/dev/null
echo "OK. Journaux : Tools/quest/hs-logs.sh"
echo "Remise à zéro complète (records, zones, autorisation) : adb shell pm clear $PKG"
