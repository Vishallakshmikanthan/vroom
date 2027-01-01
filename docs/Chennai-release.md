# Chennai release builds

Install Git LFS before cloning, or run `git lfs pull` before opening the project. Install Unity 6000.3.29f1 with Windows, Android (SDK, NDK and OpenJDK) and WebGL support.

Run the editor in batch mode from the repository root. Wait for each build to finish before using the same project again.

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
& $unity -batchmode -quit -nographics -projectPath "$PWD\VroomUnity" -buildTarget Win64 -executeMethod ChennaiBuilder.Build -logFile "$PWD\windows.log"
& $unity -batchmode -quit -nographics -projectPath "$PWD\VroomUnity" -buildTarget Android -executeMethod ChennaiBuilder.Android -logFile "$PWD\android.log"
python tools/chennai/check_package.py VroomUnity/Builds/Vroom-Chennai.apk
```

Keep the executable, DLLs and data folders inside `VroomUnity/Builds/ChennaiMetro` together. Exclude Burst debug files from distribution. The APK targets ARM64 phones in landscape and uses Unity's local debug signing by default. The first launch extracts city files to app cache. Allow about 3 GB free for installation and extraction.

For WebGL, copy Assets, Packages and ProjectSettings to a fresh project under `.local/WebRelease`. The compact fleet retains 72 imports, including all three cars in the trailer.

```powershell
$web = "$PWD\.local\WebRelease"
python tools/chennai/web_fleet.py $web
& $unity -batchmode -quit -nographics -projectPath $web -buildTarget WebGL -executeMethod ChennaiBuilder.Web -logFile "$PWD\web.log"
python tools/chennai/check_package.py "$web\Builds\Web"
python -m http.server 8080 --bind 127.0.0.1 --directory "$web\Builds\Web"
```

Open http://127.0.0.1:8080/ in a desktop WebGL 2 browser. Serve the whole Web directory over HTTP(S), with application/wasm for WASM. Leave .gz model packs as raw files without a Content-Encoding header. The game decompresses them itself. The city download is several hundred MB. Browser settings may mute or skip automatic video playback.

## Recutting the trailer

Launch the Windows player with `-chennaiFilm <absolute-output-directory>` to record 432 numbered JPEG frames. The sequence uses the vehicle catalogue, physics, traffic and city cameras with a fixed timestep. Traffic can differ between runs. The game exits after the last shot. To reuse the soundtrack, extract it from the released MP4 before encoding.

```powershell
ffmpeg -i VroomUnity/Assets/StreamingAssets/Chennai.mp4 -vn .local/score.wav
./tools/chennai/trailer.ps1 .local/frames-release .local/score.wav
```

The encode requires FFmpeg with libx264 and drawtext. Rebuild the players after changing the MP4.
