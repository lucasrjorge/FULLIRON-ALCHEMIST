using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Fulliron.EditorTools
{
    public static class UrpGlobalSettingsFix
    {
        const string AssetPath = "Assets/Settings/Project Configuration/UniversalRenderPipelineGlobalSettings.asset";

        [MenuItem("Fulliron/Manutencao/Corrigir versao do URP Global Settings")]
        public static void Fix()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetPath);
            if (asset == null)
            {
                Debug.LogError($"[Fulliron] URP Global Settings não encontrado em {AssetPath}.");
                return;
            }

            var type = asset.GetType();
            var versionField = type.GetField("m_AssetVersion", BindingFlags.Instance | BindingFlags.NonPublic);
            var lastVersionField = type.GetField("k_LastVersion", BindingFlags.Static | BindingFlags.NonPublic);
            if (versionField == null || lastVersionField == null)
            {
                Debug.LogError("[Fulliron] Campos de versão do URP Global Settings não encontrados.");
                return;
            }

            int lastVersion = (int)lastVersionField.GetValue(null);
            int currentVersion = (int)versionField.GetValue(asset);

            if (currentVersion == lastVersion)
            {
                Debug.Log($"[Fulliron] URP Global Settings já está na versão {lastVersion}.");
                return;
            }

            if (currentVersion < lastVersion)
            {
                Debug.LogWarning($"[Fulliron] URP Global Settings está na versão {currentVersion} e o pacote espera {lastVersion}. Abra Project Settings > Graphics para o Unity migrar o asset.");
                return;
            }

            versionField.SetValue(asset, lastVersion);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Fulliron] URP Global Settings ajustado da versão {currentVersion} para {lastVersion}.");
        }
    }
}
