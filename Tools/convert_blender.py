"""
Automated Blender-to-Game-Engine Asset Converter
Scans Art_Source/Blender/ for .blend files and exports FBX (or GLB) to
Game_Project/Assets/Models/ preserving subfolder structure.
Only re-exports files modified since the last export (use --force to rebuild all).
"""

import argparse
import os
import shutil
import subprocess
import sys
from pathlib import Path

ROOT_DIR = Path(__file__).resolve().parent.parent
SRC_DIR = ROOT_DIR / "Art_Source" / "Blender"
OUT_DIR = ROOT_DIR / "Game_Project" / "Assets" / "Models"

WINDOWS_BLENDER_CANDIDATES = [
    r"C:\Program Files\Blender Foundation\Blender 5.0\blender.exe",
    r"C:\Program Files\Blender Foundation\Blender 4.3\blender.exe",
    r"C:\Program Files\Blender Foundation\Blender 4.2\blender.exe",
    r"C:\Program Files\Blender Foundation\Blender 4.1\blender.exe",
    r"C:\Program Files\Blender Foundation\Blender 4.0\blender.exe",
]
MAC_BLENDER_CANDIDATE = "/Applications/Blender.app/Contents/MacOS/Blender"


def find_blender_executable() -> str:
    env_bin = os.environ.get("BLENDER_EXE")
    if env_bin and Path(env_bin).is_file():
        return env_bin

    in_path = shutil.which("blender")
    if in_path:
        return in_path

    if sys.platform.startswith("win"):
        for candidate in WINDOWS_BLENDER_CANDIDATES:
            if Path(candidate).is_file():
                return candidate
        base = Path(r"C:\Program Files\Blender Foundation")
        if base.is_dir():
            found = sorted(base.glob("Blender */blender.exe"), reverse=True)
            if found:
                return str(found[0])
    elif sys.platform == "darwin" and Path(MAC_BLENDER_CANDIDATE).is_file():
        return MAC_BLENDER_CANDIDATE

    raise FileNotFoundError(
        "Blender executable not found. Add Blender to PATH or set BLENDER_EXE."
    )


def build_blender_export_expr(out_file: Path, export_format: str) -> str:
    out_posix = out_file.as_posix()
    if export_format == "glb":
        return (
            "import bpy\n"
            "bpy.ops.export_scene.gltf("
            f"filepath={out_posix!r}, "
            "export_format='GLB', "
            "export_apply=True)\n"
        )
    return (
        "import bpy\n"
        "bpy.ops.export_scene.fbx("
        f"filepath={out_posix!r}, "
        "use_selection=False, "
        "object_types={'MESH', 'EMPTY', 'ARMATURE'}, "
        "use_mesh_modifiers=True, "
        "mesh_smooth_type='FACE', "
        "path_mode='COPY', "
        "embed_textures=True, "
        "apply_scale_options='FBX_SCALE_ALL')\n"
    )


def convert_all(export_format: str = "fbx", force: bool = False) -> int:
    if not SRC_DIR.is_dir():
        print(f"Source directory missing: {SRC_DIR}")
        return 1

    blender_exe = find_blender_executable()
    print(f"Using Blender: {blender_exe}")

    blend_files = sorted(SRC_DIR.rglob("*.blend"))
    if not blend_files:
        print(f"No .blend files found in {SRC_DIR}")
        return 0

    converted = 0
    skipped = 0
    failed = 0

    for blend_path in blend_files:
        rel = blend_path.relative_to(SRC_DIR)
        out_file = (OUT_DIR / rel).with_suffix(f".{export_format}")
        out_file.parent.mkdir(parents=True, exist_ok=True)

        if (
            not force
            and out_file.is_file()
            and out_file.stat().st_mtime >= blend_path.stat().st_mtime
        ):
            print(f"[SKIP] Up to date: {rel}")
            skipped += 1
            continue

        print(f"[EXPORT] {rel} -> {out_file.relative_to(ROOT_DIR)}")
        expr = build_blender_export_expr(out_file, export_format)
        cmd = [
            blender_exe,
            "--background",
            str(blend_path),
            "--python-expr",
            expr,
        ]
        res = subprocess.run(cmd, capture_output=True, text=True)
        if res.returncode != 0 or not out_file.is_file():
            print(f"[ERROR] Failed converting {rel} (exit {res.returncode})")
            if res.stderr:
                print(res.stderr.strip())
            failed += 1
        else:
            converted += 1

    print(
        f"Done. Converted: {converted}, Skipped: {skipped}, Failed: {failed}"
    )
    return 1 if failed else 0


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Convert .blend files in Art_Source/Blender to FBX/GLB."
    )
    parser.add_argument(
        "--format",
        choices=("fbx", "glb"),
        default="fbx",
        help="Target export format (default: fbx for Unity 6)",
    )
    parser.add_argument(
        "--force",
        action="store_true",
        help="Re-export all .blend files even if unchanged",
    )
    args = parser.parse_args()
    return convert_all(export_format=args.format, force=args.force)


if __name__ == "__main__":
    raise SystemExit(main())
