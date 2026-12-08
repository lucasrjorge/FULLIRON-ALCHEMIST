using Fulliron.Alchemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy.Editor
{
    public static class SalaArtFixesIntegration
    {
        const string ScenePath = "Assets/Scenes/SalaDeAlquimia.unity";
        const string MechanicsRootName = "Mecanicas_SalaDeAlquimia";

        [MenuItem("Fulliron/Prototype/Corrigir Arte e Interações da Sala", priority = 5)]
        public static void ApplyAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var hazards = GameObject.Find("Hazards");
            var caseArt = FindCase();
            if (caseArt != null)
                RestoreArtCase(caseArt, hazards != null ? hazards.transform : null);

            var sublimation = GameObject.Find("SublimationTable");
            if (sublimation != null)
            {
                var red = FindChild(sublimation.transform, "Alavanca_Vermelha");
                var blue = FindChild(sublimation.transform, "Alavanca_Azul");
                var heater = ConfigureArtLever(red, false);
                var cooling = ConfigureArtLever(blue, false);
                var station = Object.FindAnyObjectByType<SublimationStation>();
                if (station != null)
                {
                    var stationSerialized = new SerializedObject(station);
                    if (heater != null)
                        stationSerialized.FindProperty("heaterToggle").objectReferenceValue = heater;
                    if (cooling != null)
                        stationSerialized.FindProperty("coolingLever").objectReferenceValue = cooling;
                    stationSerialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            DestroyIfExists("HeaterToggle");
            DestroyIfExists("FanToggle");
            DestroyIfExists("ExtractButton");
            DestroyIfExists("Mecanica_Vapor");

            var waterSource = GameObject.Find("WaterSource");
            if (waterSource != null)
            {
                var basin = FindChild(waterSource.transform, "Basin");
                if (basin != null)
                    basin.gameObject.SetActive(false);
            }

            ConfigureBucketSplash();

            MoveUtilityControls();
            MoveShelfRows();
            RemoveShelfColliders();
            AssignPrimaryVisuals();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            StationAnimationsIntegration.Integrate();
            Debug.Log("[Fulliron] Arte, levers e interações da sala corrigidos.");
        }

        public static StationLever ConfigureArtLever(Transform lever, bool startsOn)
        {
            if (lever == null)
                return null;

            var restRotation = lever.localRotation;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(lever.gameObject);
            if (source != null)
                restRotation = source.transform.localRotation;

            AddCollider(lever.gameObject);
            var grab = lever.GetComponent<XRGrabInteractable>();
            if (grab == null)
            {
                grab = lever.gameObject.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
                grab.throwOnDetach = false;
            }
            grab.trackPosition = false;
            grab.trackRotation = false;

            var body = lever.GetComponent<Rigidbody>();
            if (body == null)
                body = lever.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var stationLever = lever.GetComponent<StationLever>();
            if (stationLever == null)
                stationLever = lever.gameObject.AddComponent<StationLever>();

            var serialized = new SerializedObject(stationLever);
            serialized.FindProperty("localAxis").vector3Value = Vector3.left;
            serialized.FindProperty("handleRestDirection").vector3Value = Vector3.forward;
            serialized.FindProperty("useRestLocalRotation").boolValue = true;
            serialized.FindProperty("restLocalRotation").quaternionValue = restRotation;
            serialized.FindProperty("minAngle").floatValue = 0f;
            serialized.FindProperty("maxAngle").floatValue = 30f;
            serialized.FindProperty("onAngle").floatValue = 10f;
            serialized.FindProperty("startOn").boolValue = startsOn;
            serialized.FindProperty("returnSpeed").floatValue = 150f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            stationLever.SetState(startsOn);
            return stationLever;
        }

        public static void RestoreArtCase(GameObject caseArt, Transform hazards)
        {
            if (caseArt == null)
                return;

            caseArt.SetActive(true);
            var rootCollider = caseArt.GetComponent<BoxCollider>();
            if (rootCollider != null)
                Object.DestroyImmediate(rootCollider);

            if (hazards != null)
            {
                DestroyChild(hazards, "WandGlassCase");
                DestroyChild(hazards, "EmergencyHammer");
            }

            var beam = hazards != null && FindChild(hazards, "WandBeam") != null
                ? FindChild(hazards, "WandBeam").GetComponent<LineRenderer>()
                : null;
            var beamLight = hazards != null && FindChild(hazards, "BeamLight") != null
                ? FindChild(hazards, "BeamLight").GetComponent<Light>()
                : null;

            var glass = FindChild(caseArt.transform, "Vidro_Frente");
            var pistol = FindChild(caseArt.transform, "PistolaVarinha");
            var hammer = FindChild(caseArt.transform, "Martelo");

            XRGrabInteractable pistolGrab = null;
            if (pistol != null)
            {
                AddCollider(pistol.gameObject);
                var body = pistol.GetComponent<Rigidbody>();
                if (body == null)
                    body = pistol.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;

                pistolGrab = pistol.GetComponent<XRGrabInteractable>();
                if (pistolGrab == null)
                    pistolGrab = pistol.gameObject.AddComponent<XRGrabInteractable>();
                pistolGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
                pistolGrab.throwOnDetach = false;

                if (pistol.GetComponent<ShelfItem>() == null)
                    pistol.gameObject.AddComponent<ShelfItem>();

                var wand = pistol.GetComponent<WandWeapon>();
                if (wand == null)
                    wand = pistol.gameObject.AddComponent<WandWeapon>();
                var wandSerialized = new SerializedObject(wand);
                wandSerialized.FindProperty("muzzle").objectReferenceValue = EnsureMuzzle(pistol);
                wandSerialized.FindProperty("range").floatValue = 8f;
                wandSerialized.FindProperty("cooldown").floatValue = 0.3f;
                wandSerialized.FindProperty("hitMask").intValue = ~0;
                wandSerialized.FindProperty("beam").objectReferenceValue = beam;
                wandSerialized.FindProperty("beamLight").objectReferenceValue = beamLight;
                wandSerialized.FindProperty("beamDuration").floatValue = 0.08f;
                wandSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            if (glass != null)
            {
                var glassCollider = AddCollider(glass.gameObject);
                var breakable = glass.GetComponent<BreakableGlassCase>();
                if (breakable == null)
                    breakable = glass.gameObject.AddComponent<BreakableGlassCase>();
                var serialized = new SerializedObject(breakable);
                serialized.FindProperty("glass").objectReferenceValue = glass.gameObject;
                serialized.FindProperty("glassCollider").objectReferenceValue = glassCollider;
                serialized.FindProperty("contentsGrab").objectReferenceValue = pistolGrab;
                serialized.FindProperty("contents").objectReferenceValue = pistol != null ? pistol : null;
                serialized.FindProperty("requiredImpact").floatValue = 0.4f;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                ConfigureStrikeZone(caseArt, glass, breakable);
            }

            if (hammer != null)
            {
                AddCollider(hammer.gameObject);
                var body = hammer.GetComponent<Rigidbody>();
                if (body == null)
                    body = hammer.gameObject.AddComponent<Rigidbody>();
                body.mass = 0.6f;
                body.isKinematic = true;
                body.useGravity = false;

                var grab = hammer.GetComponent<XRGrabInteractable>();
                if (grab == null)
                    grab = hammer.gameObject.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
                grab.throwOnDetach = false;

                var impact = hammer.GetComponent<SphereCollider>();
                if (impact == null)
                    impact = hammer.gameObject.AddComponent<SphereCollider>();
                impact.isTrigger = true;
                var hammerMesh = hammer.GetComponent<MeshFilter>();
                if (hammerMesh != null && hammerMesh.sharedMesh != null)
                {
                    impact.center = hammerMesh.sharedMesh.bounds.center;
                    var extents = hammerMesh.sharedMesh.bounds.extents;
                    impact.radius = Mathf.Max(extents.x, extents.y, extents.z) * 0.85f;
                }
                else
                {
                    impact.radius = 0.0016f;
                }

                if (hammer.GetComponent<ShelfItem>() == null)
                    hammer.gameObject.AddComponent<ShelfItem>();
                if (hammer.GetComponent<EmergencyHammer>() == null)
                    hammer.gameObject.AddComponent<EmergencyHammer>();
            }
        }

        static void ConfigureStrikeZone(GameObject caseArt, Transform glass, BreakableGlassCase breakable)
        {
            var zoneTransform = FindChild(caseArt.transform, "Case_StrikeZone");
            GameObject zone;
            if (zoneTransform == null)
            {
                zone = new GameObject("Case_StrikeZone");
                zone.transform.SetParent(caseArt.transform, true);
            }
            else
            {
                zone = zoneTransform.gameObject;
            }

            var structure = FindChild(caseArt.transform, "Case_Estrutura");
            var caseBounds = structure != null
                ? GetRendererBounds(structure.gameObject)
                : GetRendererBounds(caseArt);
            var glassBounds = GetRendererBounds(glass.gameObject);
            var front = glassBounds.center - caseBounds.center;
            front.y = 0f;
            if (front.sqrMagnitude < 0.0001f)
                front = caseArt.transform.forward;
            front.Normalize();

            zone.transform.SetPositionAndRotation(
                glassBounds.center + front * 0.14f,
                Quaternion.LookRotation(front, Vector3.up));

            var collider = zone.GetComponent<BoxCollider>();
            if (collider == null)
                collider = zone.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = Vector3.zero;
            collider.size = new Vector3(0.86f, 0.62f, 0.46f);

            var strikeZone = zone.GetComponent<BreakableGlassStrikeZone>();
            if (strikeZone == null)
                strikeZone = zone.AddComponent<BreakableGlassStrikeZone>();
            var serialized = new SerializedObject(strikeZone);
            serialized.FindProperty("breakable").objectReferenceValue = breakable;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureBucketSplash()
        {
            var bucket = Object.FindAnyObjectByType<WaterBucket>();
            if (bucket == null)
                return;

            var splash = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/FullironAlchemist/Prefabs/Reactions/WaterSplash.prefab");
            if (splash == null)
            {
                Debug.LogWarning("[Fulliron] WaterSplash.prefab ausente. Rode 'Construir Efeitos das Reações'.");
                return;
            }

            var serialized = new SerializedObject(bucket);
            serialized.FindProperty("splashPrefab").objectReferenceValue = splash;
            serialized.FindProperty("splashLifetime").floatValue = 1.4f;
            serialized.FindProperty("splashCooldown").floatValue = 0.25f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bucket);
        }

        static Transform EnsureMuzzle(Transform pistol)
        {
            var existing = FindChild(pistol, "Muzzle");
            if (existing != null)
                return existing;

            var filter = pistol.GetComponent<MeshFilter>();
            var bounds = filter != null && filter.sharedMesh != null
                ? filter.sharedMesh.bounds
                : new Bounds(Vector3.zero, Vector3.one * 0.01f);

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(pistol, false);
            muzzle.localPosition = new Vector3(bounds.max.x + 0.004f, bounds.center.y, bounds.center.z);
            muzzle.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
            return muzzle;
        }

        static void MoveUtilityControls()
        {
            float apothem = CurrentApothem();

            var reset = GameObject.Find("LabReset");
            if (reset != null)
                reset.transform.position = new Vector3(0f, 0f, apothem - 4.19f);

            var locomotion = GameObject.Find("LocomotionSettings");
            if (locomotion != null)
                locomotion.transform.position = new Vector3(0f, 0f, -(apothem - 4.24f));
        }

        static float CurrentApothem()
        {
            var colliders = GameObject.Find("SalaDeAlquimia_Colisores");
            if (colliders != null && colliders.transform.childCount > 0)
            {
                var position = colliders.transform.GetChild(0).position;
                return new Vector2(position.x, position.z).magnitude;
            }

            return 6.639f;
        }

        static void MoveShelfRows()
        {
            var rows = Object.FindObjectsByType<ShelfRow>(FindObjectsSortMode.None);
            foreach (var row in rows)
            {
                if (row == null)
                    continue;
                string label = row.name.Contains("_FG") ? "FG" : row.name.Contains("_ED") ? "ED" : null;
                if (label == null)
                    continue;
                var shelf = GameObject.Find("Estante_" + label);
                if (shelf == null)
                    continue;
                var front = Horizontal(-shelf.transform.position);
                var bounds = GetRendererBounds(shelf);
                row.transform.position = new Vector3(bounds.center.x, row.transform.position.y,
                    bounds.center.z) + front * 0.20f;
            }
        }

        static Bounds GetRendererBounds(GameObject root)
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

        static Vector3 Horizontal(Vector3 value)
        {
            value.y = 0f;
            return value.sqrMagnitude > 0.0001f ? value.normalized : Vector3.forward;
        }

        static void RemoveShelfColliders()
        {
            foreach (var name in new[] { "Estante_FG", "Estante_ED" })
            {
                var shelf = GameObject.Find(name);
                if (shelf == null)
                    continue;
                var collider = shelf.GetComponent<Collider>();
                if (collider != null)
                    Object.DestroyImmediate(collider);
            }
        }

        static void AssignPrimaryVisuals()
        {
            var database = AssetDatabase.LoadAssetAtPath<AlchemyDatabase>(
                "Assets/FullironAlchemist/Data/AlchemyDatabase.asset");
            if (database == null)
                return;

            var entries = new[]
            {
                ("sulfur", "Item_Sulfur"),
                ("mercury", "Item_Mercury"),
                ("salt", "Item_Salt"),
                ("dew", "Item_Dew"),
                ("iron", "Item_Iron"),
                ("silver", "Item_Silver"),
                ("copper", "Item_Copper"),
                ("tin", "Item_Tin"),
                ("lead", "Item_Lead"),
                ("gold", "Item_Gold")
            };

            foreach (var (id, prefabName) in entries)
            {
                var component = database.FindComponent(id);
                var prefab = AssetDatabase.LoadAssetAtPath<AlchemicalItem>(
                    "Assets/FullironAlchemist/Prefabs/Components/" + prefabName + ".prefab");
                if (component == null || prefab == null)
                {
                    Debug.LogWarning($"[Fulliron] Visual primário ausente para {id}.");
                    continue;
                }

                var serialized = new SerializedObject(component);
                var property = serialized.FindProperty("visualPrefab");
                if (property == null)
                    continue;
                property.objectReferenceValue = prefab;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(component);
            }

            AssetDatabase.SaveAssets();
        }

        static GameObject FindCase()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (transform.name == "CasePistolaVarinha")
                        return transform.gameObject;
                }
            }
            return null;
        }

        static Transform FindChild(Transform root, string name)
        {
            if (root == null)
                return null;
            if (root.name == name)
                return root;

            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChild(root.GetChild(i), name);
                if (found != null)
                    return found;
            }
            return null;
        }

        static void DestroyChild(Transform root, string name)
        {
            var found = FindChild(root, name);
            if (found != null)
                Object.DestroyImmediate(found.gameObject);
        }

        static void DestroyIfExists(string name)
        {
            var found = GameObject.Find(name);
            if (found != null)
                Object.DestroyImmediate(found);
        }

        static Collider AddCollider(GameObject target)
        {
            var filter = target.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                return target.GetComponent<Collider>();

            var bounds = filter.sharedMesh.bounds;
            var box = target.GetComponent<BoxCollider>();
            if (box == null)
                box = target.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            box.isTrigger = false;
            return box;
        }
    }
}
