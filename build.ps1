param([switch]$QA,[switch]$Quick)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
    if (-not (Test-Path -LiteralPath "$fx\csc.exe")) { $fx="$env:SystemRoot\Microsoft.NET\Framework\v4.0.30319" }
    $refs=@('WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','System.Xaml','System.Drawing','System.Windows.Forms','System.Web.Extensions') |
        ForEach-Object { "/r:$fx\$_.dll" }
    $resources=@('Frostwing.moc3','textures\atlas0.png','textures\atlas1.png','textures\atlas2.png','textures\atlas3.png','motions\Breathe.motion3.json') |
        ForEach-Object { "/resource:Frostwing\$_,$([System.IO.Path]::GetFileName($_))" }
    $app=@(Get-ChildItem -LiteralPath .\app -Filter '*.cs' -File | Where-Object { $_.BaseName -notin 'Companion','PetMenu','AssemblyInfo' } | ForEach-Object { $_.FullName })
    $common=@('/nologo','/codepage:65001','/optimize+','/platform:anycpu') + $refs + $resources + $app
    New-Item -ItemType Directory -Force -Path 'bin' | Out-Null
    function Invoke-FrostCheck([string]$folder,[string]$name,[string]$mode){
        Push-Location $folder
        try {
            $local=@($common | ForEach-Object { $_.Replace('/resource:Frostwing','/resource:..\Frostwing') })
            & "$fx\csc.exe" "/out:$name.exe" @local "$name.cs"
            if($LASTEXITCODE -ne 0){throw "Build error in $name"}
            if ($mode) { & ".\$name.exe" $mode } else { & ".\$name.exe" }
            if($LASTEXITCODE -ne 0){throw "Check failed in $name"}
        } finally {Pop-Location}
    }
    if(-not $Quick){
        & "$fx\csc.exe" /out:checks\Inspect.exe @common checks\Inspect.cs
        if ($LASTEXITCODE -ne 0) { throw 'Interaction test build failed' }
        & .\checks\Inspect.exe
        if ($LASTEXITCODE -ne 0) { throw 'Interaction test failed' }
    }
    if ($QA) {
        & "$fx\csc.exe" /out:checks\Surface.exe /main:Frostwing.Surface @common checks\Surface.cs app\PetMenu.cs
        if($LASTEXITCODE -ne 0){throw 'Surface test build failed'}
        & .\checks\Surface.exe
        if($LASTEXITCODE -ne 0){throw 'Surface validation failed'}
        Invoke-FrostCheck 'checks' 'ModelTest' 'cross-runtime.tsv'
        Invoke-FrostCheck 'checks' 'Silhouette' ''
        & .\qa\Test.ps1 -Mode geometry
        & .\qa\Test.ps1 -Mode key
        & .\qa\Test.ps1 -Mode mini
    }
    $entry='app\Companion.cs'
    $exe='bin\白龙助手.exe'
    & "$fx\csc.exe" /target:winexe "/out:$exe" /win32icon:app\Frost.ico @common $entry app\PetMenu.cs app\AssemblyInfo.cs
    if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed' }
    Get-Item -LiteralPath $exe | Select-Object FullName,Length
} finally {Pop-Location}
