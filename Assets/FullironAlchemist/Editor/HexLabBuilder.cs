using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

namespace Fulliron.Alchemy.Editor
{
    public static class HexLabBuilder
    {
        const string ScenePath = "Assets/Scenes/Laboratorium.unity";
        const string RootName = "FULLIRON_HEX_ROOM";
        const string KitPath = "Assets/BrokenVector/LowPolyDungeon/Prefabs";
        const string MeshFolder = "Assets/FullironAlchemist/Meshes";

        const float SideLength = 8f;
        const float CeilingY = 5.14f;
        const float Apothem = SideLength * 0.8660254f;
        const float Circumradius = SideLength;
        const float FloorStep = 4f;

        const string WallPrefab = KitPath + "/Tiles/Dungeon_Big_Wall.prefab";
        const string PillarPrefab = KitPath + "/Tiles/Pillar.prefab";
        const string FloorTilePrefab = KitPath + "/Tiles/FloorTIle.prefab";
        const string ChandelierPrefab = KitPath + "/Lamps/Chandelier.prefab";
        const string TorchPrefab = KitPath + "/Lamps/Torch.prefab";
        const string BannerPrefab = KitPath + "/Furniture/Banner.prefab";
        const string CarpetPrefab = KitPath + "/Furniture/Carpet_Red.prefab";
        const string TablePrefab = KitPath + "/Furniture/Table_Big.prefab";
        const string ShelfPrefab = KitPath + "/Furniture/Shelf.prefab";
        const string DeskPrefab = KitPath + "/Furniture/Desk.prefab";
        const string BarrelPrefab = KitPath + "/Furniture/Barrel_Closed.prefab";
        const string ChestPrefab = KitPath + "/Furniture/Chest.prefab";
        const string CauldronPrefab = KitPath + "/Clutter/Cauldron_Full.prefab";
        const string FirewoodPrefab = KitPath + "/Clutter/FirewoodStack.prefab";
        const string DoorLeftPrefab = KitPath + "/Tiles/DoorGate_Wooden_Left.prefab";
        const string DoorRightPrefab = KitPath + "/Tiles/DoorGate_Wooden_Right.prefab";

        const string ClutterPath = KitPath + "/Clutter";
        const string StoneMaterial = "Assets/FullironAlchemist/Materials/M_Stone.mat";
        const string WoodDarkMaterial = "Assets/FullironAlchemist/Materials/M_WoodDark.mat";

        [MenuItem("Fulliron/Prototype/Construir Sala Hexagonal", priority = 1)]
        public static void BuildFromMenu()
        {
            Build();
        }

        public static void BuildBatch()
        {
            Build();
            RenderPreviews();
        }

        public static void RenderPreviewBatch()
        {
            RenderPreviews();
        }

        static void Build()
        {
            if (!EnsureScene())
                return;

            var scene = EditorSceneManager.GetActiveScene();
            RemoveObject("Room");
            RemoveObject(RootName);

            var root = new GameObject(RootName).transform;
            root.position = Vector3.zero;
            root.rotation = Quaternion.identity;
            root.localScale = Vector3.one;

            BuildShell(root);
            BuildFloor(root);
            BuildCeiling(root);
            BuildFurniture(root);
            BuildTorches(root);
            BuildLights(root);
            ConfigureEnvironment();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Fulliron] Sala hexagonal construída em " + ScenePath + ".");
        }

