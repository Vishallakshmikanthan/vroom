using UnityEditor;
using UnityEditor.Build.Reporting;

public static class ChennaiStudyBuild {
    [MenuItem("Vroom/Build Chennai profiling player")]
    public static void Build(){
        bool previous=PlayerSettings.enableFrameTimingStats;
        try {
            PlayerSettings.enableFrameTimingStats=true;
            var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Chennai.unity"},
                "Builds/Study/Chennai.exe",BuildTarget.StandaloneWindows64,BuildOptions.Development);
            if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception(report.summary.result.ToString());
        } finally { PlayerSettings.enableFrameTimingStats=previous; }
    }
}
