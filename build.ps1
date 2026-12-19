param([switch]$QA,[switch]$Quick,[switch]$FreshHook)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
    if (-not (Test-Path -LiteralPath "$fx\csc.exe")) { $fx="$env:SystemRoot\Microsoft.NET\Framework\v4.0.30319" }
    $refs=@('WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','System.Xaml','System.Drawing','System.Windows.Forms','System.Web.Extensions') |
        ForEach-Object { "/r:$fx\$_.dll" }
    $resources=@('Frostwing.moc3','textures\atlas0.png','textures\atlas1.png','textures\atlas2.png','textures\atlas3.png','motions\Breathe.motion3.json') |
        ForEach-Object { "/resource:Frostwing\$_,$([System.IO.Path]::GetFileName($_))" }
    $resources+=@('/resource:art\HatchHeads.png,HatchHeads.png','/resource:art\HatchBody.png,HatchBody.png')
    $app=@(Get-ChildItem -LiteralPath .\app -Filter '*.cs' -File | Where-Object { $_.BaseName -notin 'Companion','PetMenu','AssemblyInfo' } | ForEach-Object { $_.FullName })
    $common=@('/nologo','/codepage:65001','/optimize+','/platform:anycpu') + $refs + $resources + $app
    New-Item -ItemType Directory -Force -Path 'bin' | Out-Null
    # Short-lived stdin reader for Codex. Ship it as an embedded resource so the
    # portable desktop app stays a single file. Only explicit registration extracts it.
    $wire=@('app\WorkKind.cs','app\HookEvent.cs','bridge\HookMain.cs')
    $hookResource='/resource:bin\Frostwing.Hook.exe,Frostwing.Hook.exe'
    $helper=@('/nologo','/warn:4','/codepage:65001','/optimize+','/platform:anycpu','/r:System.Runtime.Serialization.dll')
    # The Framework compiler embeds a build ID. Do not invalidate a user's
    # review for every art-only iteration when the helper inputs are identical.
    $fingerprint=(@($wire | ForEach-Object { (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash }) -join '.')
    $bridgePath='bin\Frostwing.Hook.exe'
    $stamp='bin\hook-build.txt'
    $current=$false
    if (!$FreshHook -and (Test-Path -LiteralPath $stamp) -and (Test-Path -LiteralPath $bridgePath)) {
        $expected=$fingerprint+'.'+(Get-FileHash -LiteralPath $bridgePath -Algorithm SHA256).Hash
        $current=(Get-Content -Raw -LiteralPath $stamp).Trim() -ceq $expected
    }
    if (!$current) {
        & "$fx\csc.exe" @helper /target:exe "/out:$bridgePath" @wire
        if ($LASTEXITCODE -ne 0) { throw 'Codex hook build failed' }
        Set-Content -LiteralPath $stamp -Encoding ASCII -Value ($fingerprint+'.'+(Get-FileHash -LiteralPath $bridgePath -Algorithm SHA256).Hash)
    }
    function Invoke-FrostCheck([string]$folder,[string]$name,[string]$mode){
        Push-Location $folder
        try {
            $local=@($common | ForEach-Object { $_.Replace('/resource:Frostwing','/resource:..\Frostwing').Replace('/resource:art\','/resource:..\art\') })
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
        & "$fx\csc.exe" @helper /target:exe /main:Frostwing.HookCheck /out:bin\HookCheck.exe @wire app\HookServer.cs checks\HookCheck.cs
        if ($LASTEXITCODE -ne 0) { throw 'Hook tests did not build' }
        & .\bin\HookCheck.exe --stress
        if ($LASTEXITCODE -ne 0) { throw 'Hook tests failed' }
        & "$fx\csc.exe" /main:Frostwing.HatchTest /out:bin\HatchTest.exe @common checks\HatchTest.cs
        if ($LASTEXITCODE -ne 0) { throw 'Flight tests did not build' }
        & .\bin\HatchTest.exe
        if ($LASTEXITCODE -ne 0) { throw 'Flight tests failed' }
        & "$fx\csc.exe" /main:Frostwing.GreetingTest /out:bin\GreetingTest.exe @common checks\GreetingTest.cs
        if ($LASTEXITCODE -ne 0) { throw 'Greeting tests did not build' }
        & .\bin\GreetingTest.exe
        if ($LASTEXITCODE -ne 0) { throw 'Greeting tests failed' }
        & "$fx\csc.exe" /main:Frostwing.ContinuityTest /out:bin\ContinuityTest.exe @common checks\ContinuityTest.cs
        if ($LASTEXITCODE -ne 0) { throw 'Hand motion tests did not build' }
        & .\bin\ContinuityTest.exe
        if ($LASTEXITCODE -ne 0) { throw 'Hand motion tests failed' }
        & "$fx\csc.exe" /main:Frostwing.LinkCheck /out:bin\LinkCheck.exe @common $hookResource checks\LinkCheck.cs
        if ($LASTEXITCODE -ne 0) { throw 'Integration tests did not build' }
        & .\bin\LinkCheck.exe
        if ($LASTEXITCODE -ne 0) { throw 'Integration tests failed' }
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
    & "$fx\csc.exe" /target:winexe "/out:$exe" /win32icon:app\Frost.ico @common $hookResource $entry app\PetMenu.cs app\AssemblyInfo.cs
    if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed' }
    Get-Item -LiteralPath $exe | Select-Object FullName,Length
} finally {Pop-Location}
