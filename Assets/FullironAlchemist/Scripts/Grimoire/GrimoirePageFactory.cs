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
            CreateText(root, "SecaoManual", "MANUAL", new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.064f),
                width - 0.05f, 0.016f, book.SmallFontSize * 0.92f, book.MutedInkColor, TextAlignmentOptions.Left);
            CreateText(root, "Manual", "• Manual das Bancadas",
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.085f),
                width - 0.095f, 0.022f, book.SmallFontSize * 1.10f, book.GoldColor,
                TextAlignmentOptions.Left, TextOverflowModes.Ellipsis);
            CreateText(root, "SetaManual", "›",
                new Vector3(width * 0.5f - 0.030f, 0.004f, height * 0.5f - 0.085f),
                0.025f, 0.022f, book.SmallFontSize * 1.15f, book.GoldColor,
                TextAlignmentOptions.Center);
            CreateGazeTarget(book, root, "IrManual",
                new Vector3(0f, 0f, height * 0.5f - 0.085f),
                new Vector2(width - 0.030f, 0.024f), GrimoireGazeAction.GoToPage, book.ManualStart);

            CreateText(root, "SecaoReacoes", "REAÇÕES", new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.116f),
                width - 0.05f, 0.016f, book.SmallFontSize * 0.92f, book.MutedInkColor, TextAlignmentOptions.Left);

            float rowStart = height * 0.5f - 0.136f;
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

        public static void BuildManual(GrimoireBook book, Transform root, GrimoireManualTopic topic)
        {
            float width = book.PageWidth;
            float height = book.PageHeight;

            string stationTitle;
            string subtitle;
            string steps;
            string legend;
            switch (topic)
            {
                case GrimoireManualTopic.Intro:
                    stationTitle = "Como operar as bancadas";
                    subtitle = "Princípios gerais";
                    steps = "1. Apoie o componente na bancada; não há encaixe.\n"
                        + "2. Opere a alavanca, manivela ou fole pelo tempo necessário.\n"
                        + "3. Retire o resultado: processar demais ou de menos gera outro componente permanente.\n"
                        + "4. O erro só aparece quando o componente é usado na reação.";
                    legend = "O componente é apoiado, não encaixado.";
                    break;
                case GrimoireManualTopic.Calcinatio:
                    stationTitle = "Calcinatio";
                    subtitle = "Queimar e transformar";
                    steps = "1. Apoie o componente na plataforma do forno.\n"
                        + "2. Puxe o fole para baixo para aquecer; solte para voltar.\n"
                        + "3. Observe o medidor e retire no estágio desejado.\n"
                        + "Estágios: cru, calcinado, supercalcinado, cinza, vitrificado.";
                    legend = "1 Plataforma · 2 Fole · 3 Medidor";
                    break;
                case GrimoireManualTopic.Dissolutio:
                    stationTitle = "Dissolutio";
                    subtitle = "Dissolver e filtrar";
                    steps = "1. Apoie o componente na plataforma sob o tubo.\n"
                        + "2. Gire a manivela; menos giro deixa incompleto, mais giro superdissolve.\n"
                        + "3. Retire o componente. O resultado é permanente.\n"
                        + "Estados: incompleto, dissolvido, superdissolvido.";
                    legend = "1 Plataforma · 2 Manivela";
                    break;
                case GrimoireManualTopic.Sublimatio:
                    stationTitle = "Sublimatio";
                    subtitle = "Vaporizar e cristalizar";
                    steps = "1. Apoie o componente na plataforma da câmara.\n"
                        + "2. Empurre a alavanca para aquecer; o vapor muda de cor.\n"
                        + "3. Congele o vapor na câmara de resfriamento.\n"
                        + "O gás não é retirado: o produto é o cristal.";
                    legend = "1 Plataforma · 2 Alavanca · 3 Resfriamento";
                    break;
                default:
                    stationTitle = "Mesa do Símbolo";
                    subtitle = "Posicionar, desenhar e conjurar";
                    steps = "1. Apoie os componentes nas âncoras Aqua, Ignis, Terra e Aer.\n"
                        + "2. Desenhe com o estilete o símbolo que conecta as âncoras.\n"
                        + "3. Junte as palmas/controles para conjurar.\n"
                        + "Use LIMPAR para apagar; a tolerância do desenho é alta.";
                    legend = "1 Âncoras · 2 Estilete · 3 Conjurar";
                    break;
            }

            CreateText(root, "TituloManual", "Manual das Bancadas",
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.026f),
                width - 0.04f, 0.026f, book.TitleFontSize * 0.72f, book.InkColor, TextAlignmentOptions.Left);
            CreateText(root, "Estacao", stationTitle,
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.052f),
                width - 0.04f, 0.024f, book.TitleFontSize * 0.88f, book.GoldColor, TextAlignmentOptions.Left);
            CreateText(root, "Subtitulo", subtitle,
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.074f),
                width - 0.04f, 0.016f, book.BodyFontSize * 0.82f, book.MutedInkColor, TextAlignmentOptions.Left);
            CreateText(root, "Passos", steps,
                new Vector3(-width * 0.5f + 0.022f, 0.004f, height * 0.5f - 0.120f),
                width - 0.045f, 0.075f, book.BodyFontSize * 0.86f, book.InkColor,
                TextAlignmentOptions.TopLeft, TextOverflowModes.Ellipsis);

            switch (topic)
            {
                case GrimoireManualTopic.Intro:
                    BuildManualFlow(book, root);
                    break;
                case GrimoireManualTopic.Calcinatio:
                    BuildCalcinatioDiagram(book, root);
                    break;
                case GrimoireManualTopic.Dissolutio:
                    BuildDissolutioDiagram(book, root);
                    break;
                case GrimoireManualTopic.Sublimatio:
                    BuildSublimatioDiagram(book, root);
                    break;
                default:
                    BuildSymbolTableDiagram(book, root);
                    break;
            }

            CreateText(root, "Legenda", legend,
                new Vector3(0f, 0.004f, -0.132f), width - 0.035f, 0.016f,
                book.SmallFontSize * 0.80f, book.MutedInkColor, TextAlignmentOptions.Center);

            CreatePageNumber(book, root, book.CurrentPage + 1);
        }

        static void BuildManualFlow(GrimoireBook book, Transform root)
        {
            string[] labels = { "APOIAR", "PROCESSAR", "RETIRAR", "USAR" };
            for (int i = 0; i < labels.Length; i++)
            {
                float x = -0.078f + i * 0.052f;
                CreateMedallion(root, "Fluxo_" + i, new Vector3(x, 0.004f, -0.060f),
                    book.GoldColor, 0.011f, book, true);
                CreateText(root, "FluxoNum_" + i, (i + 1).ToString(),
                    new Vector3(x, 0.012f, -0.060f), 0.020f, 0.018f,
                    book.SmallFontSize * 1.20f, book.InkColor, TextAlignmentOptions.Center);
                CreateText(root, "FluxoLabel_" + i, labels[i],
                    new Vector3(x, 0.004f, -0.088f), 0.048f, 0.016f,
                    book.SmallFontSize * 0.72f, book.MutedInkColor,
                    TextAlignmentOptions.Center, TextOverflowModes.Ellipsis);

                if (i < labels.Length - 1)
                {
                    CreateLine(root, "FluxoLinha_" + i,
                        new Vector3(x + 0.014f, 0.0075f, -0.060f),
                        new Vector3(x + 0.038f, 0.0075f, -0.060f),
                        book.GoldMaterial, 0.0012f);
                }
            }
        }

        static void BuildCalcinatioDiagram(GrimoireBook book, Transform root)
        {
            CreatePlate(root, "Fornalha", new Vector3(-0.045f, 0f, -0.052f),
                new Vector2(0.095f, 0.060f), new Color(0.42f, 0.17f, 0.06f), book);
            CreatePlate(root, "Boca", new Vector3(-0.045f, 0.0012f, -0.048f),
                new Vector2(0.045f, 0.030f), new Color(0.98f, 0.45f, 0.09f), book);
            CreatePlate(root, "Plataforma", new Vector3(-0.045f, 0.0012f, -0.100f),
                new Vector2(0.060f, 0.022f), new Color(0.78f, 0.58f, 0.22f), book);
            CreatePlate(root, "Fole", new Vector3(0.045f, 0f, -0.070f),
                new Vector2(0.022f, 0.050f), new Color(0.36f, 0.22f, 0.12f), book);
            CreateLine(root, "FoleAlca", new Vector3(0.035f, 0.009f, -0.095f),
                new Vector3(0.058f, 0.009f, -0.050f), book.GoldMaterial, 0.0015f);
            CreateMedallion(root, "Medidor", new Vector3(0.045f, 0.004f, -0.024f),
                new Color(0.80f, 0.62f, 0.20f), 0.011f, book, true);
            CreateCallout(book, root, "1", new Vector3(-0.008f, 0f, -0.100f));
            CreateCallout(book, root, "2", new Vector3(0.070f, 0f, -0.070f));
            CreateCallout(book, root, "3", new Vector3(0.070f, 0f, -0.024f));
        }

        static void BuildDissolutioDiagram(GrimoireBook book, Transform root)
        {
            CreatePlate(root, "Tubo", new Vector3(-0.045f, 0f, -0.052f),
                new Vector2(0.040f, 0.090f), new Color(0.24f, 0.42f, 0.62f), book);
            CreatePlate(root, "Liquido", new Vector3(-0.045f, 0.0012f, -0.060f),
                new Vector2(0.028f, 0.045f), new Color(0.55f, 0.76f, 0.92f), book);
            CreatePlate(root, "Plataforma", new Vector3(-0.045f, 0.0012f, -0.105f),
                new Vector2(0.060f, 0.020f), new Color(0.78f, 0.58f, 0.22f), book);
            CreateMedallion(root, "Manivela", new Vector3(0.045f, 0.004f, -0.060f),
                book.GoldColor, 0.016f, book, true);
            CreateLine(root, "ManivelaAlca", new Vector3(0.045f, 0.009f, -0.060f),
                new Vector3(0.070f, 0.009f, -0.035f), book.GoldMaterial, 0.0018f);
            CreateCallout(book, root, "1", new Vector3(-0.008f, 0f, -0.105f));
            CreateCallout(book, root, "2", new Vector3(0.072f, 0f, -0.060f));
        }

        static void BuildSublimatioDiagram(GrimoireBook book, Transform root)
        {
            CreateMedallion(root, "Camara", new Vector3(-0.040f, 0.004f, -0.060f),
                new Color(0.64f, 0.72f, 0.68f), 0.030f, book, true);
            CreateMedallion(root, "Vapor", new Vector3(-0.040f, 0.0055f, -0.060f),
                new Color(0.62f, 0.80f, 0.48f), 0.018f, book, true);
            CreatePlate(root, "Plataforma", new Vector3(-0.040f, 0.0012f, -0.105f),
                new Vector2(0.060f, 0.020f), new Color(0.78f, 0.58f, 0.22f), book);
            CreatePlate(root, "Alavanca", new Vector3(0.045f, 0f, -0.060f),
                new Vector2(0.012f, 0.040f), new Color(0.78f, 0.58f, 0.22f), book);
            CreateLine(root, "AlavancaAlca", new Vector3(0.045f, 0.009f, -0.040f),
                new Vector3(0.065f, 0.009f, -0.020f), book.GoldMaterial, 0.0018f);
            CreateMedallion(root, "Resfriamento", new Vector3(0.045f, 0.004f, -0.015f),
                new Color(0.42f, 0.64f, 0.84f), 0.016f, book, true);
            CreateLine(root, "Tubo", new Vector3(0.005f, 0.009f, -0.040f),
                new Vector3(0.038f, 0.009f, -0.020f), book.GoldMaterial, 0.0012f);
            CreateCallout(book, root, "1", new Vector3(-0.008f, 0f, -0.105f));
            CreateCallout(book, root, "2", new Vector3(0.070f, 0f, -0.060f));
            CreateCallout(book, root, "3", new Vector3(0.070f, 0f, -0.015f));
        }

        static void BuildSymbolTableDiagram(GrimoireBook book, Transform root)
        {
            CreatePlate(root, "Mesa", new Vector3(0f, 0f, -0.060f),
                new Vector2(0.130f, 0.085f), new Color(0.80f, 0.72f, 0.55f), book);

            Vector3 aqua = new Vector3(-0.045f, 0.005f, -0.085f);
            Vector3 ignis = new Vector3(0.045f, 0.005f, -0.085f);
            Vector3 terra = new Vector3(-0.045f, 0.005f, -0.035f);
            Vector3 aer = new Vector3(0.045f, 0.005f, -0.035f);
            CreateMedallion(root, "AncoraAqua", aqua, new Color(0.30f, 0.55f, 0.85f), 0.008f, book, true);
            CreateMedallion(root, "AncoraIgnis", ignis, new Color(0.85f, 0.30f, 0.16f), 0.008f, book, true);
            CreateMedallion(root, "AncoraTerra", terra, new Color(0.35f, 0.62f, 0.28f), 0.008f, book, true);
            CreateMedallion(root, "AncoraAer", aer, new Color(0.90f, 0.78f, 0.32f), 0.008f, book, true);

            CreateLine(root, "Selo1", aqua + Vector3.up * 0.005f, terra + Vector3.up * 0.005f,
                book.GoldMaterial, 0.0012f);
            CreateLine(root, "Selo2", terra + Vector3.up * 0.005f, aer + Vector3.up * 0.005f,
                book.GoldMaterial, 0.0012f);
            CreateLine(root, "Selo3", aer + Vector3.up * 0.005f, ignis + Vector3.up * 0.005f,
                book.GoldMaterial, 0.0012f);
            CreateLine(root, "Selo4", ignis + Vector3.up * 0.005f, aqua + Vector3.up * 0.005f,
                book.GoldMaterial, 0.0012f);

            CreatePlate(root, "Estilete", new Vector3(0.085f, 0f, -0.060f),
                new Vector2(0.006f, 0.050f), new Color(0.36f, 0.22f, 0.12f), book);
            CreateMedallion(root, "Conjurar", new Vector3(0.045f, 0.005f, -0.108f),
                new Color(0.80f, 0.62f, 0.20f), 0.010f, book, true);

            CreateCallout(book, root, "1", new Vector3(-0.078f, 0f, -0.060f));
            CreateCallout(book, root, "2", new Vector3(0.096f, 0f, -0.060f));
            CreateCallout(book, root, "3", new Vector3(0.068f, 0f, -0.108f));
        }

        static void CreatePlate(Transform parent, string name, Vector3 position, Vector2 size,
            Color color, GrimoireBook book)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            DestroyCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(position.x, 0.006f + position.y, position.z);
            go.transform.localScale = new Vector3(size.x, 0.0015f, size.y);

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = book.IconMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ApplyTint(renderer, color);
        }

        static void CreateCallout(GrimoireBook book, Transform root, string text, Vector3 position)
        {
            CreateMedallion(root, "Chamada_" + text, position,
                new Color(0.12f, 0.08f, 0.03f), 0.006f, book, true);
            CreateText(root, "ChamadaTexto_" + text, text,
                new Vector3(position.x, 0.012f, position.z), 0.020f, 0.015f,
                book.SmallFontSize * 1.0f, new Color(0.98f, 0.88f, 0.64f),
                TextAlignmentOptions.Center);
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
