using Fulliron.Alchemy.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fulliron.EditorTools
{
    public static class SalaDeAlquimiaFullBuilder
    {
        const string ScenePath = "Assets/Scenes/SalaDeAlquimia.unity";

        [MenuItem("Fulliron/Prototype/Montar Sala de Alquimia Completa", priority = 2)]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Fulliron", "Saia do Play Mode antes de montar a sala.", "OK");
                return;
            }

            if (EditorApplication.isCompiling)
            {
                EditorUtility.DisplayDialog("Fulliron", "Aguarde a compilação terminar antes de montar a sala.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            try
            {
                Step("Sala base", 0.05f);
                SalaDeAlquimiaBuilder.Integrate();

                Step("Estações e props", 0.18f);
                StationsPropsIntegration.Integrate();

                Step("Mecânicas e dados", 0.34f);
                PrototypeBuilder.IntegrateSalaMechanics();

                Step("Prefabs dos primários", 0.48f);
                ComponentPrefabBuilder.BuildAll();

                Step("Prefabs dos processados", 0.60f);
                ProcessedComponentPrefabBuilder.BuildAll();

                Step("Efeitos das reações", 0.72f);
                ReactionEffectsBuilder.BuildAll();

                Step("VFX dos componentes", 0.78f);
                ComponentVfxIntegration.EnsurePulseAsset();

                Step("Arte, levers e animações", 0.86f);
                SalaArtFixesIntegration.ApplyAll();

                Step("Cena principal", 0.95f);
                MainSceneSetup.SetMainScene();

                AlchemyDataTools.ValidateData();
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log("[Fulliron] Sala de Alquimia completa montada com sucesso.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void Step(string label, float progress)
        {
            EditorUtility.DisplayProgressBar("FULLIRON ALCHEMIST", label, progress);
            Debug.Log($"[Fulliron] Montagem da sala: {label}.");
        }
    }
}
