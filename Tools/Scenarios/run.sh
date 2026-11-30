#!/usr/bin/env bash
set -u
export MSYS_NO_PATHCONV=1
ALL="wagon-parked wagon-drive wagon-on-raft wagon-ramp wagons-headon wagons-tbone skiff-climb skiff-cell-loss skiffs-headon skiff-lands-on-wagon skiff-rams-wagon wagon-under-skiff"
if [ $# -eq 0 ]; then
  echo "usage: Tools/Scenarios/run.sh <scenario>... | all"
  echo "scenarios: $ALL"
  echo "env: BOAT_SRC (project to copy, default this repo), BOAT_LAB (default ~/BoatGameLab), BOAT_NO_SYNC=1, BOAT_TIMEOUT (s), UNITY_EXE"
  exit 2
fi
HERE="$(cd "$(dirname "$0")" && pwd)"
SRC="${BOAT_SRC:-$(cd "$HERE/../.." && pwd)}"
LAB="${BOAT_LAB:-$HOME/BoatGameLab}"
UNITY="${UNITY_EXE:-/c/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor/Unity.exe}"
OUT="$LAB/Results"
SCENARIOS="$*"
[ "$1" = all ] && SCENARIOS="$ALL"
mkdir -p "$LAB" "$OUT"
if [ -z "${BOAT_NO_SYNC:-}" ]; then
  for d in Assets Packages ProjectSettings; do
    robocopy "$(cygpath -w "$SRC/$d")" "$(cygpath -w "$LAB/$d")" /MIR /XF ScenarioRun.unity ScenarioRun.unity.meta /NFL /NDL /NJH /NJS /NP > /dev/null
    if [ $? -ge 8 ]; then echo "sync of $d failed"; exit 1; fi
  done
fi
status=0
for s in $SCENARIOS; do
  rm -f "$OUT/$s".samples.csv "$OUT/$s".events.csv
  timeout "${BOAT_TIMEOUT:-1200}" "$UNITY" -batchmode -nographics -projectPath "$(cygpath -w "$LAB")" \
    -executeMethod KeelAndCrown.EditorTools.Scenarios.Run -scenario "$s" -scenarioOut "$(cygpath -w "$OUT/$s")" \
    -logFile "$(cygpath -w "$OUT/$s.log")"
  if [ -f "$OUT/$s.samples.csv" ]; then
    python "$(cygpath -w "$HERE/summarize.py")" "$(cygpath -w "$OUT/$s")"
  else
    echo "$s: no results, see $OUT/$s.log"
    status=1
  fi
done
exit $status
