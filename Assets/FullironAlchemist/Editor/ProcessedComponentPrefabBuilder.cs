using System;
using System.Collections.Generic;
using Fulliron.Alchemy;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fulliron.EditorTools
{
    public static class ProcessedComponentPrefabBuilder
    {
        const string ItemBasePath = "Assets/FullironAlchemist/Prefabs/Item_Base.prefab";
        const string ManifestPath = "Assets/FullironAlchemist/Data/ProcessedComponents/processed_visuals.json";
        const string ModelFolder = "Assets/FullironAlchemist/Art/Components/Models";
        const string PrefabFolder = "Assets/FullironAlchemist/Prefabs/Components/Processed";
        const string MaterialFolder = "Assets/FullironAlchemist/Materials/Components/Processed";
        const string PrimaryMaterialFolder = "Assets/FullironAlchemist/Materials/Components";
        const string ComponentFolder = "Assets/FullironAlchemist/Data/Components";

        [Serializable]
        sealed class Manifest
        {
            public List<Entry> models = new List<Entry>();
            public List<MaterialSpec> materials = new List<MaterialSpec>();
        }

        [Serializable]
        sealed class Entry
        {
            public string key;
            public string file;
            public string folder;
            public string componentId;
            public string displayName;
            public string elementName;
            public string elementSymbol;
            public string primary;
            public string process;
            public int tier;
            public string kind;
        }

        [Serializable]
        sealed class MaterialSpec
        {
            public string name;
            public string hex;
            public float metallic;
            public float roughness;
            public float alpha;
            public string emission;
            public float emissionStrength;
        }

        [MenuItem("Fulliron/Prototype/Construir Prefabs dos Processados")]
        public static void BuildAll()
        {
            AssetDatabase.Refresh();
            var manifestAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            if (manifestAsset == null)
            {
                Debug.LogError($"[Fulliron] Manifesto dos processados não encontrado em {ManifestPath}.");
                return;
            }

            Manifest manifest;
            try
            {
                manifest = JsonUtility.FromJson<Manifest>(manifestAsset.text);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Fulliron] Manifesto dos processados inválido: {exception.Message}");
                return;
            }

            if (manifest == null || manifest.models == null || manifest.models.Count == 0)
            {
                Debug.LogError("[Fulliron] Manifesto dos processados está vazio.");
                return;
            }

            if (manifest.materials == null)
                manifest.materials = new List<MaterialSpec>();

            EnsureFolder("Assets/FullironAlchemist/Prefabs/Components", "Processed");
            EnsureFolder("Assets/FullironAlchemist/Materials/Components", "Processed");

            var materials = EnsureMaterials(manifest.materials);
            AssetDatabase.SaveAssets();

            RemapModels(manifest, materials);

            var itemBase = AssetDatabase.LoadAssetAtPath<GameObject>(ItemBasePath);
            if (itemBase == null)
            {
                Debug.LogError($"[Fulliron] Prefab base não encontrado em {ItemBasePath}.");
                return;
            }

            var components = BuildComponentIndex();
            int built = 0;
            int linked = 0;
            foreach (var entry in manifest.models)
            {
                bool willLink = !string.IsNullOrWhiteSpace(entry.componentId) &&
                                components.ContainsKey(entry.componentId);
                if (BuildPrefab(entry, materials, itemBase, components))
                {
                    built++;
                    if (willLink)
                        linked++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Fulliron] {built} prefab(s) de processados construídos; {linked} componente(s) ligados.");
        }

        [MenuItem("Fulliron/Prototype/Atualizar Itens Processados da Cena")]
        public static void UpgradeSceneItems()
        {
            int replaced = 0;
            var items = UnityEngine.Object.FindObjectsByType<AlchemicalItem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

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

                UnityEngine.Object.DestroyImmediate(item.gameObject);
                replaced++;
            }

            if (replaced > 0)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }

            Debug.Log($"[Fulliron] {replaced} item(ns) processado(s) atualizado(s) na cena.");
        }

        static Dictionary<string, Material> EnsureMaterials(List<MaterialSpec> specs)
        {
            var result = new Dictionary<string, Material>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[Fulliron] Shader Universal Render Pipeline/Lit não encontrado.");
                return result;
            }

            foreach (var spec in specs)
            {
                if (string.IsNullOrWhiteSpace(spec.name))
                    continue;

                string primaryPath = $"{PrimaryMaterialFolder}/{spec.name}.mat";
                string processedPath = $"{MaterialFolder}/{spec.name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(primaryPath);
                if (material == null)
                    material = AssetDatabase.LoadAssetAtPath<Material>(processedPath);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, processedPath);
                }
                else if (material.shader != shader)
                {
                    material.shader = shader;
                }

                var baseColor = ColorUtility.TryParseHtmlString(spec.hex, out var parsed) ? parsed : Color.white;
                var emissionColor = ColorUtility.TryParseHtmlString(spec.emission, out var parsedEmission)
                    ? parsedEmission
                    : Color.black;

                material.SetColor("_BaseColor", baseColor.linear);
                material.SetFloat("_Metallic", spec.metallic);
                material.SetFloat("_Smoothness", 1f - spec.roughness);
                material.SetFloat("_SpecularHighlights", 1f);
                material.SetFloat("_EnvironmentReflections", 1f);
                material.SetColor("_EmissionColor", emissionColor.linear);
                material.EnableKeyword("_EMISSION");
                material.enableInstancing = true;

                float outline = spec.name.Contains("_Residue") ? 0.0035f : 0.0045f;
                ToonMaterialUtility.Convert(material, outline);
                material.SetColor("_EmissionColor", emissionColor.linear);
                material.SetFloat("_EmissionStrength", Mathf.Max(0f, spec.emissionStrength));
                if (emissionColor.maxColorComponent <= 0.001f)
                    material.DisableKeyword("_EMISSION");

                EditorUtility.SetDirty(material);
                result[spec.name] = material;
            }

            return result;
        }

        static void RemapModels(Manifest manifest, Dictionary<string, Material> materials)
        {
            foreach (var entry in manifest.models)
            {
                string path = ModelPath(entry);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    importer = AssetImporter.GetAtPath(path) as ModelImporter;
                }

                if (importer == null)
                {
                    Debug.LogWarning($"[Fulliron] Modelo processado não encontrado: {path}.");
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

        static bool BuildPrefab(Entry entry, Dictionary<string, Material> materials,
            GameObject itemBase, Dictionary<string, AlchemicalComponent> components)
        {
            string modelPath = ModelPath(entry);
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                Debug.LogError($"[Fulliron] Modelo processado não encontrado: {modelPath}.");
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
                root.name = $"Item_{entry.key}";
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
                    UnityEngine.Object.DestroyImmediate(visual.GetChild(i).gameObject);

                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                model.name = "Model";
                model.transform.SetParent(visual, false);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                ApplyMaterials(model, materials);

                var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length == 0)
                {
                    Debug.LogError($"[Fulliron] Modelo processado sem MeshRenderer: {modelPath}.");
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
                    UnityEngine.Object.DestroyImmediate(sphere);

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
                serialized.FindProperty("tintRenderers").boolValue = false;
                serialized.FindProperty("toggleGasVisual").boolValue = false;
                serialized.FindProperty("gasVisual").objectReferenceValue = null;
                serialized.FindProperty("gasScale").floatValue = 1f;
                serialized.FindProperty("solidScale").floatValue = 1f;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                string prefabPath = $"{PrefabFolder}/Item_{entry.key}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                if (!string.IsNullOrWhiteSpace(entry.componentId) &&
                    components.TryGetValue(entry.componentId, out var component))
                {
                    AssignVisualPrefab(component, prefabPath);
                }

                Debug.Log($"[Fulliron] Prefab processado: {prefabPath}.");
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void ApplyMaterials(GameObject model, Dictionary<string, Material> materials)
        {
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var current = renderer.sharedMaterials;
                for (int i = 0; i < current.Length; i++)
                {
                    if (current[i] == null)
                        continue;

                    string name = current[i].name;
                    if (!materials.TryGetValue(name, out var replacement))
                    {
                        int dot = name.LastIndexOf('.');
                        if (dot > 0)
                            materials.TryGetValue(name.Substring(0, dot), out replacement);
                    }

                    if (replacement != null)
                        current[i] = replacement;
                }
                renderer.sharedMaterials = current;
            }
        }

        static Dictionary<string, AlchemicalComponent> BuildComponentIndex()
        {
            var result = new Dictionary<string, AlchemicalComponent>();
            var guids = AssetDatabase.FindAssets("t:AlchemicalComponent", new[] { ComponentFolder });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var component = AssetDatabase.LoadAssetAtPath<AlchemicalComponent>(path);
                if (component == null || string.IsNullOrWhiteSpace(component.Id))
                    continue;
                result[component.Id] = component;
            }
            return result;
        }

        static void AssignVisualPrefab(AlchemicalComponent component, string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Fulliron] Prefab não encontrado para ligar: {prefabPath}.");
                return;
            }

            var serialized = new SerializedObject(component);
            serialized.FindProperty("visualPrefab").objectReferenceValue = prefab.GetComponent<AlchemicalItem>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(component);
        }

        static string ModelPath(Entry entry)
        {
            return $"{ModelFolder}/{entry.folder}/{entry.file}.fbx";
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
