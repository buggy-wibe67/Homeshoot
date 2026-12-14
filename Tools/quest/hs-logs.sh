#!/usr/bin/env bash
# HomeShoot — collecte des journaux [HomeShoot] du casque pendant un essai.
# Usage : Tools/quest/hs-logs.sh            (Ctrl+C pour arrêter)
# Crée dans logs-quest/ :
#   homeshoot-<date>.log   lignes [HomeShoot] seules (états du jeu, pièce, sécurité, perf), à envoyer pour analyse
#   unity-<date>.log       journal Unity complet (erreurs, exceptions), au cas où
# Les journaux ne contiennent ni images ni géométrie détaillée de la pièce (règle de HomeShootLog).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$ROOT/logs-quest"
mkdir -p "$OUT"
STAMP="$(date +%Y%m%d-%H%M%S)"
HS="$OUT/homeshoot-$STAMP.log"
FULL="$OUT/unity-$STAMP.log"

[[ "$(adb get-state 2>/dev/null || true)" == "device" ]] || { echo "Casque non connecté (adb devices)." >&2; exit 1; }
{
  echo "# HomeShoot — essai du $(date '+%F %T')"
  echo "# Casque : $(adb shell getprop ro.product.model | tr -d '\r'), Horizon OS $(adb shell getprop ro.build.version.incremental | tr -d '\r')"
  echo "# Version installée : $(adb shell dumpsys package com.homeshoot.mrshooter | grep -m1 versionName | tr -d '\r ' || echo absente)"
  echo "# (le commit du build est dans la ligne [HomeShoot][Boot] ci-dessous)"
} | tee "$HS"

adb logcat -c   # on repart d'un journal vide
echo "Collecte en cours dans $OUT (Ctrl+C pour arrêter)…"
trap 'echo; echo "Fichiers : $HS ($(grep -c "\[HomeShoot\]" "$HS" || true) lignes) et $FULL"; exit 0' INT
adb logcat -v time Unity:V AndroidRuntime:E CRASH:E '*:S' | tee "$FULL" | grep --line-buffered -E "\[HomeShoot\]|Exception|FATAL" | tee -a "$HS"
