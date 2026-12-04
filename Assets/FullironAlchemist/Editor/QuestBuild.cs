using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fulliron.EditorTools
{
    public static class QuestBuild
    {
        const string OutputDirectory = "Builds/Quest";
        const string OutputName = "FullironAlchemist.apk";

        [MenuItem("Fulliron/Build/Gerar APK para Quest")]
        public static void BuildApk()
        {
            Build(false);
        }

        [MenuItem("Fulliron/Build/Gerar APK e Instalar no Quest")]
        public static void BuildApkAndRun()
        {
            Build(true);
        }

        public static void BuildFromCommandLine()
        {
            Build(false);
        }

        static void Build(bool runOnDevice)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[Fulliron] Nenhuma cena habilitada nas Build Settings.");
                return;
            }

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string outputDirectory = Path.Combine(projectRoot, OutputDirectory);
            Directory.CreateDirectory(outputDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(outputDirectory, OutputName),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = runOnDevice ? BuildOptions.BuildAndRun : BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
                Debug.Log($"[Fulliron] APK gerado em {options.locationPathName} ({summary.totalSize / (1024 * 1024)} MB em {summary.totalTime}).");
            else
                Debug.LogError($"[Fulliron] Build falhou: {summary.result} ({summary.totalErrors} erros).");
        }
    }
}
