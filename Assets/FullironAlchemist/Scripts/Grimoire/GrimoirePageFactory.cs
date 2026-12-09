using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    static class GrimoirePageFactory
    {
        static readonly Quaternion PageTextRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        static readonly AlchemicalElement[] Elements =
        {
            AlchemicalElement.Aqua,
            AlchemicalElement.Ignis,
            AlchemicalElement.Terra,
            AlchemicalElement.Aer
        };

        public static void BuildSummary(GrimoireBook book, Transform root)
        {
            float width = book.PageWidth;
            float height = book.PageHeight;

            CreateText(root, "Titulo", "Sumário", new Vector3(0f, 0.004f, height * 0.5f - 0.032f),
                width - 0.035f, 0.038f, book.TitleFontSize * 0.95f, book.InkColor, TextAlignmentOptions.Center);
            CreateText(root, "SecaoReacoes", "REAÇÕES", new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.068f),
                width - 0.05f, 0.018f, book.SmallFontSize, book.MutedInkColor, TextAlignmentOptions.Left);

            float rowStart = height * 0.5f - 0.090f;
            float rowStep = Mathf.Min(0.026f,
                (rowStart + height * 0.5f - 0.050f) / Mathf.Max(1, book.Recipes.Count));
            for (int i = 0; i < book.Recipes.Count; i++)
            {
                var recipe = book.Recipes[i];
                float z = rowStart - i * rowStep;

                CreateText(root, "Reacao_" + i, "• " + recipe.displayName,
                    new Vector3(-width * 0.5f + 0.022f, 0.004f, z),
                    width - 0.095f, 0.022f, book.SmallFontSize * 1.10f, book.InkColor,
                    TextAlignmentOptions.Left, TextOverflowModes.Ellipsis);
                CreateText(root, "Seta_" + i, "›",
                    new Vector3(width * 0.5f - 0.030f, 0.004f, z),
                    0.025f, 0.022f, book.SmallFontSize * 1.15f, book.GoldColor,
                    TextAlignmentOptions.Center);
                CreateGazeTarget(book, root, "IrReacao_" + i,
                    new Vector3(0f, 0f, z), new Vector2(width - 0.030f, 0.024f),
                    GrimoireGazeAction.GoToPage, book.RecipePageIndex(recipe));
            }

            float catalogZ = Mathf.Min(rowStart - book.Recipes.Count * rowStep - 0.004f,
                -height * 0.5f + 0.040f);
            CreateText(root, "Catalogo", "• Catálogo de Componentes",
                new Vector3(-width * 0.5f + 0.022f, 0.004f, catalogZ),
                width - 0.095f, 0.022f, book.SmallFontSize * 1.10f, book.GoldColor,
                TextAlignmentOptions.Left, TextOverflowModes.Ellipsis);
            CreateText(root, "SetaCatalogo", "›", new Vector3(width * 0.5f - 0.030f, 0.004f, catalogZ),
                0.025f, 0.022f, book.SmallFontSize * 1.15f, book.GoldColor, TextAlignmentOptions.Center);
            CreateGazeTarget(book, root, "IrCatalogo", new Vector3(0f, 0f, catalogZ),
                new Vector2(width - 0.030f, 0.024f), GrimoireGazeAction.GoToPage, book.CatalogStart);

            CreatePageNumber(book, root, 1);
        }

        public static void BuildRecipe(GrimoireBook book, Transform root, ReactionRecipe recipe)
        {
            float width = book.PageWidth;
            float height = book.PageHeight;
            var result = book.ResultComponent(recipe);
            string resultName = result != null ? result.DisplayName : "???";

            CreateText(root, "Titulo", recipe.displayName,
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.026f),
                width - 0.04f, 0.030f, book.TitleFontSize, book.InkColor, TextAlignmentOptions.Left);
            CreateText(root, "Resultado", "Resultado: " + resultName,
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.053f),
                width - 0.15f, 0.018f, book.BodyFontSize * 0.95f, book.GoldColor, TextAlignmentOptions.Left);

            string description = book.ResultDescription(recipe);
            if (string.IsNullOrWhiteSpace(description))
                description = "O resultado ainda não se revelou por completo.";

            CreateText(root, "Descricao", description,
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.104f),
                width - 0.11f, 0.060f, book.BodyFontSize * 0.86f, book.InkColor,
                TextAlignmentOptions.TopLeft, TextOverflowModes.Ellipsis);

            if (result != null)
            {
                CreateSeal(root, new Vector3(width * 0.5f - 0.047f, 0.004f, height * 0.5f - 0.073f),
                    result.Tint, 0.020f, book);
                CreateText(root, "Aparencia", "aparência",
                    new Vector3(width * 0.5f - 0.047f, 0.004f, height * 0.5f - 0.102f),
                    0.070f, 0.012f, book.SmallFontSize * 0.74f, book.MutedInkColor,
                    TextAlignmentOptions.Center);
            }

            CreateText(root, "TituloSimbolo", "SÍMBOLO",
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.156f),
                width * 0.5f, 0.014f, book.SmallFontSize, book.MutedInkColor, TextAlignmentOptions.Left);

            var diagramCenter = new Vector3(-width * 0.5f + 0.085f, 0.004f, -0.030f);
            CreateSymbol(book, root, recipe, diagramCenter, 0.098f);

            CreateText(root, "DicaComponentes", "Toque no ícone escurecido\npara ver a dica do processo.",
                new Vector3(width * 0.5f - 0.062f, 0.004f, -0.032f),
                0.095f, 0.042f, book.SmallFontSize * 0.76f, book.MutedInkColor,
                TextAlignmentOptions.Center);

            CreateText(root, "TituloComponentes", "COMPONENTES",
                new Vector3(-width * 0.5f + 0.022f, 0.004f, -0.092f),
                width - 0.04f, 0.014f, book.SmallFontSize, book.MutedInkColor, TextAlignmentOptions.Left);

            float itemZ = -0.108f;
            float itemStep = 0.0575f;
            for (int i = 0; i < Elements.Length; i++)
            {
                var element = Elements[i];
                var requirement = FindRequirement(recipe, element);
                bool known = book.IsRequirementKnown(requirement);
                bool revealed = book.Manager != null && book.Manager.IsPlacementRevealed(recipe, element);
                var component = book.ResolveRequirement(requirement);
                string name = known && component != null ? component.DisplayName : "???";

                float x = -itemStep * 1.5f + itemStep * i;
                Color tint = known && component != null ? component.Tint : new Color(0.20f, 0.18f, 0.16f);
                var medallion = CreateMedallion(root, "Componente_" + element,
                    new Vector3(x, 0.004f, itemZ), tint, 0.0125f, book, known);

                if (!known)
                {
                    CreateText(root, "Interrogacao_" + element, "?",
                        new Vector3(x, 0.008f, itemZ), 0.030f, 0.020f, book.SmallFontSize * 1.1f,
                        new Color(0.95f, 0.88f, 0.72f), TextAlignmentOptions.Center);

                    var reveal = medallion.AddComponent<GrimoireTouchReveal>();
                    reveal.Configure(book, book.RequirementHint(requirement));
                }

                string elementLabel = revealed ? GrimoireBook.ElementLabel(element) : "?";
                CreateText(root, "Rotulo_" + element, elementLabel + "\n" + name,
                    new Vector3(x, 0.004f, itemZ - 0.021f), 0.052f, 0.026f,
                    book.SmallFontSize * 0.90f, known ? book.InkColor : book.MutedInkColor,
                    TextAlignmentOptions.Center, TextOverflowModes.Ellipsis);
            }

            CreatePageNumber(book, root, book.CurrentPage + 1);
        }

        public static void BuildCatalog(GrimoireBook book, Transform root, int start)
        {
            float width = book.PageWidth;
            float height = book.PageHeight;

            CreateText(root, "Titulo", "Catálogo",
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.026f),
                width - 0.04f, 0.030f, book.TitleFontSize, book.InkColor, TextAlignmentOptions.Left);
            CreateText(root, "Subtitulo", "Componentes conhecidos",
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.052f),
                width - 0.04f, 0.016f, book.BodyFontSize * 0.82f, book.GoldColor, TextAlignmentOptions.Left);

            if (book.Catalog.Count == 0)
            {
                CreateText(root, "Vazio", "Nenhum componente descoberto ainda.",
                    new Vector3(0f, 0.004f, 0.01f), width - 0.05f, 0.03f,
                    book.BodyFontSize, book.MutedInkColor, TextAlignmentOptions.Center);
                CreatePageNumber(book, root, book.CurrentPage + 1);
                return;
            }

            float[] entryZ = { 0.055f, -0.060f };
            for (int i = 0; i < 2; i++)
            {
                int index = start + i;
                if (index >= book.Catalog.Count)
                    break;

                var entry = book.Catalog[index];
                float z = entryZ[i];

                CreateMedallion(root, "Catalogo_" + index,
                    new Vector3(-width * 0.5f + 0.040f, 0.004f, z),
                    entry.Tint, 0.017f, book, true);

                CreateText(root, "Nome_" + index, entry.Name,
                    new Vector3(-width * 0.5f + 0.064f, 0.004f, z + 0.018f),
                    width - 0.085f, 0.020f, book.CatalogFontSize * 1.15f, book.InkColor,
                    TextAlignmentOptions.Left, TextOverflowModes.Ellipsis);

                string lore = string.IsNullOrWhiteSpace(entry.Description)
                    ? "Sem descrição registrada."
                    : entry.Description;
                CreateText(root, "Lore_" + index, lore,
                    new Vector3(-width * 0.5f + 0.022f, 0.004f, z - 0.026f),
                    width - 0.05f, 0.048f, book.CatalogFontSize, book.InkColor,
                    TextAlignmentOptions.TopLeft, TextOverflowModes.Ellipsis);

                string construction = string.IsNullOrWhiteSpace(entry.Construction)
                    ? "Sem registro de como confeccionar."
                    : entry.Construction;
                CreateText(root, "Construcao_" + index, construction,
                    new Vector3(-width * 0.5f + 0.022f, 0.004f, z - 0.066f),
                    width - 0.05f, 0.030f, book.SmallFontSize, book.GoldColor,
                    TextAlignmentOptions.TopLeft, TextOverflowModes.Ellipsis);
            }

            if (book.Catalog.Count > start + 2)
            {
                CreateLine(root, "Separador", new Vector3(-width * 0.5f + 0.022f, 0.004f, -0.029f),
                    new Vector3(width * 0.5f - 0.022f, 0.004f, -0.029f), book.GoldMaterial, 0.0006f);
            }

            CreatePageNumber(book, root, book.CurrentPage + 1);
        }

        public static void BuildNavigation(GrimoireBook book, Transform root)
        {
            float width = book.PageWidth;
            float height = book.PageHeight;
            float z = -height * 0.5f + 0.012f;

            CreateNavIcon(book, root, "PaginaAnterior", new Vector3(-width * 0.5f + 0.028f, 0.004f, z),
                "<", GrimoireGazeAction.PreviousPage);
            CreateNavIcon(book, root, "PaginaSeguinte", new Vector3(width * 0.5f - 0.028f, 0.004f, z),
                ">", GrimoireGazeAction.NextPage);
        }

        static void CreatePageNumber(GrimoireBook book, Transform root, int pageNumber)
        {
            float height = book.PageHeight;
            CreateText(root, "NumeroPagina", pageNumber + " / " + book.PageCount,
                new Vector3(0f, 0.004f, -height * 0.5f + 0.014f),
                book.PageWidth - 0.10f, 0.014f, book.SmallFontSize * 0.86f,
                book.MutedInkColor, TextAlignmentOptions.Center);
        }

        static void CreateNavIcon(GrimoireBook book, Transform root, string name, Vector3 position,
            string glyph, GrimoireGazeAction action)
        {
            CreateMedallion(root, name, position, new Color(0.12f, 0.08f, 0.03f), 0.0105f, book, true);
            CreateText(root, name + "_Glifo", glyph,
                new Vector3(position.x, 0.009f, position.z), 0.030f, 0.024f,
                book.SmallFontSize * 1.45f, new Color(0.98f, 0.88f, 0.64f),
                TextAlignmentOptions.Center);

            CreateGazeTarget(book, root, name + "_Alvo",
                new Vector3(position.x, 0f, position.z), new Vector2(0.036f, 0.028f),
                action, 0);
        }

        static GrimoireGazeTarget CreateGazeTarget(GrimoireBook book, Transform parent, string name,
            Vector3 localPosition, Vector2 size, GrimoireGazeAction action, int pageIndex)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            var collider = go.AddComponent<BoxCollider>();
            collider.size = new Vector3(size.x, 0.004f, size.y);
            collider.center = new Vector3(0f, 0.009f, 0f);

            go.AddComponent<XRSimpleInteractable>();
            var target = go.AddComponent<GrimoireGazeTarget>();
            target.Configure(book, action, pageIndex);
            return target;
        }

        static GameObject CreateMedallion(Transform parent, string name, Vector3 position, Color color,
            float radius, GrimoireBook book, bool rim)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;

            if (rim)
            {
                var rimGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rimGo.name = name + "_Aro";
                DestroyCollider(rimGo);
                rimGo.transform.SetParent(go.transform, false);
                rimGo.transform.localPosition = new Vector3(position.x, position.y + 0.001f, position.z);
                rimGo.transform.localScale = new Vector3(radius * 2.35f, 0.0012f, radius * 2.35f);
                var rimRenderer = rimGo.GetComponent<Renderer>();
                rimRenderer.sharedMaterial = book.GoldMaterial;
                rimRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rimRenderer.receiveShadows = false;
            }

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name + "_Disco";
            DestroyCollider(disc);
            disc.transform.SetParent(go.transform, false);
            disc.transform.localPosition = new Vector3(position.x, position.y + 0.0028f, position.z);
            disc.transform.localScale = new Vector3(radius * 2f, 0.0014f, radius * 2f);

            var renderer = disc.GetComponent<Renderer>();
            renderer.sharedMaterial = book.IconMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ApplyTint(renderer, color);

            return disc;
        }

        static void CreateSeal(Transform parent, Vector3 position, Color color, float radius, GrimoireBook book)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Selo_Aro";
            DestroyCollider(ring);
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = new Vector3(position.x, position.y + 0.002f, position.z);
            ring.transform.localScale = new Vector3(radius * 2.4f, 0.0012f, radius * 2.4f);
            var ringRenderer = ring.GetComponent<Renderer>();
            ringRenderer.sharedMaterial = book.GoldMaterial;
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ringRenderer.receiveShadows = false;

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Selo_Disco";
            DestroyCollider(disc);
            disc.transform.SetParent(parent, false);
            disc.transform.localPosition = new Vector3(position.x, position.y + 0.0032f, position.z);
            disc.transform.localScale = new Vector3(radius * 2f, 0.0014f, radius * 2f);
            var renderer = disc.GetComponent<Renderer>();
            renderer.sharedMaterial = book.IconMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ApplyTint(renderer, color);
        }

        static void CreateSymbol(GrimoireBook book, Transform root, ReactionRecipe recipe,
            Vector3 center, float size)
        {
            var lineObject = new GameObject("Simbolo");
            lineObject.transform.SetParent(root, false);
            lineObject.transform.localPosition = new Vector3(center.x, 0.0045f, center.z);

            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = Elements.Length;
            line.widthMultiplier = 0.0015f;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = book.GoldMaterial;

            for (int i = 0; i < Elements.Length; i++)
            {
                var anchor = book.AnchorPosition(Elements[i]);
                Vector3 local = new Vector3((anchor.x - 0.5f) * size, 0f, (anchor.y - 0.5f) * size);
                line.SetPosition(i, local);

                var requirement = FindRequirement(recipe, Elements[i]);
                bool known = book.IsRequirementKnown(requirement);
                bool revealed = book.Manager != null && book.Manager.IsPlacementRevealed(recipe, Elements[i]);
                var component = book.ResolveRequirement(requirement);
                Color tint = revealed && known && component != null
                    ? component.Tint
                    : new Color(0.34f, 0.30f, 0.24f);

                CreateMedallion(root, "Ancora_" + Elements[i],
                    new Vector3(center.x + local.x, center.y, center.z + local.z),
                    tint, 0.0055f, book, true);

                float labelX = center.x + local.x + (anchor.x < 0.5f ? -0.020f : 0.020f);
                CreateText(root, "Elemento_" + Elements[i], GrimoireBook.ElementLabel(Elements[i]),
                    new Vector3(labelX, 0.004f, center.z + local.z),
                    0.040f, 0.012f, book.SmallFontSize * 0.78f, book.MutedInkColor,
                    TextAlignmentOptions.Center);
            }
        }

        static ReactionRequirement FindRequirement(ReactionRecipe recipe, AlchemicalElement element)
        {
            if (recipe == null || recipe.requirements == null)
                return null;

            for (int i = 0; i < recipe.requirements.Count; i++)
            {
                var requirement = recipe.requirements[i];
                if (requirement != null && requirement.anchorElement == element)
                    return requirement;
            }

            return null;
        }

        static TextMeshPro CreateText(Transform parent, string name, string text, Vector3 localPosition,
            float width, float height, float fontSize, Color color, TextAlignmentOptions alignment,
            TextOverflowModes overflow = TextOverflowModes.Overflow)
        {
            if (alignment == TextAlignmentOptions.Left || alignment == TextAlignmentOptions.TopLeft)
                localPosition.x += width * 0.5f;

            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = PageTextRotation;
            go.transform.localScale = Vector3.one;

            if (go.GetComponent<MeshFilter>() == null)
                go.AddComponent<MeshFilter>();

            var tmp = go.AddComponent<TextMeshPro>();
            var book = parent.GetComponentInParent<GrimoireBook>();
            tmp.font = book != null && book.Font != null ? book.Font : TMP_Settings.defaultFontAsset;
            if (tmp.font == null)
                tmp.font = TMP_Settings.defaultFontAsset;
            tmp.fontSize = fontSize;
            tmp.text = text;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = overflow;
            tmp.richText = true;
            tmp.rectTransform.sizeDelta = new Vector2(width, height);
            tmp.margin = Vector4.zero;
            tmp.ForceMeshUpdate();

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && tmp.font != null)
                renderer.sharedMaterial = tmp.font.material;

            return tmp;
        }

        static void CreateLine(Transform parent, string name, Vector3 from, Vector3 to,
            Material material, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.widthMultiplier = width;
            line.numCapVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = material;
        }

        static void ApplyTint(Renderer renderer, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        static void DestroyCollider(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
        }
    }
}
