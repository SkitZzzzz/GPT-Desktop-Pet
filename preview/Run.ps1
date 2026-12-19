param(
    [switch]$ContactOnly,
    [switch]$Sheet,
    [string]$Project=(Join-Path $PSScriptRoot '..')
)
$ErrorActionPreference='Stop'
$Project=(Resolve-Path -LiteralPath $Project).Path
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
    if (-not (Test-Path -LiteralPath "$fx\csc.exe")) { $fx="$env:SystemRoot\Microsoft.NET\Framework\v4.0.30319" }
    $refs=@('WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','System.Xaml','System.Drawing','System.Windows.Forms','System.Web.Extensions') |
        ForEach-Object { "/r:$fx\$_.dll" }
    $resources=@(Get-ChildItem -LiteralPath (Join-Path $Project 'Frostwing') -Recurse -File |
        Where-Object { $_.Extension -in '.moc3','.png','.json' } |
        ForEach-Object { "/resource:$($_.FullName),$($_.Name)" })
    $source=@(Get-ChildItem -LiteralPath (Join-Path $Project 'app') -File -Filter '*.cs' |
        Where-Object { $_.BaseName -notin 'Companion','PetMenu','AssemblyInfo' } |
        ForEach-Object { $_.FullName })
    & "$fx\csc.exe" /nologo /codepage:65001 /optimize+ /platform:anycpu /out:ShowWalk.exe /main:Frostwing.ShowWalk @refs @resources @source ShowWalk.cs Views.cs
    if($LASTEXITCODE -ne 0){throw 'Walk preview build failed.'}
    if($Sheet){ & .\ShowWalk.exe sheet } elseif($ContactOnly){ & .\ShowWalk.exe contact } else { & .\ShowWalk.exe }
    if($LASTEXITCODE -ne 0){throw 'Walk preview render failed.'}
} finally {Pop-Location}
