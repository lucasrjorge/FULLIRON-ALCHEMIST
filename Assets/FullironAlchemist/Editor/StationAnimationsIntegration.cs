using Fulliron.Alchemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fulliron.Alchemy.Editor
{
    public static class StationAnimationsIntegration
    {
        const string ScenePath = "Assets/Scenes/SalaDeAlquimia.unity";
        const string AnimationsRootName = "Animacoes_SalaDeAlquimia";
        const string MechanicsRootName = "Mecanicas_SalaDeAlquimia";

        [MenuItem("Fulliron/Prototype/Adicionar Animações das Estações", priority = 4)]
        public static void Integrate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldRoot = GameObject.Find(AnimationsRootName);
            if (oldRoot != null)
                Object.DestroyImmediate(oldRoot);

            var animationsRoot = new GameObject(AnimationsRootName);
            var calcArt = GameObject.Find("CalcinationStation");
            var dissArt = GameObject.Find("DissolutioStation");
            var sublArt = GameObject.Find("SublimationTable");
            if (calcArt == null || dissArt == null || sublArt == null)
            {
                Debug.LogError("[Fulliron] Estações de arte não encontradas na cena.");
                return;
            }

            BuildCalcination(animationsRoot.transform, calcArt);
            BuildDissolution(animationsRoot.transform, dissArt);
            BuildSublimation(animationsRoot.transform, sublArt);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Fulliron] Animações das estações integradas.");
        }

        static void BuildCalcination(Transform parent, GameObject art)
        {
            var station = Object.FindAnyObjectByType<CalcinationStation>();
            if (station == null)
            {
                Debug.LogError("[Fulliron] CalcinationStation ausente.");
                return;
            }

            var go = new GameObject("Animacao_Calcination");
            go.transform.SetParent(parent, false);
            var animator = go.AddComponent<CalcinationAnimator>();

            var dish = FindChildRecursive(art.transform, "Terra_Simbolo");
            var door = FindChildRecursive(art.transform, "Pivot_Porta_Forno");
            var dishPosition = dish != null ? dish.position : art.transform.position + Vector3.up * 0.9f;
            var direction = door != null ? door.position - dishPosition : Vector3.left;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector3.left;
            direction.Normalize();

            var start = CreateAnchor(parent, "Ancora_Residuo_Calcination_Inicio",
                dishPosition + direction * 1.2f + Vector3.up * 0.12f);
            var end = CreateAnchor(parent, "Ancora_Residuo_Calcination_Fim",
                dishPosition + Vector3.up * 0.05f);

            var pump = Object.FindAnyObjectByType<PumpHandle>();
            var seal = FindButton("SealButton");

            var serialized = new SerializedObject(animator);
            serialized.FindProperty("station").objectReferenceValue = station;
            serialized.FindProperty("artRoot").objectReferenceValue = art.transform;
            serialized.FindProperty("pump").objectReferenceValue = pump;
            serialized.FindProperty("sealButton").objectReferenceValue = seal;
            serialized.FindProperty("residueStart").objectReferenceValue = start;
            serialized.FindProperty("residueEnd").objectReferenceValue = end;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var stationSerialized = new SerializedObject(station);
            var spawn = stationSerialized.FindProperty("residueSpawn");
            if (spawn != null)
                spawn.objectReferenceValue = start;
            stationSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildDissolution(Transform parent, GameObject art)
        {
            var station = Object.FindAnyObjectByType<DissolutionStation>();
            if (station == null)
            {
                Debug.LogError("[Fulliron] DissolutionStation ausente.");
                return;
            }

            var go = new GameObject("Animacao_Dissolution");
            go.transform.SetParent(parent, false);
            var animator = go.AddComponent<DissolutionAnimator>();

            var front = HorizontalFront(art.transform);
            var side = Vector3.Cross(front, Vector3.up).normalized;
            var origin = art.transform.position;
            var dish = origin + front * 0.55f + side * 0.45f + Vector3.up * 0.96f;
            var start = CreateAnchor(parent, "Ancora_Residuo_Dissolution_Inicio",
                dish + Vector3.up * 0.18f);
            var end = CreateAnchor(parent, "Ancora_Residuo_Dissolution_Fim",
                dish + Vector3.up * 0.05f);

            var crank = Object.FindAnyObjectByType<CrankWheel>();

            var serialized = new SerializedObject(animator);
            serialized.FindProperty("station").objectReferenceValue = station;
            serialized.FindProperty("artRoot").objectReferenceValue = art.transform;
            serialized.FindProperty("crank").objectReferenceValue = crank;
            serialized.FindProperty("residueStart").objectReferenceValue = start;
            serialized.FindProperty("residueEnd").objectReferenceValue = end;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var stationSerialized = new SerializedObject(station);
            var spawn = stationSerialized.FindProperty("residueSpawn");
            if (spawn != null)
                spawn.objectReferenceValue = start;
            stationSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildSublimation(Transform parent, GameObject art)
        {
            var station = Object.FindAnyObjectByType<SublimationStation>();
            if (station == null)
            {
                Debug.LogError("[Fulliron] SublimationStation ausente.");
                return;
            }

            var go = new GameObject("Animacao_Sublimation");
            go.transform.SetParent(parent, false);
            var animator = go.AddComponent<SublimationAnimator>();

            var heater = FindToggle("HeaterToggle");
            var fan = FindToggle("FanToggle");
            var crystals = FindChildRecursive(art.transform, "Cristais_Base");
            var top = FindChildRecursive(art.transform, "Pivot_Tampa_Sublimatio");
            var right = FindChildRecursive(art.transform, "Pivot_Porta_Direita_Sublimatio");

            var crystalPosition = crystals != null
                ? crystals.position + Vector3.up * 0.03f
                : art.transform.position + Vector3.up * 0.95f;
            var crystalAnchor = CreateAnchor(parent, "Ancora_Cristal_Sublimation", crystalPosition);

            var flowStart = CreateAnchor(parent, "Ancora_Gas_1",
                top != null ? top.position + Vector3.up * 0.25f : crystalAnchor.position + Vector3.up * 1.4f);
            var flowMid = CreateAnchor(parent, "Ancora_Gas_2",
                right != null ? right.position + Vector3.up * 0.05f : crystalAnchor.position + Vector3.up * 0.7f);
            var flowEnd = CreateAnchor(parent, "Ancora_Gas_3",
                crystalAnchor.position + Vector3.up * 0.15f);

            var serialized = new SerializedObject(animator);
            serialized.FindProperty("station").objectReferenceValue = station;
            serialized.FindProperty("artRoot").objectReferenceValue = art.transform;
            serialized.FindProperty("heater").objectReferenceValue = heater;
            serialized.FindProperty("fan").objectReferenceValue = fan;
            serialized.FindProperty("flowRoot").objectReferenceValue = flowStart;
            var path = serialized.FindProperty("flowPath");
            if (path != null)
            {
                path.arraySize = 3;
                path.GetArrayElementAtIndex(0).objectReferenceValue = flowStart;
                path.GetArrayElementAtIndex(1).objectReferenceValue = flowMid;
                path.GetArrayElementAtIndex(2).objectReferenceValue = flowEnd;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var stationSerialized = new SerializedObject(station);
            var crystalSpawn = stationSerialized.FindProperty("crystalSpawn");
            if (crystalSpawn != null)
                crystalSpawn.objectReferenceValue = crystalAnchor;
            var delay = stationSerialized.FindProperty("crystalSpawnDelay");
            if (delay != null)
                delay.floatValue = 1.35f;
            stationSerialized.ApplyModifiedPropertiesWithoutUndo();

            var extract = GameObject.Find("ExtractButton");
            if (extract != null)
                extract.SetActive(false);

            var vaporPlaceholder = GameObject.Find("Mecanica_Vapor");
            if (vaporPlaceholder != null)
                vaporPlaceholder.SetActive(false);
        }

        static Transform CreateAnchor(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            return go.transform;
        }

        static ToggleButton FindToggle(string name)
        {
            var root = GameObject.Find(MechanicsRootName);
            if (root == null)
                return null;
            var found = FindChildRecursive(root.transform, name);
            return found != null ? found.GetComponent<ToggleButton>() : null;
        }

        static SimpleButton FindButton(string name)
        {
            var root = GameObject.Find(MechanicsRootName);
            if (root == null)
                return null;
            var found = FindChildRecursive(root.transform, name);
            return found != null ? found.GetComponent<SimpleButton>() : null;
        }

        static Transform FindChildRecursive(Transform root, string name)
        {
            if (root == null)
                return null;
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name)
                    return child;
            return null;
        }

        static Vector3 HorizontalFront(Transform station)
        {
            var direction = Vector3.ProjectOnPlane(-station.position, Vector3.up);
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.ProjectOnPlane(station.forward, Vector3.up);
            return direction.normalized;
        }
    }
}
