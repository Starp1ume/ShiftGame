using System; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static class WindowsBuild
{
    public static void Run()
    {
        string o = Environment.GetEnvironmentVariable("SHIFT_VERIFY_OUT");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = Path.Combine(Application.dataPath, "../WinBuild/ShiftGame.exe"), target = BuildTarget.StandaloneWindows64 });
        File.WriteAllText(Path.Combine(o, "windows.txt"), r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize);
        EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
