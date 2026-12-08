using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;

namespace Fulliron.Alchemy.Editor
{
    public static class ComponentVfxIntegration
    {
        const string Folder = "Assets/FullironAlchemist/Resources/VFX";
        const string AssetPath = Folder + "/Comp_StatePulse.vfx";
        const string TemplateRelativePath = "/Editor/Templates/03_Simple_Burst.vfx";

        [MenuItem("Fulliron/Prototype/Construir VFX dos Componentes", priority = 6)]
        public static void EnsurePulseAsset()
        {
            if (AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(AssetPath) != null)
            {
                AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[Fulliron] VFX de estado reimportado: " + AssetPath);
                return;
            }

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(VisualEffectAsset).Assembly);
            if (package == null)
            {
                Debug.LogError("[Fulliron] Pacote Visual Effect Graph não encontrado. Adicione com.unity.visualeffectgraph.");
                return;
            }

            string source = package.resolvedPath + TemplateRelativePath;
            if (!File.Exists(source))
            {
                Debug.LogError("[Fulliron] Template VFX não encontrado em " + source);
                return;
            }

            Directory.CreateDirectory(Folder);
            string text = File.ReadAllText(source);
            text = text.Replace("m_Name: 03_Simple_Burst", "m_Name: Comp_StatePulse");
            text = text.Replace("m_SerializableObject: 128", "m_SerializableObject: 48");
            text = ReplaceGradientWithGold(text);
            File.WriteAllText(AssetPath, text);
            AssetDatabase.ImportAsset(AssetPath);

            Debug.Log("[Fulliron] VFX de pulso dourado criado em " + AssetPath);
        }

        [MenuItem("Fulliron/Prototype/Validar VFX dos Componentes", priority = 7)]
        public static void ValidatePulseAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(AssetPath);
            if (asset == null)
                Debug.LogError("[Fulliron] VFX de pulso ausente em " + AssetPath);
            else
                Debug.Log("[Fulliron] VFX de pulso ok: " + AssetPath);
        }

        static string ReplaceGradientWithGold(string text)
        {
            const string oldGradient =
                "{\"colorKeys\":[{\"color\":{\"r\":0.973445475101471,\"g\":0.5209956765174866,\"b\":0.0021246890537440778,\"a\":1.0},\"time\":0.5000076293945313},{\"color\":{\"r\":0.2158605307340622,\"g\":0.6866854429244995,\"b\":1.0,\"a\":1.0},\"time\":0.5020981431007385}],\"alphaKeys\":[{\"alpha\":1.0,\"time\":0.0},{\"alpha\":1.0,\"time\":0.800000011920929},{\"alpha\":0.0,\"time\":1.0}],\"gradientMode\":0}";
            const string goldGradient =
                "{\"colorKeys\":[{\"color\":{\"r\":1.0,\"g\":0.72,\"b\":0.12,\"a\":1.0},\"time\":0.0},{\"color\":{\"r\":1.0,\"g\":0.9,\"b\":0.45,\"a\":1.0},\"time\":0.5},{\"color\":{\"r\":1.0,\"g\":0.65,\"b\":0.05,\"a\":1.0},\"time\":1.0}],\"alphaKeys\":[{\"alpha\":1.0,\"time\":0.0},{\"alpha\":0.9,\"time\":0.7},{\"alpha\":0.0,\"time\":1.0}],\"gradientMode\":0}";
            return text.Replace(oldGradient, goldGradient);
        }
    }
}
