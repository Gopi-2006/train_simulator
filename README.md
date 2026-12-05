# train_simulator

Indian Railways 3D Train Simulator project (Unity 6 URP) with Git LFS and automated Blender-to-FBX conversion.

## Repository Layout
- `Art_Source/Blender/` — Source `.blend` files for conversion
- `Game_Project/Assets/Models/` — Exported `.fbx` models for Unity 6
- `Tools/convert_blender.py` — Incremental Blender CLI converter
- `convert_assets.bat` / `convert_assets.sh` — One-click asset conversion

## Converting Blender Assets
```bash
python Tools/convert_blender.py
```
Or double-click `convert_assets.bat` on Windows.
