using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Fulliron.EditorTools
{
    public static class ToonMaterialUtility
    {
        public const string ShaderName = "Fulliron/ToonLit";
        public const string RoomMaterialFolder = "Assets/FullironAlchemist/Materials/Environment";
        public const string PresetFolder = "Assets/FullironAlchemist/Materials/Toon";
        public const string PresetPath = PresetFolder + "/M_Toon_Base.mat";

        static readonly Color ShadowTint = new Color(0.50f, 0.48f, 0.52f, 1f);
        static readonly Color MidTint = new Color(0.82f, 0.80f, 0.84f, 1f);
        static readonly Color OutlineColor = new Color(0.045f, 0.030f, 0.020f, 1f);

        static readonly Dictionary<string, float> RoomOutlineWidths = new Dictionary<string, float>
        {
            { "M_Sala_Pedra", 0.020f },
            { "M_Sala_PedraEscura", 0.020f },
            { "M_Sala_PedraClara", 0.020f },
            { "M_Sala_PedraFria", 0.020f },
            { "M_Sala_Domo", 0f },
            { "M_Sala_Madeira", 0.020f },
            { "M_Sala_MadeiraEscura", 0.020f },
            { "M_Sala_Ouro", 0.015f },
            { "M_Sala_Vitral", 0f },
            { "M_Sala_Oculo", 0f },
            { "M_Sala_Campo", 0f },
            { "M_Sala_CampoEscuro", 0.015f },
            { "M_Sala_Tronco", 0.015f },
            { "M_Sala_Sol", 0f },
            { "M_Sala_Janela", -1f },
        };

        [MenuItem("Fulliron/Materiais/Converter Sala de Alquimia para Toon")]
        public static void ConvertRoomMaterials()
        {
            if (!AssetDatabase.IsValidFolder(RoomMaterialFolder))
            {
                Debug.LogWarning("[Fulliron] Pasta de materiais da sala não encontrada.");
                return;
            }

            var guids = AssetDatabase.FindAssets("t:Material", new[] { RoomMaterialFolder });
            int converted = 0;
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                    continue;

                float outlineWidth = RoomOutlineWidths.TryGetValue(material.name, out var width) ? width : 0.015f;
                if (outlineWidth < 0f)
                    continue;
                if (Convert(material, outlineWidth))
                    converted++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Fulliron] {converted} material(is) da sala convertido(s) para o toon.");
        }

        [MenuItem("Fulliron/Materiais/Converter Selecionados para Toon")]
        public static void ConvertSelected()
        {
            int converted = 0;
            foreach (var material in Selection.objects.OfType<Material>())
            {
                if (Convert(material, 0.010f))
                    converted++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Fulliron] {converted} material(is) selecionado(s) convertido(s) para o toon.");
        }

        [MenuItem("Fulliron/Materiais/Criar Material Toon Base")]
        public static void CreatePreset()
        {
            if (!AssetDatabase.IsValidFolder(PresetFolder))
                AssetDatabase.CreateFolder("Assets/FullironAlchemist/Materials", "Toon");

            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("[Fulliron] Shader toon não encontrado.");
                return;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(PresetPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, PresetPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", Color.white);
            ApplyDefaults(material, 0.010f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            Selection.activeObject = material;
            Debug.Log($"[Fulliron] Material toon base: {PresetPath}.");
        }

        public static bool Convert(Material material, float outlineWidth)
        {
            if (material == null)
                return false;
            if (material.name == "M_Sala_Janela" || material.name == "M_DewGlass")
                return false;

            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("[Fulliron] Shader Fulliron/ToonLit não encontrado.");
                return false;
            }

            var baseColor = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
            var baseMap = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
            var baseMapScale = material.HasProperty("_BaseMap") ? material.GetTextureScale("_BaseMap") : Vector2.one;
            var baseMapOffset = material.HasProperty("_BaseMap") ? material.GetTextureOffset("_BaseMap") : Vector2.zero;
            var emission = material.HasProperty("_EmissionColor") ? material.GetColor("_EmissionColor") : Color.black;

            material.shader = shader;
            material.SetColor("_BaseColor", baseColor);
            if (baseMap != null)
            {
                material.SetTexture("_BaseMap", baseMap);
                material.SetTextureScale("_BaseMap", baseMapScale);
                material.SetTextureOffset("_BaseMap", baseMapOffset);
            }

            material.SetColor("_EmissionColor", emission);
            material.SetFloat("_EmissionStrength", emission.maxColorComponent > 0.001f ? 1f : 0f);
            ApplyDefaults(material, outlineWidth);
            EditorUtility.SetDirty(material);
            return true;
        }

        static void ApplyDefaults(Material material, float outlineWidth)
        {
            material.SetColor("_ShadowTint", ShadowTint);
            material.SetColor("_MidTint", MidTint);
            material.SetFloat("_Steps", 3f);
            material.SetFloat("_Ambient", 0.75f);
            material.SetFloat("_ShadowStrength", 1f);
            material.SetColor("_OutlineColor", OutlineColor);
            material.SetFloat("_OutlineWidth", Mathf.Max(0f, outlineWidth));
            material.SetFloat("_Cull", 2f);
            material.enableInstancing = true;
            material.SetOverrideTag("RenderType", "Opaque");
            material.renderQueue = -1;
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_ZWrite", 1f);
        }
    }
}
