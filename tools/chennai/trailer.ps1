param([Parameter(Mandatory)] [string]$Frames,[Parameter(Mandatory)] [string]$Score)
$ErrorActionPreference="Stop"
$display="VroomUnity/Assets/Meridian/Resources/Display.ttf"
$label="VroomUnity/Assets/Meridian/Resources/Label.ttf"
$filters=@(
  "eq=gamma=1.09:saturation=1.14",
  "drawbox=color=0xffe8c3@0.36:t=fill:enable='eq(n,36)+eq(n,144)+eq(n,288)'",
  "drawbox=color=0xffe8c3@0.15:t=fill:enable='eq(n,37)+eq(n,145)+eq(n,289)'",
  "drawbox=color=0x071017@0.70:t=fill:enable='eq(n,239)+eq(n,359)'",
  "drawbox=color=0x071017@0.56:t=fill:enable='gte(n,384)'",
  "drawtext=fontfile=${display}:text=VROOM:fontsize=240:fontcolor=0xfff8e9:x='(w-tw)/2-14*pow(max(0,388-n),2)':y=388:enable='gte(n,384)'",
  "drawtext=fontfile=${label}:text='C H E N N A I':fontsize=60:fontcolor=0x69ffdc:x=(w-tw)/2:y=638:enable='gte(n,388)'",
  "fade=out:s=424:n=8"
)
& ffmpeg -v error -y -framerate 30 -i "$Frames/%04d.jpg" -i $Score -vf ($filters -join ',') -c:v libx264 -threads 8 -preset veryfast -crf 17 -pix_fmt yuv420p -profile:v high -level 4.1 -movflags +faststart -c:a aac -b:a 192k -af "afade=t=out:st=14.1:d=0.3" -t 14.4 VroomUnity/Assets/StreamingAssets/Chennai.mp4
if($LASTEXITCODE){throw "Trailer encode failed"}
