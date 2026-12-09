using System.Linq;
using Fulliron.Alchemy;
using UnityEditor;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR;

namespace Fulliron.EditorTools
{
    public static class HandsIntegration
    {
        const string ScenePath = "Assets/Scenes/SalaDeAlquimia.unity";
        const string ModelPath = "Assets/FullironAlchemist/Art/Hands/Models/Hands.fbx";
        const string MaterialFolder = "Assets/FullironAlchemist/Materials/Hands";
        const string PrefabFolder = "Assets/FullironAlchemist/Prefabs/VR";

        [MenuItem("Fulliron/Prototype/Integrar Mãos")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolders();
            var materials = EnsureMaterials();
            RemapMaterials(materials);
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var left = BuildPrefab("Hand_L", materials);
            var right = BuildPrefab("Hand_R", materials);

            Attach("Left Controller", "Left Controller Visual", "Hand_L");
            Attach("Right Controller", "Right Controller Visual", "Hand_R");
            ConfigureGrip("Left Controller");
            ConfigureGrip("Right Controller");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Fulliron] Mãos integradas nos controladores.");
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/FullironAlchemist/Materials"))
                AssetDatabase.CreateFolder("Assets/FullironAlchemist", "Materials");
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder("Assets/FullironAlchemist/Materials", "Hands");
            if (!AssetDatabase.IsValidFolder("Assets/FullironAlchemist/Prefabs"))
                AssetDatabase.CreateFolder("Assets/FullironAlchemist", "Prefabs");
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder("Assets/FullironAlchemist/Prefabs", "VR");
        }

        static Material[] EnsureMaterials()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var leather = EnsureMaterial("M_Hand_Couro", "#6B4A2E", null, 0.008f, shader);
            var dark = EnsureMaterial("M_Hand_CouroEscuro", "#4A3120", null, 0.008f, shader);
            var gold = EnsureMaterial("M_Hand_Sigilo", "#FFD65A", "#FFD65A", 0f, shader);
            return new[] { leather, dark, gold };
        }

        static Material EnsureMaterial(string name, string hex, string emissionHex, float outline, Shader shader)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;

            var color = ColorUtility.TryParseHtmlString(hex, out var parsed) ? parsed : Color.white;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.28f);
            material.enableInstancing = true;

            if (string.IsNullOrEmpty(emissionHex))
            {
                material.SetColor("_EmissionColor", Color.black);
                material.DisableKeyword("_EMISSION");
            }
            else
            {
                var emission = ColorUtility.TryParseHtmlString(emissionHex, out var parsedEmission)
                    ? parsedEmission
                    : color;
                material.SetColor("_EmissionColor", emission * 0.85f);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            ToonMaterialUtility.Convert(material, outline);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void RemapMaterials(Material[] materials)
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[Fulliron] FBX das mãos não encontrado em {ModelPath}.");
                return;
            }

            foreach (var material in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name), material);
            importer.SaveAndReimport();
        }

        static GameObject BuildPrefab(string handName, Material[] materials)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogError($"[Fulliron] Modelo das mãos não encontrado em {ModelPath}.");
                return null;
            }

            var instance = Object.Instantiate(model);
            var keep = instance.transform.Find(handName);
            if (keep == null)
            {
                Object.DestroyImmediate(instance);
                Debug.LogError($"[Fulliron] Objeto {handName} ausente no FBX.");
                return null;
            }

            var siblings = instance.transform.Cast<Transform>().ToArray();
            foreach (var child in siblings)
            {
                if (child == keep)
                    continue;
                Object.DestroyImmediate(child.gameObject);
            }

            keep.SetParent(null, true);
            keep.name = handName;
            ApplyMaterials(keep.gameObject, materials);
            ConfigureRig(keep.gameObject, handName);

            string prefabPath = $"{PrefabFolder}/{handName}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(keep.gameObject, prefabPath);
            Object.DestroyImmediate(keep.gameObject);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        static void ConfigureRig(GameObject root, string handName)
        {
            var node = handName == "Hand_L" ? XRNode.LeftHand : XRNode.RightHand;

            var pose = root.AddComponent<HandPoseDriver>();
            pose.Configure(node);
            AddJoints(pose, root.transform, "Indicador", 52f, 68f, 44f);
            AddJoints(pose, root.transform, "Medio", 58f, 72f, 48f);
            AddJoints(pose, root.transform, "Anelar", 64f, 72f, 48f);
            AddJoints(pose, root.transform, "Minimo", 68f, 70f, 44f);
            AddJoints(pose, root.transform, "Polegar", 26f, 32f);

            var glow = root.AddComponent<HandSigilGlow>();
            glow.Configure(node);
        }

        static void AddJoints(HandPoseDriver pose, Transform root, string prefix, params float[] angles)
        {
            for (int i = 0; i < angles.Length; i++)
            {
                string name = prefix + "_" + (i + 1);
                var joint = root.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == name || t.name.StartsWith(name + "."));
                if (joint == null)
                {
                    Debug.LogWarning($"[Fulliron] Falange {name} não encontrada nas mãos.");
                    continue;
                }
                pose.AddJoint(joint, angles[i]);
            }
        }

        static void ApplyMaterials(GameObject root, Material[] materials)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var current = renderer.sharedMaterials;
                for (int i = 0; i < current.Length; i++)
                {
                    if (current[i] == null)
                        continue;
                    var match = materials.FirstOrDefault(m => m.name == current[i].name);
                    if (match != null)
                        current[i] = match;
                }
                renderer.sharedMaterials = current;
            }
        }

        static void ConfigureGrip(string controllerName)
        {
            var controller = GameObject.Find(controllerName);
            if (controller == null)
                return;

            var interactor = controller.GetComponentInChildren<NearFarInteractor>(true);
            if (interactor == null)
            {
                Debug.LogWarning($"[Fulliron] NearFarInteractor ausente em {controllerName}.");
                return;
            }

            var attach = controller.transform.Find("Palm Attach");
            if (attach == null)
            {
                var go = new GameObject("Palm Attach");
                attach = go.transform;
                attach.SetParent(controller.transform, false);
            }

            bool isLeft = controllerName.StartsWith("Left");
            attach.localPosition = new Vector3(isLeft ? 0.022f : -0.022f, 0f, 0.046f);
            attach.localRotation = Quaternion.Euler(0f, 0f, isLeft ? 90f : -90f);
            attach.localScale = Vector3.one;
            interactor.attachTransform = attach;

            var aligner = controller.GetComponent<HandGripAligner>();
            if (aligner == null)
                aligner = controller.AddComponent<HandGripAligner>();
            aligner.Configure(interactor);
        }

        static void Attach(string controllerName, string visualName, string handName)
        {
            var controller = GameObject.Find(controllerName);
            if (controller == null)
            {
                Debug.LogError($"[Fulliron] {controllerName} não encontrado na cena.");
                return;
            }

            var existing = controller.transform.Find(handName);
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{handName}.prefab");
            if (prefab == null)
                return;

            var hand = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller.scene);
            hand.name = handName;
            hand.transform.SetParent(controller.transform, false);
            hand.transform.localPosition = Vector3.zero;
            float roll = handName == "Hand_L" ? 90f : -90f;
            hand.transform.localRotation = Quaternion.Euler(0f, 0f, roll) * Quaternion.Euler(270f, 0f, 0f);

            var visual = controller.transform.Find(visualName);
            if (visual != null)
                visual.gameObject.SetActive(false);
        }
    }
}
