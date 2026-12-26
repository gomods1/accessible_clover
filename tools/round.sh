#!/bin/sh
# Plays one fair round by keys: starts it with the first bet, pulls the lever seven times, comes back to the room. usage: tools/round.sh
cd "$(dirname "$0")/.."
S='"key space" "wait 250" "until spun" "wait 150"'
eval sh tools/t.sh '"focus start"' '"wait 200"' '"key enter"' '"wait 500"' '"goto slot"' '"until idle"' '"wait 500"' $S $S $S $S $S $S $S '"wait 1500"' '"goto room"' '"wait 200"' '"key m"' '"key d"'
