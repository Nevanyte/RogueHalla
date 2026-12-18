#!/usr/bin/env bash
# Rebuild the standalone art studies from the authored geometry.
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p models shots site/thumb site/plates unity work
names=(Warren Scorch Gallows Rime Sanctum Coliseum Coffer)
blender_cmd=(blender -b --factory-startup -t 3 --python-exit-code 1)
for model in "${names[@]}"; do
  python "${model,,}.py"
done
"${blender_cmd[@]}" --python pigment.py -- "${names[@]}"
"${blender_cmd[@]}" --python export.py
"${blender_cmd[@]}" --python verify_models.py
python plans.py
python paper.py
python validate.py
npm run build
python render.py
python readability.py
python book.py
python pack.py --html
python verify.py offline
python pack.py --zip
