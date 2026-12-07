using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Fulliron.EditorTools
{
    public static class StationsPropsIntegration
    {
        const string ScenePath = "Assets/Scenes/SalaDeAlquimia.unity";
        const string StationsFolder = "Assets/FullironAlchemist/Art/Stations/Models";
        const string PropsFolder = "Assets/FullironAlchemist/Art/Props/Models";
        const string StationMaterialFolder = "Assets/FullironAlchemist/Materials/Stations";
        const string PropMaterialFolder = "Assets/FullironAlchemist/Materials/Props";

        sealed class MaterialSpec
        {
            public string Name;
            public string Hex;
            public string EmissionHex;
            public bool Transparent;
            public float Alpha = 1f;
            public float Outline;
        }

        static readonly MaterialSpec[] Specs =
        {
            new MaterialSpec { Name = "M_Est_Madeira", Hex = "#8A5E3C", Outline = 0.012f },
            new MaterialSpec { Name = "M_Est_MadeiraEscura", Hex = "#63452F", Outline = 0.012f },
            new MaterialSpec { Name = "M_Est_Ouro", Hex = "#D9A83D", Outline = 0.010f },
            new MaterialSpec { Name = "M_Est_Pedra", Hex = "#C3C0B8", Outline = 0.012f },
            new MaterialSpec { Name = "M_Est_PedraEscura", Hex = "#9A958C", Outline = 0.012f },
            new MaterialSpec { Name = "M_Est_Metal", Hex = "#9AA6AE", Outline = 0.010f },
            new MaterialSpec { Name = "M_Est_MetalEscuro", Hex = "#6E7982", Outline = 0.010f },
            new MaterialSpec { Name = "M_Est_Couro", Hex = "#6B4A2E", Outline = 0.010f },
            new MaterialSpec { Name = "M_Est_Pergaminho", Hex = "#E8D9B8", Outline = 0f },
            new MaterialSpec { Name = "M_Est_Vidro", Hex = "#CFEFF7", Transparent = true, Alpha = 0.20f },
            new MaterialSpec { Name = "M_Est_Agua", Hex = "#1E6FD0", Transparent = true, Alpha = 0.55f },
            new MaterialSpec { Name = "M_Est_Fogo", Hex = "#FF8A2A", EmissionHex = "#FF8A2A", Outline = 0f },
            new MaterialSpec { Name = "M_Est_Brasa", Hex = "#FFB347", EmissionHex = "#FFB347", Outline = 0f },
            new MaterialSpec { Name = "M_Est_Vermelho", Hex = "#B03A2E", Outline = 0.010f },
            new MaterialSpec { Name = "M_Est_Azul", Hex = "#2E6FB0", Outline = 0.010f },
            new MaterialSpec { Name = "M_Est_Cristal", Hex = "#BFE7F2", Transparent = true, Alpha = 0.65f },
            new MaterialSpec { Name = "M_Est_GizBranco", Hex = "#E7E3D8", Outline = 0.005f },
            new MaterialSpec { Name = "M_Est_GizVermelho", Hex = "#B5473B", Outline = 0.005f },
            new MaterialSpec { Name = "M_Est_GizAzul", Hex = "#3B6FA8", Outline = 0.005f },
            new MaterialSpec { Name = "M_Est_GizVerde", Hex = "#4F8A4A", Outline = 0.005f },
            new MaterialSpec { Name = "M_Est_GizAmarelo", Hex = "#D8B542", Outline = 0.005f },

            new MaterialSpec { Name = "M_Prop_Madeira", Hex = "#8A5E3C", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_MadeiraEscura", Hex = "#63452F", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_MadeiraClara", Hex = "#A5764C", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_Ouro", Hex = "#D9A83D", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_Pedra", Hex = "#C3C0B8", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_Metal", Hex = "#9AA6AE", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_MetalEscuro", Hex = "#6E7982", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_Couro", Hex = "#6B4A2E", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_Papel", Hex = "#E9DCC0", Outline = 0f },
            new MaterialSpec { Name = "M_Prop_PapelVelho", Hex = "#CBB98F", Outline = 0f },
            new MaterialSpec { Name = "M_Prop_Tinta", Hex = "#2A2018", Outline = 0f },
            new MaterialSpec { Name = "M_Prop_Vidro", Hex = "#CFEFF7", Transparent = true, Alpha = 0.18f },
            new MaterialSpec { Name = "M_Prop_Agua", Hex = "#1E6FD0", Transparent = true, Alpha = 0.55f },
            new MaterialSpec { Name = "M_Prop_Simbolo", Hex = "#FFD65A", EmissionHex = "#FFD65A", Outline = 0f },
            new MaterialSpec { Name = "M_Prop_SimboloAzul", Hex = "#6ED8FF", EmissionHex = "#6ED8FF", Outline = 0f },
            new MaterialSpec { Name = "M_Prop_Vermelho", Hex = "#B03A2E", Outline = 0.005f },
            new MaterialSpec { Name = "M_Prop_Giz", Hex = "#EDE9DE", Outline = 0f },
            new MaterialSpec { Name = "M_Prop_Cristal", Hex = "#BFE7F2", Transparent = true, Alpha = 0.65f },
        };

        static readonly string[] StationModels =
        {
            "Estante", "MesaDoSimbolo", "CalcinationStation", "DissolutioStation", "SublimationTable"
        };

        static readonly string[] PropModels =
        {
            "Balde", "PapirosCorrecao", "CasePistolaVarinha", "Bandeja", "PoteDeGiz"
        };

        [MenuItem("Fulliron/Prototype/Integrar Estacoes e Props")]
        public static void Integrate()
        {
            EnsureFolder("Assets/FullironAlchemist/Materials", "Stations");
            EnsureFolder("Assets/FullironAlchemist/Materials", "Props");
            var materials = EnsureMaterials();
            RemapAll(materials);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldRoot = GameObject.Find("EstacoesProps");
            if (oldRoot != null)
                Object.DestroyImmediate(oldRoot);

            var room = GameObject.Find("SalaDeAlquimia");
            if (room == null)
            {
                Debug.LogError("[Fulliron] SalaDeAlquimia não encontrada na cena.");
                return;
            }

            var root = new GameObject("EstacoesProps");
            var stations = new Dictionary<string, GameObject>();

            stations["Mesa"] = PlaceModel("MesaDoSimbolo", StationsFolder, "FE", 0f, "MesaDoSimbolo", root.transform, room, true);
            stations["ShelfFG"] = PlaceModel("Estante", StationsFolder, "FG", 0f, "Estante_FG", root.transform, room, true);
            stations["ShelfED"] = PlaceModel("Estante", StationsFolder, "ED", 0f, "Estante_ED", root.transform, room, true);
            stations["Calcination"] = PlaceModel("CalcinationStation", StationsFolder, "GH", 0f, "CalcinationStation", root.transform, room, true);
            stations["Dissolution"] = PlaceModel("DissolutioStation", StationsFolder, "DC", 0f, "DissolutioStation", root.transform, room, true);
            stations["Sublimation"] = PlaceModel("SublimationTable", StationsFolder, "AB", 0f, "SublimationTable", root.transform, room, true);

            PlaceModel("Balde", PropsFolder, "HA", -1.05f, "Balde", root.transform, room, false);
            var caseProp = PlaceModel("CasePistolaVarinha", PropsFolder, "HA", 1.10f, "CasePistolaVarinha", root.transform, room, false);
            var papiros = PlaceModel("PapirosCorrecao", PropsFolder, "CB", 0f, "PapirosCorrecao", root.transform, room, false);

            if (stations["Mesa"] != null)
                PlaceMesaProps(stations["Mesa"], root.transform);

            if (papiros != null)
                AddSign(papiros, FrontOf(room, "CB"), 0.10f, 0.108f, 0.82f, 0.20f, 0.034f,
                    "USE EM CASO DE\nDESBALANCEAMENTO DO\nCAMPO ENERGÉTICO");

            if (caseProp != null)
                AddSign(caseProp, FrontOf(room, "HA"), 0.10f, 0.098f, 0.98f, 0.20f, 0.038f,
                    "USE EM CASO DE\nHOMÚNUCULO RAIVOSO");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Fulliron] Estações e props integrados na Sala de Alquimia.");
        }

        static GameObject PlaceModel(string modelName, string folder, string edge, float tangentOffset,
            string instanceName, Transform parent, GameObject room, bool station)
        {
            string path = $"{folder}/{modelName}.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
            {
                Debug.LogError($"[Fulliron] Modelo não encontrado: {path}.");
                return null;
            }

            var wall = FindChild(room.transform, "Parede_" + edge);
            var renderer = wall != null ? wall.GetComponent<MeshRenderer>() : null;
            if (renderer == null)
            {
                Debug.LogError($"[Fulliron] Parede {edge} não encontrada.");
                return null;
            }

            var wallBounds = renderer.bounds;
            var wallCenter = new Vector3(wallBounds.center.x, 0f, wallBounds.center.z);
            var outward = new Vector3(wallCenter.x, 0f, wallCenter.z).normalized;
            var inward = -outward;
            var tangent = Vector3.Cross(Vector3.up, inward);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.gameObject.scene);
            instance.name = instanceName;
            instance.transform.SetParent(parent, true);
            instance.transform.position = Vector3.zero;
            instance.transform.rotation = Quaternion.LookRotation(inward, Vector3.up) * instance.transform.rotation;

            float depth = ExtentAlong(instance, outward);
            float protrusion = WallProtrusion(wall, inward, wallCenter);
            var position = wallCenter + tangent * tangentOffset + inward * (protrusion + depth + 0.03f);
            instance.transform.position = position;

            var placedBounds = GetWorldBounds(instance);
            if (placedBounds.min.y > 0.01f)
                instance.transform.position -= Vector3.up * (placedBounds.min.y - 0.005f);

            if (station)
                AddStationCollider(instance);
            else
                AddCollider(instance);

            Debug.Log($"[Fulliron] {instanceName}: aresta {edge}, {depth:0.00} m de fundura.");
            return instance;
        }

        static void PlaceMesaProps(GameObject mesa, Transform parent)
        {
            var trayPlaceholder = FindChild(mesa.transform, "Bandeja");
            var basketPlaceholder = FindChild(mesa.transform, "CestaDeGizes");
            var trayAnchor = FindChild(mesa.transform, "Anchor_Bandeja");
            var basketAnchor = FindChild(mesa.transform, "Anchor_PoteDeGiz");
            float yaw = mesa.transform.eulerAngles.y;
            var rotation = Quaternion.Euler(0f, yaw, 0f);

            if (trayPlaceholder != null)
                trayPlaceholder.gameObject.SetActive(false);
            if (basketPlaceholder != null)
                basketPlaceholder.gameObject.SetActive(false);
            foreach (var child in mesa.GetComponentsInChildren<Transform>(true))
                if (child.name.StartsWith("Giz_"))
                    child.gameObject.SetActive(false);

            var trayTarget = trayAnchor != null ? trayAnchor : trayPlaceholder;
            if (trayTarget != null)
                InstantiateProp("Bandeja", "Bandeja_Prop", parent, trayTarget.position, rotation);

            var basketTarget = basketAnchor != null ? basketAnchor : basketPlaceholder;
            if (basketTarget != null)
                InstantiateProp("PoteDeGiz", "PoteDeGiz_Prop", parent, basketTarget.position, rotation);
        }

        static GameObject InstantiateProp(string modelName, string instanceName, Transform parent,
            Vector3 position, Quaternion rotation)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsFolder}/{modelName}.fbx");
            if (model == null)
            {
                Debug.LogError($"[Fulliron] Prop não encontrado: {modelName}.");
                return null;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.gameObject.scene);
            instance.name = instanceName;
            instance.transform.SetParent(parent, true);
            instance.transform.position = position;
            instance.transform.rotation = rotation * instance.transform.rotation;
            AddCollider(instance);
            return instance;
        }

        static void AddSign(GameObject prop, Vector3 front, float heightOffset, float backOffset,
            float width, float height, float fontSize, string text)
        {
            var target = prop.transform;
            var propTop = GetWorldBounds(prop).max.y;
            var label = new GameObject(prop.name + "_Placa");
            label.transform.SetParent(target.parent, true);
            label.transform.position = new Vector3(target.position.x, propTop + heightOffset, target.position.z)
                                       - front * backOffset;
            label.transform.rotation = Quaternion.LookRotation(front, Vector3.up) * Quaternion.Euler(0f, 180f, 0f);

            var tmp = label.AddComponent<TextMeshPro>();
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = 0.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.color = new Color(0.95f, 0.89f, 0.72f);
            tmp.rectTransform.sizeDelta = new Vector2(width, height);
            tmp.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tmp.ForceMeshUpdate();

            float measuredWidth = Mathf.Max(0.0001f, tmp.textBounds.size.x);
            float measuredHeight = Mathf.Max(0.0001f, tmp.textBounds.size.y);
            float factor = Mathf.Min(width * 0.92f / measuredWidth, height * 0.92f / measuredHeight);
            tmp.fontSize = Mathf.Clamp(0.5f * factor, 0.01f, 4f);
            tmp.ForceMeshUpdate();

            var textRenderer = label.GetComponent<MeshRenderer>();
            if (textRenderer != null)
                textRenderer.sharedMaterial = tmp.fontSharedMaterial;
        }

        static Dictionary<string, Material> EnsureMaterials()
        {
            var result = new Dictionary<string, Material>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[Fulliron] URP Lit não encontrado.");
                return result;
            }

            foreach (var spec in Specs)
            {
                string folder = spec.Name.StartsWith("M_Est_") ? StationMaterialFolder : PropMaterialFolder;
                string path = $"{folder}/{spec.Name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }
                material.shader = shader;

                var color = ColorUtility.TryParseHtmlString(spec.Hex, out var parsed) ? parsed : Color.white;
                var finalColor = color;
                finalColor.a = spec.Transparent ? spec.Alpha : 1f;
                material.SetColor("_BaseColor", finalColor.linear);
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Smoothness", 0.25f);

                if (!string.IsNullOrEmpty(spec.EmissionHex))
                {
                    var emission = ColorUtility.TryParseHtmlString(spec.EmissionHex, out var parsedEmission)
                        ? parsedEmission
                        : color;
                    material.SetColor("_EmissionColor", emission.linear);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    material.SetColor("_EmissionColor", Color.black);
                    material.DisableKeyword("_EMISSION");
                }

                if (spec.Transparent)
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
                    ToonMaterialUtility.Convert(material, spec.Outline);
                }

                EditorUtility.SetDirty(material);
                result[spec.Name] = material;
            }
            return result;
        }

        static void RemapAll(Dictionary<string, Material> materials)
        {
            foreach (var name in StationModels)
                Remap($"{StationsFolder}/{name}.fbx", materials);
            foreach (var name in PropModels)
                Remap($"{PropsFolder}/{name}.fbx", materials);
        }

        static void Remap(string path, Dictionary<string, Material> materials)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return;
            foreach (var pair in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            importer.SaveAndReimport();
        }

        static float WallProtrusion(Transform wall, Vector3 inward, Vector3 wallCenter)
        {
            var filter = wall.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                return 0f;
            float centerDepth = Vector3.Dot(wallCenter, inward);
            float max = centerDepth;
            var mesh = filter.sharedMesh;
            var matrix = filter.transform.localToWorldMatrix;
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                max = Mathf.Max(max, Vector3.Dot(matrix.MultiplyPoint3x4(vertices[i]), inward));
            return Mathf.Max(0f, max - centerDepth);
        }

        static float ExtentAlong(GameObject root, Vector3 direction)
        {
            float max = 0f;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null)
                    continue;
                var bounds = mesh.bounds;
                var matrix = filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                    max = Mathf.Max(max, Vector3.Dot(matrix.MultiplyPoint3x4(corner), direction));
                }
            }
            return max;
        }

        static Bounds GetLocalBounds(GameObject root)
        {
            bool has = false;
            var bounds = new Bounds();
            var toLocal = root.transform.worldToLocalMatrix;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null)
                    continue;
                var meshBounds = mesh.bounds;
                var matrix = toLocal * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? meshBounds.min.x : meshBounds.max.x,
                        (i & 2) == 0 ? meshBounds.min.y : meshBounds.max.y,
                        (i & 4) == 0 ? meshBounds.min.z : meshBounds.max.z);
                    var point = matrix.MultiplyPoint3x4(corner);
                    if (!has)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        has = true;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }
            return bounds;
        }

        static Bounds GetWorldBounds(GameObject root)
        {
            bool has = false;
            var bounds = new Bounds();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!has)
                {
                    bounds = renderer.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            return bounds;
        }

        static void AddCollider(GameObject root)
        {
            var local = GetLocalBounds(root);
            var collider = root.GetComponent<BoxCollider>();
            if (collider == null)
                collider = root.AddComponent<BoxCollider>();
            collider.center = local.center;
            collider.size = local.size;
        }

        static void AddStationCollider(GameObject root)
        {
            var box = root.GetComponent<BoxCollider>();
            if (box != null)
                Object.DestroyImmediate(box);

            if (root.name.StartsWith("Estante"))
                return;

            Transform structure = null;
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.EndsWith("_Estrutura"))
                {
                    structure = child;
                    break;
                }
            }

            if (structure == null)
            {
                AddCollider(root);
                return;
            }

            var filter = structure.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                AddCollider(root);
                return;
            }

            var meshCollider = structure.GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = structure.gameObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = filter.sharedMesh;
            meshCollider.convex = false;
        }

        static Vector3 FrontOf(GameObject room, string edge)
        {
            var wall = FindChild(room.transform, "Parede_" + edge);
            var renderer = wall != null ? wall.GetComponent<MeshRenderer>() : null;
            if (renderer == null)
                return Vector3.forward;
            var center = renderer.bounds.center;
            return new Vector3(-center.x, 0f, -center.z).normalized;
        }

        static Transform FindChild(Transform root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == name || t.name.StartsWith(name + "."));
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
