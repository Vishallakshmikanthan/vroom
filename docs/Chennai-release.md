# Chennai release builds

Install Git LFS before cloning, or run `git lfs pull` before opening the project. Install Unity 6000.3.29f1 with Windows, Android (SDK, NDK and OpenJDK) and WebGL support.

Run the editor in batch mode from the repository root. Wait for each build to finish before using the same project again.

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
& $unity -batchmode -quit -nographics -projectPath "$PWD\VroomUnity" -buildTarget Win64 -executeMethod ChennaiBuilder.Build -logFile "$PWD\windows.log"
& $unity -batchmode -quit -nographics -projectPath "$PWD\VroomUnity" -buildTarget Android -executeMethod ChennaiBuilder.Android -logFile "$PWD\android.log"
$tools = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\36.0.0"
python tools/chennai/package_android.py VroomUnity/Builds/Vroom-Chennai.apk VroomUnity/Builds/Chennai-Android.apk $tools
```

Keep the executable, DLLs and data folders inside `VroomUnity/Builds/ChennaiMetro` together. Exclude Burst debug files from distribution.

Install the **final** `Chennai-Android.apk`. Android packaging expands the gzipped city models and drops their extensions. The Python step restores the original compressed assets, aligns the APK, signs it with the local Android debug key and checks the signature and city files. This is a sideload build for ARM64 phones in landscape. The first launch extracts city files to app cache. Allow about 3 GB free for installation and extraction.

For WebGL, copy Assets, Packages and ProjectSettings to a fresh project under `.local/WebRelease`. The compact fleet retains 72 imports, including all three cars in the trailer.

```powershell
$web = "$PWD\.local\WebRelease"
python tools/chennai/web_fleet.py $web
& $unity -batchmode -quit -nographics -projectPath $web -buildTarget WebGL -executeMethod ChennaiBuilder.Web -logFile "$PWD\web.log"
Copy-Item tools/chennai/web.html "$web\Builds\Web\index.html" -Force
Copy-Item VroomUnity/Assets/Resources/Vroom.png "$web\Builds\Web\Vroom.png" -Force
python tools/chennai/check_package.py "$web\Builds\Web"
python -m http.server 8080 --bind 127.0.0.1 --directory "$web\Builds\Web"
```

Open http://127.0.0.1:8080/ in a desktop WebGL 2 browser. Serve the whole Web directory over HTTP(S), with application/wasm for WASM. Leave .gz model packs as raw files without a Content-Encoding header. The game decompresses them itself. The city download is several hundred MB. Browser settings may mute or skip automatic video playback.

## Vercel hosting

[Play online](https://vroom-chennai.vercel.app/play/) or [open the launch site](https://vroom-chennai.vercel.app/). Click **Start game** to load Unity. Use a desktop WebGL 2 browser with hardware acceleration. Allow about 350 MB for the first load. The website and player are served from the same Vercel project.

The Vercel project root is `site/`. The build script verifies the WebGL release ZIP against its SHA-256 digest, extracts the Unity files and compresses the WASM, data and binary city files. The browser decodes those files using the response headers in `site/vercel.json`. The game handles its own three gzip packs. To self-host with a basic HTTP server, use the original WebGL ZIP.

To check packaging locally, run `python build.py /path/to/Vroom-Chennai-WebGL.zip` from `site/`. For a new release, update the URL, checksum and versioned asset path together in `build.py`, `vercel.json` and `player.html`. Versioned game files have a one-year immutable cache. The CLI upload excludes the gallery. The builder restores it from a pinned Git commit and checks its contents before publishing. When updating the gallery, refresh the media commit and digest or remove the `media/` exclusion from `.vercelignore` to include local assets.

## Recutting the trailer

Launch the Windows player with `-chennaiFilm <absolute-output-directory>` to record numbered JPEGs in one folder per shot. The sequence uses the vehicle catalogue, physics, traffic and city cameras with a fixed timestep. Traffic can differ between runs. The game exits after the last shot.

For the showroom sequence, run the Windows player in a visible window at 1920×1080 with `-chennaiCollection <absolute-output-directory>/collection`. The game selects all 236 rows in the BMW showroom and records the rendered interface. Use the same output root as the road shots.

The bundled 46.7-second film is ready to play. Recutting it requires the locally supplied 28-second Aeroplane clip and the two recordings credited in [EngineCredits.txt](../VroomUnity/Assets/StreamingAssets/EngineCredits.txt). These raw inputs are separate from the source tree. Confirm rights for the intended use before distributing a recut.

```powershell
python -m pip install opencv-python Pillow numpy
python tools/chennai/trailer.py .local/cinema "Aeroplane Song.mp3" .local/V8.mp3 .local/accel.mp3 VroomUnity/Assets/StreamingAssets/Chennai.mp4
```

The edit uses a filtered lead-in, then aligns the fast cuts to the kick at 140 BPM. For a different cue, adjust the timing and audio mix in the script. FFmpeg with libx264 must be on PATH. Rebuild the players after changing the MP4.

## Touch regression test

Run the Windows game in a visible window with `-screen-fullscreen 0 -screen-width 1584 -screen-height 720 -chennaiLite -chennaiTouchTest <absolute-output-directory>`. It injects touch events through Unity’s Input System, saves screenshots of each interaction and logs `TOUCH FAILURES 0` on success. The menus require the rendered GUI pass. Also check landscape safe areas and the native search keyboard on an Android device.
