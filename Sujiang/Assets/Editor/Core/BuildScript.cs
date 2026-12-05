using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sujiang.EditorTools
{
    /// <summary>
    /// 命令行构建入口。Unity 批处理调用方式：
    /// Unity.exe -quit -batchmode -projectPath &lt;工程路径&gt; -executeMethod Sujiang.EditorTools.BuildScript.BuildWindows
    /// </summary>
    public static class BuildScript
    {
        private const string OutputDir = "Build/Windows";
        private const string OutputExe = "Sujiang.exe";

        [MenuItem("Sujiang/③ 构建 Windows 版本", false, 40)]
        public static void BuildWindows()
        {
            string[] scenes = CollectScenes();

            if (scenes.Length == 0)
            {
                Debug.LogError("[BuildScript] 构建失败：Build Settings 里没有场景。");
                return;
            }

            if (!Directory.Exists(OutputDir)) Directory.CreateDirectory(OutputDir);

            string outputPath = Path.Combine(OutputDir, OutputExe);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[BuildScript] 构建成功：" + outputPath + "，大小 " + report.summary.totalSize + " 字节");
            }
            else
            {
                Debug.LogError("[BuildScript] 构建失败：" + report.summary.result);
            }
        }

        private static string[] CollectScenes()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            string[] result = new string[scenes.Length];

            for (int i = 0; i < scenes.Length; i++)
            {
                result[i] = scenes[i].path;
            }

            return result;
        }
    }
}
