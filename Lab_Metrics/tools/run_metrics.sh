#!/bin/bash
# Пересчитывает все отчёты по метрикам для обеих версий кода.
# Нужны: lizard и multimetric (pip install lizard multimetric), cccc, python3.
set -e
cd "$(dirname "$0")/.."
for v in original refactored; do
  out=reports/$v
  mkdir -p "$out"
  files=$(ls $v/*.h $v/*.cpp)
  lizard -l cpp $v          > "$out/lizard.txt"
  lizard -l cpp --csv $v    > "$out/lizard.csv"
  lizard -l cpp --html $v   > "$out/lizard.html"
  multimetric $files        > "$out/multimetric.json" 2>/dev/null
  cccc --outdir="$out/cccc" $files > /dev/null 2>&1
  python3 tools/method_metrics.py $v "$out/method_metrics.json" > "$out/method_metrics.txt"
  echo "== $v"; cat "$out/method_metrics.txt"
done
