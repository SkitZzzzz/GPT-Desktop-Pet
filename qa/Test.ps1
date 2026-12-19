param([string]$Part='all',[string]$Mode='poses',[string]$Angles='',[string]$Set='',[string]$File='')
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
    $fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
    $refs=@('WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','System.Xaml','System.Drawing','System.Windows.Forms','System.Web.Extensions')|ForEach-Object {"/r:$fx\$_.dll"}
    $f=$Part.ToLower().Replace(',','_')
    if($f -notmatch '^[a-z_]+$'){throw 'Invalid module'}
    $root=if($f -eq 'all'){'..\Frostwing'}else{"$f\Frostwing"}
    New-Item -ItemType Directory -Path $f -Force |Out-Null
    if(!(Test-Path "$root\Frostwing.moc3")){throw 'Missing model'}
    $src=@(Get-ChildItem ..\app\*.cs | Where-Object {$_.BaseName -notin 'Companion','AssemblyInfo','PetMenu'} |ForEach-Object {$_.FullName})
    $resources=@(Get-ChildItem $root -Recurse -File |Where-Object {$_.Extension -in '.moc3','.png','.json'}|ForEach-Object {"/resource:$($_.FullName),$($_.Name)"})
    $resources+=@('/resource:..\art\HatchHeads.png,HatchHeads.png','/resource:..\art\HatchBody.png,HatchBody.png')
    & "$fx\csc.exe" /nologo /codepage:65001 /optimize+ /platform:anycpu "/out:$f\Review.exe" @refs @resources @src Review.cs
    if($LASTEXITCODE -ne 0){throw 'Failed to compile'}
    Push-Location $f
    try{
        & ".\Review.exe" "$Mode" "a$Angles" "p$Set" "f$File"
        if($LASTEXITCODE -ne 0){throw 'Review failed'}
    }finally{Pop-Location}
}finally{Pop-Location}
