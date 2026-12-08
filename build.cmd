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
"%SecretSpotCompiler%" /nologo /codepage:65001 /langversion:5 /warn:4 /warnaserror+ /optimize+ /target:winexe /win32manifest:app.manifest /out:"%SecretSpotOutput%" @sources.rsp
set "SecretSpotBuildResult=%ERRORLEVEL%"
if "%SecretSpotBuildResult%"=="0" echo Criado: %SecretSpotOutput%
popd
exit /b %SecretSpotBuildResult%
