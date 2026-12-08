@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "SecretSpotCompiler=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%SecretSpotCompiler%" (
    echo O compilador do .NET Framework nao foi encontrado.
    popd
    exit /b 1
)
if not exist "dist" mkdir "dist"
set "SecretSpotOutput=dist\SecretSpot.exe"
if not "%~1"=="" set "SecretSpotOutput=%~1"
"%SecretSpotCompiler%" /nologo /codepage:65001 /langversion:5 /warn:4 /warnaserror+ /optimize+ /target:winexe /win32manifest:app.manifest /out:"%SecretSpotOutput%" /resource:Wallpaper.png,SecretSpot.Wallpaper.png /resource:Scenes\Window.png,SecretSpot.Scenes.Window.png /resource:Scenes\Bedroom.png,SecretSpot.Scenes.Bedroom.png /resource:Scenes\Forest.png,SecretSpot.Scenes.Forest.png /resource:Scenes\Retro.png,SecretSpot.Scenes.Retro.png /resource:Scenes\BlueLake.png,SecretSpot.Scenes.BlueLake.png /resource:Scenes\GreenValley.png,SecretSpot.Scenes.GreenValley.png /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll Program.cs DesktopSession.cs MainForm.cs Settings.cs SteamCatalog.cs WindowInterop.cs WallpaperSpan.cs SceneCatalog.cs SceneOverlay.cs AmbientComposition.cs DistraintDisplayMode.cs BattleBlockDisplayMode.cs GameTaskbar.cs DarkMotion.cs GameInput.cs WindowedMode.cs CustomGameDialog.cs CatArt.cs CatInput.cs CatOverlay.cs BoardArt.cs ShortcutKeys.cs
set "SecretSpotBuildResult=%ERRORLEVEL%"
if "%SecretSpotBuildResult%"=="0" echo Criado: %SecretSpotOutput%
popd
exit /b %SecretSpotBuildResult%
