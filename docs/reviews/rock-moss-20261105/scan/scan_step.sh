# scan_step: runs no_mesh_scan.cs, prints its report. 0 nothing lost; 2 meshes lost; 3 the scan itself didn't finish (never reads as clean). Holds no lock of its own.
scan_step() {
  rm -f /d/GameDev/_eval/no_mesh_scan.txt
  unity command script eval_file --file 'D:\GameDev\_eval\no_mesh_scan.cs' --timeout 500 2>&1 | tail -1 | cut -c1-110
  local f=/d/GameDev/_eval/no_mesh_scan.txt
  if [ ! -f "$f" ] || ! grep -q '^scan complete: scenes 13, lost [0-9]*' "$f"; then echo "LOST-MESH SCAN DID NOT FINISH"; return 3; fi
  cat "$f"
  grep -q '^scan complete: scenes 13, lost 0' "$f" && return 0
  echo "MESHES LOST: see above"; return 2
}
