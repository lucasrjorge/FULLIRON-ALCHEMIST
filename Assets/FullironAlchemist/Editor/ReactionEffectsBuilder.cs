using System;
using System.Collections.Generic;
using System.IO;
using Fulliron.Alchemy;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.EditorTools
{
    public static class ReactionEffectsBuilder
    {
        const string Root = "Assets/FullironAlchemist";
        const string MaterialFolder = Root + "/Materials/Reactions";
        const string PrefabFolder = Root + "/Prefabs/Reactions";
        const string ComponentFolder = Root + "/Data/Components";
        const string RecipeFolder = Root + "/Data/Reactions";
        const string ProcessingFolder = Root + "/Data/Processing";
        const string DatabasePath = Root + "/Data/AlchemyDatabase.asset";
        const string ItemBasePath = Root + "/Prefabs/Item_Base.prefab";

        static readonly string[] Primaries =
        {
            "Sulfur", "Mercury", "Salt", "Dew", "Gold",
            "Silver", "Copper", "Iron", "Tin", "Lead"
        };

        static readonly Dictionary<string, string> BurntNames = new Dictionary<string, string>
        {
            { "Sulfur", "Hidrogênio" },
            { "Salt", "Astato" },
            { "Mercury", "Xenônio" },
            { "Dew", "Nitrogênio" },
            { "Gold", "Rênio" },
            { "Silver", "Neodímio" },
            { "Copper", "Molibdênio" },
            { "Iron", "Cromo" },
            { "Tin", "Itérbio" },
            { "Lead", "Tório" }
        };

        static readonly Dictionary<string, string> ElementNames = new Dictionary<string, string>
        {
            { "tin_calcined", "Hólmio" },
            { "tin_supercalcined", "Érbio" },
            { "tin_ash", "Túlio" },
            { "sulfur_incomplete", "Silício" },
            { "sulfur_dissolved", "Alumínio" },
            { "dew_crystal_weak", "Cálcio" },
            { "mercury_incomplete", "Gálio" }
        };

        static Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        [MenuItem("Fulliron/Prototype/Construir Efeitos das Reações")]
        public static void BuildAll()
        {
            EnsureFolder(Root + "/Materials", "Reactions");
            EnsureFolder(Root + "/Prefabs", "Reactions");

            BuildMaterials();

            BuildScorchPrefab();
            BuildLabFirePrefab();
            BuildTreePrefab();
            BuildPotassiumPrefab();
            BuildHurricanePrefab();
            BuildHappyGolemPrefab();
            BuildTeleportDaggerPrefab();
            BuildFireballPrefab();
            BuildRadiationPrefab();
            BuildHurricaneChaosPrefab();
            BuildMetalBlockPrefab();

            LoadPrefabs();
            WirePrefabs();

            BuildComponentAssets();
            BuildRecipes();
            UpdateCalcinatioProfiles();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Fulliron] Efeitos das reações construídos/atualizados.");
        }

        static void BuildMaterials()
        {
            materials.Clear();

            Toon("M_Reaction_Bark", "#6B4A2B");
            Toon("M_Reaction_BarkDark", "#4A301C");
            Toon("M_Reaction_Leaf", "#3E8A3A");
            Toon("M_Reaction_LeafLight", "#78C64A");
            Toon("M_Reaction_Stone", "#8A8A82");
            Toon("M_Reaction_StoneDark", "#5E5E58");
            Toon("M_Reaction_Face", "#17120E");
            Toon("M_Reaction_Metal", "#B8C2CA");
            Toon("M_Reaction_Handle", "#2A2018");
            Toon("M_Reaction_Potassium", "#2FFF6A", 3.2f, "#2FFF6A");
            Toon("M_Reaction_Hurricane", "#8FE8FF", 0.8f, "#8FE8FF");
            Toon("M_Reaction_Fire", "#FF7A1A", 3.0f, "#FF6A12");
            Toon("M_Reaction_Scorch", "#1E1410");
            Toon("M_Reaction_Radiation", "#5FFF7A", 4.0f, "#5FFF7A");
            Toon("M_Reaction_Wind", "#C8F4FF", 0.5f, "#8FE8FF");

            Glass("M_Reaction_Glass", "#BFE8F5", 0.24f);

            Particle("M_FX_Leaf", "#78C64A", "#78C64A");
            Particle("M_FX_Fire", "#FF6A12", "#FF6A12");
            Particle("M_FX_Wind", "#C8F4FF", "#C8F4FF");
            Particle("M_FX_Green", "#5FFF7A", "#5FFF7A");
            Particle("M_FX_Spark", "#FFE08A", "#FFE08A");
            Particle("M_FX_Smoke", "#5A5450", "#000000");
            Particle("M_FX_Teleport", "#C08AFF", "#C08AFF");
        }

        static Material Toon(string name, string hex, float emissionStrength = 0f, string emissionHex = null)
        {
            var shader = Shader.Find("Fulliron/ToonLit");
            var material = EnsureMaterial(name, shader);
            var color = Parse(hex);
            material.SetColor("_BaseColor", color.linear);
            material.SetColor("_EmissionColor", Parse(emissionHex ?? "#000000").linear);
            material.SetFloat("_EmissionStrength", emissionStrength);
            material.SetFloat("_OutlineWidth", 0.004f);
            material.SetFloat("_Steps", 3f);
            material.SetFloat("_Ambient", 0.75f);
            material.SetFloat("_ShadowStrength", 1f);
            material.SetColor("_ShadowTint", new Color(0.50f, 0.48f, 0.52f, 1f));
            material.SetColor("_MidTint", new Color(0.82f, 0.80f, 0.84f, 1f));
            material.SetColor("_OutlineColor", new Color(0.045f, 0.030f, 0.020f, 1f));
            material.SetFloat("_Cull", 2f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            materials[name] = material;
            return material;
        }

        static Material Glass(string name, string hex, float alpha)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = EnsureMaterial(name, shader);
            var color = Parse(hex);
            color.a = alpha;
            material.SetColor("_BaseColor", color.linear);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.9f);
            SetupTransparent(material);
            materials[name] = material;
            return material;
        }

        static Material Particle(string name, string colorHex, string emissionHex)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Particles/Lit");
            var material = EnsureMaterial(name, shader);
            var color = Parse(colorHex);
            material.SetColor("_BaseColor", color.linear);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color.linear);
            material.SetColor("_EmissionColor", Parse(emissionHex).linear);
            SetupTransparent(material);
            material.enableInstancing = true;
            materials[name] = material;
            return material;
        }

        static Material EnsureMaterial(string name, Shader shader)
        {
            string path = $"{MaterialFolder}/{name}.mat";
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

            return material;
        }

        static void SetupTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        static void BuildScorchPrefab()
        {
            var root = new GameObject("Failure_Scorch");
            var disc = Primitive(PrimitiveType.Cylinder, "Scorch", root.transform,
                new Vector3(0f, 0.003f, 0f), new Vector3(0.65f, 0.003f, 0.65f),
                materials["M_Reaction_Scorch"], false);
            disc.transform.localRotation = Quaternion.identity;

            var embers = Particles(root.transform, "Embers", materials["M_FX_Smoke"],
                false, 18, 0.6f, 0.04f, 0.02f, 0.2f, new Color(0.25f, 0.20f, 0.16f, 0.8f));
            embers.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            SavePrefab(root, "Failure_Scorch");
        }

        static void BuildLabFirePrefab()
        {
            var root = new GameObject("Failure_LabFire");
            var fire = root.AddComponent<FireHazard>();

            var fireRoot = new GameObject("Fire");
            fireRoot.transform.SetParent(root.transform, false);
            var flames = Particles(fireRoot.transform, "Flames", materials["M_FX_Fire"],
                true, 45, 1.1f, 0.32f, 0.7f, 0.55f, new Color(1f, 0.38f, 0.08f, 1f));
            flames.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            var glow = Light(fireRoot.transform, "FireLight", new Color(1f, 0.42f, 0.12f), 2.4f, 2.2f);
            glow.transform.localPosition = new Vector3(0f, 0.45f, 0f);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.center = new Vector3(0f, 0.45f, 0f);
            trigger.size = new Vector3(0.85f, 0.9f, 0.85f);

            var serialized = new SerializedObject(fire);
            serialized.FindProperty("fireRoot").objectReferenceValue = fireRoot;
            serialized.FindProperty("fireLight").objectReferenceValue = glow;
            serialized.FindProperty("fireParticles").objectReferenceValue = flames;
            serialized.FindProperty("autoExtinguishAfter").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, "Failure_LabFire");
        }

        static void BuildTreePrefab()
        {
            var root = new GameObject("Reaction_Tree");
            var roots = new GameObject("Roots");
            roots.transform.SetParent(root.transform, false);
            for (int i = 0; i < 6; i++)
            {
                float angle = Mathf.Lerp(0f, Mathf.PI * 2f, i / 6f);
                Vector3 start = new Vector3(0f, 0.08f, 0f);
                Vector3 end = new Vector3(Mathf.Cos(angle) * 0.45f, 0.01f, Mathf.Sin(angle) * 0.45f);
                Limb(roots.transform, $"Root_{i}", start, end, 0.045f, materials["M_Reaction_BarkDark"]);
            }

            var trunk = new GameObject("Trunk");
            trunk.transform.SetParent(root.transform, false);
            Limb(trunk.transform, "TrunkBase", new Vector3(0f, 0f, 0f), new Vector3(0f, 1.1f, 0f), 0.14f,
                materials["M_Reaction_Bark"]);
            Limb(trunk.transform, "TrunkTop", new Vector3(0f, 0.85f, 0f), new Vector3(0f, 1.75f, 0f), 0.095f,
                materials["M_Reaction_Bark"]);
            for (int i = 0; i < 6; i++)
            {
                float angle = Mathf.Lerp(0f, Mathf.PI * 2f, i / 6f);
                Vector3 start = new Vector3(0f, Mathf.Lerp(0.55f, 0.9f, i / 6f), 0f);
                Vector3 end = new Vector3(Mathf.Cos(angle) * 0.55f, 1.35f + 0.18f * (i % 2), Mathf.Sin(angle) * 0.55f);
                Limb(trunk.transform, $"Branch_{i}", start, end, 0.055f, materials["M_Reaction_Bark"]);
            }

            var canopy = new GameObject("Canopy");
            canopy.transform.SetParent(root.transform, false);
            Vector3[] clusters =
            {
                new Vector3(0f, 1.85f, 0f),
                new Vector3(0.48f, 1.55f, 0.1f),
                new Vector3(-0.45f, 1.6f, -0.12f),
                new Vector3(0.18f, 1.45f, -0.45f),
                new Vector3(-0.15f, 1.5f, 0.42f),
                new Vector3(0.3f, 1.9f, 0.35f),
                new Vector3(-0.35f, 1.9f, 0.3f)
            };
            for (int i = 0; i < clusters.Length; i++)
            {
                var leaf = Primitive(PrimitiveType.Sphere, $"LeafCluster_{i}", canopy.transform,
                    clusters[i], Vector3.one * (0.38f + 0.05f * (i % 3)),
                    i % 2 == 0 ? materials["M_Reaction_Leaf"] : materials["M_Reaction_LeafLight"], false);
                leaf.transform.localRotation = Quaternion.Euler(0f, i * 37f, i * 11f);
            }

            var growVfx = Particles(canopy.transform, "GrowLeaves", materials["M_FX_Leaf"],
                false, 30, 2.2f, 0.08f, 0.05f, 0.35f, new Color(0.4f, 0.85f, 0.3f, 1f));
            growVfx.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            var fireRoot = new GameObject("Fire");
            fireRoot.transform.SetParent(root.transform, false);
            var flames = Particles(fireRoot.transform, "Flames", materials["M_FX_Fire"],
                true, 50, 1.6f, 0.38f, 0.9f, 0.6f, new Color(1f, 0.38f, 0.08f, 1f));
            flames.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var fireLight = Light(fireRoot.transform, "FireLight", new Color(1f, 0.42f, 0.12f), 3f, 4f);
            fireLight.transform.localPosition = new Vector3(0f, 1.3f, 0f);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.center = new Vector3(0f, 1.1f, 0f);
            trigger.size = new Vector3(1.6f, 2.4f, 1.6f);

            var fire = root.AddComponent<FireHazard>();
            var fireSerialized = new SerializedObject(fire);
            fireSerialized.FindProperty("fireRoot").objectReferenceValue = fireRoot;
            fireSerialized.FindProperty("fireLight").objectReferenceValue = fireLight;
            fireSerialized.FindProperty("fireParticles").objectReferenceValue = flames;
            fireSerialized.ApplyModifiedPropertiesWithoutUndo();

            var effect = root.AddComponent<TreeReactionEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("roots").objectReferenceValue = roots.transform;
            serialized.FindProperty("trunk").objectReferenceValue = trunk.transform;
            serialized.FindProperty("canopy").objectReferenceValue = canopy.transform;
            serialized.FindProperty("fire").objectReferenceValue = fire;
            serialized.FindProperty("growVfx").objectReferenceValue = growVfx;
            serialized.FindProperty("growDuration").floatValue = 2.8f;
            serialized.FindProperty("failureDelay").floatValue = 2f;
            serialized.FindProperty("audioSource").objectReferenceValue = Audio(root.transform, "GrowthAudio");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, "Reaction_Tree");
        }

        static void BuildPotassiumPrefab()
        {
            var root = CreateItemRoot("Reaction_Potassium");
            var visual = root.transform.Find("Visual");
            var model = new GameObject("Model");
            model.transform.SetParent(visual, false);

            Primitive(PrimitiveType.Sphere, "Sphere", model.transform, new Vector3(0f, 0.06f, 0f),
                Vector3.one * 0.11f, materials["M_Reaction_Potassium"], false);
            Primitive(PrimitiveType.Sphere, "Core", model.transform, new Vector3(0f, 0.06f, 0f),
                Vector3.one * 0.055f, materials["M_Reaction_Radiation"], false);

            var glow = Light(model.transform, "Glow", new Color(0.35f, 1f, 0.4f), 1.8f, 1.4f);
            glow.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            var sparks = Particles(model.transform, "Sparks", materials["M_FX_Green"],
                true, 26, 1.2f, 0.08f, 0.02f, 0.25f, new Color(0.35f, 1f, 0.4f, 1f));
            sparks.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            var effect = root.AddComponent<PotassiumEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("glow").objectReferenceValue = glow;
            serialized.FindProperty("sparks").objectReferenceValue = sparks;
            serialized.FindProperty("audioSource").objectReferenceValue = Audio(root.transform, "GeigerAudio");
            serialized.FindProperty("minInterval").floatValue = 0.16f;
            serialized.FindProperty("maxInterval").floatValue = 0.85f;
            serialized.FindProperty("volume").floatValue = 0.45f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            FinalizeItem(root, model);
            SavePrefab(root, "Reaction_Potassium");
        }

        static void BuildHurricanePrefab()
        {
            var root = CreateItemRoot("Reaction_Hurricane");
            var visual = root.transform.Find("Visual");
            var model = new GameObject("Model");
            model.transform.SetParent(visual, false);

            Primitive(PrimitiveType.Cylinder, "Flask", model.transform, new Vector3(0f, 0.08f, 0f),
                new Vector3(0.13f, 0.1f, 0.13f), materials["M_Reaction_Glass"], false);
            Primitive(PrimitiveType.Cylinder, "Base", model.transform, new Vector3(0f, 0.005f, 0f),
                new Vector3(0.16f, 0.01f, 0.16f), materials["M_Reaction_Metal"], false);
            Primitive(PrimitiveType.Cylinder, "Rim", model.transform, new Vector3(0f, 0.19f, 0f),
                new Vector3(0.15f, 0.012f, 0.15f), materials["M_Reaction_Metal"], false);

            var vortex = new GameObject("Vortex");
            vortex.transform.SetParent(model.transform, false);
            vortex.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var cone = Primitive(PrimitiveType.Cylinder, $"Wind_{i}", vortex.transform,
                    new Vector3(0f, 0.02f * i, 0f),
                    new Vector3(0.11f - i * 0.022f, 0.07f, 0.11f - i * 0.022f),
                    materials["M_Reaction_Hurricane"], false);
                cone.transform.localRotation = Quaternion.Euler(0f, i * 40f, 0f);
            }

            var wind = Particles(vortex.transform, "WindParticles", materials["M_FX_Wind"],
                true, 45, 1.0f, 0.06f, 0.35f, 0.4f, new Color(0.7f, 0.95f, 1f, 0.85f));
            var glow = Light(vortex.transform, "Glow", new Color(0.5f, 0.9f, 1f), 1.2f, 1.2f);

            var effect = root.AddComponent<HurricaneEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("vortexRoot").objectReferenceValue = vortex.transform;
            serialized.FindProperty("vortexParticles").objectReferenceValue = wind;
            serialized.FindProperty("audioSource").objectReferenceValue = Audio(root.transform, "WindAudio");
            serialized.FindProperty("glow").objectReferenceValue = glow;
            serialized.FindProperty("spinSpeed").floatValue = 220f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            FinalizeItem(root, model);
            SavePrefab(root, "Reaction_Hurricane");
        }

        static void BuildHappyGolemPrefab()
        {
            var root = new GameObject("Reaction_HappyGolem");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            Primitive(PrimitiveType.Sphere, "Body", visual.transform, new Vector3(0f, 0.55f, 0f),
                new Vector3(0.72f, 0.9f, 0.5f), materials["M_Reaction_Stone"], false);
            Primitive(PrimitiveType.Sphere, "Head", visual.transform, new Vector3(0f, 1.25f, 0f),
                Vector3.one * 0.52f, materials["M_Reaction_Stone"], false);
            for (int i = -1; i <= 1; i += 2)
            {
                Primitive(PrimitiveType.Capsule, $"Arm_{i}", visual.transform, new Vector3(i * 0.48f, 0.62f, 0f),
                    new Vector3(0.18f, 0.5f, 0.18f), materials["M_Reaction_StoneDark"], false);
                Primitive(PrimitiveType.Capsule, $"Leg_{i}", visual.transform, new Vector3(i * 0.2f, 0.08f, 0f),
                    new Vector3(0.2f, 0.36f, 0.2f), materials["M_Reaction_StoneDark"], false);
            }

            Primitive(PrimitiveType.Sphere, "Eye_L", visual.transform, new Vector3(-0.14f, 1.32f, -0.23f),
                Vector3.one * 0.09f, materials["M_Reaction_Face"], false);
            Primitive(PrimitiveType.Sphere, "Eye_R", visual.transform, new Vector3(0.14f, 1.32f, -0.23f),
                Vector3.one * 0.09f, materials["M_Reaction_Face"], false);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 0.075f;
                float y = 1.14f + Mathf.Abs(i) * 0.012f;
                Primitive(PrimitiveType.Cube, $"Smile_{i}", visual.transform, new Vector3(x, y, -0.245f),
                    new Vector3(0.045f, 0.045f, 0.02f), materials["M_Reaction_Face"], false);
            }

            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var collider = root.AddComponent<SphereCollider>();
            collider.center = new Vector3(0f, 0.55f, 0f);
            collider.radius = 0.55f;

            var golem = root.AddComponent<GolemController>();
            var golemSerialized = new SerializedObject(golem);
            golemSerialized.FindProperty("visual").objectReferenceValue = visual.transform;
            golemSerialized.FindProperty("moveSpeed").floatValue = 0.55f;
            golemSerialized.FindProperty("wanderRadius").floatValue = 3.5f;
            golemSerialized.FindProperty("lifetime").floatValue = 120f;
            golemSerialized.FindProperty("pushRadius").floatValue = 0f;
            golemSerialized.FindProperty("pushForce").floatValue = 0f;
            golemSerialized.FindProperty("tossUpward").floatValue = 0f;
            golemSerialized.ApplyModifiedPropertiesWithoutUndo();

            var effect = root.AddComponent<HappyGolemEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("golem").objectReferenceValue = golem;
            serialized.FindProperty("lifetime").floatValue = 120f;
            serialized.FindProperty("failureScale").floatValue = 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, "Reaction_HappyGolem");
        }

        static void BuildTeleportDaggerPrefab()
        {
            var root = CreateItemRoot("Reaction_TeleportDagger");
            var visual = root.transform.Find("Visual");
            var model = new GameObject("Model");
            model.transform.SetParent(visual, false);

            Primitive(PrimitiveType.Cube, "Blade", model.transform, new Vector3(0f, 0.1f, 0f),
                new Vector3(0.045f, 0.24f, 0.012f), materials["M_Reaction_Metal"], false);
            Primitive(PrimitiveType.Cube, "Tip", model.transform, new Vector3(0f, 0.24f, 0f),
                new Vector3(0.025f, 0.08f, 0.008f), materials["M_Reaction_Metal"], false);
            Primitive(PrimitiveType.Cylinder, "Grip", model.transform, new Vector3(0f, -0.04f, 0f),
                new Vector3(0.035f, 0.08f, 0.035f), materials["M_Reaction_Handle"], false);
            Primitive(PrimitiveType.Cylinder, "Ring", model.transform, new Vector3(0f, -0.13f, 0f),
                new Vector3(0.055f, 0.01f, 0.055f), materials["M_Reaction_Metal"], false);

            var vfx = Particles(model.transform, "TeleportVfx", materials["M_FX_Teleport"],
                false, 24, 0.5f, 0.02f, 0.04f, 0.2f, new Color(0.7f, 0.45f, 1f, 1f));
            vfx.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var flash = Light(model.transform, "Flash", new Color(0.7f, 0.45f, 1f), 0f, 2f);
            flash.enabled = false;

            var effect = root.AddComponent<TeleportDaggerEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("body").objectReferenceValue = root.GetComponent<Rigidbody>();
            serialized.FindProperty("minThrowSpeed").floatValue = 2f;
            serialized.FindProperty("throwWindow").floatValue = 5f;
            serialized.FindProperty("groundProbeHeight").floatValue = 2f;
            serialized.FindProperty("teleportVfx").objectReferenceValue = vfx;
            serialized.FindProperty("flash").objectReferenceValue = flash;
            serialized.FindProperty("audioSource").objectReferenceValue = Audio(root.transform, "TeleportAudio");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            FinalizeItem(root, model);
            SavePrefab(root, "Reaction_TeleportDagger");
        }

        static void BuildFireballPrefab()
        {
            var root = CreateItemRoot("Reaction_Fireball");
            var visual = root.transform.Find("Visual");
            var model = new GameObject("Model");
            model.transform.SetParent(visual, false);

            Primitive(PrimitiveType.Sphere, "Core", model.transform, new Vector3(0f, 0.07f, 0f),
                Vector3.one * 0.13f, materials["M_Reaction_Fire"], false);
            var glow = Light(model.transform, "Glow", new Color(1f, 0.45f, 0.12f), 2.4f, 2f);
            glow.transform.localPosition = new Vector3(0f, 0.1f, 0f);

            var flames = Particles(model.transform, "Flames", materials["M_FX_Fire"],
                true, 34, 0.8f, 0.18f, 0.45f, 0.45f, new Color(1f, 0.42f, 0.1f, 1f));
            flames.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            var embers = Particles(model.transform, "Embers", materials["M_FX_Spark"],
                false, 20, 0.8f, 0.08f, 0.12f, 0.25f, new Color(1f, 0.8f, 0.35f, 1f));
            embers.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            embers.Stop();

            var effect = root.AddComponent<FireballEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("body").objectReferenceValue = root.GetComponent<Rigidbody>();
            serialized.FindProperty("minThrowSpeed").floatValue = 1.5f;
            serialized.FindProperty("scorchPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Failure_Scorch.prefab");
            serialized.FindProperty("labFirePrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Failure_LabFire.prefab");
            serialized.FindProperty("visualRoot").objectReferenceValue = model.transform;
            serialized.FindProperty("glow").objectReferenceValue = glow;
            serialized.FindProperty("flames").objectReferenceValue = flames;
            serialized.FindProperty("embers").objectReferenceValue = embers;
            serialized.FindProperty("audioSource").objectReferenceValue = Audio(root.transform, "FireAudio");
            serialized.FindProperty("growDuration").floatValue = 3.5f;
            serialized.FindProperty("growScale").floatValue = 3f;
            serialized.FindProperty("explosionRadius").floatValue = 2.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            FinalizeItem(root, model);
            SavePrefab(root, "Reaction_Fireball");
        }

        static void BuildRadiationPrefab()
        {
            var root = new GameObject("Failure_Radiation");
            Primitive(PrimitiveType.Sphere, "Core", root.transform, new Vector3(0f, 0.55f, 0f),
                Vector3.one * 0.45f, materials["M_Reaction_Radiation"], false);
            Primitive(PrimitiveType.Sphere, "FlashSphere", root.transform, new Vector3(0f, 0.55f, 0f),
                Vector3.one * 0.9f, materials["M_Reaction_Radiation"], false);

            var burst = Particles(root.transform, "Burst", materials["M_FX_Green"],
                false, 90, 0.9f, 0.25f, 1.4f, 1.2f, new Color(0.35f, 1f, 0.4f, 1f));
            burst.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            var fallout = Particles(root.transform, "Fallout", materials["M_FX_Smoke"],
                true, 25, 1.5f, 0.22f, 0.35f, 0.4f, new Color(0.25f, 0.8f, 0.3f, 0.7f));
            fallout.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            var flash = Light(root.transform, "Flash", new Color(0.4f, 1f, 0.45f), 0f, 4f);
            flash.transform.localPosition = new Vector3(0f, 0.7f, 0f);

            var effect = root.AddComponent<RadiationBurstEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("flash").objectReferenceValue = flash;
            serialized.FindProperty("burst").objectReferenceValue = burst;
            serialized.FindProperty("fallout").objectReferenceValue = fallout;
            serialized.FindProperty("audioSource").objectReferenceValue = Audio(root.transform, "BurstAudio");
            serialized.FindProperty("duration").floatValue = 3.5f;
            serialized.FindProperty("pushRadius").floatValue = 2.2f;
            serialized.FindProperty("pushForce").floatValue = 4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, "Failure_Radiation");
        }

        static void BuildHurricaneChaosPrefab()
        {
            var root = new GameObject("Failure_HurricaneChaos");
            var vortex = new GameObject("Vortex");
            vortex.transform.SetParent(root.transform, false);
            for (int i = 0; i < 4; i++)
            {
                var cone = Primitive(PrimitiveType.Cylinder, $"Wind_{i}", vortex.transform,
                    new Vector3(0f, 0.25f + i * 0.25f, 0f),
                    new Vector3(2.4f - i * 0.42f, 0.35f, 2.4f - i * 0.42f),
                    materials["M_Reaction_Wind"], false);
                cone.transform.localRotation = Quaternion.Euler(0f, i * 35f, 0f);
            }

            var wind = Particles(root.transform, "Wind", materials["M_FX_Wind"],
                true, 90, 1.4f, 0.3f, 0.7f, 0.8f, new Color(0.7f, 0.95f, 1f, 0.75f));
            wind.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            var light = Light(root.transform, "WindLight", new Color(0.6f, 0.9f, 1f), 1.6f, 5f);
            light.transform.localPosition = new Vector3(0f, 1.2f, 0f);

            var effect = root.AddComponent<HurricaneChaosEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("affectedLayers").intValue = ~0;
            serialized.FindProperty("liftForce").floatValue = 0.7f;
            serialized.FindProperty("spinForce").floatValue = 18f;
            serialized.FindProperty("maxDuration").floatValue = 0f;
            serialized.FindProperty("vortexRoot").objectReferenceValue = vortex.transform;
            serialized.FindProperty("wind").objectReferenceValue = wind;
            serialized.FindProperty("audioSource").objectReferenceValue = Audio(root.transform, "WindAudio");
            serialized.FindProperty("windLight").objectReferenceValue = light;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, "Failure_HurricaneChaos");
        }

        static void BuildMetalBlockPrefab()
        {
            var root = new GameObject("Failure_MetalBlock");
            Primitive(PrimitiveType.Cube, "Block", root.transform, new Vector3(0f, 0.12f, 0f),
                Vector3.one * 0.24f, materials["M_Reaction_Metal"], false);

            var body = root.AddComponent<Rigidbody>();
            body.mass = 1.2f;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.12f, 0f);
            collider.size = Vector3.one * 0.24f;
            var grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = true;

            SavePrefab(root, "Failure_MetalBlock");
        }

        static void LoadPrefabs()
        {
            prefabs.Clear();
            string[] names =
            {
                "Reaction_Tree", "Reaction_Potassium", "Reaction_Hurricane", "Reaction_HappyGolem",
                "Reaction_TeleportDagger", "Reaction_Fireball", "Failure_Radiation",
                "Failure_HurricaneChaos", "Failure_MetalBlock", "Failure_LabFire", "Failure_Scorch"
            };
            foreach (var name in names)
                prefabs[name] = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");
        }

        static void WirePrefabs()
        {
            var fireball = prefabs["Reaction_Fireball"];
            var effect = fireball != null ? fireball.GetComponent<FireballEffect>() : null;
            if (effect != null)
            {
                var serialized = new SerializedObject(effect);
                serialized.FindProperty("scorchPrefab").objectReferenceValue = prefabs["Failure_Scorch"];
                serialized.FindProperty("labFirePrefab").objectReferenceValue = prefabs["Failure_LabFire"];
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void BuildComponentAssets()
        {
            var index = BuildComponentIndex();

            foreach (var pair in ElementNames)
            {
                if (index.TryGetValue(pair.Key, out var component) && component != null)
                {
                    var serialized = new SerializedObject(component);
                    serialized.FindProperty("displayName").stringValue = pair.Value;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(component);
                }
            }

            for (int i = 0; i < Primaries.Length; i++)
            {
                string primary = Primaries[i];
                string id = $"{primary.ToLowerInvariant()}_burnt";
                var visual = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"{Root}/Prefabs/Components/Processed/Item_{primary}_Calcinatio_4.prefab");
                var component = CreateOrUpdateComponent(
                    $"Vitrificado_{primary}", id, BurntNames[primary],
                    "Resultado vitrificado da Calcinatio.",
                    ComponentState.Burnt, EffectTag.Heat | EffectTag.Dry,
                    new Color(0.24f, 0.22f, 0.22f), $"{primary.ToLowerInvariant()}_calcinatio", 4,
                    ProcessType.Calcinatio, visual != null ? visual.GetComponent<AlchemicalItem>() : null);
                index[id] = component;
            }

            var tree = index.TryGetValue("tree", out var treeComponent) ? treeComponent : null;
            var potassium = CreateOrUpdateComponent("Potassio", "potassium", "Potássio",
                "Esfera verde que estala como um contador Geiger.", ComponentState.Raw,
                EffectTag.Heat | EffectTag.Volatile, new Color(0.18f, 1f, 0.42f), null, 0,
                ProcessType.None, GetItem(prefabs["Reaction_Potassium"]));
            var hurricane = CreateOrUpdateComponent("Furacao", "hurricane", "Furacão",
                "Pequeno furacão preso em um frasco circular.", ComponentState.Raw,
                EffectTag.Volatile, new Color(0.55f, 0.9f, 1f), null, 0,
                ProcessType.None, GetItem(prefabs["Reaction_Hurricane"]));
            var happyGolem = CreateOrUpdateComponent("GolemFeliz", "happy_golem", "Golem Feliz",
                "Golem de pedra que caminha pelo laboratório.", ComponentState.Raw,
                EffectTag.Pure, new Color(0.55f, 0.55f, 0.5f), null, 0,
                ProcessType.None, null);
            var dagger = CreateOrUpdateComponent("AdagaDeTeleporte", "teleport_dagger", "Adaga de Teleporte",
                "Adaga que teleporta quem a arremessa.", ComponentState.Raw,
                EffectTag.Volatile, new Color(0.72f, 0.78f, 0.82f), null, 0,
                ProcessType.None, GetItem(prefabs["Reaction_TeleportDagger"]));
            var fireball = CreateOrUpdateComponent("BolaDeFogo", "fireball", "Bola de Fogo",
                "Esfera incandescente que deixa marcas queimadas.", ComponentState.Raw,
                EffectTag.Heat, new Color(1f, 0.45f, 0.12f), null, 0,
                ProcessType.None, GetItem(prefabs["Reaction_Fireball"]));

            var database = AssetDatabase.LoadAssetAtPath<AlchemyDatabase>(DatabasePath);
            if (database == null)
            {
                Debug.LogError($"[Fulliron] Banco não encontrado: {DatabasePath}");
                return;
            }

            AddComponent(database, tree);
            AddComponent(database, potassium);
            AddComponent(database, hurricane);
            AddComponent(database, happyGolem);
            AddComponent(database, dagger);
            AddComponent(database, fireball);
            for (int i = 0; i < Primaries.Length; i++)
            {
                string id = $"{Primaries[i].ToLowerInvariant()}_burnt";
                if (index.TryGetValue(id, out var burnt))
                    AddComponent(database, burnt);
            }

            EditorUtility.SetDirty(database);
        }

        static void BuildRecipes()
        {
            var index = BuildComponentIndex();
            var database = AssetDatabase.LoadAssetAtPath<AlchemyDatabase>(DatabasePath);
            if (database == null)
                return;

            var arvore = CreateOrUpdateRecipe(
                "Reaction_Arvore", "arvore", "Reação Árvore", "ouro",
                "Sal em Ignis, Mercúrio em Terra, Cálcio em Aqua e Prata em Aer formam a Árvore.",
                new[]
                {
                    Req(AlchemicalElement.Ignis, index, "salt"),
                    Req(AlchemicalElement.Terra, index, "mercury"),
                    Req(AlchemicalElement.Aqua, index, "dew_crystal_weak"),
                    Req(AlchemicalElement.Aer, index, "silver")
                },
                index, "tree", prefabs["Reaction_Tree"], prefabs["Reaction_Tree"],
                CleanupType.WaterBucket, PlayerEffectFlags.None, 0f,
                "A árvore cresceu nas âncoras erradas e começou a pegar fogo. Apague com o balde.");

            var potassio = CreateOrUpdateRecipe(
                "Reaction_Potassio", "potassio", "Criar Potássio", "ouro",
                "Silício em Ignis, Terra de Sal em Terra, Chumbo em Aqua e Ferro em Aer criam o Potássio.",
                new[]
                {
                    Req(AlchemicalElement.Ignis, index, "sulfur_incomplete"),
                    Req(AlchemicalElement.Terra, index, "terra_salt"),
                    Req(AlchemicalElement.Aqua, index, "lead"),
                    Req(AlchemicalElement.Aer, index, "iron")
                },
                index, "potassium", prefabs["Reaction_Potassium"], prefabs["Failure_Radiation"],
                CleanupType.None, PlayerEffectFlags.Blur | PlayerEffectFlags.ChromaticAberration, 60f,
                "O potássio explodiu em radiação. A visão ficou turva e com aberração cromática.");

            var furacao = CreateOrUpdateRecipe(
                "Reaction_Furacao", "furacao", "Furacão", "ouro",
                "Hólmio em Ignis, Ferro em Terra, Sal em Aqua e Ouro em Aer criam um furacão em um frasco.",
                new[]
                {
                    Req(AlchemicalElement.Ignis, index, "tin_calcined"),
                    Req(AlchemicalElement.Terra, index, "iron"),
                    Req(AlchemicalElement.Aqua, index, "salt"),
                    Req(AlchemicalElement.Aer, index, "gold")
                },
                index, "hurricane", prefabs["Reaction_Hurricane"], prefabs["Failure_HurricaneChaos"],
                CleanupType.CorrectionPapyrus, PlayerEffectFlags.None, 0f,
                "O furacão escapou e começou a girar todos os objetos. Use o Papiro de Correção.");

            var golem = CreateOrUpdateRecipe(
                "Reaction_GolemFeliz", "golem_feliz", "Golem Feliz", "ouro",
                "Hólmio em Ignis, Silício em Terra, Cálcio em Aqua e Terra de Estanho em Aer criam um golem feliz.",
                new[]
                {
                    Req(AlchemicalElement.Ignis, index, "tin_calcined"),
                    Req(AlchemicalElement.Terra, index, "sulfur_incomplete"),
                    Req(AlchemicalElement.Aqua, index, "dew_crystal_weak"),
                    Req(AlchemicalElement.Aer, index, "terra_tin")
                },
                index, "happy_golem", prefabs["Reaction_HappyGolem"], prefabs["Reaction_HappyGolem"],
                CleanupType.None, PlayerEffectFlags.None, 0f,
                "O golem ficou duas vezes maior e continua andando pelo laboratório.");

            var adaga = CreateOrUpdateRecipe(
                "Reaction_Adaga", "adaga", "Adaga de Teleporte", "ouro",
                "Hólmio em Ignis, Érbio em Terra, Túlio em Aqua e Itérbio em Aer criam a Adaga de Teleporte.",
                new[]
                {
                    Req(AlchemicalElement.Ignis, index, "tin_calcined"),
                    Req(AlchemicalElement.Terra, index, "tin_supercalcined"),
                    Req(AlchemicalElement.Aqua, index, "tin_ash"),
                    Req(AlchemicalElement.Aer, index, "tin_burnt")
                },
                index, "teleport_dagger", prefabs["Reaction_TeleportDagger"], prefabs["Failure_MetalBlock"],
                CleanupType.TableCleanup, PlayerEffectFlags.None, 0f,
                "A adaga virou um bloco de metal inútil. Limpe a mesa.");

            var bola = CreateOrUpdateRecipe(
                "Reaction_BolaDeFogo", "bola_de_fogo", "Bola de Fogo", "ouro",
                "Itérbio em Ignis, Alumínio em Terra, Sal em Aqua e Gálio em Aer criam uma Bola de Fogo.",
                new[]
                {
                    Req(AlchemicalElement.Ignis, index, "tin_burnt"),
                    Req(AlchemicalElement.Terra, index, "sulfur_dissolved"),
                    Req(AlchemicalElement.Aqua, index, "salt"),
                    Req(AlchemicalElement.Aer, index, "mercury_incomplete")
                },
                index, "fireball", prefabs["Reaction_Fireball"], prefabs["Reaction_Fireball"],
                CleanupType.WaterBucket, PlayerEffectFlags.None, 0f,
                "A bola de fogo cresceu até explodir e o laboratório pegou fogo. Apague com o balde.");

            AddRecipe(database, arvore);
            AddRecipe(database, potassio);
            AddRecipe(database, furacao);
            AddRecipe(database, golem);
            AddRecipe(database, adaga);
            AddRecipe(database, bola);
            EditorUtility.SetDirty(database);
        }

        static void UpdateCalcinatioProfiles()
        {
            for (int i = 0; i < Primaries.Length; i++)
            {
                string primary = Primaries[i];
                string path = $"{ProcessingFolder}/Profile_Calcinatio_{primary.ToLowerInvariant()}.asset";
                var profile = AssetDatabase.LoadAssetAtPath<ProcessingProfile>(path);
                if (profile == null)
                    continue;

                var burnt = AssetDatabase.LoadAssetAtPath<AlchemicalComponent>(
                    $"{ComponentFolder}/Vitrificado_{primary}.asset");
                if (burnt == null)
                    continue;

                var outcomes = profile.outcomes;
                if (outcomes == null)
                {
                    outcomes = new List<ProcessingOutcome>();
                    profile.outcomes = outcomes;
                }
                for (int j = outcomes.Count - 1; j >= 0; j--)
                {
                    if (outcomes[j] != null && outcomes[j].output != null && outcomes[j].output.Id == burnt.Id)
                        outcomes.RemoveAt(j);
                }

                for (int j = 0; j < outcomes.Count; j++)
                {
                    var outcome = outcomes[j];
                    if (outcome == null || outcome.output == null)
                        continue;

                    string id = outcome.output.Id;
                    if (id.EndsWith("_calcined"))
                    {
                        outcome.minProgress = 0.15f;
                        outcome.maxProgress = 0.42f;
                    }
                    else if (id.EndsWith("_supercalcined"))
                    {
                        outcome.minProgress = 0.42f;
                        outcome.maxProgress = 0.68f;
                    }
                    else if (id.EndsWith("_ash"))
                    {
                        outcome.minProgress = 0.68f;
                        outcome.maxProgress = 0.86f;
                    }
                }

                outcomes.Add(new ProcessingOutcome
                {
                    minProgress = 0.86f,
                    maxProgress = 1f,
                    output = burnt,
                    outputState = ComponentState.Burnt,
                    residueAmount = 2,
                    message = "Vitrificado."
                });

                EditorUtility.SetDirty(profile);
            }
        }

        static void AddComponent(AlchemyDatabase database, AlchemicalComponent component)
        {
            if (component == null || database.components.Contains(component))
                return;
            database.components.Add(component);
        }

        static void AddRecipe(AlchemyDatabase database, ReactionRecipe recipe)
        {
            if (recipe == null || database.reactionRecipes.Contains(recipe))
                return;
            database.reactionRecipes.Add(recipe);
        }

        static ReactionRequirement Req(AlchemicalElement anchor, Dictionary<string, AlchemicalComponent> index,
            string componentId)
        {
            index.TryGetValue(componentId, out var component);
            return new ReactionRequirement
            {
                anchorElement = anchor,
                exactComponent = component,
                requiredComponentId = componentId,
                requireState = true,
                requiredState = component != null ? component.DefaultState : ComponentState.Raw,
                matchAllTags = true
            };
        }

        static ReactionRecipe CreateOrUpdateRecipe(
            string fileName, string id, string displayName, string symbolId, string description,
            ReactionRequirement[] requirements, Dictionary<string, AlchemicalComponent> index,
            string resultId, GameObject successEffect, GameObject failureEffect,
            CleanupType cleanup, PlayerEffectFlags playerEffect, float playerDuration, string failureMessage)
        {
            string path = $"{RecipeFolder}/{fileName}.asset";
            var recipe = AssetDatabase.LoadAssetAtPath<ReactionRecipe>(path);
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<ReactionRecipe>();
                AssetDatabase.CreateAsset(recipe, path);
            }

            index.TryGetValue(resultId, out var result);
            recipe.id = id;
            recipe.displayName = displayName;
            recipe.symbolId = symbolId;
            recipe.resultDescription = description;
            recipe.requirements = new List<ReactionRequirement>(requirements);
            recipe.result = result;
            recipe.resultComponentId = resultId;
            recipe.resultState = result != null ? result.DefaultState : ComponentState.Raw;
            recipe.successEffectPrefab = successEffect;
            recipe.consumeComponents = true;
            recipe.priority = 20;
            recipe.failureProfile = new FailureProfile
            {
                defectType = DefectType.WrongPlacement,
                cleanupType = cleanup,
                anomalyType = AnomalyType.None,
                failureEffectPrefab = failureEffect,
                playerEffect = playerEffect,
                playerEffectDuration = playerDuration,
                recordInGrimoire = true,
                failureMessage = failureMessage
            };

            EditorUtility.SetDirty(recipe);
            return recipe;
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

        static AlchemicalComponent CreateOrUpdateComponent(
            string fileName, string id, string displayName, string description,
            ComponentState state, EffectTag tags, Color color, string lineage, int stage,
            ProcessType processedBy, AlchemicalItem visualPrefab)
        {
            string path = $"{ComponentFolder}/{fileName}.asset";
            var component = AssetDatabase.LoadAssetAtPath<AlchemicalComponent>(path);
            if (component == null)
            {
                component = ScriptableObject.CreateInstance<AlchemicalComponent>();
                AssetDatabase.CreateAsset(component, path);
            }

            var serialized = new SerializedObject(component);
            serialized.FindProperty("id").stringValue = id;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("description").stringValue = description;
            serialized.FindProperty("primary").boolValue = false;
            serialized.FindProperty("defaultState").enumValueIndex = (int)state;
            serialized.FindProperty("tags").intValue = (int)tags;
            serialized.FindProperty("lineageId").stringValue = lineage ?? string.Empty;
            serialized.FindProperty("processStage").intValue = stage;
            serialized.FindProperty("processedBy").enumValueIndex = (int)processedBy;
            serialized.FindProperty("visualPrefab").objectReferenceValue = visualPrefab;
            serialized.FindProperty("color").colorValue = color;
            serialized.FindProperty("emissionColor").colorValue = Color.black;
            serialized.FindProperty("emissionIntensity").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(component);
            return component;
        }

        static AlchemicalItem GetItem(GameObject prefab)
        {
            return prefab != null ? prefab.GetComponent<AlchemicalItem>() : null;
        }

        static GameObject CreateItemRoot(string name)
        {
            var itemBase = AssetDatabase.LoadAssetAtPath<GameObject>(ItemBasePath);
            var root = (GameObject)PrefabUtility.InstantiatePrefab(itemBase);
            root.name = name;
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var visual = root.transform.Find("Visual");
            if (visual != null)
            {
                for (int i = visual.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(visual.GetChild(i).gameObject);
            }

            var visuals = root.GetComponent<ComponentVisuals>();
            if (visuals != null)
                UnityEngine.Object.DestroyImmediate(visuals);

            return root;
        }

        static void FinalizeItem(GameObject root, GameObject model)
        {
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
                return;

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
        }

        static void SavePrefab(GameObject root, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent,
            Vector3 position, Vector3 scale, Material material, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            if (material != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!keepCollider)
            {
                var collider = go.GetComponent<Collider>();
                if (collider != null)
                    UnityEngine.Object.DestroyImmediate(collider);
            }
            return go;
        }

        static void Limb(Transform parent, string name, Vector3 start, Vector3 end, float radius, Material material)
        {
            Vector3 direction = end - start;
            float length = direction.magnitude;
            if (length < 0.001f)
                return;

            var limb = Primitive(PrimitiveType.Cylinder, name, parent,
                (start + end) * 0.5f, new Vector3(radius, length * 0.5f, radius), material, false);
            limb.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
        }

        static ParticleSystem Particles(Transform parent, string name, Material material,
            bool loop, int rate, float lifetime, float size, float speed, float radius, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = loop;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = new ParticleSystem.MinMaxGradient(color);
            main.maxParticles = Mathf.Max(8, rate * 2);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = particles.emission;
            emission.rateOverTime = rate;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = material;
            return particles;
        }

        static Light Light(Transform parent, string name, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        static AudioSource Audio(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.playOnAwake = false;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.4f;
            source.maxDistance = 12f;
            return source;
        }

        static Color Parse(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.white;
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
