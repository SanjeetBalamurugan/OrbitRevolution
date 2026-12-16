@echo off
rem ============================================================
rem  make_atlas.bat - .blend object  ->  pixel-art atlas
rem  Put this file next to render_sprites.py and pack_atlas.py.
rem  Edit the lines in the "SETTINGS" block, then double-click.
rem  Needs once:  pip install pillow numpy
rem ============================================================

rem ---------------- SETTINGS ----------------
set BLENDER="C:\Program Files\Blender Foundation\Blender 5.1\blender.exe"
set BLEND=D:\Godot\Projects\OrbitRevolution\_Source\Astroids\Astroids.blend
set TARGET=Asteroid
set NAME=asteroid
set OUT=D:\Godot\Projects\OrbitRevolution\_Source\Astroids\out\%NAME%
set SIZE=64
set FRAMES=16
set ELEVATION=30
set COLORS=16
rem Optional: copy the finished atlas into your Godot project (remove 'rem' and edit):
rem set GODOT_DIR=D:\Godot\Projects\OrbitRevolution\sprites
rem ------------------------------------------

%BLENDER% -b "%BLEND%" -P "%~dp0render_sprites.py" -- --target %TARGET% --name %NAME% --size %SIZE% --mode turntable --frames %FRAMES% --elevation %ELEVATION% --out "%OUT%"
if errorlevel 1 goto fail

python "%~dp0pack_atlas.py" "%OUT%" --colors %COLORS% --outline "#12111a"
if errorlevel 1 goto fail

if defined GODOT_DIR copy /Y "%OUT%\%NAME%_atlas.*" "%GODOT_DIR%\"
echo.
echo Done: %OUT%\%NAME%_atlas.png  (+ .json and _preview.gif)
pause
goto :eof

:fail
echo.
echo Something failed - scroll up for the error message.
pause