        static bool EnsureScene()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.path == ScenePath)
                return true;

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (sceneAsset == null)
            {
                Debug.LogError("[Fulliron] Cena não encontrada: " + ScenePath);
                return false;
            }

            EditorSceneManager.OpenScene(ScenePath);
            return true;
        }

        static void RemoveObject(string name)
        {
            var target = GameObject.Find(name);
            if (target == null)
                return;

            Object.DestroyImmediate(target);
        }

        static void BuildShell(Transform root)
        {
            var shell = new GameObject("Shell").transform;
            shell.SetParent(root, false);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                var position = Polar(angle, Apothem);
                ImportedAssetUtility.Spawn(
                    WallPrefab,
                    shell,
                    "Wall_" + i,
                    position,
                    angle + 180f,
                    PropPlacement.Floor);
            }

            for (int i = 0; i < 6; i++)
            {
                float angle = 30f + i * 60f;
                var position = Polar(angle, Circumradius);
                var pillar = ImportedAssetUtility.Spawn(
                    PillarPrefab,
                    shell,
                    "Pillar_" + i,
                    position,
                    angle,
                    PropPlacement.Floor);
                if (pillar != null)
                    pillar.transform.localScale = new Vector3(1.15f, 1f, 1.15f);
            }
        }

        static void BuildFloor(Transform root)
        {
            var floor = GameObject.Find("HexFloor");
            if (floor == null)
                floor = GameObject.Find("Plane");
            if (floor == null)
                floor = new GameObject("HexFloor");

            floor.name = "HexFloor";
            floor.transform.SetParent(null);
            floor.transform.position = Vector3.zero;
            floor.transform.rotation = Quaternion.identity;
            floor.transform.localScale = Vector3.one;

            var colliderMesh = EnsureHexMesh("Assets/FullironAlchemist/Meshes/HexFloor.asset", Circumradius, true);

            var meshFilter = floor.GetComponent<MeshFilter>();
            if (meshFilter == null)
                meshFilter = floor.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = colliderMesh;

            var meshRenderer = floor.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
                meshRenderer.enabled = false;

            var meshCollider = floor.GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = floor.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = colliderMesh;
            meshCollider.convex = false;

            var teleportArea = floor.GetComponent<TeleportationArea>();
            if (teleportArea == null)
            {
                teleportArea = floor.AddComponent<TeleportationArea>();
                teleportArea.interactionLayers = InteractionLayerMask.GetMask("Teleport");
            }

            var tiles = new GameObject("FloorTiles").transform;
            tiles.SetParent(root, false);

            int index = 0;
            for (float x = -Circumradius + FloorStep * 0.5f; x <= Circumradius; x += FloorStep)
            {
                for (float z = -Circumradius + FloorStep * 0.5f; z <= Circumradius; z += FloorStep)
                {
                    var tile = ImportedAssetUtility.Spawn(
                        FloorTilePrefab,
                        tiles,
                        "FloorTile_" + index,
                        new Vector3(x, -0.14f, z),
                        0f,
                        PropPlacement.Floor);
                    if (tile != null)
                        ImportedAssetUtility.RemoveColliders(tile);
                    index++;
                }
            }
        }

        static void BuildCeiling(Transform root)
        {
            var shell = new GameObject("Ceiling").transform;
            shell.SetParent(root, false);

            var ceiling = new GameObject("CeilingSurface");
            ceiling.transform.SetParent(shell, false);
            ceiling.transform.localPosition = new Vector3(0f, CeilingY, 0f);

            var mesh = EnsureHexMesh("Assets/FullironAlchemist/Meshes/HexCeiling.asset", Circumradius, false);
            var filter = ceiling.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = ceiling.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LoadMaterial(StoneMaterial, new Color(0.42f, 0.4f, 0.36f));

            for (int i = 0; i < 3; i++)
            {
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                beam.name = "Beam_" + i;
                beam.transform.SetParent(shell, false);
                beam.transform.localPosition = new Vector3(0f, CeilingY - 0.2f, 0f);
                beam.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
                beam.transform.localScale = new Vector3(Apothem * 2f, 0.28f, 0.3f);
                var beamCollider = beam.GetComponent<Collider>();
                if (beamCollider != null)
                    Object.DestroyImmediate(beamCollider);
                var beamRenderer = beam.GetComponent<MeshRenderer>();
                beamRenderer.sharedMaterial = LoadMaterial(WoodDarkMaterial, new Color(0.24f, 0.15f, 0.09f));
            }

            var chandelier = ImportedAssetUtility.Spawn(
                ChandelierPrefab,
                shell,
                "Chandelier",
                new Vector3(0f, CeilingY, 0.4f),
                0f,
                PropPlacement.Hanging,
                true);

            if (chandelier != null)
            {
                var lights = chandelier.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < lights.Length; i++)
                    lights[i].enabled = false;
            }
        }

        static void BuildFurniture(Transform root)
        {
            var furniture = new GameObject("Furniture").transform;
            furniture.SetParent(root, false);

            var carpet = ImportedAssetUtility.Spawn(
                CarpetPrefab,
                furniture,
                "Carpet",
                new Vector3(0f, 0.01f, 1.1f),
                0f,
                PropPlacement.Floor);
            if (carpet != null)
                ImportedAssetUtility.RemoveColliders(carpet);

            var table = ImportedAssetUtility.Spawn(
                TablePrefab,
                furniture,
                "AlchemyTable",
                Polar(0f, 5.5f),
                180f,
                PropPlacement.Floor);

            if (table != null)
            {
                var tableBounds = ImportedAssetUtility.GetBounds(table);
                float top = tableBounds.max.y + 0.002f;
                var tableCenter = tableBounds.center;
                SpawnClutter(furniture, "Cauldron_Small", tableCenter + new Vector3(-1.2f, 0f, 0.1f), 12f, top);
                SpawnClutter(furniture, "Flask", tableCenter + new Vector3(-0.55f, 0f, -0.35f), 0f, top);
                SpawnClutter(furniture, "Beaker_Full_Var1", tableCenter + new Vector3(-0.1f, 0f, 0.25f), 0f, top);
                SpawnClutter(furniture, "Book_Open", tableCenter + new Vector3(0.7f, 0f, -0.2f), 20f, top);
                SpawnClutter(furniture, "Scroll_Open", tableCenter + new Vector3(1.25f, 0f, 0.25f), -15f, top);
                SpawnClutterAsset(furniture, KitPath + "/Lamps/Candlestick.prefab", "Candlestick_Table", tableCenter + new Vector3(1.45f, 0f, 0.55f), 0f, top);
            }

            ImportedAssetUtility.Spawn(
                ShelfPrefab,
                furniture,
                "Shelf_NW_0",
                Polar(300f, 6.75f) + Tangent(300f) * -1.3f,
                120f,
                PropPlacement.WallBase);
            ImportedAssetUtility.Spawn(
                ShelfPrefab,
                furniture,
                "Shelf_NW_1",
                Polar(300f, 6.75f) + Tangent(300f) * 1.3f,
                120f,
                PropPlacement.WallBase);

            var desk = ImportedAssetUtility.Spawn(
                DeskPrefab,
                furniture,
                "Desk_NE",
                Polar(60f, 6.75f),
                240f,
                PropPlacement.WallBase);
            if (desk != null)
            {
                var deskBounds = ImportedAssetUtility.GetBounds(desk);
                SpawnClutter(furniture, "CrystalBall", deskBounds.center + new Vector3(0f, 0f, 0f), 0f, deskBounds.max.y + 0.002f);
                SpawnClutter(furniture, "Book_Big_Green", deskBounds.center + new Vector3(0.5f, 0f, 0.2f), 0f, deskBounds.max.y + 0.002f);
            }

            ImportedAssetUtility.Spawn(
                CauldronPrefab,
                furniture,
                "Cauldron_SW",
                Polar(240f, 5.4f),
                60f,
                PropPlacement.Floor);
            ImportedAssetUtility.Spawn(
                FirewoodPrefab,
                furniture,
                "Firewood_SW",
                Polar(240f, 5.4f) + Tangent(240f) * 1.1f,
                60f,
                PropPlacement.Floor);

            ImportedAssetUtility.Spawn(
                BarrelPrefab,
                furniture,
                "Barrel_SE_0",
                Polar(120f, 5.5f) + Tangent(120f) * -0.8f,
                300f,
                PropPlacement.Floor);
            ImportedAssetUtility.Spawn(
                BarrelPrefab,
                furniture,
                "Barrel_SE_1",
                Polar(120f, 5.8f) + Tangent(120f) * 0.1f,
                300f,
                PropPlacement.Floor);
            ImportedAssetUtility.Spawn(
                ChestPrefab,
                furniture,
                "Chest_SE",
                Polar(120f, 5.4f) + Tangent(120f) * 0.9f,
                280f,
                PropPlacement.Floor);

            var doorAngle = 180f;
            var doorRadius = Apothem - 0.12f;
            var doorCenter = Polar(doorAngle, doorRadius);
            var doorTangent = Tangent(doorAngle);
            ImportedAssetUtility.Spawn(
                DoorLeftPrefab,
                furniture,
                "Door_Left",
                doorCenter + doorTangent * -0.86f,
                doorAngle + 180f,
                PropPlacement.WallBase);
            ImportedAssetUtility.Spawn(
                DoorRightPrefab,
                furniture,
                "Door_Right",
                doorCenter + doorTangent * 0.86f,
                doorAngle + 180f,
                PropPlacement.WallBase);

            SpawnBanner(furniture, doorAngle, -2.7f, 1.0f, "Banner_South_0");
            SpawnBanner(furniture, doorAngle, 2.7f, 1.0f, "Banner_South_1");
            SpawnBanner(furniture, 0f, 0f, 1.2f, "Banner_North");
        }

        static void SpawnClutter(Transform parent, string prefabName, Vector3 position, float yaw, float top)
        {
            SpawnClutterAsset(parent, ClutterPath + "/" + prefabName + ".prefab", prefabName, position, yaw, top);
        }

        static void SpawnClutterAsset(Transform parent, string assetPath, string name, Vector3 position, float yaw, float top)
        {
            ImportedAssetUtility.Spawn(
                assetPath,
                parent,
                name + "_" + Mathf.RoundToInt(position.x * 10f) + "_" + Mathf.RoundToInt(position.z * 10f),
                new Vector3(position.x, top, position.z),
                yaw,
                PropPlacement.Floor);
        }

        static void SpawnBanner(Transform parent, float wallAngle, float tangentOffset, float y, string name)
        {
            var position = Polar(wallAngle, Apothem - 0.12f) + Tangent(wallAngle) * tangentOffset;
            position.y = y;
            ImportedAssetUtility.Spawn(
                BannerPrefab,
                parent,
                name,
                position,
                wallAngle + 180f,
                PropPlacement.WallBase);
        }

        static void BuildTorches(Transform root)
        {
            var torches = new GameObject("Torches").transform;
            torches.SetParent(root, false);

            float[] angles = { 60f, 120f, 240f, 300f };
            for (int i = 0; i < angles.Length; i++)
            {
                float angle = angles[i];
                var position = Polar(angle, Apothem - 0.16f);
                position.y = 2.45f;
                var torch = ImportedAssetUtility.Spawn(
                    TorchPrefab,
                    torches,
                    "Torch_" + i,
                    position,
                    angle + 180f,
                    PropPlacement.WallCenter);

                if (torch == null)
                    continue;

                var lights = torch.GetComponentsInChildren<Light>(true);
                for (int l = 0; l < lights.Length; l++)
                {
                    lights[l].type = LightType.Point;
                    lights[l].range = 5.5f;
                    lights[l].intensity = 1.5f;
                    lights[l].color = new Color(1f, 0.72f, 0.42f);
                    lights[l].shadows = LightShadows.None;
                }
            }
        }

        static void BuildLights(Transform root)
        {
            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);

            CreatePointLight(lights, "Light_Center", new Vector3(0f, 4f, 0.4f), 2.8f, 18f, new Color(1f, 0.86f, 0.68f));
            CreatePointLight(lights, "Light_Symbol", new Vector3(0f, 2.5f, 2.6f), 1.8f, 5f, new Color(1f, 0.93f, 0.82f));
            CreatePointLight(lights, "Light_Grimoire", new Vector3(-2.3f, 2.3f, 2.3f), 1.6f, 4f, new Color(1f, 0.93f, 0.82f));
            CreatePointLight(lights, "Light_ShelfEast", new Vector3(3.2f, 2.3f, 2.2f), 1.4f, 5f, new Color(1f, 0.93f, 0.82f));
            CreatePointLight(lights, "Light_ShelfWest", new Vector3(-3.2f, 2.3f, 1.2f), 1.4f, 5f, new Color(1f, 0.93f, 0.82f));
            CreatePointLight(lights, "Light_Door", new Vector3(0f, 3f, -5.8f), 1.8f, 7f, new Color(1f, 0.82f, 0.58f));
        }

        static void CreatePointLight(Transform parent, string name, Vector3 position, float intensity, float range, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = intensity;
            light.range = range;
            light.color = color;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
        }

        static void ConfigureEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.25f, 0.2f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0.4f;
        }

        static Material LoadMaterial(string path, Color fallbackColor)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var created = new Material(shader);
            created.name = Path.GetFileNameWithoutExtension(path);
            if (created.HasProperty("_BaseColor"))
                created.SetColor("_BaseColor", fallbackColor);
            EnsureFolder(MeshFolder);
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        static Mesh EnsureHexMesh(string path, float radius, bool facingUp)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null && Mathf.Abs(existing.bounds.extents.x - radius) < 0.01f)
                return existing;
            if (existing != null)
                AssetDatabase.DeleteAsset(path);

            var vertices = new Vector3[7];
            var uvs = new Vector2[7];
            var normals = new Vector3[7];
            var triangles = new int[18];

            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            normals[0] = facingUp ? Vector3.up : Vector3.down;

            for (int i = 0; i < 6; i++)
            {
                float angle = (30f + i * 60f) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                uvs[i + 1] = new Vector2(vertices[i + 1].x / (radius * 2f) + 0.5f, vertices[i + 1].z / (radius * 2f) + 0.5f);
                normals[i + 1] = normals[0];
            }

            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                int index = i * 3;
                if (facingUp)
                {
                    triangles[index] = 0;
                    triangles[index + 1] = i + 1;
                    triangles[index + 2] = next + 1;
                }
                else
                {
                    triangles[index] = 0;
                    triangles[index + 1] = next + 1;
                    triangles[index + 2] = i + 1;
                }
            }

            var mesh = new Mesh();
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            EnsureFolder(MeshFolder);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Vector3 Polar(float angleDegrees, float radius)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
        }

        static Vector3 Tangent(float angleDegrees)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;
            int lastSlash = folder.LastIndexOf('/');
            if (lastSlash <= 0)
                return;
            EnsureFolder(folder.Substring(0, lastSlash));
            AssetDatabase.CreateFolder(folder.Substring(0, lastSlash), folder.Substring(lastSlash + 1));
        }

        static void RenderPreviews()
        {
            if (!EnsureScene())
                return;

            Directory.CreateDirectory("Logs");

            var cameraObject = new GameObject("HexPreviewCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 72f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 80f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.02f, 0.03f);

            RenderView(camera, "North", new Vector3(0f, 1.7f, -4.5f), new Vector3(0f, 1.6f, 4f), false);
            RenderView(camera, "South", new Vector3(0f, 1.7f, 3f), new Vector3(0f, 1.6f, -6f), false);
            RenderView(camera, "East", new Vector3(-2f, 1.7f, 0.6f), new Vector3(6f, 1.5f, 0.6f), false);
            RenderView(camera, "West", new Vector3(2f, 1.7f, 0.6f), new Vector3(-6f, 1.5f, 0.6f), false);
            RenderView(camera, "Top", new Vector3(0f, 18f, 0.01f), new Vector3(0f, 0f, 0f), true);

            Object.DestroyImmediate(cameraObject);
        }

        static void RenderView(Camera camera, string name, Vector3 position, Vector3 target, bool orthographic)
        {
            camera.transform.position = position;
            camera.transform.LookAt(target);
            camera.orthographic = orthographic;
            camera.orthographicSize = 9.5f;

            const int width = 1280;
            const int height = 720;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();

            File.WriteAllBytes("Logs/HexPreview_" + name + ".png", texture.EncodeToPNG());

            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(texture);
        }
    }
}
