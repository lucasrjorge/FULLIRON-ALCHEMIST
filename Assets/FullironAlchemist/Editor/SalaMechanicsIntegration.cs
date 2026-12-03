using System.Collections.Generic;
using Fulliron.Alchemy;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
            var surfaceCenter = parchment != null ? parchment.position : mesaBounds.center + Vector3.up * 0.9f;
            var surfaceRotation = Quaternion.Euler(0f, parchment != null ? parchment.eulerAngles.y : mesa.transform.eulerAngles.y, 0f);
            var surfaceSize = new Vector2(2.4f, 1.1f);

            var surfaceRoot = new GameObject("Mecanica_DrawingSurface");
            surfaceRoot.transform.SetParent(parent, true);
            surfaceRoot.transform.SetPositionAndRotation(surfaceCenter, surfaceRotation);
            var surface = surfaceRoot.AddComponent<SymbolDrawingSurface>();

            var surfaceSerialized = new SerializedObject(surface);
            surfaceSerialized.FindProperty("surfaceSize").vector2Value = surfaceSize;
            surfaceSerialized.FindProperty("strokeMaterial").objectReferenceValue = materials.Symbol;
            surfaceSerialized.ApplyModifiedPropertiesWithoutUndo();

            var clearButton = CreateButton(parent, "ClearDrawingButton",
                surfaceCenter + front * 0.55f - surfaceRoot.transform.right * 0.75f + Vector3.up * 0.02f,
                materials, "LIMPAR");

            var stylusRoot = new GameObject("Mecanica_Estilete");
            stylusRoot.transform.SetParent(parent, true);
            var gizObject = FindSceneObject("Giz");
            var giz = gizObject != null ? gizObject.transform : null;
            var stylusCenter = giz != null ? giz.position + Vector3.up * 0.05f : mesaBounds.center + Vector3.up * 1.05f;
            stylusRoot.transform.SetPositionAndRotation(stylusCenter, Quaternion.identity);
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
                new Vector2(0.5f - 1.0f / surfaceSize.x, 0.5f - 0.44f / surfaceSize.y),
                new Vector2(0.5f + 1.0f / surfaceSize.x, 0.5f - 0.44f / surfaceSize.y),
                new Vector2(0.5f - 1.0f / surfaceSize.x, 0.5f + 0.44f / surfaceSize.y),
                new Vector2(0.5f + 1.0f / surfaceSize.x, 0.5f + 0.44f / surfaceSize.y)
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

            var sockets = new ItemSocket[4];
            var offsets = new[]
            {
                new Vector3(-1.0f, 0f, -0.44f),
                new Vector3(1.0f, 0f, -0.44f),
                new Vector3(-1.0f, 0f, 0.44f),
                new Vector3(1.0f, 0f, 0.44f)
            };

            var right = surfaceRoot.transform.right;
            var forward = surfaceRoot.transform.forward;
            for (int i = 0; i < sockets.Length; i++)
            {
                var pos = surfaceCenter + right * offsets[i].x + forward * offsets[i].z + Vector3.up * 0.02f;
                var socketParent = new GameObject("Mecanica_Anchor_" + elements[i]);
                socketParent.transform.SetParent(parent, true);
                socketParent.transform.SetPositionAndRotation(pos, surfaceRotation);
                sockets[i] = CreateElementSocket(socketParent.transform, "AnchorSocket_" + elements[i], elements[i], Vector3.zero);
            }

            var castButton = CreateButton(parent, "CastButton",
                surfaceCenter + front * 0.55f + surfaceRoot.transform.right * 0.75f + Vector3.up * 0.02f,
                materials, "CONJURAR");

            var resultSpawn = new GameObject("Mecanica_ResultSpawn").transform;
            resultSpawn.SetParent(parent, true);
            resultSpawn.position = surfaceCenter + front * 0.3f + Vector3.up * 0.35f;

            var status = CreateWorldText(parent, "SymbolStatus", "",
                mesaBounds.center + Vector3.up * (mesaBounds.extents.y + 0.1f) + front * 0.2f,
                Quaternion.LookRotation(front), 0.02f, 24f, new Vector2(20f, 4f),
                new Color(1f, 0.92f, 0.65f));

            var castZone = new GameObject("Mecanica_CastZone");
            castZone.transform.SetParent(parent, true);
            castZone.transform.position = mesaBounds.center;
            var zoneCollider = castZone.AddComponent<BoxCollider>();
            zoneCollider.size = new Vector3(mesaBounds.size.x * 1.05f, 2.2f, mesaBounds.size.z * 1.5f);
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
            socketArray.arraySize = sockets.Length;
            for (int i = 0; i < sockets.Length; i++)
                socketArray.GetArrayElementAtIndex(i).objectReferenceValue = sockets[i];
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
            var bookPosition = book != null ? book.position : mesa.transform.position + Vector3.up * 1.2f;
            var front = Horizontal(roomCenter - mesa.transform.position);

            var boardRoot = new GameObject("Mecanica_GrimoireBoard");
            boardRoot.transform.SetParent(parent, true);
            boardRoot.transform.position = bookPosition + Vector3.up * 0.55f + front * 0.1f;
            boardRoot.transform.rotation = Quaternion.LookRotation(front);

            CreateBox(boardRoot.transform, "Panel", new Vector3(0f, 0f, 0.03f),
                new Vector3(1.1f, 0.7f, 0.02f), materials.WoodDark, false);

            var title = CreateWorldText(boardRoot.transform, "Title", "GRIMÓRIO",
                new Vector3(0f, 0.28f, 0f), Quaternion.identity, 0.02f, 28f,
                new Vector2(20f, 3f), new Color(1f, 0.9f, 0.55f));
            var reactions = CreateWorldText(boardRoot.transform, "Reactions", "Reações:",
                new Vector3(-0.25f, 0.08f, 0f), Quaternion.identity, 0.018f, 20f,
                new Vector2(18f, 24f), new Color(0.95f, 0.86f, 0.65f));
            reactions.alignment = TextAlignmentOptions.TopLeft;
            var components = CreateWorldText(boardRoot.transform, "Components", "Componentes:",
                new Vector3(0.25f, 0.08f, 0f), Quaternion.identity, 0.018f, 20f,
                new Vector2(18f, 24f), new Color(0.95f, 0.86f, 0.65f));
            components.alignment = TextAlignmentOptions.TopLeft;

            var board = boardRoot.AddComponent<GrimoireBoard>();
            var serialized = new SerializedObject(board);
            serialized.FindProperty("manager").objectReferenceValue = manager;
            serialized.FindProperty("titleText").objectReferenceValue = title;
            serialized.FindProperty("reactionsText").objectReferenceValue = reactions;
            serialized.FindProperty("componentsText").objectReferenceValue = components;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
                var rowPosition = new Vector3(shelfBounds.center.x, artButton.position.y + 0.05f, shelfBounds.center.z);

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
            var port = FindChildRecursive(station.transform, "Portinhola_Tubo");
            var socketPosition = port != null
                ? port.position + Vector3.up * 0.25f
                : bounds.center + Vector3.up * 0.7f;
            var socketParent = new GameObject("Mecanica_CalcinationSocket");
            socketParent.transform.SetParent(parent, true);
            socketParent.transform.SetPositionAndRotation(socketPosition, station.transform.rotation);
            var socket = CreateElementSocket(socketParent.transform, "CalcinationSocket", AlchemicalElement.None, Vector3.zero);

            var blower = FindChildRecursive(station.transform, "Soprador");
            var blowerBounds = blower != null ? GetRendererBounds(blower) : bounds;
            var pumpPosition = blowerBounds.center + Vector3.up * 0.2f;
            var pumpRoot = new GameObject("Mecanica_PumpHandle");
            pumpRoot.transform.SetParent(parent, true);
            pumpRoot.transform.position = pumpPosition;
            var pumpBody = pumpRoot.AddComponent<Rigidbody>();
            pumpBody.isKinematic = true;
            pumpBody.useGravity = false;
            var pumpCollider = pumpRoot.AddComponent<SphereCollider>();
            pumpCollider.radius = 0.07f;
            var pumpGrab = pumpRoot.AddComponent<XRGrabInteractable>();
            pumpGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            pumpGrab.throwOnDetach = false;
            CreateCylinder(pumpRoot.transform, "Grip", Vector3.zero, 0.03f, 0.18f, materials.WoodLight, false);
            var pump = pumpRoot.AddComponent<PumpHandle>();
            var pumpSerialized = new SerializedObject(pump);
            pumpSerialized.FindProperty("localAxis").vector3Value = Vector3.down;
            pumpSerialized.FindProperty("triggerDistance").floatValue = 0.08f;
            pumpSerialized.ApplyModifiedPropertiesWithoutUndo();

            var artSeal = FindChildRecursive(station.transform, "Botao_Calcinatio");
            var sealPosition = artSeal != null ? artSeal.position + Vector3.up * 0.05f : bounds.center + front * 0.5f;
            var sealButton = CreateButton(parent, "SealButton", sealPosition, materials, "SELAR");

            var lightObject = new GameObject("Mecanica_CalcinationFireLight");
            lightObject.transform.SetParent(parent, true);
            lightObject.transform.position = bounds.center + Vector3.up * 0.55f;
            var fireLight = lightObject.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.range = 3f;
            fireLight.intensity = 0.5f;
            fireLight.color = new Color(1f, 0.45f, 0.12f);
            fireLight.shadows = LightShadows.None;

            var earth = FindChildRecursive(station.transform, "Terra_Simbolo");
            var residuePosition = earth != null ? earth.position + Vector3.up * 0.06f : bounds.center + station.transform.right * 0.8f + Vector3.up * 0.85f;
            var residueSpawn = new GameObject("Mecanica_CalcinationResidue").transform;
            residueSpawn.SetParent(parent, true);
            residueSpawn.position = residuePosition;

            var status = CreateWorldText(parent, "CalcinationStatus", "",
                bounds.center + Vector3.up * (bounds.extents.y + 0.1f) + front * 0.2f,
                Quaternion.LookRotation(front), 0.02f, 24f, new Vector2(20f, 4f),
                new Color(1f, 0.92f, 0.65f));
            var gauge = CreateGauge(parent, bounds.center + front * 0.6f + Vector3.up * 1.1f, materials);
            var alert = CreateStationAlert(parent, bounds.center + Vector3.up * 1.2f, materials);

            var mechanics = new GameObject("Mecanica_Calcination");
            mechanics.transform.SetParent(parent, true);
            mechanics.transform.position = bounds.center;
            var calcination = mechanics.AddComponent<CalcinationStation>();
            var serialized = new SerializedObject(calcination);
            serialized.FindProperty("database").objectReferenceValue = data.Database;
            serialized.FindProperty("itemSocket").objectReferenceValue = socket;
            serialized.FindProperty("pumpHandle").objectReferenceValue = pump;
            serialized.FindProperty("sealButton").objectReferenceValue = sealButton;
            serialized.FindProperty("heatGauge").objectReferenceValue = gauge;
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("fireLight").objectReferenceValue = fireLight;
            serialized.FindProperty("residueSpawn").objectReferenceValue = residueSpawn;
            serialized.FindProperty("residueItemPrefab").objectReferenceValue = itemPrefab;
            serialized.FindProperty("alert").objectReferenceValue = alert;
            serialized.FindProperty("grimoire").objectReferenceValue = grimoire;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
            var socketPosition = new Vector3(waterBounds.center.x, waterBounds.max.y + 0.06f, waterBounds.center.z);
            var socketParent = new GameObject("Mecanica_DissolutionSocket");
            socketParent.transform.SetParent(parent, true);
            socketParent.transform.SetPositionAndRotation(socketPosition, station.transform.rotation);
            var socket = CreateElementSocket(socketParent.transform, "DissolutionSocket", AlchemicalElement.None, Vector3.zero);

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
            var crankAxis = pivot.transform.InverseTransformDirection(SmallestWorldAxis(manivelaBounds.size));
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
            serialized.FindProperty("itemSocket").objectReferenceValue = socket;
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
            var socketPosition = red != null
                ? red.position - right * 0.54f + Vector3.up * 0.28f
                : bounds.center + Vector3.up * 0.75f;
            var socketParent = new GameObject("Mecanica_SublimationSocket");
            socketParent.transform.SetParent(parent, true);
            socketParent.transform.SetPositionAndRotation(socketPosition, station.transform.rotation);
            var socket = CreateElementSocket(socketParent.transform, "SublimationSocket", AlchemicalElement.None, Vector3.zero);

            var heaterPosition = red != null ? red.position + Vector3.up * 0.05f : bounds.center + front * 0.5f;
            var fanPosition = blue != null ? blue.position + Vector3.up * 0.05f : bounds.center + front * 0.5f + right * 0.4f;
            var heaterToggle = CreateToggle(parent, "HeaterToggle", heaterPosition, materials, "AQUECER");
            var fanToggle = CreateToggle(parent, "FanToggle", fanPosition, materials, "VENTILAR");

            var extractButton = CreateButton(parent, "ExtractButton",
                bounds.center + front * 0.5f + Vector3.up * 0.95f, materials, "EXTRAIR");

            var crystalPosition = blue != null
                ? blue.position - right * 0.12f - Vector3.up * 0.35f
                : bounds.center + right * 0.8f + Vector3.up * 0.9f;
            var gasSpawn = new GameObject("Mecanica_GasSpawn").transform;
            gasSpawn.SetParent(parent, true);
            gasSpawn.position = crystalPosition + Vector3.up * 0.45f;
            var crystalSpawn = new GameObject("Mecanica_CrystalSpawn").transform;
            crystalSpawn.SetParent(parent, true);
            crystalSpawn.position = crystalPosition;

            var vapor = CreateSphere(parent, "Mecanica_Vapor", socketPosition + Vector3.up * 0.25f, 0.35f, materials.Glass, false);
            var vaporRenderer = vapor.GetComponent<MeshRenderer>();
            var vaporLightObject = new GameObject("Mecanica_VaporLight");
            vaporLightObject.transform.SetParent(parent, true);
            vaporLightObject.transform.position = socketPosition + Vector3.up * 0.35f;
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
            serialized.FindProperty("itemSocket").objectReferenceValue = socket;
            serialized.FindProperty("heaterToggle").objectReferenceValue = heaterToggle;
            serialized.FindProperty("fanToggle").objectReferenceValue = fanToggle;
            serialized.FindProperty("extractButton").objectReferenceValue = extractButton;
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("gasSpawn").objectReferenceValue = gasSpawn;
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
                var baldeBounds = GetRendererBounds(balde);
                ConfigureArtBucket(balde);
                var source = FindChildRecursive(hazards, "WaterSource");
                if (source != null)
                    source.position = baldeBounds.center + Vector3.up * 0.5f + front * 1.6f;
                var bucket = FindChildRecursive(hazards, "WaterBucket");
                if (bucket != null)
                    Object.DestroyImmediate(bucket.gameObject);
            }

            var papiros = FindSceneObject("PapirosCorrecao");
            if (papiros != null)
            {
                var papirosBounds = GetRendererBounds(papiros);
                var papel = FindChildRecursive(hazards, "CorrectionPapyrus");
                if (papel != null)
                {
                    papel.position = new Vector3(
                        papirosBounds.center.x,
                        papirosBounds.max.y + 0.02f,
                        papirosBounds.center.z);
                    papel.rotation = Quaternion.Euler(0f, papiros.transform.eulerAngles.y, 0f);
                }
            }

            var caseProp = FindSceneObject("CasePistolaVarinha");
            if (caseProp != null)
            {
                var caseBounds = GetRendererBounds(caseProp);
                var caseFront = Horizontal(roomCenter - caseProp.transform.position);
                var glassCase = FindChildRecursive(hazards, "WandGlassCase");
                if (glassCase != null)
                {
                    glassCase.position = caseBounds.center;
                    glassCase.rotation = Quaternion.LookRotation(caseFront);
                }

                var hammer = FindChildRecursive(hazards, "EmergencyHammer");
                if (hammer != null)
                    hammer.position = caseBounds.center + caseFront * 0.5f + Vector3.down * 0.3f;

                caseProp.SetActive(false);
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
            if (balde.GetComponent<WaterBucket>() == null)
                balde.AddComponent<WaterBucket>();

            if (balde.GetComponent<Rigidbody>() == null)
            {
                var body = balde.AddComponent<Rigidbody>();
                body.mass = 1f;
                body.useGravity = true;
            }

            if (balde.GetComponent<XRGrabInteractable>() == null)
                balde.AddComponent<XRGrabInteractable>();

            var water = FindChildRecursive(balde.transform, "Agua_Balde");
            var surface = FindChildRecursive(balde.transform, "Agua_Balde_Superficie");
            var bucket = balde.GetComponent<WaterBucket>();
            var serialized = new SerializedObject(bucket);
            serialized.FindProperty("waterVisual").objectReferenceValue = water != null ? water.gameObject : null;
            serialized.FindProperty("waterSurfaceVisual").objectReferenceValue = surface != null ? surface.gameObject : null;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (water != null)
                water.gameObject.SetActive(false);
            if (surface != null)
                surface.gameObject.SetActive(false);
        }

        static Vector3 SmallestWorldAxis(Vector3 size)
        {
            if (size.x <= size.y && size.x <= size.z)
                return Vector3.right;
            if (size.y <= size.z)
                return Vector3.up;
            return Vector3.forward;
        }
    }
}
