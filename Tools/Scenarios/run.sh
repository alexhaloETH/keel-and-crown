#!/usr/bin/env bash
set -u
export MSYS_NO_PATHCONV=1
GROUND="wagon-parked wagon-drive wagon-ramp wagon-on-raft warwagon-drive wagon-brake wagon-turns wagon-wheel-loss wagon-slopes wagon-jump wagon-damaged"
AIR="skiff-climb skiff-sail skiff-cell-loss gunship-climb skiff-turns skiff-gusts skiff-engine-loss skiff-ceiling air-touchdown skiff-sail-wind skiff-damaged skiff-torn-sail"
COLLISIONS="wagons-headon wagons-tbone skiffs-headon skiff-rams-wagon skiff-lands-on-wagon wagon-under-skiff gunship-rams-warwagon wagons-glance-30 wagons-glance-60 gunship-rams-gunship"
PLAYER="player-jump-skiff player-jump-wagon player-sprint-deck player-stairs-sprint player-walk-off-wagon player-walk-off-skiff player-repair-wagon player-repair-skiff player-stations player-board"
COMBAT="gunships-broadside part-looks cannon-arcs warwagon-broadside"
ALL="$GROUND $AIR $COLLISIONS $PLAYER $COMBAT"
if [ $# -eq 0 ]; then
  echo "usage: Tools/Scenarios/run.sh <scenario or group>...   groups: ground, air, collisions, player, combat, all"
  echo "       Tools/Scenarios/run.sh check [scenario or group]...   runs them (default all), then compare.py against baseline.json; exits 1 on drift"
  echo "ground: $GROUND"
  echo "air: $AIR"
  echo "collisions: $COLLISIONS"
  echo "player: $PLAYER"
  echo "combat: $COMBAT"
  echo "env: BOAT_SRC (project to copy, default this repo), BOAT_LAB (default ~/BoatGameLab), BOAT_NO_SYNC=1, BOAT_TIMEOUT (s), UNITY_EXE"
  echo "     BOAT_CLIP=1 renders with graphics and writes <scenario>.mp4 (needs ffmpeg)"
  echo "     BOAT_CLIP_VIEW=deck rides the first vehicle's helm instead and writes <scenario>.deck.mp4"
  exit 2
fi
CHECK=""
if [ "$1" = check ]; then
  CHECK=1
  shift
  [ $# -eq 0 ] && set -- all
fi
HERE="$(cd "$(dirname "$0")" && pwd)"
SRC="${BOAT_SRC:-$(cd "$HERE/../.." && pwd)}"
LAB="${BOAT_LAB:-$HOME/BoatGameLab}"
UNITY="${UNITY_EXE:-/c/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor/Unity.exe}"
OUT="$LAB/Results"
SCENARIOS=""
for name in "$@"; do
  case "$name" in
    ground) SCENARIOS="$SCENARIOS $GROUND" ;;
    air) SCENARIOS="$SCENARIOS $AIR" ;;
    collisions) SCENARIOS="$SCENARIOS $COLLISIONS" ;;
    player) SCENARIOS="$SCENARIOS $PLAYER" ;;
    combat) SCENARIOS="$SCENARIOS $COMBAT" ;;
    all) SCENARIOS="$SCENARIOS $ALL" ;;
    *) SCENARIOS="$SCENARIOS $name" ;;
  esac
done
mkdir -p "$LAB" "$OUT"
if [ -z "${BOAT_NO_SYNC:-}" ]; then
  for d in Assets Packages ProjectSettings; do
    robocopy "$(cygpath -w "$SRC/$d")" "$(cygpath -w "$LAB/$d")" /MIR /XF ScenarioRun.unity ScenarioRun.unity.meta /NFL /NDL /NJH /NJS /NP > /dev/null
    if [ $? -ge 8 ]; then echo "sync of $d failed"; exit 1; fi
  done
fi
status=0
for s in $SCENARIOS; do
  rm -f "$OUT/$s".samples.csv "$OUT/$s".events.csv "$OUT/$s".player.csv
  render=(-nographics)
  if [ -n "${BOAT_CLIP:-}" ]; then
    view="${BOAT_CLIP_VIEW:-chase}"
    clip="$OUT/$s"
    [ "$view" != chase ] && clip="$OUT/$s.$view"
    rm -rf "$clip.frames" "$clip.mp4"
    render=(-clipOut "$(cygpath -w "$clip.frames")" -clipView "$view")
  fi
  timeout "${BOAT_TIMEOUT:-1200}" "$UNITY" -batchmode "${render[@]}" -projectPath "$(cygpath -w "$LAB")" \
    -executeMethod KeelAndCrown.EditorTools.Scenarios.Run -scenario "$s" -scenarioOut "$(cygpath -w "$OUT/$s")" \
    -logFile "$(cygpath -w "$OUT/$s.log")"
  if [ -n "${BOAT_CLIP:-}" ] && [ -f "$clip.frames/00000.jpg" ]; then
    ffmpeg -y -loglevel error -framerate 30 -i "$(cygpath -w "$clip.frames")\\%05d.jpg" \
      -vf "scale=1280:-2:flags=lanczos" -c:v libx264 -preset slow -crf 20 -pix_fmt yuv420p -movflags +faststart \
      "$(cygpath -w "$clip.mp4")" && echo "$s: clip in $clip.mp4"
  fi
  if [ -f "$OUT/$s.samples.csv" ] && [ -n "$CHECK" ]; then
    echo "$s: done"
  elif [ -f "$OUT/$s.samples.csv" ]; then
    python "$(cygpath -w "$HERE/summarize.py")" "$(cygpath -w "$OUT/$s")"
  else
    echo "$s: no results, see $OUT/$s.log"
    status=1
  fi
done
if [ -n "$CHECK" ]; then
  python "$(cygpath -w "$HERE/compare.py")" --results "$(cygpath -w "$OUT")" $SCENARIOS
  exit $?
fi
exit $status
