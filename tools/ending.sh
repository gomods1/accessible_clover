#!/bin/sh
# From the running test game's menu to the area outside the door. usage: tools/ending.sh [good]
cd "$(dirname "$0")/.."; [ "$1" = good ] && H=holy || H=state
sh tools/t.sh "transition 4" "goto room" "goto room" "drawers 4" "$H" "reward DoorKey" "goto room" "openbox" "wait 2500" "goto room" "wait 200" "focus reward" "key enter" "wait 500" "focus door" "key enter" "wait 1500" "goto stats" "wait 600" "key back" "screen outside 25" "wait 600"
