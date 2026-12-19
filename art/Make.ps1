param([ValidateSet('All','Head','Wings','Dress','Mane','Proof')][string]$Part='All')
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
    $fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
    $refs=@('WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','System.Xaml','System.Drawing','System.Windows.Forms') | ForEach-Object { "/r:$fx\$_.dll" }
    $names=@('Dress','Mane','Wings','Head')
    if($Part -ne 'All'){$names=@($Part.Substring(0,1).ToUpper()+$Part.Substring(1).ToLower())}
    foreach($name in $names) {
        $src=@('Common.cs')
        if($name -ne 'Proof'){$src+=("$name.cs")}
        & "$fx\csc.exe" /nologo /codepage:65001 /optimize+ /debug:pdbonly /main:Frostwing.Studio "/out:Bind$name.exe" @refs @src
        if($LASTEXITCODE -ne 0){throw "Compile error in $name"}
        & ".\Bind$name.exe" "$name"
        if($LASTEXITCODE -ne 0){throw "Artwork error in $name"}
    }
}finally{Pop-Location}
