using System.Collections.Generic;
using Fulliron.Alchemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Fulliron.EditorTools
{
    public static class ComponentPrefabBuilder
    {
        const string ItemBasePath = "Assets/FullironAlchemist/Prefabs/Item_Base.prefab";
        const string PrefabFolder = "Assets/FullironAlchemist/Prefabs/Components";
        const string ModelFolder = "Assets/FullironAlchemist/Art/Components/Models";
        const string MaterialFolder = "Assets/FullironAlchemist/Materials/Components";
        const string ComponentFolder = "Assets/FullironAlchemist/Data/Components";

        sealed class MaterialSpec
        {
            public string Name;
            public string Hex;
            public float Metallic;
            public float Roughness;
            public float Alpha;
        }

        sealed class ComponentSpec
        {
            public string Model;
            public string ComponentAsset;
            public bool Tint;
        }

        static readonly MaterialSpec[] MaterialSpecs =
        {
            new MaterialSpec { Name = "M_Sulfur", Hex = "#D2A62A", Roughness = 0.54f, Alpha = 1f },
            new MaterialSpec { Name = "M_SulfurCrystal", Hex = "#E8D26A", Roughness = 0.30f, Alpha = 1f },
            new MaterialSpec { Name = "M_SulfurInclusion", Hex = "#4A3A26", Roughness = 0.80f, Alpha = 1f },
            new MaterialSpec { Name = "M_Mercury", Hex = "#CDD2D8", Metallic = 1f, Roughness = 0.06f, Alpha = 1f },
            new MaterialSpec { Name = "M_Salt", Hex = "#EDF1F3", Roughness = 0.18f, Alpha = 1f },
            new MaterialSpec { Name = "M_SaltEdge", Hex = "#DCE3EA", Roughness = 0.30f, Alpha = 1f },
            new MaterialSpec { Name = "M_DewLiquid", Hex = "#1C63C8", Roughness = 0.12f, Alpha = 1f },
            new MaterialSpec { Name = "M_DewGlass", Hex = "#DDF0F5", Roughness = 0.06f, Alpha = 0.42f },
            new MaterialSpec { Name = "M_Cork", Hex = "#B5793F", Roughness = 0.78f, Alpha = 1f },
            new MaterialSpec { Name = "M_Copper", Hex = "#C4713E", Metallic = 1f, Roughness = 0.30f, Alpha = 1f },
            new MaterialSpec { Name = "M_Leather", Hex = "#3A2B20", Roughness = 0.65f, Alpha = 1f },
            new MaterialSpec { Name = "M_Gold", Hex = "#F6C847", Metallic = 1f, Roughness = 0.13f, Alpha = 1f },
            new MaterialSpec { Name = "M_Silver", Hex = "#D9DDE1", Metallic = 1f, Roughness = 0.20f, Alpha = 1f },
            new MaterialSpec { Name = "M_CopperNugget", Hex = "#B5643A", Metallic = 1f, Roughness = 0.38f, Alpha = 1f },
            new MaterialSpec { Name = "M_Iron", Hex = "#A2A8B0", Metallic = 1f, Roughness = 0.14f, Alpha = 1f },
            new MaterialSpec { Name = "M_Tin", Hex = "#B6BBBF", Metallic = 0.9f, Roughness = 0.30f, Alpha = 1f },
            new MaterialSpec { Name = "M_Lead", Hex = "#4E545E", Metallic = 0.9f, Roughness = 0.38f, Alpha = 1f },
            new MaterialSpec { Name = "M_LeadMatrix", Hex = "#3F434A", Metallic = 0.35f, Roughness = 0.75f, Alpha = 1f },
        };

        static readonly ComponentSpec[] ComponentSpecs =
        {
            new ComponentSpec { Model = "Sulfur", ComponentAsset = ComponentFolder + "/Enxofre.asset", Tint = true },
            new ComponentSpec { Model = "Mercury", ComponentAsset = ComponentFolder + "/Mercurio.asset", Tint = true },
            new ComponentSpec { Model = "Salt", ComponentAsset = ComponentFolder + "/Sal.asset", Tint = true },
            new ComponentSpec { Model = "Dew", ComponentAsset = ComponentFolder + "/Orvalho.asset", Tint = false },
            new ComponentSpec { Model = "Gold", ComponentAsset = ComponentFolder + "/Ouro.asset", Tint = true },
            new ComponentSpec { Model = "Silver", ComponentAsset = null, Tint = false },
            new ComponentSpec { Model = "Copper", ComponentAsset = null, Tint = false },
            new ComponentSpec { Model = "Iron", ComponentAsset = ComponentFolder + "/Ferro.asset", Tint = true },
            new ComponentSpec { Model = "Tin", ComponentAsset = null, Tint = false },
            new ComponentSpec { Model = "Lead", ComponentAsset = null, Tint = false },
        };

        [MenuItem("Fulliron/Prototype/Construir Prefabs dos Componentes")]
        public static void BuildAll()
        {
            EnsureFolder("Assets/FullironAlchemist/Materials", "Components");
            EnsureFolder("Assets/FullironAlchemist/Prefabs", "Components");

            var materials = EnsureMaterials();
            foreach (var material in materials.Values)
            {
                if (material != null && material.name != "M_DewGlass")
                    ToonMaterialUtility.Convert(material, 0.005f);
            }
            AssetDatabase.SaveAssets();

            var itemBase = AssetDatabase.LoadAssetAtPath<GameObject>(ItemBasePath);
            if (itemBase == null)
            {
                Debug.LogError($"[Fulliron] Prefab base não encontrado em {ItemBasePath}.");
                return;
            }

            RemapModels(materials);

            int built = 0;
            foreach (var spec in ComponentSpecs)
                if (BuildPrefab(spec, materials, itemBase))
                    built++;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Fulliron] {built} prefab(s) de componentes primários construídos/atualizados.");
        }

        [MenuItem("Fulliron/Prototype/Atualizar Itens de Teste da Cena")]
        public static void UpgradeSceneTestItems()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
                return;

            int replaced = 0;
            var items = Object.FindObjectsByType<AlchemicalItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var item in items)
            {
                var serialized = new SerializedObject(item);
                var initial = serialized.FindProperty("initialComponent").objectReferenceValue as AlchemicalComponent;
                bool applyInitial = serialized.FindProperty("applyInitialOnAwake").boolValue;
                if (initial == null || !applyInitial || initial.VisualPrefab == null)
                    continue;

                var source = PrefabUtility.GetCorrespondingObjectFromSource(item.gameObject);
                if (source == null || AssetDatabase.GetAssetPath(source) != ItemBasePath)
                    continue;

                var transform = item.transform;
                var replacement = (GameObject)PrefabUtility.InstantiatePrefab(initial.VisualPrefab.gameObject, transform.parent);
                replacement.name = item.gameObject.name;
                replacement.transform.localPosition = transform.localPosition;
                replacement.transform.localRotation = transform.localRotation;
                replacement.transform.localScale = transform.localScale;

                var replacementItem = replacement.GetComponent<AlchemicalItem>();
                var replacementSerialized = new SerializedObject(replacementItem);
                replacementSerialized.FindProperty("initialComponent").objectReferenceValue = initial;
                replacementSerialized.FindProperty("initialState").enumValueIndex =
                    serialized.FindProperty("initialState").enumValueIndex;
                replacementSerialized.FindProperty("applyInitialOnAwake").boolValue = true;
                replacementSerialized.ApplyModifiedPropertiesWithoutUndo();

                Object.DestroyImmediate(item.gameObject);
                replaced++;
            }

            if (replaced > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log($"[Fulliron] {replaced} item(ns) de teste atualizado(s) na cena {scene.name}.");
        }

        static Dictionary<string, Material> EnsureMaterials()
        {
            var result = new Dictionary<string, Material>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[Fulliron] Shader Universal Render Pipeline/Lit não encontrado.");
                return result;
            }

            foreach (var spec in MaterialSpecs)
            {
                string path = $"{MaterialFolder}/{spec.Name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }
                else if (material.shader != shader)
                {
                    material.shader = shader;
                }

                var color = ColorUtility.TryParseHtmlString(spec.Hex, out var parsed) ? parsed : Color.white;
                material.SetColor("_BaseColor", color.linear);
                material.SetFloat("_Metallic", spec.Metallic);
                material.SetFloat("_Smoothness", 1f - spec.Roughness);
                material.SetFloat("_SpecularHighlights", 1f);
                material.SetFloat("_EnvironmentReflections", 1f);
                material.enableInstancing = true;

                if (spec.Alpha < 1f)
                {
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_Blend", 0f);
                    material.SetFloat("_AlphaClip", 0f);
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.renderQueue = (int)RenderQueue.Transparent;
                }
                else
                {
                    material.SetFloat("_Surface", 0f);
                    material.SetFloat("_ZWrite", 1f);
                    material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.SetOverrideTag("RenderType", "Opaque");
                    material.renderQueue = -1;
                }

                var alpha = color;
                alpha.a = spec.Alpha;
                material.SetColor("_BaseColor", alpha.linear);

                EditorUtility.SetDirty(material);
                result[spec.Name] = material;
            }

            return result;
        }

        static void RemapModels(Dictionary<string, Material> materials)
        {
            foreach (var spec in ComponentSpecs)
            {
                string path = $"{ModelFolder}/{spec.Model}.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.LogWarning($"[Fulliron] Modelo não encontrado para remapear: {path}.");
                    continue;
                }

                foreach (var pair in materials)
                {
                    var identifier = new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key);
                    importer.AddRemap(identifier, pair.Value);
                }

                importer.SaveAndReimport();
            }
        }

        static bool BuildPrefab(ComponentSpec spec, Dictionary<string, Material> materials, GameObject itemBase)
        {
            string modelPath = $"{ModelFolder}/{spec.Model}.fbx";
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                Debug.LogError($"[Fulliron] Modelo não encontrado: {modelPath}.");
                return false;
            }

            var root = (GameObject)PrefabUtility.InstantiatePrefab(itemBase);
            if (root == null)
            {
                Debug.LogError("[Fulliron] Não foi possível instanciar o prefab base.");
                return false;
            }

            try
            {
                root.name = $"Item_{spec.Model}";
                root.transform.position = Vector3.zero;
                root.transform.rotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;

                var visual = root.transform.Find("Visual");
                if (visual == null)
                {
                    Debug.LogError("[Fulliron] Prefab base sem o nó 'Visual'.");
                    return false;
                }

                for (int i = visual.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(visual.GetChild(i).gameObject);

                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                model.name = "Model";
                model.transform.SetParent(visual, false);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                ApplyMaterials(model, materials);

                var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length == 0)
                {
                    Debug.LogError($"[Fulliron] Modelo sem MeshRenderer: {modelPath}.");
                    return false;
                }

                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);

                model.transform.position = new Vector3(-bounds.center.x, -0.05f - bounds.min.y, -bounds.center.z);

                bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);

                var sphere = root.GetComponent<SphereCollider>();
                if (sphere != null)
                    Object.DestroyImmediate(sphere);

                var collider = root.GetComponent<BoxCollider>();
                if (collider == null)
                    collider = root.AddComponent<BoxCollider>();
                collider.center = bounds.center;
                collider.size = bounds.size;

                var label = root.transform.Find("Label");
                if (label != null)
                    label.localPosition = new Vector3(0f, bounds.max.y + 0.055f, 0f);

                var visuals = root.GetComponent<ComponentVisuals>();
                if (visuals == null)
                    visuals = root.AddComponent<ComponentVisuals>();

                var serialized = new SerializedObject(visuals);
                serialized.FindProperty("item").objectReferenceValue = root.GetComponent<AlchemicalItem>();
                serialized.FindProperty("visualRoot").objectReferenceValue = visual;
                var array = serialized.FindProperty("renderers");
                array.arraySize = renderers.Length;
                for (int i = 0; i < renderers.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
                serialized.FindProperty("tintRenderers").boolValue = spec.Tint;
                serialized.FindProperty("toggleGasVisual").boolValue = true;
                serialized.FindProperty("gasVisual").objectReferenceValue = null;
                serialized.FindProperty("gasScale").floatValue = 1.2f;
                serialized.FindProperty("solidScale").floatValue = 1f;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                string prefabPath = $"{PrefabFolder}/Item_{spec.Model}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                if (!string.IsNullOrEmpty(spec.ComponentAsset))
                    AssignVisualPrefab(spec.ComponentAsset, prefabPath);

                Debug.Log($"[Fulliron] Prefab criado: {prefabPath} (collider {collider.size.x:0.000} x {collider.size.y:0.000} x {collider.size.z:0.000} m).");
                return true;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static void ApplyMaterials(GameObject model, Dictionary<string, Material> materials)
        {
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var current = renderer.sharedMaterials;
                for (int i = 0; i < current.Length; i++)
                {
                    if (current[i] != null && materials.TryGetValue(current[i].name, out var replacement))
                        current[i] = replacement;
                }
                renderer.sharedMaterials = current;
            }
        }

        static void AssignVisualPrefab(string componentPath, string prefabPath)
        {
            var component = AssetDatabase.LoadAssetAtPath<AlchemicalComponent>(componentPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (component == null || prefab == null)
            {
                Debug.LogWarning($"[Fulliron] Não foi possível ligar {componentPath} a {prefabPath}.");
                return;
            }

            var serialized = new SerializedObject(component);
            serialized.FindProperty("visualPrefab").objectReferenceValue = prefab.GetComponent<AlchemicalItem>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(component);
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
