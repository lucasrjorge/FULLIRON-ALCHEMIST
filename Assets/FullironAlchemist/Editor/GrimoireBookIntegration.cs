using Fulliron.Alchemy;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace Fulliron.Alchemy.Editor
{
    public static partial class PrototypeBuilder
    {
        const string GrimoireIconMaterialPath = "Assets/FullironAlchemist/Materials/M_GrimoireIconUnlit.mat";
        const string SalaSymbolPath = "Assets/FullironAlchemist/Data/Symbols/Symbol_Ouro_Sala.asset";
        const float GrimoireStandHeight = 0.17f;
        const float GrimoireRootOffset = 0.064f;

        [MenuItem("Fulliron/Prototype/Reconstruir Grimório Físico", priority = 4)]
        public static void RebuildPhysicalGrimoire()
        {
            if (!CanBuild())
                return;

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.OpenScene(SalaScenePath, OpenSceneMode.Single);
            var manager = Object.FindAnyObjectByType<GrimoireManager>();
            var mesa = GameObject.Find("MesaDoSimbolo");
            if (manager == null || mesa == null)
            {
                Debug.LogError("[Fulliron] Grimório físico: GrimoireManager ou MesaDoSimbolo não encontrados.");
                return;
            }

            var mechanics = GameObject.Find(MechanicsRootName);
            var room = GameObject.Find("SalaDeAlquimia");
            var roomCenter = room != null
                ? new Vector3(room.transform.position.x, 0f, room.transform.position.z)
                : Vector3.zero;

            RemoveOldGrimoireBoard();
            var existing = mechanics != null ? FindChildRecursive(mechanics.transform, "Grimoire_Fisico") : null;
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);
            var oldStand = mechanics != null ? FindChildRecursive(mechanics.transform, "Grimoire_Suporte") : null;
            if (oldStand != null)
                Object.DestroyImmediate(oldStand.gameObject);

            var symbol = AssetDatabase.LoadAssetAtPath<SymbolTemplate>(SalaSymbolPath);
            if (symbol == null)
                symbol = AssetDatabase.LoadAssetAtPath<SymbolTemplate>("Assets/FullironAlchemist/Data/Symbols/Symbol_Ouro.asset");

            var materials = CreateMaterials();
            var book = BuildSalaGrimoireBook(mechanics != null ? mechanics.transform : null,
                roomCenter, mesa, symbol, manager, materials);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SalaScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (book != null)
                Selection.activeGameObject = book.gameObject;
            Debug.Log("[Fulliron] Grimório físico reconstruído na Sala de Alquimia.");
        }

        static void RemoveOldGrimoireBoard()
        {
            var board = GameObject.Find("Mecanica_GrimoireBoard");
            if (board != null)
                Object.DestroyImmediate(board);

            var supports = GameObject.Find(MechanicsRootName + "/Supports");
            if (supports != null)
                Object.DestroyImmediate(supports);
        }

        static GrimoireBook BuildSalaGrimoireBook(
            Transform parent,
            Vector3 roomCenter,
            GameObject mesa,
            SymbolTemplate symbol,
            GrimoireManager manager,
            PrototypeMaterials materials)
        {
            if (mesa == null)
                return null;

            var art = FindChildRecursive(mesa.transform, "Grimorio");
            Bounds artBounds = art != null
                ? GetRendererBounds(art.gameObject)
                : new Bounds(mesa.transform.position + Vector3.up * 0.84f, new Vector3(0.31f, 0.09f, 0.26f));

            if (art != null)
                art.gameObject.SetActive(false);

            var front = Horizontal(roomCenter - mesa.transform.position);
            var position = new Vector3(artBounds.center.x - 0.035f,
                artBounds.min.y + GrimoireStandHeight + GrimoireRootOffset, artBounds.center.z);
            var rotation = Quaternion.LookRotation(-front, Vector3.up);

            return BuildGrimoireBook(parent, "Grimoire_Fisico", position, rotation, symbol, manager, materials);
        }

        static GrimoireBook BuildGrimoireBook(
            Transform parent,
            string name,
            Vector3 position,
            Quaternion rotation,
            SymbolTemplate symbol,
            GrimoireManager manager,
            PrototypeMaterials materials)
        {
            var standBaseY = position.y - GrimoireRootOffset - GrimoireStandHeight;
            var stand = new GameObject("Grimoire_Suporte");
            stand.transform.SetParent(parent, true);
            stand.transform.SetPositionAndRotation(new Vector3(position.x, standBaseY, position.z), rotation);
            CreateBox(stand.transform, "Base", new Vector3(0f, GrimoireStandHeight * 0.5f, 0f),
                new Vector3(0.54f, GrimoireStandHeight, 0.38f), materials.WoodDark, true);
            CreateBox(stand.transform, "Tampo", new Vector3(0f, GrimoireStandHeight - 0.010f, 0f),
                new Vector3(0.57f, 0.020f, 0.45f), materials.WoodDark, true);
            CreateBox(stand.transform, "Borda_Frente", new Vector3(0f, GrimoireStandHeight + 0.008f, -0.217f),
                new Vector3(0.55f, 0.016f, 0.018f), materials.Brass, true);
            CreateBox(stand.transform, "Borda_Tras", new Vector3(0f, GrimoireStandHeight + 0.008f, 0.217f),
                new Vector3(0.55f, 0.016f, 0.018f), materials.Brass, true);

            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(position, rotation);

            var body = root.AddComponent<Rigidbody>();
            body.mass = 1.1f;
            body.linearDamping = 0.15f;
            body.angularDamping = 0.35f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.centerOfMass = new Vector3(0f, -0.03f, 0f);

            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, -0.031f, 0f);
            collider.size = new Vector3(0.57f, 0.06f, 0.39f);

            var handles = new GameObject("Alcas");
            handles.transform.SetParent(root.transform, false);
            var spineHandle = handles.AddComponent<BoxCollider>();
            spineHandle.center = new Vector3(0f, -0.020f, 0f);
            spineHandle.size = new Vector3(0.070f, 0.060f, 0.380f);
            var frontHandle = handles.AddComponent<BoxCollider>();
            frontHandle.center = new Vector3(0f, -0.030f, -0.195f);
            frontHandle.size = new Vector3(0.550f, 0.050f, 0.030f);
            var backHandle = handles.AddComponent<BoxCollider>();
            backHandle.center = new Vector3(0f, -0.030f, 0.195f);
            backHandle.size = new Vector3(0.550f, 0.050f, 0.030f);

            var grab = root.AddComponent<XRGrabInteractable>();
            grab.throwOnDetach = true;
            grab.throwSmoothingDuration = 0.20f;
            grab.throwVelocityScale = 1.4f;
            var attach = new GameObject("PontoDePegada");
            attach.transform.SetParent(handles.transform, false);
            attach.transform.localPosition = new Vector3(0f, -0.020f, 0f);
            grab.attachTransform = attach.transform;

            var grabSerialized = new SerializedObject(grab);
            var grabColliders = grabSerialized.FindProperty("m_Colliders");
            grabColliders.arraySize = 3;
            grabColliders.GetArrayElementAtIndex(0).objectReferenceValue = spineHandle;
            grabColliders.GetArrayElementAtIndex(1).objectReferenceValue = frontHandle;
            grabColliders.GetArrayElementAtIndex(2).objectReferenceValue = backHandle;
            grabSerialized.ApplyModifiedPropertiesWithoutUndo();

            var book = root.AddComponent<GrimoireBook>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            float pageWidth = book.PageWidth;
            float pageHeight = book.PageHeight;
            float openWidth = pageWidth * 2f;
            float openDepth = pageHeight;

            CreateBox(visual.transform, "Capa", new Vector3(0f, -0.058f, 0f),
                new Vector3(openWidth + 0.06f, 0.012f, openDepth + 0.04f), materials.Leather, false);
            CreateBox(visual.transform, "Lombada", new Vector3(0f, -0.022f, 0f),
                new Vector3(0.032f, 0.066f, openDepth + 0.04f), materials.Leather, false);
            CreateBox(visual.transform, "Miolo_Esq", new Vector3(-pageWidth * 0.5f, -0.028f, 0f),
                new Vector3(pageWidth, 0.042f, openDepth), materials.Pages, false);
            CreateBox(visual.transform, "Miolo_Dir", new Vector3(pageWidth * 0.5f, -0.028f, 0f),
                new Vector3(pageWidth, 0.042f, openDepth), materials.Pages, false);
            CreateBox(visual.transform, "Folha_Esq", new Vector3(-pageWidth * 0.5f, 0.004f, 0f),
                new Vector3(pageWidth, 0.002f, openDepth), materials.Pages, false);

            CreateBox(visual.transform, "Trim_Esq", new Vector3(-openWidth * 0.5f - 0.025f, -0.04f, 0f),
                new Vector3(0.014f, 0.026f, openDepth + 0.02f), materials.Brass, false);
            CreateBox(visual.transform, "Trim_Dir", new Vector3(openWidth * 0.5f + 0.025f, -0.04f, 0f),
                new Vector3(0.014f, 0.026f, openDepth + 0.02f), materials.Brass, false);
            CreateBox(visual.transform, "Trim_Frente", new Vector3(0f, -0.04f, -openDepth * 0.5f - 0.014f),
                new Vector3(openWidth + 0.03f, 0.022f, 0.012f), materials.Brass, false);
            CreateBox(visual.transform, "Trim_Tras", new Vector3(0f, -0.04f, openDepth * 0.5f + 0.014f),
                new Vector3(openWidth + 0.03f, 0.022f, 0.012f), materials.Brass, false);
            CreateBox(visual.transform, "Fecho", new Vector3(openWidth * 0.5f + 0.042f, -0.022f, 0f),
                new Vector3(0.014f, 0.05f, 0.055f), materials.Brass, false);

            var pagePivot = new GameObject("Pagina_Direita_Pivot");
            pagePivot.transform.SetParent(visual.transform, false);
            pagePivot.transform.localPosition = new Vector3(0f, 0.006f, 0f);

            CreateBox(pagePivot.transform, "Folha_Dir", new Vector3(pageWidth * 0.5f, 0f, 0f),
                new Vector3(pageWidth, 0.002f, openDepth), materials.Pages, false);

            var content = new GameObject("Conteudo_Dir");
            content.transform.SetParent(pagePivot.transform, false);
            content.transform.localPosition = new Vector3(pageWidth * 0.5f, 0.002f, 0f);

            CreatePageText(visual.transform, "TituloCapa", "GRIMÓRIO",
                new Vector3(-pageWidth * 0.5f, 0.0065f, pageHeight * 0.5f - 0.048f),
                pageWidth - 0.03f, 0.04f, 0.145f, materials, new Color(0.12f, 0.07f, 0.025f),
                TextAlignmentOptions.Center);
            CreatePageText(visual.transform, "SubtituloCapa", "Laboratório de Alquimia",
                new Vector3(-pageWidth * 0.5f, 0.0065f, pageHeight * 0.5f - 0.078f),
                pageWidth - 0.03f, 0.02f, 0.045f, materials, new Color(0.18f, 0.11f, 0.045f),
                TextAlignmentOptions.Center);

            CreateCylinder(visual.transform, "SeloCapa",
                new Vector3(-pageWidth * 0.5f, 0.007f, 0.018f), 0.031f, 0.003f, materials.Brass, false);
            CreateBox(visual.transform, "Runa_H", new Vector3(-pageWidth * 0.5f, 0.0095f, 0.018f),
                new Vector3(0.048f, 0.001f, 0.006f), materials.Leather, false);
            CreateBox(visual.transform, "Runa_V", new Vector3(-pageWidth * 0.5f, 0.0095f, 0.018f),
                new Vector3(0.006f, 0.001f, 0.048f), materials.Leather, false);

            CreatePageText(visual.transform, "Instrucoes",
                "Segure o livro com uma mão.\nVire a página com a outra\nou olhe por 3 s para um selo.",
                new Vector3(-pageWidth * 0.5f, 0.0065f, -0.062f),
                pageWidth - 0.03f, 0.055f, 0.044f, materials, new Color(0.16f, 0.10f, 0.04f),
                TextAlignmentOptions.Center);
            CreatePageText(visual.transform, "SumarioCapa", "SUMÁRIO",
                new Vector3(-pageWidth * 0.5f, 0.0065f, -pageHeight * 0.5f + 0.032f),
                pageWidth - 0.03f, 0.016f, 0.045f, materials, new Color(0.42f, 0.25f, 0.05f),
                TextAlignmentOptions.Center);

            var leftTarget = new GameObject("AlvoSumario");
            leftTarget.transform.SetParent(visual.transform, false);
            leftTarget.transform.localPosition = new Vector3(-pageWidth * 0.5f, 0f, 0f);
            var leftCollider = leftTarget.AddComponent<BoxCollider>();
            leftCollider.size = new Vector3(pageWidth - 0.08f, 0.004f, pageHeight - 0.06f);
            leftCollider.center = new Vector3(0f, 0.010f, 0f);
            leftTarget.AddComponent<XRSimpleInteractable>();
            var leftGaze = leftTarget.AddComponent<GrimoireGazeTarget>();
            leftGaze.Configure(book, GrimoireGazeAction.Summary);

            CreateBox(pagePivot.transform, "Fita_Dir", new Vector3(pageWidth - 0.008f, 0.004f, 0.022f),
                new Vector3(0.014f, 0.002f, 0.098f), materials.Leather, false);
            var nextTarget = new GameObject("AlvoFita_Dir");
            nextTarget.transform.SetParent(pagePivot.transform, false);
            nextTarget.transform.localPosition = new Vector3(pageWidth - 0.010f, 0f, 0.022f);
            var nextCollider = nextTarget.AddComponent<BoxCollider>();
            nextCollider.size = new Vector3(0.040f, 0.020f, 0.120f);
            nextCollider.center = new Vector3(0f, 0.012f, 0f);
            nextTarget.AddComponent<XRSimpleInteractable>();
            var nextGrab = nextTarget.AddComponent<GrimoirePageGrab>();
            nextGrab.Configure(book, false);

            CreateBox(visual.transform, "Fita_Esq", new Vector3(-pageWidth + 0.008f, 0.004f, 0.022f),
                new Vector3(0.014f, 0.002f, 0.098f), materials.Leather, false);
            var previousTarget = new GameObject("AlvoFita_Esq");
            previousTarget.transform.SetParent(visual.transform, false);
            previousTarget.transform.localPosition = new Vector3(-pageWidth + 0.010f, 0f, 0.022f);
            var previousCollider = previousTarget.AddComponent<BoxCollider>();
            previousCollider.size = new Vector3(0.040f, 0.020f, 0.120f);
            previousCollider.center = new Vector3(0f, 0.012f, 0f);
            previousTarget.AddComponent<XRSimpleInteractable>();
            var previousGrab = previousTarget.AddComponent<GrimoirePageGrab>();
            previousGrab.Configure(book, true);

            var serialized = new SerializedObject(book);
            serialized.FindProperty("manager").objectReferenceValue = manager;
            serialized.FindProperty("database").objectReferenceValue = manager != null ? manager.Database : null;
            serialized.FindProperty("symbolTemplate").objectReferenceValue = symbol;
            serialized.FindProperty("font").objectReferenceValue = GetFont();
            serialized.FindProperty("pagePivot").objectReferenceValue = pagePivot.transform;
            serialized.FindProperty("pageContentRoot").objectReferenceValue = content.transform;
            serialized.FindProperty("nextPageGrab").objectReferenceValue = nextGrab;
            serialized.FindProperty("previousPageGrab").objectReferenceValue = previousGrab;
            serialized.FindProperty("leftHand").objectReferenceValue = FindHand("Left Controller", "Hand_L");
            serialized.FindProperty("rightHand").objectReferenceValue = FindHand("Right Controller", "Hand_R");
            serialized.FindProperty("leftFingertip").objectReferenceValue = FindFingertip("Left Controller", "Hand_L");
            serialized.FindProperty("rightFingertip").objectReferenceValue = FindFingertip("Right Controller", "Hand_R");
            serialized.FindProperty("iconMaterial").objectReferenceValue =
                GetOrCreateSymbolMaterial(GrimoireIconMaterialPath, Color.white);
            serialized.FindProperty("goldMaterial").objectReferenceValue = materials.Symbol;
            serialized.FindProperty("hintMaterial").objectReferenceValue = materials.WoodDark;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return book;
        }

        static Transform FindHand(string controllerName, string handName)
        {
            var controller = GameObject.Find(controllerName);
            if (controller != null)
            {
                var hand = FindChildRecursive(controller.transform, handName);
                return hand != null ? hand : controller.transform;
            }

            var handObject = GameObject.Find(handName);
            return handObject != null ? handObject.transform : null;
        }

        static Transform FindFingertip(string controllerName, string handName)
        {
            var controller = GameObject.Find(controllerName);
            if (controller == null)
                return null;

            var hand = FindChildRecursive(controller.transform, handName);
            return FindChildByPrefix(hand != null ? hand : controller.transform, "Indicador_3");
        }

        static Transform FindChildByPrefix(Transform root, string prefix)
        {
            if (root == null)
                return null;
            if (root.name == prefix || root.name.StartsWith(prefix + "."))
                return root;

            for (int i = 0; i < root.childCount; i++)
            {
                var result = FindChildByPrefix(root.GetChild(i), prefix);
                if (result != null)
                    return result;
            }

            return null;
        }

        static TextMeshPro CreatePageText(Transform parent, string name, string text, Vector3 localPosition,
            float width, float height, float fontSize, PrototypeMaterials materials, Color color,
            TextAlignmentOptions alignment)
        {
            var tmp = CreateWorldText(parent, name, text, localPosition,
                Quaternion.LookRotation(Vector3.down, Vector3.forward), 1f, fontSize,
                new Vector2(width, height), color);
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.ForceMeshUpdate();
            return tmp;
        }
    }
}
