using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// POLISH (WebGL build test), editor only.
/// Tools > Polish > WebGL Test Build: builds the game for WebGL into Builds/WebGL-Test (that folder is
/// ignored by git and is separate from your own WebGL_File build), starts Unity's local web server and
/// opens it in the browser. A short summary is written to Temp/PolishWebGL.txt.
/// </summary>
public static class PolishBuildTest
{
    [MenuItem("Tools/Polish/WebGL Test Build")]
    public static void BuildWebGL()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Builds/WebGL-Test",
            target = BuildTarget.WebGL,
            options = BuildOptions.AutoRunPlayer,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary s = report.summary;
        string text = "result: " + s.result
                      + "\nscenes: " + string.Join(", ", scenes)
                      + "\nsize: " + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB"
                      + "\ntime: " + s.totalTime
                      + "\nerrors: " + s.totalErrors + "  warnings: " + s.totalWarnings
                      + "\noutput: " + s.outputPath;
        foreach (var step in report.steps)
            foreach (var msg in step.messages)
                if (msg.type == LogType.Error || msg.type == LogType.Exception)
                    text += "\nERROR in " + step.name + ": " + msg.content;

        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/PolishWebGL.txt", text);
        Debug.Log("[Polish] WebGL test build: " + s.result + " (" + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " + s.totalTime + ").");
    }
}
