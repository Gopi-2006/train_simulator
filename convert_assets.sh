#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
python3 Tools/convert_blender.py --format fbx "$@"
