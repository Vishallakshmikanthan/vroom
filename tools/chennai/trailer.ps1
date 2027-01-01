param([Parameter(Mandatory)] [string]$Frames,[Parameter(Mandatory)] [string]$Score)
$ErrorActionPreference="Stop"
$display="VroomUnity/Assets/Meridian/Resources/Display.ttf"
$label="VroomUnity/Assets/Meridian/Resources/Label.ttf"
$filters=@(
  "eq=gamma=1.09:saturation=1.14",
  "drawbox=color=0xffe8c3@0.36:t=fill:enable='eq(n,36)+eq(n,108)+eq(n,252)'",
  "drawbox=color=0xffe8c3@0.15:t=fill:enable='eq(n,37)+eq(n,109)+eq(n,253)'",
  "drawbox=color=0x071017@0.70:t=fill:enable='eq(n,191)+eq(n,323)'",
  "drawbox=x=105:y=872:w=9:h=80:color=0x69ffdc:t=fill:enable='between(n,4,34)+between(n,110,142)+between(n,254,298)'",
  "drawtext=fontfile=${display}:text='BMW M4 COMPETITION':fontsize=62:fontcolor=0xfff8e9:shadowx=2:shadowy=3:shadowcolor=black@0.75:x='140+min(0,n-8)*12':y=890:enable='between(n,4,34)'",
  "drawtext=fontfile=${display}:text='AUDI R8':fontsize=62:fontcolor=0xfff8e9:shadowx=2:shadowy=3:shadowcolor=black@0.75:x='140+min(0,n-114)*12':y=890:enable='between(n,110,142)'",
  "drawtext=fontfile=${display}:text='LAMBORGHINI REVUELTO':fontsize=62:fontcolor=0xfff8e9:shadowx=2:shadowy=3:shadowcolor=black@0.75:x='140+min(0,n-258)*12':y=890:enable='between(n,254,298)'",
  "drawbox=color=0x071017@0.56:t=fill:enable='gte(n,384)'",
  "drawtext=fontfile=${display}:text=VROOM:fontsize=240:fontcolor=0xfff8e9:x='(w-tw)/2-14*pow(max(0,388-n),2)':y=388:enable='gte(n,384)'",
  "drawtext=fontfile=${label}:text='C H E N N A I':fontsize=60:fontcolor=0x69ffdc:x=(w-tw)/2:y=638:enable='gte(n,388)'",
  "fade=out:s=424:n=8"
)
& ffmpeg -v error -y -framerate 30 -i "$Frames/%04d.jpg" -i $Score -vf ($filters -join ',') -c:v libx264 -threads 8 -preset veryfast -crf 20 -pix_fmt yuv420p -profile:v high -level 4.1 -movflags +faststart -c:a aac -b:a 192k -af "afade=t=out:st=14.1:d=0.3" -t 14.4 VroomUnity/Assets/StreamingAssets/Chennai.mp4
if($LASTEXITCODE){throw "Trailer encode failed"}
