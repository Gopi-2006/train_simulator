@echo off
setlocal
cd /d "%~dp0"
python Tools\convert_blender.py --format fbx %*
if errorlevel 1 (
    echo.
    echo [ERROR] Asset conversion failed.
    pause
    exit /b 1
)
echo.
echo [OK] Blender asset conversion complete.
pause
