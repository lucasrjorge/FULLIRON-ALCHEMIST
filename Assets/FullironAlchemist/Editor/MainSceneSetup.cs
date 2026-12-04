using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fulliron.EditorTools
{
    public static class MainSceneSetup
    {
        const string MainScenePath = "Assets/Scenes/SalaDeAlquimia.unity";
        const string LegacyScenePath = "Assets/Scenes/Laboratorium.unity";
        const string TutorialScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Fulliron/Prototype/Definir Sala de Alquimia como Cena Principal")]
        public static void SetMainScene()
        {
            var mainScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
            if (mainScene == null)
            {
                Debug.LogError($"[Fulliron] Cena principal não encontrada: {MainScenePath}.");
                return;
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(scene => scene.path == MainScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));

            for (int i = 0; i < scenes.Count; i++)
            {
                var scene = scenes[i];
                if (scene.path == TutorialScenePath)
                    scene.enabled = false;
                if (scene.path == LegacyScenePath)
                    scene.enabled = true;
                scenes[i] = scene;
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            EditorSceneManager.playModeStartScene = mainScene;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Fulliron] Sala de Alquimia definida como cena principal (build index 0 e Play Mode).");
        }
    }
}
