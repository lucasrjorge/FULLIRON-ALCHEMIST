using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Fulliron.EditorTools
{
    public static class SalaDeAlquimiaBuilder
    {
        const string RoomModelPath = "Assets/FullironAlchemist/Art/Environment/Models/SalaDeAlquimia.fbx";
        const string BackdropModelPath = "Assets/FullironAlchemist/Art/Environment/Models/SalaDeAlquimia_Backdrop.fbx";
        const string MaterialFolder = "Assets/FullironAlchemist/Materials/Environment";
        const string SourceScene = "Assets/Scenes/Laboratorium.unity";
        const string TargetScene = "Assets/Scenes/SalaDeAlquimia.unity";

        sealed class MaterialSpec
        {
            public string Name;
            public string Hex;
            public float Metallic;
            public float Smoothness;
            public string EmissionHex;
            public float EmissionStrength;
            public float Alpha = 1f;
        }

        static readonly MaterialSpec[] Specs =
        {
            new MaterialSpec { Name = "M_Sala_Pedra", Hex = "#B4B1A9", Smoothness = 0.05f },
            new MaterialSpec { Name = "M_Sala_PedraEscura", Hex = "#807C74", Smoothness = 0.05f },
            new MaterialSpec { Name = "M_Sala_PedraClara", Hex = "#D2CEC4", Smoothness = 0.05f },
            new MaterialSpec { Name = "M_Sala_PedraFria", Hex = "#99A1A3", Smoothness = 0.05f },
            new MaterialSpec { Name = "M_Sala_Domo", Hex = "#DDD7C9", Smoothness = 0.04f },
            new MaterialSpec { Name = "M_Sala_Madeira", Hex = "#6E4A2E", Smoothness = 0.08f },
            new MaterialSpec { Name = "M_Sala_MadeiraEscura", Hex = "#4A3120", Smoothness = 0.08f },
            new MaterialSpec { Name = "M_Sala_Ouro", Hex = "#D9A83D", Metallic = 0.25f, Smoothness = 0.55f },
            new MaterialSpec { Name = "M_Sala_Vitral", Hex = "#7DB8D8", EmissionHex = "#7DB8D8", EmissionStrength = 0.8f },
            new MaterialSpec { Name = "M_Sala_Oculo", Hex = "#FFF2C8", EmissionHex = "#FFF2C8", EmissionStrength = 1.5f },
            new MaterialSpec { Name = "M_Sala_Janela", Hex = "#A8D2E0", Smoothness = 0.2f, Alpha = 0.18f },
            new MaterialSpec { Name = "M_Sala_Campo", Hex = "#78A94D", Smoothness = 0.02f },
            new MaterialSpec { Name = "M_Sala_CampoEscuro", Hex = "#4F7C37", Smoothness = 0.02f },
            new MaterialSpec { Name = "M_Sala_Tronco", Hex = "#5A3C24", Smoothness = 0.05f },
            new MaterialSpec { Name = "M_Sala_Sol", Hex = "#FFCB45", EmissionHex = "#FFCB45", EmissionStrength = 1.8f },
        };

        [MenuItem("Fulliron/Prototype/Integrar Sala de Alquimia")]
        public static void Integrate()
        {
            if (!AssetDatabase.IsValidFolder("Assets/FullironAlchemist/Materials/Environment"))
                AssetDatabase.CreateFolder("Assets/FullironAlchemist/Materials", "Environment");

            var materials = EnsureMaterials();
            ToonMaterialUtility.ConvertRoomMaterials();
            RemapModel(RoomModelPath, materials);
            RemapModel(BackdropModelPath, materials);

            var roomModel = AssetDatabase.LoadAssetAtPath<GameObject>(RoomModelPath);
            var backdropModel = AssetDatabase.LoadAssetAtPath<GameObject>(BackdropModelPath);
            if (roomModel == null || backdropModel == null)
            {
                Debug.LogError("[Fulliron] FBX da sala ou do fundo não encontrado. Rode 'git lfs pull' e reimporte o projeto.");
                return;
            }

            bool roomHasMesh = roomModel.GetComponentsInChildren<MeshFilter>(true)
                .Any(filter => filter.sharedMesh != null);
            bool roomHasFeWall = roomModel.GetComponentsInChildren<Transform>(true)
                .Any(child => child.name.StartsWith("Parede_FE"));
            bool backdropHasMesh = backdropModel.GetComponentsInChildren<MeshFilter>(true)
                .Any(filter => filter.sharedMesh != null);
            if (!roomHasMesh || !roomHasFeWall || !backdropHasMesh)
            {
                Debug.LogError("[Fulliron] Modelo da sala ou do fundo vazio; integração cancelada. Rode 'git lfs pull' e reimporte o projeto.");
                return;
            }

            bool sceneExists = AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScene) != null;
            if (!sceneExists && !AssetDatabase.CopyAsset(SourceScene, TargetScene))
            {
                Debug.LogError($"[Fulliron] Não foi possível copiar {SourceScene} para {TargetScene}.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            foreach (var rootName in new[]
                     {
                         "FULLIRON_PROTOTYPE", "FULLIRON_HEX_ROOM", "HexFloor",
                         "SalaDeAlquimia", "SalaDeAlquimia_Backdrop", "SalaDeAlquimia_Chao",
                         "SalaDeAlquimia_Colisores", "Luz_Interna_Sala", "XR Interaction Simulator", "Plane"
                     })
            {
                var found = GameObject.Find(rootName);
                if (found != null)
                    Object.DestroyImmediate(found);
            }

            var room = (GameObject)PrefabUtility.InstantiatePrefab(roomModel, scene);
            room.name = "SalaDeAlquimia";
            room.transform.position = Vector3.zero;
            AssignMaterials(room, materials);

            var backdrop = (GameObject)PrefabUtility.InstantiatePrefab(backdropModel, scene);
            backdrop.name = "SalaDeAlquimia_Backdrop";
            backdrop.transform.position = Vector3.zero;
            AssignMaterials(backdrop, materials);

            bool rotate = IsNorthAtNegativeZ(room);
            if (rotate)
            {
                room.transform.rotation = Quaternion.AngleAxis(180f, Vector3.up) * room.transform.rotation;
                backdrop.transform.rotation = Quaternion.AngleAxis(180f, Vector3.up) * backdrop.transform.rotation;
            }

            float apothem = BuildColliders(room.transform);
            SetupXrRig(apothem);
            SetupLighting();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TargetScene);

            var buildScenes = EditorBuildSettings.scenes.ToList();
            var buildSceneGuid = new GUID(AssetDatabase.AssetPathToGUID(TargetScene));
            var buildSceneEntry = new EditorBuildSettingsScene(buildSceneGuid, true);
            int buildSceneIndex = buildScenes.FindIndex(entry => entry.path == TargetScene);
            if (buildSceneIndex < 0)
                buildScenes.Add(buildSceneEntry);
            else
                buildScenes[buildSceneIndex] = buildSceneEntry;
            EditorBuildSettings.scenes = buildScenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Fulliron] Sala de Alquimia integrada em {TargetScene}.");
        }

        static Dictionary<string, Material> EnsureMaterials()
        {
            var result = new Dictionary<string, Material>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[Fulliron] Shader URP Lit não encontrado.");
                return result;
            }

            foreach (var spec in Specs)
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
                var finalColor = color;
                finalColor.a = spec.Alpha;
                material.SetColor("_BaseColor", finalColor.linear);
                material.SetFloat("_Metallic", spec.Metallic);
                material.SetFloat("_Smoothness", spec.Smoothness);
                material.SetFloat("_SpecularHighlights", spec.Metallic > 0f ? 1f : 0.2f);
                material.SetFloat("_EnvironmentReflections", 1f);
                material.enableInstancing = true;

                if (!string.IsNullOrEmpty(spec.EmissionHex))
                {
                    var emission = ColorUtility.TryParseHtmlString(spec.EmissionHex, out var parsedEmission)
                        ? parsedEmission
                        : color;
                    material.SetColor("_EmissionColor", emission.linear * spec.EmissionStrength);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    material.DisableKeyword("_EMISSION");
                }

                if (spec.Alpha < 1f)
                {
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_Blend", 0f);
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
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

                EditorUtility.SetDirty(material);
                result[spec.Name] = material;
            }
            return result;
        }

        static void RemapModel(string path, Dictionary<string, Material> materials)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Fulliron] Modelo não encontrado: {path}.");
                return;
            }

            foreach (var pair in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);

            importer.SaveAndReimport();
        }

        static void AssignMaterials(GameObject root, Dictionary<string, Material> materials)
        {
            var glass = materials["M_Sala_Janela"];
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var current = renderer.sharedMaterials;
                for (int i = 0; i < current.Length; i++)
                {
                    if (current[i] == null)
                        continue;
                    string name = current[i].name.Replace(" (Instance)", string.Empty);
                    if (materials.TryGetValue(name, out var replacement))
                        current[i] = replacement;
                }
                if (renderer.gameObject.name.StartsWith("Vidro_"))
                {
                    for (int i = 0; i < current.Length; i++)
                        current[i] = glass;
                }
                renderer.sharedMaterials = current;
            }
        }

        static bool IsNorthAtNegativeZ(GameObject room)
        {
            var fe = room.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.StartsWith("Parede_FE"));
            if (fe == null)
                return false;
            var renderer = fe.GetComponent<MeshRenderer>();
            return renderer != null && renderer.bounds.center.z < 0f;
        }

        static float BuildColliders(Transform room)
        {
            float apothem = 6.639f;
            float side = 5.5f;
            float wallHeight = 5.6f;

            var fe = room.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.StartsWith("Parede_FE"));
            var renderer = fe != null ? fe.GetComponent<MeshRenderer>() : null;
            if (renderer != null)
            {
                var bounds = renderer.bounds;
                apothem = new Vector2(bounds.center.x, bounds.center.z).magnitude;
                side = Mathf.Max(bounds.size.x, bounds.size.z) - 0.08f;
                wallHeight = bounds.size.y;
            }

            var floor = new GameObject("SalaDeAlquimia_Chao");
            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            var floorCollider = floor.AddComponent<BoxCollider>();
            floorCollider.size = new Vector3(apothem * 2f + 0.92f, 0.2f, apothem * 2f + 0.92f);
            floor.AddComponent<TeleportationArea>();

            var colliders = new GameObject("SalaDeAlquimia_Colisores").transform;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                var normal = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var wall = new GameObject($"Colisor_Parede_{i + 1}");
                wall.transform.SetParent(colliders, false);
                wall.transform.position = normal * apothem + Vector3.up * (wallHeight * 0.5f);
                wall.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
                var collider = wall.AddComponent<BoxCollider>();
                collider.size = new Vector3(side, wallHeight, 0.4f);
            }

            return apothem;
        }

        static void SetupXrRig(float apothem)
        {
            var rig = GameObject.Find("XR Origin (XR Rig)");
            if (rig == null)
                return;

            rig.transform.position = new Vector3(0f, 0f, -(apothem - 2.24f));
            rig.transform.rotation = Quaternion.identity;

            var origin = rig.GetComponent<XROrigin>();
            if (origin != null)
            {
                origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
                origin.CameraYOffset = 1.36144f;
            }
        }

        static void SetupLighting()
        {
            var sun = GameObject.Find("Directional Light");
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                var light = sun.GetComponent<Light>();
                if (light != null)
                {
                    light.type = LightType.Directional;
                    light.color = new Color(1f, 0.95f, 0.88f);
                    light.intensity = 2.0f;
                    light.shadows = LightShadows.Soft;
                }
            }

            var fill = new GameObject("Luz_Interna_Sala");
            fill.transform.position = new Vector3(0f, 4.2f, 0f);
            var fillLight = fill.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = 22f;
            fillLight.intensity = 4.0f;
            fillLight.color = new Color(1f, 0.92f, 0.84f);
            fillLight.shadows = LightShadows.None;
        }
    }
}
