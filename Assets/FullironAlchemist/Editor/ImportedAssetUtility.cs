using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fulliron.Alchemy.Editor
{
    public enum PropPlacement
    {
        Floor,
        WallBase,
        WallCenter,
        Hanging
    }

    public static class ImportedAssetUtility
    {
        const string ImportedMaterialsFolder = "Assets/FullironAlchemist/Materials/Imported";
        const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

        public static GameObject Spawn(
            string assetPath,
            Transform parent,
            string name,
            Vector3 position,
            float yaw,
            PropPlacement placement,
            bool disableLights = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogError("[Fulliron] Prefab não encontrado: " + assetPath);
                return null;
            }

            var holder = new GameObject(string.IsNullOrEmpty(name) ? prefab.name : name);
            holder.transform.SetParent(parent, false);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            Bounds bounds = GetBounds(instance);
            Vector3 offset;
            switch (placement)
            {
                case PropPlacement.WallBase:
                    offset = new Vector3(bounds.center.x, bounds.min.y, bounds.min.z);
                    break;
                case PropPlacement.WallCenter:
                    offset = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z);
                    break;
                case PropPlacement.Hanging:
                    offset = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                    break;
                default:
                    offset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                    break;
            }

            instance.transform.localPosition = -offset;
            holder.transform.localPosition = position;
            holder.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            UpgradeMaterials(instance);

            if (disableLights)
            {
                var lights = instance.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < lights.Length; i++)
                    lights[i].enabled = false;
            }

            return holder;
        }

        public static Bounds GetBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds bounds = new Bounds(root.transform.position, Vector3.zero);

            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                    continue;
                if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
                    continue;

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return bounds;
        }

        public static void RemoveColliders(GameObject root)
        {
            var colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                Object.DestroyImmediate(colliders[i]);
        }

        public static void UpgradeMaterials(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                var renderer = renderers[r];
                var materials = renderer.sharedMaterials;
                bool changed = false;

                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null || source.shader == null)
                        continue;
                    if (source.shader.name.StartsWith("Universal Render Pipeline"))
                        continue;

                    var converted = ConvertMaterial(source);
                    if (converted != null && converted != source)
                    {
                        materials[i] = converted;
                        changed = true;
                    }
                }

                if (changed)
                    renderer.sharedMaterials = materials;
            }
        }

        static Material ConvertMaterial(Material source)
        {
            string key = BuildKey(source);
            Material cached;
            if (MaterialCache.TryGetValue(key, out cached) && cached != null)
                return cached;

            string assetPath = ImportedMaterialsFolder + "/" + key + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                MaterialCache[key] = existing;
                return existing;
            }

            var shader = Shader.Find(UrpLitShaderName);
            if (shader == null)
            {
                Debug.LogError("[Fulliron] Shader URP Lit não encontrado; materiais importados ficarão sem conversão.");
                return source;
            }

            var material = new Material(shader);
            material.name = key;

            var mainTexture = GetTexture(source, "_MainTex");
            if (mainTexture == null)
                mainTexture = GetTexture(source, "_BaseMap");

            var color = GetColor(source, "_Color", Color.white);
            if (material.HasProperty("_BaseMap") && mainTexture != null)
                material.SetTexture("_BaseMap", mainTexture);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);

            CopyFloat(source, material, "_Metallic", "_Metallic", 0f);
            CopyFloat(source, material, "_Glossiness", "_Smoothness", 0.25f);

            var normalMap = GetTexture(source, "_BumpMap");
            if (normalMap != null && material.HasProperty("_BumpMap"))
                material.SetTexture("_BumpMap", normalMap);

            var emissionColor = GetColor(source, "_EmissionColor", Color.black);
            var emissionMap = GetTexture(source, "_EmissionMap");
            if (material.HasProperty("_EmissionColor") &&
                (emissionColor.maxColorComponent > 0.01f || emissionMap != null))
            {
                material.SetColor("_EmissionColor", emissionColor);
                if (emissionMap != null && material.HasProperty("_EmissionMap"))
                    material.SetTexture("_EmissionMap", emissionMap);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            float mode = 0f;
            if (source.HasProperty("_Mode"))
                mode = source.GetFloat("_Mode");
            if (mode > 0.5f && material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }

            EnsureFolder(ImportedMaterialsFolder);
            AssetDatabase.CreateAsset(material, assetPath);
            MaterialCache[key] = material;
            return material;
        }

        static void CopyFloat(Material source, Material target, string sourceProperty, string targetProperty, float fallback)
        {
            float value = fallback;
            if (source.HasProperty(sourceProperty))
                value = source.GetFloat(sourceProperty);
            if (target.HasProperty(targetProperty))
                target.SetFloat(targetProperty, value);
        }

        static Texture GetTexture(Material material, string property)
        {
            return material.HasProperty(property) ? material.GetTexture(property) : null;
        }

        static Color GetColor(Material material, string property, Color fallback)
        {
            return material.HasProperty(property) ? material.GetColor(property) : fallback;
        }

        static string BuildKey(Material source)
        {
            var builder = new StringBuilder();
            builder.Append(source.name);
            builder.Append('|').Append(source.shader != null ? source.shader.name : "null");

            var mainTexture = GetTexture(source, "_MainTex");
            if (mainTexture == null)
                mainTexture = GetTexture(source, "_BaseMap");
            builder.Append('|').Append(TextureKey(mainTexture));
            builder.Append('|').Append(GetColor(source, "_Color", Color.white).ToString("F3"));
            builder.Append('|').Append(GetColor(source, "_EmissionColor", Color.black).ToString("F3"));

            if (source.HasProperty("_Metallic"))
                builder.Append('|').Append(source.GetFloat("_Metallic").ToString("F2"));
            if (source.HasProperty("_Glossiness"))
                builder.Append('|').Append(source.GetFloat("_Glossiness").ToString("F2"));
            if (source.HasProperty("_Mode"))
                builder.Append('|').Append(source.GetFloat("_Mode").ToString("F1"));

            uint hash = 2166136261u;
            string text = builder.ToString();
            for (int i = 0; i < text.Length; i++)
            {
                hash ^= text[i];
                hash *= 16777619u;
            }

            return Sanitize(source.name) + "_" + hash.ToString("x8");
        }

        static string TextureKey(Texture texture)
        {
            if (texture == null)
                return "none";
            string path = AssetDatabase.GetAssetPath(texture);
            return string.IsNullOrEmpty(path) ? texture.name : path;
        }

        static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "material";

            var builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length && builder.Length < 40; i++)
            {
                char c = value[i];
                builder.Append(char.IsLetterOrDigit(c) ? c : '_');
            }

            return builder.Length == 0 ? "material" : builder.ToString();
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            int lastSlash = folder.LastIndexOf('/');
            if (lastSlash <= 0)
                return;

            string parent = folder.Substring(0, lastSlash);
            string name = folder.Substring(lastSlash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
