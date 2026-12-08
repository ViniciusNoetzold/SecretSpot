# Opens SecretSpot.exe a few times with different saved settings and fails if it closes by itself or
# writes error.log. Each run uses a fresh settings folder under %LOCALAPPDATA%\SecretSpot.
param(
    [Parameter(Mandatory = $true)] [string] $Executable,
    [int] $Seconds = 12
)

$ErrorActionPreference = 'Stop'
$program = (Resolve-Path $Executable).Path
$data = Join-Path $env:LOCALAPPDATA 'SecretSpot'

function Invoke-Smoke([string] $Label, [string] $Settings, [string[]] $Arguments) {
    Write-Host "== $Label"
    if (Test-Path $data) { Remove-Item $data -Recurse -Force }
    New-Item -ItemType Directory -Force $data | Out-Null
    if ($Settings) { Set-Content -Path (Join-Path $data 'settings.xml') -Value $Settings -Encoding UTF8 }

    $start = @{ FilePath = $program; PassThru = $true }
    if ($Arguments.Count -gt 0) { $start.ArgumentList = $Arguments }
    $process = Start-Process @start
    Start-Sleep -Seconds $Seconds
    $log = Join-Path $data 'error.log'
    $failure = $null
    if ($process.HasExited) { $failure = "fechou sozinho (código $($process.ExitCode))" }
    elseif (Test-Path $log) { $failure = 'registrou um erro' }
    if (-not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
        $process.WaitForExit()
    }
    if (Test-Path $log) { Get-Content $log | Write-Host }
    if ($failure) { throw "$Label`: o SecretSpot $failure." }
    Write-Host "ok    $Label ficou aberto por $Seconds s sem erros"
}

Invoke-Smoke 'Primeira abertura' $null @()

Invoke-Smoke 'Bandeja, quadro travado na tela e janela OBS' @'
<?xml version="1.0"?>
<Settings>
  <Version>6</Version>
  <CatStyle>Board</CatStyle>
  <CatFloating>true</CatFloating>
  <CatLocked>true</CatLocked>
  <CatOpacity>70</CatOpacity>
  <CatKeys><int>87</int><int>65</int><int>83</int><int>68</int><int>32</int><int>38</int></CatKeys>
  <StreamWindow>true</StreamWindow>
  <StreamColor>Magenta</StreamColor>
</Settings>
'@ @('--tray')

Invoke-Smoke 'Gato na tela, solto, com atalho Ctrl + Shift + H' @'
<?xml version="1.0"?>
<Settings>
  <Version>6</Version>
  <CatStyle>Cat</CatStyle>
  <CatFloating>true</CatFloating>
  <CatFloatPlaced>true</CatFloatPlaced>
  <CatFloatX>-4000</CatFloatX>
  <CatFloatY>200</CatFloatY>
  <Shortcut>196680</Shortcut>
</Settings>
'@ @()

Remove-Item $data -Recurse -Force
