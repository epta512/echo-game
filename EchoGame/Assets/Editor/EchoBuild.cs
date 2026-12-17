using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public static class EchoBuild
{
    [MenuItem("ЭХО/Сборка/macOS")]
    public static void Mac() => Build(BuildTarget.StandaloneOSX, "macOS/Echo.app");
    [MenuItem("ЭХО/Сборка/Windows")]
    public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Windows/Echo/Echo.exe");
    public static void Profile() => Build(BuildTarget.StandaloneOSX, "Profile/Echo.app", BuildOptions.Development);

    static void Build(BuildTarget target, string path, BuildOptions options = BuildOptions.None)
    {
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds", path));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s => s.enabled)
            .Select(s => s.path).ToArray(), output, target, options);
        var result = report.summary;
        Debug.Log($"ECHO {target} {result.result} {result.totalErrors} errors, {result.totalWarnings} warnings: {output}");
        if (result.result != BuildResult.Succeeded) throw new UnityEditor.Build.BuildFailedException(output);
    }
}
