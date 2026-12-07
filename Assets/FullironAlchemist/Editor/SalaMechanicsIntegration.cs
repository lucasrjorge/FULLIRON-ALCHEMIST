using System.Collections.Generic;
using Fulliron.Alchemy;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace Fulliron.Alchemy.Editor
{
    public static partial class PrototypeBuilder
    {
        const string SalaScenePath = "Assets/Scenes/SalaDeAlquimia.unity";
        const string MechanicsRootName = "Mecanicas_SalaDeAlquimia";
        const float SymbolSurfaceTilt = 19.4f;

        [MenuItem("Fulliron/Prototype/Integrar Mecanicas na Sala de Alquimia", priority = 3)]
        public static void IntegrateSalaMechanics()
        {
            if (!CanBuild())
                return;

            EnsureFolders();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.OpenScene(SalaScenePath, OpenSceneMode.Single);

            var materials = CreateMaterials();
            var data = CreateData();
            if (data == null || data.Database == null || data.Symbol == null)
            {
                Debug.LogError("[Fulliron] Não foi possível preparar os dados de alquimia.");
                return;
            }

            var itemPrefab = CreateItemPrefab(materials);
            if (itemPrefab == null)
            {
                Debug.LogError("[Fulliron] Não foi possível criar o prefab Item_Base.");
                return;
            }

            var oldRoot = GameObject.Find(MechanicsRootName);
            if (oldRoot != null)
                Object.DestroyImmediate(oldRoot);

            var room = GameObject.Find("SalaDeAlquimia");
            if (room == null)
            {
                Debug.LogError("[Fulliron] SalaDeAlquimia não encontrada.");
                return;
            }

            var mechanicsRoot = new GameObject(MechanicsRootName);
            var roomCenter = new Vector3(room.transform.position.x, 0f, room.transform.position.z);

            var grimoire = EnsureGrimoireManager(mechanicsRoot.transform, data.Database);
            var symbolTable = BuildSalaSymbolTable(mechanicsRoot.transform, roomCenter, materials, data, itemPrefab, grimoire);

            var shelfFG = FindSceneObject("Estante_FG");
            var shelfED = FindSceneObject("Estante_ED");
            if (shelfFG != null)
                BuildSalaShelf(mechanicsRoot.transform, shelfFG, data.Database, itemPrefab, materials,
                    new[] { "sulfur", "mercury", "salt", "dew", "iron" }, "FG");
            if (shelfED != null)
                BuildSalaShelf(mechanicsRoot.transform, shelfED, data.Database, itemPrefab, materials,
                    new[] { "silver", "copper", "tin", "lead", "gold" }, "ED");

            var calcination = FindSceneObject("CalcinationStation");
            if (calcination != null)
                BuildSalaCalcination(mechanicsRoot.transform, roomCenter, calcination, data, itemPrefab, materials, grimoire);

            var dissolution = FindSceneObject("DissolutioStation");
            if (dissolution != null)
                BuildSalaDissolution(mechanicsRoot.transform, roomCenter, dissolution, data, itemPrefab, materials, grimoire);

            var sublimation = FindSceneObject("SublimationTable");
            if (sublimation != null)
                BuildSalaSublimation(mechanicsRoot.transform, roomCenter, sublimation, data, itemPrefab, materials, grimoire);

            BuildHazards(mechanicsRoot.transform, symbolTable, materials);
            RepositionHazards(mechanicsRoot.transform, roomCenter, data, itemPrefab);

            BuildLabReset(mechanicsRoot.transform, materials);
            BuildLocomotionSettings(mechanicsRoot.transform, materials);
            BuildLabPersistence(mechanicsRoot.transform, data, itemPrefab, "fulliron.lab.sala");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SalaScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Fulliron] Mecânicas integradas na Sala de Alquimia.");
        }

        static GrimoireManager EnsureGrimoireManager(Transform parent, AlchemyDatabase database)
        {
            var existing = Object.FindAnyObjectByType<GrimoireManager>();
            if (existing != null)
                return existing;

            var go = new GameObject("GrimoireManager");
            go.transform.SetParent(parent, false);
            var manager = go.AddComponent<GrimoireManager>();
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("database").objectReferenceValue = database;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return manager;
        }

        static SymbolTable BuildSalaSymbolTable(
            Transform parent,
            Vector3 roomCenter,
            PrototypeMaterials materials,
            PrototypeData data,
            AlchemicalItem itemPrefab,
            GrimoireManager grimoire)
        {
            var mesa = FindSceneObject("MesaDoSimbolo");
            if (mesa == null)
            {
                Debug.LogError("[Fulliron] MesaDoSimbolo não encontrada.");
                return null;
            }

            var mesaBounds = GetRendererBounds(mesa);
            var front = Horizontal(roomCenter - mesa.transform.position);
            var parchment = FindChildRecursive(mesa.transform, "Pergaminho");
            var surfaceRotation = Quaternion.LookRotation(front) * Quaternion.Euler(SymbolSurfaceTilt, 0f, 0f);
            var surfaceCenter = parchment != null
                ? GetRendererBounds(parchment.gameObject).center + surfaceRotation * Vector3.up * 0.004f
                : mesaBounds.center + Vector3.up * 0.88f;
            var surfaceSize = new Vector2(2.2f, 0.9f);
            var surfaceUp = surfaceRotation * Vector3.up;

            var surfaceRoot = new GameObject("Mecanica_DrawingSurface");
            surfaceRoot.transform.SetParent(parent, true);
            surfaceRoot.transform.SetPositionAndRotation(surfaceCenter, surfaceRotation);
            var surface = surfaceRoot.AddComponent<SymbolDrawingSurface>();

            var surfaceSerialized = new SerializedObject(surface);
            surfaceSerialized.FindProperty("surfaceSize").vector2Value = surfaceSize;
            surfaceSerialized.FindProperty("strokeMaterial").objectReferenceValue = materials.Symbol;
            surfaceSerialized.ApplyModifiedPropertiesWithoutUndo();

            var buttonsY = mesa.transform.position.y + 0.825f;
            var clearButton = CreateButton(parent, "ClearDrawingButton",
                new Vector3(surfaceCenter.x, buttonsY, surfaceCenter.z)
                + surfaceRoot.transform.right * -1.48f + front * 0.34f,
                materials, "LIMPAR");

            var stylusRoot = new GameObject("Mecanica_Estilete");
            stylusRoot.transform.SetParent(parent, true);
            var stylusCenter = new Vector3(surfaceCenter.x, buttonsY + 0.05f, surfaceCenter.z)
                               + surfaceRoot.transform.right * 1.48f - front * 0.34f;
            stylusRoot.transform.SetPositionAndRotation(stylusCenter,
                Quaternion.LookRotation(front) * Quaternion.Euler(0f, 0f, 90f));
            var stylusBody = stylusRoot.AddComponent<Rigidbody>();
            stylusBody.useGravity = false;
            var stylusCollider = stylusRoot.AddComponent<BoxCollider>();
            stylusCollider.size = new Vector3(0.05f, 0.3f, 0.05f);
            var stylusGrab = stylusRoot.AddComponent<XRGrabInteractable>();
            CreateCylinder(stylusRoot.transform, "Body", Vector3.zero, 0.015f, 0.28f, materials.WoodLight, false);
            var tip = new GameObject("Tip");
            tip.transform.SetParent(stylusRoot.transform, false);
            tip.transform.localPosition = new Vector3(0f, -0.14f, 0f);
            CreateSphere(tip.transform, "Nib", Vector3.zero, 0.04f, materials.Symbol, false);

            surfaceSerialized = new SerializedObject(surface);
            surfaceSerialized.FindProperty("stylusTip").objectReferenceValue = tip.transform;
            surfaceSerialized.FindProperty("stylusGrab").objectReferenceValue = stylusGrab;
            surfaceSerialized.FindProperty("clearButton").objectReferenceValue = clearButton;
            surfaceSerialized.ApplyModifiedPropertiesWithoutUndo();

            var anchors = new Vector2[]
            {
                new Vector2(0.5f - 1.0f / surfaceSize.x, 0.5f - 0.425f / surfaceSize.y),
                new Vector2(0.5f + 1.0f / surfaceSize.x, 0.5f - 0.425f / surfaceSize.y),
                new Vector2(0.5f - 1.0f / surfaceSize.x, 0.5f + 0.425f / surfaceSize.y),
                new Vector2(0.5f + 1.0f / surfaceSize.x, 0.5f + 0.425f / surfaceSize.y)
            };
            var elements = new[]
            {
                AlchemicalElement.Aqua,
                AlchemicalElement.Ignis,
                AlchemicalElement.Terra,
                AlchemicalElement.Aer
            };

            var salaSymbol = BuildSalaSymbolTemplate(data.Symbol, anchors, elements);
            if (salaSymbol == null)
                salaSymbol = data.Symbol;

            var anchorZones = new PhysicalItemZone[4];
            var offsets = new[]
            {
                new Vector3(-1.0f, 0f, -0.425f),
                new Vector3(1.0f, 0f, -0.425f),
                new Vector3(-1.0f, 0f, 0.425f),
                new Vector3(1.0f, 0f, 0.38f)
            };

            var right = surfaceRoot.transform.right;
            var forward = surfaceRoot.transform.forward;
            for (int i = 0; i < anchorZones.Length; i++)
            {
                var pos = surfaceCenter + right * offsets[i].x + forward * offsets[i].z + surfaceUp * 0.012f;
                anchorZones[i] = CreateElementAnchorZone(parent, "Mecanica_Anchor_" + elements[i],
                    pos, surfaceRotation, elements[i], materials);
            }

            var castButton = CreateButton(parent, "CastButton",
                new Vector3(surfaceCenter.x, buttonsY, surfaceCenter.z)
                + right * 1.48f + front * 0.34f,
                materials, "CONJURAR");

            var resultSpawn = new GameObject("Mecanica_ResultSpawn").transform;
            resultSpawn.SetParent(parent, true);
            resultSpawn.position = surfaceCenter + front * 0.38f + Vector3.up * 0.28f;

            var status = CreateWorldText(parent, "SymbolStatus", "",
                surfaceCenter - forward * 0.58f + Vector3.up * 0.52f,
                Quaternion.LookRotation(front), 0.02f, 24f, new Vector2(20f, 4f),
                new Color(1f, 0.92f, 0.65f));

            var castZone = new GameObject("Mecanica_CastZone");
            castZone.transform.SetParent(parent, true);
            castZone.transform.position = surfaceCenter + Vector3.up * 0.25f;
            var zoneCollider = castZone.AddComponent<BoxCollider>();
            zoneCollider.size = new Vector3(surfaceSize.x + 1.2f, 1.7f, 1.5f);
            zoneCollider.isTrigger = true;
            var gesture = castZone.AddComponent<CastGestureDetector>();
            var gestureSerialized = new SerializedObject(gesture);
            gestureSerialized.FindProperty("castZone").objectReferenceValue = zoneCollider;
            gestureSerialized.ApplyModifiedPropertiesWithoutUndo();

            var table = new GameObject("Mecanica_SymbolTable");
            table.transform.SetParent(parent, true);
            table.transform.position = mesaBounds.center;
            var symbolTable = table.AddComponent<SymbolTable>();
            var serialized = new SerializedObject(symbolTable);
            serialized.FindProperty("database").objectReferenceValue = data.Database;
            serialized.FindProperty("castButton").objectReferenceValue = castButton;
            serialized.FindProperty("grimoire").objectReferenceValue = grimoire;
            serialized.FindProperty("resultItemPrefab").objectReferenceValue = itemPrefab;
            serialized.FindProperty("resultSpawn").objectReferenceValue = resultSpawn;
            serialized.FindProperty("feedbackText").objectReferenceValue = status;
            serialized.FindProperty("wrongPlacementSpawn").objectReferenceValue = resultSpawn;
            serialized.FindProperty("drawingSurface").objectReferenceValue = surface;
            var templates = serialized.FindProperty("symbolTemplates");
            templates.arraySize = 1;
            templates.GetArrayElementAtIndex(0).objectReferenceValue = salaSymbol;
            serialized.FindProperty("castGesture").objectReferenceValue = gesture;
            serialized.FindProperty("symbolId").stringValue = "ouro";
            var socketArray = serialized.FindProperty("sockets");
            socketArray.arraySize = 0;
            var zoneArray = serialized.FindProperty("anchorZones");
            zoneArray.arraySize = anchorZones.Length;
            for (int i = 0; i < anchorZones.Length; i++)
                zoneArray.GetArrayElementAtIndex(i).objectReferenceValue = anchorZones[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            BuildSalaGrimoireBoard(parent, roomCenter, mesa, grimoire, materials);
            return symbolTable;
        }

        static void BuildSalaGrimoireBoard(
            Transform parent,
            Vector3 roomCenter,
            GameObject mesa,
            GrimoireManager manager,
            PrototypeMaterials materials)
        {
            var book = FindChildRecursive(mesa.transform, "Grimorio");
            var bookPosition = book != null
                ? GetRendererBounds(book.gameObject).center
                : mesa.transform.position + Vector3.up * 1.2f;
            var front = Horizontal(roomCenter - mesa.transform.position);

            var boardRoot = new GameObject("Mecanica_GrimoireBoard");
            boardRoot.transform.SetParent(parent, true);
            boardRoot.transform.position = bookPosition - front * 0.40f + Vector3.up * 0.33f;
            boardRoot.transform.rotation = Quaternion.LookRotation(front) * Quaternion.Euler(-9f, 0f, 0f);

            var boardBottom = boardRoot.transform.position - boardRoot.transform.up * 0.20f;
            var supportHeight = Mathf.Max(0.06f, boardBottom.y - bookPosition.y + 0.04f);
            var supportsRoot = new GameObject("Supports");
            supportsRoot.transform.SetParent(parent, true);
            supportsRoot.transform.position = boardBottom;
            supportsRoot.transform.rotation = Quaternion.LookRotation(front);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox(supportsRoot.transform, "Support_" + (side > 0 ? "D" : "E"),
                    new Vector3(side * 0.30f, -supportHeight * 0.5f, -0.03f),
                    new Vector3(0.04f, supportHeight, 0.04f), materials.WoodDark, false);
                CreateBox(supportsRoot.transform, "Foot_" + (side > 0 ? "D" : "E"),
                    new Vector3(side * 0.30f, -supportHeight + 0.015f, 0f),
                    new Vector3(0.12f, 0.03f, 0.16f), materials.WoodDark, false);
            }
            CreateBox(supportsRoot.transform, "Support_Back",
                new Vector3(0f, -supportHeight * 0.5f, -0.05f),
                new Vector3(0.66f, 0.03f, 0.03f), materials.WoodDark, false);

            CreateBox(boardRoot.transform, "Panel", new Vector3(0f, 0f, -0.02f),
                new Vector3(0.62f, 0.40f, 0.02f), materials.Pages, false);

            var title = CreateBoardText(boardRoot.transform, "Title", "GRIMÓRIO",
                new Vector3(0f, 0.135f, 0.12f), 0.30f, new Vector2(0.58f, 0.08f),
                new Color(0.16f, 0.10f, 0.05f), TextAlignmentOptions.Center);
            var reactions = CreateBoardText(boardRoot.transform, "Reactions", "Reações:",
                new Vector3(-0.15f, -0.04f, 0.12f), 0.13f, new Vector2(0.27f, 0.20f),
                new Color(0.20f, 0.13f, 0.06f), TextAlignmentOptions.TopLeft);
            var components = CreateBoardText(boardRoot.transform, "Components", "Componentes:",
                new Vector3(0.15f, -0.04f, 0.12f), 0.13f, new Vector2(0.27f, 0.20f),
                new Color(0.20f, 0.13f, 0.06f), TextAlignmentOptions.TopLeft);

            var board = boardRoot.AddComponent<GrimoireBoard>();
            var serialized = new SerializedObject(board);
            serialized.FindProperty("manager").objectReferenceValue = manager;
            serialized.FindProperty("titleText").objectReferenceValue = title;
            serialized.FindProperty("reactionsText").objectReferenceValue = reactions;
            serialized.FindProperty("componentsText").objectReferenceValue = components;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static TextMeshPro CreateBoardText(Transform parent, string name, string text,
            Vector3 localPosition, float fontSize, Vector2 rectSize, Color color,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            go.transform.localScale = Vector3.one;

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.fontSize = fontSize;
            tmp.text = text;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = rectSize;
            tmp.ForceMeshUpdate();

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && tmp.font != null)
                renderer.sharedMaterial = tmp.font.material;
            return tmp;
        }

        static void BuildSalaShelf(
            Transform parent,
            GameObject shelf,
            AlchemyDatabase database,
            AlchemicalItem itemPrefab,
            PrototypeMaterials materials,
            string[] componentIds,
            string label)
        {
            var shelfBounds = GetRendererBounds(shelf);
            for (int i = 0; i < 5 && i < componentIds.Length; i++)
            {
                var artButton = FindChildRecursive(shelf.transform, "Botao_Fileira_" + (i + 1));
                if (artButton == null)
                    continue;

                var right = Horizontal(shelf.transform.right);
                if (right.sqrMagnitude < 0.001f)
                    right = Horizontal(artButton.position - shelf.transform.position);
                var front = Horizontal(-shelf.transform.position);
                var rowPosition = new Vector3(shelfBounds.center.x, artButton.position.y + 0.05f,
                    shelfBounds.center.z) + front * 0.20f;

                var row = new GameObject("Mecanica_ShelfRow_" + label + "_" + (i + 1));
                row.transform.SetParent(parent, true);
                row.transform.position = rowPosition;
                var slotOffsets = new[] { -0.66f, 0f, 0.66f };
                var slots = new Transform[slotOffsets.Length];
                for (int s = 0; s < slots.Length; s++)
                {
                    var slot = new GameObject("Slot_" + (s + 1)).transform;
                    slot.SetParent(row.transform, false);
                    slot.localPosition = right * slotOffsets[s] + Vector3.up * 0.02f;
                    slots[s] = slot;
                }

                var restockButton = CreateButton(parent, "Restock_" + label + "_" + (i + 1),
                    artButton.position + Vector3.up * 0.03f, materials, "REPOR");

                var shelfRow = row.AddComponent<ShelfRow>();
                var serialized = new SerializedObject(shelfRow);
                serialized.FindProperty("component").objectReferenceValue = database.FindComponent(componentIds[i]);
                serialized.FindProperty("itemPrefab").objectReferenceValue = itemPrefab;
                serialized.FindProperty("restockButton").objectReferenceValue = restockButton;
                serialized.FindProperty("restockOnStart").boolValue = true;
                serialized.FindProperty("occupiedRadius").floatValue = 0.16f;
                var slotsProperty = serialized.FindProperty("slots");
                slotsProperty.arraySize = slots.Length;
                for (int s = 0; s < slots.Length; s++)
                    slotsProperty.GetArrayElementAtIndex(s).objectReferenceValue = slots[s];
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void BuildSalaCalcination(
            Transform parent,
            Vector3 roomCenter,
            GameObject station,
            PrototypeData data,
            AlchemicalItem itemPrefab,
            PrototypeMaterials materials,
            GrimoireManager grimoire)
        {
            var bounds = GetRendererBounds(station);
            var front = Horizontal(roomCenter - station.transform.position);
            var structure = FindChildRecursive(station.transform, "Calcination_Estrutura");
            var fireCenter = GetCalcinationFireCenter(structure, bounds, front);
            var platformPosition = fireCenter + front * 0.12f + Vector3.down * 0.01f;

            var platformRoot = new GameObject("Mecanica_CalcinationPlatform");
            platformRoot.transform.SetParent(parent, true);
            platformRoot.transform.position = platformPosition;
            var platformVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platformVisual.name = "Plataforma";
            platformVisual.transform.SetParent(platformRoot.transform, false);
            platformVisual.transform.localPosition = Vector3.zero;
            platformVisual.transform.localScale = new Vector3(0.55f, 0.07f, 0.42f);
            var platformRenderer = platformVisual.GetComponent<MeshRenderer>();
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/FullironAlchemist/Materials/Stations/M_Est_Pedra.mat");
            if (platformRenderer != null && stone != null)
                platformRenderer.sharedMaterial = stone;
            CreateBox(platformRoot.transform, "Borda", new Vector3(0.275f, 0.05f, 0f),
                new Vector3(0.04f, 0.05f, 0.42f), materials.Brass, false);
            platformRoot.AddComponent<XRSimpleInteractable>();
            CreateHoverLabel(platformRoot.transform, "HoverLabel", "FORNO",
                new Vector3(0f, 0.16f, 0f), 0.025f, 24f, new Vector2(12f, 4f), materials.Hover);

            var zoneObject = new GameObject("Mecanica_CalcinationZone");
            zoneObject.transform.SetParent(platformRoot.transform, false);
            zoneObject.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            var zoneCollider = zoneObject.AddComponent<BoxCollider>();
            zoneCollider.size = new Vector3(0.55f, 0.30f, 0.45f);
            zoneCollider.isTrigger = true;
            var itemZone = zoneObject.AddComponent<PhysicalItemZone>();

            var blower = FindChildRecursive(station.transform, "Soprador");
            var blowerBounds = blower != null ? GetRendererBounds(blower) : bounds;
            var pumpPosition = new Vector3(blowerBounds.center.x, blowerBounds.max.y + 0.09f, blowerBounds.center.z);
            var pumpRoot = new GameObject("Mecanica_PumpHandle");
            pumpRoot.transform.SetParent(parent, true);
            pumpRoot.transform.position = pumpPosition;
            var pumpBody = pumpRoot.AddComponent<Rigidbody>();
            pumpBody.isKinematic = true;
            pumpBody.useGravity = false;
            var pumpCollider = pumpRoot.AddComponent<SphereCollider>();
            pumpCollider.radius = 0.17f;
            var pumpGrab = pumpRoot.AddComponent<XRGrabInteractable>();
            pumpGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            pumpGrab.throwOnDetach = false;
            pumpGrab.trackPosition = false;
            pumpGrab.trackRotation = false;
            CreateCylinder(pumpRoot.transform, "Grip", new Vector3(0f, 0.05f, 0f), 0.025f, 0.16f, materials.Brass, false);
            CreateBox(pumpRoot.transform, "HandleBar", new Vector3(0f, 0.13f, 0f),
                new Vector3(0.05f, 0.05f, 0.30f), materials.Brass, false);
            CreateHoverLabel(pumpRoot.transform, "HoverLabel", "SOPRADOR",
                new Vector3(0f, 0.32f, 0f), 0.025f, 26f, new Vector2(16f, 4f), materials.Hover);
            var pump = pumpRoot.AddComponent<PumpHandle>();
            var pumpSerialized = new SerializedObject(pump);
            pumpSerialized.FindProperty("localAxis").vector3Value = Vector3.down;
            pumpSerialized.FindProperty("travel").floatValue = 0.12f;
            pumpSerialized.FindProperty("triggerDistance").floatValue = 0.08f;
            pumpSerialized.FindProperty("returnSpeed").floatValue = 0.35f;
            pumpSerialized.ApplyModifiedPropertiesWithoutUndo();

            var artSeal = FindChildRecursive(station.transform, "Botao_Calcinatio");
            var sealPosition = artSeal != null ? artSeal.position + Vector3.up * 0.05f : bounds.center + front * 0.5f;
            var sealButton = CreateButton(parent, "SealButton", sealPosition, materials, "SELAR");

            var fireLightPosition = fireCenter + front * 0.12f + Vector3.up * 0.08f;
            var lightObject = new GameObject("Mecanica_CalcinationFireLight");
            lightObject.transform.SetParent(parent, true);
            lightObject.transform.position = fireLightPosition;
            var fireLight = lightObject.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.range = 2.2f;
            fireLight.intensity = 0f;
            fireLight.color = new Color(1f, 0.45f, 0.12f);
            fireLight.shadows = LightShadows.None;

            var fireMaterial = EnsureCalcinationFireMaterial();
            var fireIndex = AssignCalcinationFireMaterial(structure, fireMaterial);

            var earth = FindChildRecursive(station.transform, "Terra_Simbolo");
            var residuePosition = earth != null ? earth.position + Vector3.up * 0.06f : bounds.center + station.transform.right * 0.8f + Vector3.up * 0.85f;
            var residueSpawn = new GameObject("Mecanica_CalcinationResidue").transform;
            residueSpawn.SetParent(parent, true);
            residueSpawn.position = residuePosition;

            var status = CreateWorldText(parent, "CalcinationStatus", "",
                bounds.center + Vector3.up * (bounds.extents.y + 0.1f) + front * 0.2f,
                Quaternion.LookRotation(front), 0.02f, 24f, new Vector2(20f, 4f),
                new Color(1f, 0.92f, 0.65f));

            var tangent = Vector3.Cross(Vector3.up, front);
            var gaugePosition = fireCenter + front * 0.03f
                + tangent * 0.36f + Vector3.up * 0.30f;
            var gauge = CreateGauge(parent, gaugePosition, materials);
            gauge.transform.rotation = Quaternion.LookRotation(front, Vector3.up);

            var alert = CreateStationAlert(parent, bounds.center + Vector3.up * 1.2f, materials);

            var mechanics = new GameObject("Mecanica_Calcination");
            mechanics.transform.SetParent(parent, true);
            mechanics.transform.position = bounds.center;
            var calcination = mechanics.AddComponent<CalcinationStation>();
            var serialized = new SerializedObject(calcination);
            serialized.FindProperty("database").objectReferenceValue = data.Database;
            serialized.FindProperty("itemSocket").objectReferenceValue = null;
            serialized.FindProperty("itemZone").objectReferenceValue = itemZone;
            serialized.FindProperty("pumpHandle").objectReferenceValue = pump;
            serialized.FindProperty("sealButton").objectReferenceValue = sealButton;
            serialized.FindProperty("heatGauge").objectReferenceValue = gauge;
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("fireLight").objectReferenceValue = fireLight;
            serialized.FindProperty("fireRenderer").objectReferenceValue = structure != null ? structure.GetComponent<MeshRenderer>() : null;
            serialized.FindProperty("fireMaterialIndex").intValue = fireIndex;
            serialized.FindProperty("residueSpawn").objectReferenceValue = residueSpawn;
            serialized.FindProperty("residueItemPrefab").objectReferenceValue = itemPrefab;
            serialized.FindProperty("alert").objectReferenceValue = alert;
            serialized.FindProperty("grimoire").objectReferenceValue = grimoire;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Vector3 GetCalcinationFireCenter(Transform structure, Bounds fallbackBounds, Vector3 front)
        {
            if (structure != null)
            {
                var meshFilter = structure.GetComponent<MeshFilter>();
                var renderer = structure.GetComponent<MeshRenderer>();
                if (meshFilter != null && renderer != null && meshFilter.sharedMesh != null)
                {
                    var mesh = meshFilter.sharedMesh;
                    var vertices = mesh.vertices;
                    for (int i = 0; i < mesh.subMeshCount && i < renderer.sharedMaterials.Length; i++)
                    {
                        if (!IsCalcinationFireMaterial(renderer.sharedMaterials[i]))
                            continue;

                        var triangles = mesh.GetTriangles(i);
                        var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                        var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                        for (int t = 0; t < triangles.Length; t++)
                        {
                            var world = meshFilter.transform.TransformPoint(vertices[triangles[t]]);
                            min = Vector3.Min(min, world);
                            max = Vector3.Max(max, world);
                        }

                        if (min.x <= max.x)
                            return (min + max) * 0.5f;
                    }
                }
            }

            return fallbackBounds.center + front * 0.4f + Vector3.down * 0.2f;
        }

        static Material EnsureCalcinationFireMaterial()
        {
            const string path = "Assets/FullironAlchemist/Materials/Stations/M_Calcinatio_Fogo.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.name = "M_Calcinatio_Fogo";
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", new Color(1f, 0.28f, 0.04f, 0f));
            material.SetColor("_EmissionColor", Color.black);
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
            return material;
        }

        static int AssignCalcinationFireMaterial(Transform structure, Material fireMaterial)
        {
            if (structure == null || fireMaterial == null)
                return 4;

            var renderer = structure.GetComponent<MeshRenderer>();
            if (renderer == null)
                return 4;

            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (!IsCalcinationFireMaterial(materials[i]))
                    continue;

                materials[i] = fireMaterial;
                renderer.sharedMaterials = materials;
                return i;
            }

            return 4;
        }

        static bool IsCalcinationFireMaterial(Material material)
        {
            return material != null
                && (material.name.StartsWith("M_Est_Fogo") || material.name.StartsWith("M_Calcinatio_Fogo"));
        }

        static void BuildSalaDissolution(
            Transform parent,
            Vector3 roomCenter,
            GameObject station,
            PrototypeData data,
            AlchemicalItem itemPrefab,
            PrototypeMaterials materials,
            GrimoireManager grimoire)
        {
            var bounds = GetRendererBounds(station);
            var front = Horizontal(roomCenter - station.transform.position);
            var water = FindChildRecursive(station.transform, "Dissolutio_Agua");
            var waterBounds = water != null ? GetRendererBounds(water) : bounds;
            var platformCenter = new Vector3(
                waterBounds.center.x,
                waterBounds.min.y + 0.03f,
                waterBounds.center.z) + front * 0.42f;
            var platformSize = new Vector3(0.42f, 0.06f, 0.42f);
            var platform = CreateLoadingPlatform(parent, "Mecanica_DissolutionPlatform",
                platformCenter, Quaternion.identity, platformSize, "DISSOLUTIO", materials);
            var itemZone = CreatePhysicalZone(platform.transform, "Mecanica_DissolutionZone",
                new Vector3(0.38f, 0.32f, 0.38f));

            var manivela = FindChildRecursive(station.transform, "Manivela");
            var manivelaBounds = manivela != null ? GetRendererBounds(manivela) : bounds;
            var pivot = new GameObject("Mecanica_CrankPivot");
            pivot.transform.SetParent(parent, true);
            pivot.transform.position = manivelaBounds.center;

            var handleRoot = new GameObject("Mecanica_CrankHandle");
            handleRoot.transform.SetParent(parent, true);
            handleRoot.transform.position = manivelaBounds.center + (manivela != null ? manivela.transform.right : station.transform.right) * 0.3f + Vector3.up * 0.05f;
            var handleBody = handleRoot.AddComponent<Rigidbody>();
            handleBody.isKinematic = true;
            handleBody.useGravity = false;
            var handleCollider = handleRoot.AddComponent<SphereCollider>();
            handleCollider.radius = 0.07f;
            var handleGrab = handleRoot.AddComponent<XRGrabInteractable>();
            handleGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            handleGrab.throwOnDetach = false;
            CreateCylinder(handleRoot.transform, "Grip", Vector3.zero, 0.03f, 0.18f, materials.WoodLight, false);
            var crank = handleRoot.AddComponent<CrankWheel>();
            var crankSerialized = new SerializedObject(crank);
            crankSerialized.FindProperty("center").objectReferenceValue = pivot.transform;
            var crankAxis = pivot.transform.InverseTransformDirection(-front);
            crankSerialized.FindProperty("localAxis").vector3Value = crankAxis;
            crankSerialized.ApplyModifiedPropertiesWithoutUndo();

            var residueSpawn = new GameObject("Mecanica_DissolutionResidue").transform;
            residueSpawn.SetParent(parent, true);
            residueSpawn.position = waterBounds.center + station.transform.right * 0.9f + Vector3.up * 0.7f;

            var extractedSpawn = new GameObject("Mecanica_DissolutionExtract").transform;
            extractedSpawn.SetParent(parent, true);
            extractedSpawn.position = bounds.center + front * 0.5f + Vector3.up * 0.95f;

            var status = CreateWorldText(parent, "DissolutionStatus", "",
                bounds.center + Vector3.up * (bounds.extents.y + 0.1f) + front * 0.2f,
                Quaternion.LookRotation(front), 0.02f, 24f, new Vector2(20f, 4f),
                new Color(1f, 0.92f, 0.65f));
            var gauge = CreateGauge(parent, bounds.center + front * 0.6f + Vector3.up * 1.1f, materials);
            var alert = CreateStationAlert(parent, bounds.center + Vector3.up * 1.2f, materials);

            var mechanics = new GameObject("Mecanica_Dissolution");
            mechanics.transform.SetParent(parent, true);
            mechanics.transform.position = bounds.center;
            var dissolution = mechanics.AddComponent<DissolutionStation>();
            var serialized = new SerializedObject(dissolution);
            serialized.FindProperty("database").objectReferenceValue = data.Database;
            serialized.FindProperty("itemSocket").objectReferenceValue = null;
            serialized.FindProperty("itemZone").objectReferenceValue = itemZone;
            serialized.FindProperty("crank").objectReferenceValue = crank;
            serialized.FindProperty("gauge").objectReferenceValue = gauge;
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("residueSpawn").objectReferenceValue = residueSpawn;
            serialized.FindProperty("residueItemPrefab").objectReferenceValue = itemPrefab;
            serialized.FindProperty("extractedSpawn").objectReferenceValue = extractedSpawn;
            serialized.FindProperty("alert").objectReferenceValue = alert;
            serialized.FindProperty("grimoire").objectReferenceValue = grimoire;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildSalaSublimation(
            Transform parent,
            Vector3 roomCenter,
            GameObject station,
            PrototypeData data,
            AlchemicalItem itemPrefab,
            PrototypeMaterials materials,
            GrimoireManager grimoire)
        {
            var bounds = GetRendererBounds(station);
            var front = Horizontal(roomCenter - station.transform.position);
            var red = FindChildRecursive(station.transform, "Alavanca_Vermelha");
            var blue = FindChildRecursive(station.transform, "Alavanca_Azul");
            var right = (red != null ? red.transform.right : station.transform.right);
            var window = FindChildRecursive(station.transform, "Sublimation_Janela");
            var windowBounds = window != null ? GetRendererBounds(window) : bounds;
            var platformCenter = new Vector3(
                windowBounds.center.x,
                Mathf.Max(0.94f, windowBounds.min.y - 0.09f),
                windowBounds.center.z) + front * 0.20f;
            var platformSize = new Vector3(0.36f, 0.06f, 0.30f);
            var platform = CreateLoadingPlatform(parent, "Mecanica_SublimationPlatform",
                platformCenter, Quaternion.identity, platformSize, "SUBLIMATIO", materials);
            var itemZone = CreatePhysicalZone(platform.transform, "Mecanica_SublimationZone",
                new Vector3(0.34f, 0.30f, 0.28f));

            var structure = FindChildRecursive(station.transform, "Sublimation_Estrutura");
            var darkMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/FullironAlchemist/Materials/Stations/M_Est_MetalEscuro.mat");
            if (structure != null && darkMaterial != null)
            {
                var structureRenderer = structure.GetComponent<MeshRenderer>();
                if (structureRenderer != null)
                {
                    var structureMaterials = structureRenderer.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < structureMaterials.Length; i++)
                    {
                        if (structureMaterials[i] != null && structureMaterials[i].name.StartsWith("M_Est_Brasa"))
                        {
                            structureMaterials[i] = darkMaterial;
                            changed = true;
                        }
                    }
                    if (changed)
                        structureRenderer.sharedMaterials = structureMaterials;
                }
            }

            var heaterToggle = SalaArtFixesIntegration.ConfigureArtLever(red, false);
            var coolingLever = SalaArtFixesIntegration.ConfigureArtLever(blue, false);
            var crystalPosition = blue != null
                ? blue.position - right * 0.12f - Vector3.up * 0.35f
                : bounds.center + right * 0.8f + Vector3.up * 0.9f;
            var crystalSpawn = new GameObject("Mecanica_CrystalSpawn").transform;
            crystalSpawn.SetParent(parent, true);
            crystalSpawn.position = crystalPosition;

            var vaporPosition = platformCenter + Vector3.up * 0.20f;
            var vapor = CreateSphere(parent, "Mecanica_Vapor", vaporPosition + Vector3.up * 0.25f, 0.35f, materials.Glass, false);
            var vaporRenderer = vapor.GetComponent<MeshRenderer>();
            var vaporLightObject = new GameObject("Mecanica_VaporLight");
            vaporLightObject.transform.SetParent(parent, true);
            vaporLightObject.transform.position = vaporPosition + Vector3.up * 0.35f;
            var vaporLight = vaporLightObject.AddComponent<Light>();
            vaporLight.type = LightType.Point;
            vaporLight.range = 3f;
            vaporLight.intensity = 0.5f;
            vaporLight.shadows = LightShadows.None;
            vaporLight.enabled = false;

            var status = CreateWorldText(parent, "SublimationStatus", "",
                bounds.center + Vector3.up * (bounds.extents.y + 0.1f) + front * 0.2f,
                Quaternion.LookRotation(front), 0.02f, 24f, new Vector2(20f, 4f),
                new Color(1f, 0.92f, 0.65f));
            var alert = CreateStationAlert(parent, bounds.center + Vector3.up * 1.2f, materials);

            var mechanics = new GameObject("Mecanica_Sublimation");
            mechanics.transform.SetParent(parent, true);
            mechanics.transform.position = bounds.center;
            var sublimation = mechanics.AddComponent<SublimationStation>();
            var serialized = new SerializedObject(sublimation);
            serialized.FindProperty("database").objectReferenceValue = data.Database;
            serialized.FindProperty("itemSocket").objectReferenceValue = null;
            serialized.FindProperty("itemZone").objectReferenceValue = itemZone;
            serialized.FindProperty("heaterToggle").objectReferenceValue = heaterToggle;
            serialized.FindProperty("coolingLever").objectReferenceValue = coolingLever;
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("crystalSpawn").objectReferenceValue = crystalSpawn;
            serialized.FindProperty("outputItemPrefab").objectReferenceValue = itemPrefab;
            serialized.FindProperty("vaporRenderer").objectReferenceValue = vaporRenderer;
            serialized.FindProperty("vaporLight").objectReferenceValue = vaporLight;
            serialized.FindProperty("alert").objectReferenceValue = alert;
            serialized.FindProperty("grimoire").objectReferenceValue = grimoire;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void RepositionHazards(Transform parent, Vector3 roomCenter, PrototypeData data, AlchemicalItem itemPrefab)
        {
            var hazards = FindChildRecursive(parent, "Hazards");
            if (hazards == null)
                return;

            var mesa = FindSceneObject("MesaDoSimbolo");
            var mesaBounds = mesa != null ? GetRendererBounds(mesa) : new Bounds(roomCenter, Vector3.one * 2f);
            var front = mesa != null ? Horizontal(roomCenter - mesa.transform.position) : Vector3.forward;

            var fire = FindChildRecursive(hazards, "FireHazard");
            if (fire != null)
                fire.position = mesaBounds.center + front * 0.65f + Vector3.up * 0.8f;

            var balde = FindSceneObject("Balde");
            if (balde != null)
            {
                ConfigureArtBucket(balde);
                var source = FindChildRecursive(hazards, "WaterSource");
                if (source != null)
                    Object.DestroyImmediate(source.gameObject);
                var bucket = FindChildRecursive(hazards, "WaterBucket");
                if (bucket != null)
                    Object.DestroyImmediate(bucket.gameObject);
            }

            var papiros = FindSceneObject("PapirosCorrecao");
            if (papiros != null)
            {
                var papel = FindChildRecursive(hazards, "CorrectionPapyrus");
                if (papel != null)
                    Object.DestroyImmediate(papel.gameObject);
                ConfigureCorrectionPapyrus(papiros);
            }

            var caseProp = FindSceneObject("CasePistolaVarinha");
            if (caseProp != null)
            {
                caseProp.SetActive(true);
                SalaArtFixesIntegration.RestoreArtCase(caseProp, hazards);
            }

            var spawn = FindChildRecursive(hazards, "GolemSpawnPoint");
            if (spawn != null)
                spawn.position = mesaBounds.center + front * 0.8f;
        }

        static SymbolTemplate BuildSalaSymbolTemplate(SymbolTemplate source, Vector2[] anchors, AlchemicalElement[] elements)
        {
            if (source == null)
                return null;

            const string path = "Assets/FullironAlchemist/Data/Symbols/Symbol_Ouro_Sala.asset";
            var template = AssetDatabase.LoadAssetAtPath<SymbolTemplate>(path);
            if (template == null)
            {
                template = ScriptableObject.CreateInstance<SymbolTemplate>();
                AssetDatabase.CreateAsset(template, path);
            }

            template.id = source.id;
            template.displayName = source.displayName;
            template.maxSigilSize = source.maxSigilSize;
            template.referenceImage = source.referenceImage;
            template.anchors = (Vector2[])anchors.Clone();
            template.anchorElements = (AlchemicalElement[])elements.Clone();
            template.sigilPositionTolerance = 0.14f;
            template.minMainLength = 0.4f;
            EditorUtility.SetDirty(template);
            return template;
        }

        static GameObject FindSceneObject(string name)
        {
            var go = GameObject.Find(name);
            if (go != null)
                return go;

            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                var found = FindChildRecursive(roots[i].transform, name);
                if (found != null)
                    return found.gameObject;
            }

            return null;
        }

        static Transform FindChildRecursive(Transform root, string name)
        {
            if (root == null)
                return null;
            if (root.name == name)
                return root;

            for (int i = 0; i < root.childCount; i++)
            {
                var result = FindChildRecursive(root.GetChild(i), name);
                if (result != null)
                    return result;
            }

            return null;
        }

        static Bounds GetRendererBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.one);

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static Bounds GetRendererBounds(Transform target)
        {
            return target != null ? GetRendererBounds(target.gameObject) : new Bounds(Vector3.zero, Vector3.one);
        }

        static Vector3 Horizontal(Vector3 value)
        {
            value.y = 0f;
            return value.sqrMagnitude > 0.0001f ? value.normalized : Vector3.forward;
        }

        static void ConfigureArtBucket(GameObject balde)
        {
            var rootCollider = balde.GetComponent<Collider>();
            if (rootCollider != null)
                Object.DestroyImmediate(rootCollider);

            var oldBucket = balde.GetComponent<WaterBucket>();
            if (oldBucket != null)
                Object.DestroyImmediate(oldBucket);
            var oldBody = balde.GetComponent<Rigidbody>();
            if (oldBody != null)
                Object.DestroyImmediate(oldBody);
            var oldGrab = balde.GetComponent<XRGrabInteractable>();
            if (oldGrab != null)
                Object.DestroyImmediate(oldGrab);

            var grab = FindChildRecursive(balde.transform, "Balde_Grab");
            if (grab == null)
            {
                Debug.LogError("[Fulliron] Balde_Grab ausente. Reexporte o FBX do balde antes de integrar.");
                return;
            }

            var water = FindChildRecursive(grab.transform, "Agua_Balde");
            var surface = FindChildRecursive(grab.transform, "Agua_Balde_Superficie");
            var bucket = grab.GetComponent<WaterBucket>();
            if (bucket == null)
                bucket = grab.gameObject.AddComponent<WaterBucket>();

            var bucketSerialized = new SerializedObject(bucket);
            bucketSerialized.FindProperty("waterVisual").objectReferenceValue = water != null ? water.gameObject : null;
            bucketSerialized.FindProperty("waterSurfaceVisual").objectReferenceValue = surface != null ? surface.gameObject : null;
            bucketSerialized.ApplyModifiedPropertiesWithoutUndo();

            if (water != null)
                water.gameObject.SetActive(false);
            if (surface != null)
                surface.gameObject.SetActive(false);

            AddLocalBoundsCollider(grab.gameObject);

            var body = grab.GetComponent<Rigidbody>();
            if (body == null)
                body = grab.gameObject.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.isKinematic = true;
            body.useGravity = false;

            var interaction = grab.GetComponent<XRGrabInteractable>();
            if (interaction == null)
                interaction = grab.gameObject.AddComponent<XRGrabInteractable>();
            interaction.movementType = XRBaseInteractable.MovementType.Instantaneous;
            interaction.throwOnDetach = false;

            if (grab.GetComponent<ShelfItem>() == null)
                grab.gameObject.AddComponent<ShelfItem>();

            var structure = FindChildRecursive(balde.transform, "Balde_Estrutura");
            if (structure != null)
            {
                var filter = structure.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                {
                    var meshCollider = structure.GetComponent<MeshCollider>();
                    if (meshCollider == null)
                        meshCollider = structure.gameObject.AddComponent<MeshCollider>();
                    meshCollider.sharedMesh = filter.sharedMesh;
                    meshCollider.convex = false;
                }
            }

            ConfigureBucketButton(balde, bucket);
        }

        static void ConfigureBucketButton(GameObject balde, WaterBucket bucket)
        {
            var button = FindChildRecursive(balde.transform, "Botao_Balde");
            if (button == null)
            {
                Debug.LogWarning("[Fulliron] Botao_Balde não encontrado no modelo do balde.");
                return;
            }

            AddLocalBoundsCollider(button.gameObject);

            if (button.GetComponent<XRSimpleInteractable>() == null)
                button.gameObject.AddComponent<XRSimpleInteractable>();

            var simple = button.GetComponent<SimpleButton>();
            if (simple == null)
                simple = button.gameObject.AddComponent<SimpleButton>();

            var center = Vector3.zero;
            var baldeObject = FindSceneObject("Balde");
            if (baldeObject != null)
                center = baldeObject.transform.position;
            var pushWorld = Horizontal(button.position - center);
            var localPush = button.transform.InverseTransformDirection(pushWorld);

            var simpleSerialized = new SerializedObject(simple);
            simpleSerialized.FindProperty("cap").objectReferenceValue = button.transform;
            simpleSerialized.FindProperty("pressDirection").vector3Value = localPush;
            simpleSerialized.FindProperty("pressDepth").floatValue = 0.02f / 100f;
            simpleSerialized.FindProperty("pressDuration").floatValue = 0.08f;
            simpleSerialized.FindProperty("returnDuration").floatValue = 0.15f;
            simpleSerialized.ApplyModifiedPropertiesWithoutUndo();

            var dispenser = button.GetComponent<WaterDispenser>();
            if (dispenser == null)
                dispenser = button.gameObject.AddComponent<WaterDispenser>();

            var spout = FindChildRecursive(balde.transform, "Mecanica_BaldeSpout");
            if (spout == null)
            {
                var spoutObject = new GameObject("Mecanica_BaldeSpout");
                spout = spoutObject.transform;
                spout.SetParent(balde.transform, true);
            }

            var front = Horizontal(-balde.transform.position);
            spout.position = button.position + front * 0.335f + Vector3.down * 0.57f;

            var dispenserSerialized = new SerializedObject(dispenser);
            dispenserSerialized.FindProperty("bucket").objectReferenceValue = bucket;
            dispenserSerialized.FindProperty("spout").objectReferenceValue = spout;
            dispenserSerialized.FindProperty("fillRadius").floatValue = 0.85f;
            dispenserSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureCorrectionPapyrus(GameObject papiros)
        {
            var rootCollider = papiros.GetComponent<Collider>();
            if (rootCollider != null)
                Object.DestroyImmediate(rootCollider);

            var paper = FindChildRecursive(papiros.transform, "Papiro_Superior");
            if (paper == null)
                paper = FindChildRecursive(papiros.transform, "Papiro_7");
            if (paper == null)
            {
                Debug.LogError("[Fulliron] Papiro_Superior não encontrado no modelo dos papiros.");
                return;
            }

            AddLocalBoundsCollider(paper.gameObject);

            var body = paper.GetComponent<Rigidbody>();
            if (body == null)
                body = paper.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var interaction = paper.GetComponent<XRGrabInteractable>();
            if (interaction == null)
                interaction = paper.gameObject.AddComponent<XRGrabInteractable>();
            interaction.movementType = XRBaseInteractable.MovementType.Instantaneous;
            interaction.throwOnDetach = false;

            if (paper.GetComponent<ShelfItem>() == null)
                paper.gameObject.AddComponent<ShelfItem>();

            var papyrus = paper.GetComponent<CorrectionPapyrus>();
            if (papyrus == null)
                papyrus = paper.gameObject.AddComponent<CorrectionPapyrus>();

            var papyrusSerialized = new SerializedObject(papyrus);
            papyrusSerialized.FindProperty("drawDistance").floatValue = 0.35f;
            papyrusSerialized.FindProperty("hideAfterUse").boolValue = true;
            papyrusSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddLocalBoundsCollider(GameObject target)
        {
            if (target == null)
                return;

            var box = target.GetComponent<BoxCollider>();
            if (box == null)
                box = target.AddComponent<BoxCollider>();

            var local = GetLocalBounds(target, target.transform);
            box.center = local.center;
            box.size = local.size;
        }

        static Bounds GetLocalBounds(GameObject root, Transform space)
        {
            bool has = false;
            var bounds = new Bounds();
            var toLocal = space.worldToLocalMatrix;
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

        static PhysicalItemZone CreatePhysicalZone(Transform platform, string name, Vector3 size)
        {
            var zoneObject = new GameObject(name);
            zoneObject.transform.SetParent(platform, false);
            zoneObject.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            zoneObject.transform.localRotation = Quaternion.identity;
            var collider = zoneObject.AddComponent<BoxCollider>();
            collider.size = size;
            collider.isTrigger = true;
            return zoneObject.AddComponent<PhysicalItemZone>();
        }

        static PhysicalItemZone CreateElementAnchorZone(
            Transform parent,
            string name,
            Vector3 position,
            Quaternion rotation,
            AlchemicalElement element,
            PrototypeMaterials materials)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(position, rotation);

            CreateBox(root.transform, "Base", Vector3.zero,
                new Vector3(0.20f, 0.02f, 0.20f), materials.Metal, true);
            CreateBox(root.transform, "Rim_Frente", new Vector3(0f, 0.025f, 0.09f),
                new Vector3(0.20f, 0.035f, 0.02f), materials.Brass, true);
            CreateBox(root.transform, "Rim_Tras", new Vector3(0f, 0.025f, -0.09f),
                new Vector3(0.20f, 0.035f, 0.02f), materials.Brass, true);
            CreateBox(root.transform, "Rim_Direita", new Vector3(0.09f, 0.025f, 0f),
                new Vector3(0.02f, 0.035f, 0.20f), materials.Brass, true);
            CreateBox(root.transform, "Rim_Esquerda", new Vector3(-0.09f, 0.025f, 0f),
                new Vector3(0.02f, 0.035f, 0.20f), materials.Brass, true);

            root.AddComponent<XRSimpleInteractable>();
            CreateHoverLabel(root.transform, "HoverLabel", element.ToString(),
                new Vector3(0f, 0.18f, 0f), 0.022f, 22f, new Vector2(12f, 4f), materials.Hover);

            var zoneObject = new GameObject("Zona");
            zoneObject.transform.SetParent(root.transform, false);
            zoneObject.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            zoneObject.transform.localRotation = Quaternion.identity;
            var zoneCollider = zoneObject.AddComponent<BoxCollider>();
            zoneCollider.size = new Vector3(0.20f, 0.16f, 0.20f);
            zoneCollider.isTrigger = true;

            var zone = zoneObject.AddComponent<PhysicalItemZone>();
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("element").enumValueIndex = (int)element;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return zone;
        }

        static GameObject CreateLoadingPlatform(
            Transform parent,
            string name,
            Vector3 center,
            Quaternion rotation,
            Vector3 size,
            string label,
            PrototypeMaterials materials)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(center, rotation);
            CreateBox(root.transform, "Plataforma", Vector3.zero, size, materials.Stone, true);
            CreateBox(root.transform, "Borda_Frente",
                new Vector3(0f, size.y * 0.5f + 0.012f, size.z * 0.5f - 0.02f),
                new Vector3(size.x, 0.024f, 0.04f), materials.Brass, false);
            root.AddComponent<XRSimpleInteractable>();
            CreateHoverLabel(root.transform, "HoverLabel", label,
                new Vector3(0f, size.y * 0.5f + 0.16f, 0f),
                0.025f, 24f, new Vector2(16f, 4f), materials.Hover);
            return root;
        }
    }
}
