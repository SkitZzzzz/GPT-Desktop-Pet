param(
    [Parameter(Mandatory=$true,Position=0)][string]$Frames,
    [Parameter(Position=1)][string]$Output=(Join-Path $PSScriptRoot 'Frostwing.mp4'),
    [ValidateRange(1,120)][int]$Fps=60,
    [int]$Expected=0,
    [ValidateRange(1,35)][int]$Crf=13
)
$ErrorActionPreference='Stop'
$encoder=Join-Path $PSScriptRoot 'ffmpeg.exe'
if(-not (Test-Path -LiteralPath $encoder -PathType Leaf)){
    $encoder=(Get-Command ffmpeg -CommandType Application -ErrorAction Stop).Source
}
$folder=(Get-Item -LiteralPath $Frames).FullName
$target=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if([IO.Path]::GetExtension($target) -ne '.mp4'){throw 'Output must be an MP4 path.'}
if(-not [IO.Directory]::Exists([IO.Path]::GetDirectoryName($target))){throw "No output folder for $target"}
$files=@(Get-ChildItem -LiteralPath $folder -File -Filter '*.png' | Where-Object { $_.BaseName -match '^[0-9]{3,}$' } | Sort-Object { [int]$_.BaseName })
$count=$files.Count
if($count -eq 0){throw 'No input frames found.'}
if($Expected -gt 0 -and $Expected -ne $count){throw "Expected $Expected images, got $count."}
for($i=0;$i -lt $count;$i++){
    $want=$i.ToString('000')+'.png'
    if($files[$i].Name -ne $want -or $files[$i].Length -lt 32){throw "Missing or empty frame $want"}
}
$pattern=Join-Path $folder '%03d.png'
$filter='scale=in_range=full:out_range=tv:out_color_matrix=bt709:flags=lanczos+accurate_rnd+full_chroma_int,format=yuv420p,setsar=1'
$params=@(
    '-hide_banner','-loglevel','error','-nostdin','-y','-xerror',
    '-framerate',$Fps,'-start_number',0,'-i',$pattern,'-frames:v',$count,'-map','0:v:0','-an',
    '-vf',$filter,'-color_range','tv','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709',
    '-c:v','libx264','-preset','slow','-crf',$Crf,'-profile:v','high','-pix_fmt','yuv420p',
    '-g',(2*$Fps),'-fps_mode','cfr','-movflags','+faststart','-video_track_timescale',60000,$target
)
& $encoder @params
if($LASTEXITCODE -ne 0){throw "Encoding failed ($LASTEXITCODE)"}
$stats=@(& $encoder -hide_banner -loglevel error -nostdin -xerror -i $target -an -map '0:v:0' -progress 'pipe:1' -f null '-')
if($LASTEXITCODE -ne 0){throw 'The encoded stream could not be decoded.'}
$last=$stats | Where-Object {$_ -match '^frame='} | Select-Object -Last 1
if(-not $last -or [int]$last.Substring(6) -ne $count){throw "Decode verification failed, expected $count, found $last."}
[pscustomobject]@{
   Video=$target
   Codec='H.264 High, BT.709, yuv420p, fast start'
   CheckedFrames=$count
   FramesPerSecond=$Fps
   DurationSeconds=[Math]::Round($count/[double]$Fps,3)
   Bytes=(Get-Item -LiteralPath $target).Length
}
