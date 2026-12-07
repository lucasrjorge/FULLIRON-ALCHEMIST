using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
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
            Build();
        }

        [MenuItem("Fulliron/Build/Gerar APK e Instalar no Quest")]
        public static void BuildApkAndInstall()
        {
            if (Build())
                InstallAndLaunch();
        }

        public static void BuildFromCommandLine()
        {
            Build();
        }

        static bool Build()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[Fulliron] Nenhuma cena habilitada nas Build Settings.");
                return false;
            }

            var simulator = UnityEngine.Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>();
            if (simulator != null)
                Debug.LogWarning("[Fulliron] XR Interaction Simulator ativo na cena aberta. Ele substitui o HMD real na build; remova-o antes de gerar o APK.");

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string outputDirectory = Path.Combine(projectRoot, OutputDirectory);
            Directory.CreateDirectory(outputDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(outputDirectory, OutputName),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Fulliron] APK gerado em {options.locationPathName} ({summary.totalSize / (1024 * 1024)} MB em {summary.totalTime}).");
                return true;
            }

            Debug.LogError($"[Fulliron] Build falhou: {summary.result} ({summary.totalErrors} erros).");
            return false;
        }

        static void InstallAndLaunch()
        {
            string adb = ResolveAdb();
            if (adb == null)
            {
                Debug.LogError("[Fulliron] adb não encontrado.");
                return;
            }

            string apk = Path.Combine(Path.GetDirectoryName(Application.dataPath), OutputDirectory, OutputName);
            if (!RunAdb(adb, $"install -r \"{apk}\""))
                return;

            string package = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            RunAdb(adb, $"shell monkey -p {package} -c android.intent.category.LAUNCHER 1");
        }

        static string ResolveAdb()
        {
            string editorRoot = Path.GetDirectoryName(Path.GetDirectoryName(EditorApplication.applicationContentsPath));
            string bundled = Path.Combine(editorRoot, "PlaybackEngines", "AndroidPlayer", "SDK", "platform-tools", "adb");
            if (File.Exists(bundled))
                return bundled;

            string userSdk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "Android", "sdk", "platform-tools", "adb");
            return File.Exists(userSdk) ? userSdk : null;
        }

        static bool RunAdb(string adbPath, string arguments)
        {
            var process = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = adbPath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            Debug.Log($"[Fulliron] adb {arguments} -> {output.Trim()} {error.Trim()}");
            return process.ExitCode == 0;
        }
    }
}
