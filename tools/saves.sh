#!/bin/sh
# Keeps the user's save apart from test games. The game must be closed. Library: ../clover-saves (never committed)
#   saves.sh test [NAME]  sets the user's SaveData aside (user_live) and starts tests with library save NAME, or with none
#   saves.sh back         stores the test save under a dated name and puts the user's back (or leaves none, when the user had none)
G="/c/Program Files (x86)/Steam/steamapps/common/CloverPit"; LIVE="$G/SaveData"; LIB="$(cd "$(dirname "$0")/.." && pwd)/clover-saves"; U="$LIB/user_live"
# A game that was just closed stays in the list for some seconds.
i=0; while tasklist //FI "IMAGENAME eq CloverPit.exe" | grep -qi "CloverPit.exe"; do i=$((i+1)); [ $i -gt 15 ] && { echo "close the game first"; exit 1; }; sleep 1; done
mkdir -p "$LIB"
case "$1" in
test) [ -e "$U" ] && { echo "already in test mode"; exit 1; }
  mkdir "$U"; if [ -e "$LIVE" ]; then cp -pr "$LIVE" "$U/" && diff -rq "$LIVE" "$U/SaveData" || { echo "copy differs, nothing removed"; exit 1; }; rm -rf "$LIVE"; else touch "$U/NO_SAVE"; fi
  [ -n "$2" ] && cp -pr "$LIB/$2/SaveData" "$LIVE"; echo "test mode with ${2:-no save}" ;;
back) [ -e "$U" ] || { echo "not in test mode"; exit 1; }
  if [ -e "$LIVE" ]; then T="$LIB/test_$(date +%Y-%m-%d_%H%M%S)"; mkdir "$T" && cp -pr "$LIVE" "$T/" && diff -rq "$LIVE" "$T/SaveData" || exit 1; rm -rf "$LIVE"; echo "test save kept in $T"; fi
  if [ -e "$U/SaveData" ]; then cp -pr "$U/SaveData" "$LIVE"; diff -rq "$U/SaveData" "$LIVE" || { echo "not restored correctly; still in $U"; exit 1; }; mv "$U" "$LIB/user_$(date +%Y-%m-%d_%H%M%S)"; echo "the user's save is back"; else rm -rf "$U"; echo "the user had no save: the game starts fresh"; fi ;;
*) echo "usage: saves.sh test [NAME] | back"; exit 1 ;;
esac
