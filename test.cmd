@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "SecretSpotCompiler=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%SecretSpotCompiler%" (
    echo O compilador do .NET Framework nao foi encontrado.
    popd
    exit /b 1
)
if not exist "dist\tests" mkdir "dist\tests"
rem The program's own sources with the checks, as a console program; the same rules as build.cmd.
"%SecretSpotCompiler%" /nologo /codepage:65001 /langversion:5 /warn:4 /warnaserror+ /target:exe /main:SecretSpot.Tests.Checks /out:dist\tests\Checks.exe @sources.rsp tests\Checks.cs
if errorlevel 1 (
    popd
    exit /b 1
)
set "SecretSpotTestData=%TEMP%\SecretSpotChecks-%RANDOM%"
mkdir "%SecretSpotTestData%"
dist\tests\Checks.exe "%SecretSpotTestData%"
set "SecretSpotTestResult=%ERRORLEVEL%"
rmdir /s /q "%SecretSpotTestData%"
popd
exit /b %SecretSpotTestResult%
