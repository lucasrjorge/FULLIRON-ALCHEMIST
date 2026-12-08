using System.Collections.Generic;
using Fulliron.Alchemy;
using UnityEditor;
using UnityEngine;

namespace Fulliron.Alchemy.Editor
{
    public static class AlchemyLogicTests
    {
        const string DatabasePath = "Assets/FullironAlchemist/Data/AlchemyDatabase.asset";

        [MenuItem("Fulliron/Debug/Rodar Testes de Lógica")]
        public static void Run()
        {
            var database = AssetDatabase.LoadAssetAtPath<AlchemyDatabase>(DatabasePath);
            if (database == null)
            {
                Debug.LogError("[Fulliron] Testes: banco não encontrado em " + DatabasePath);
                return;
            }

            int passed = 0;
            int failed = 0;
            TestProfiles(database, ref passed, ref failed);
            TestReactions(database, ref passed, ref failed);

            Debug.Log($"[Fulliron] Testes de lógica: {passed} passaram, {failed} falharam.");
        }

        static void TestProfiles(AlchemyDatabase database, ref int passed, ref int failed)
        {
            string[] primaryIds =
            {
                "sulfur", "mercury", "salt", "dew", "iron",
                "gold", "silver", "copper", "tin", "lead"
            };

            ProcessType[] processes = { ProcessType.Dissolutio, ProcessType.Calcinatio, ProcessType.Sublimatio };

            for (int i = 0; i < primaryIds.Length; i++)
            {
                var primary = database.FindComponent(primaryIds[i]);
                Check("primário " + primaryIds[i] + " existe", primary != null, ref passed, ref failed);
                if (primary == null)
                    continue;

                for (int p = 0; p < processes.Length; p++)
                {
                    var profile = database.FindProfile(primary, ComponentState.Raw, processes[p]);
                    Check($"{primaryIds[i]}.{processes[p]} tem perfil", profile != null, ref passed, ref failed);
                    if (profile != null)
                        CheckCoverage($"{primaryIds[i]}.{processes[p]}", profile, ref passed, ref failed);
                }
            }

            var processed = database.FindComponent("silver_dissolved");
            Check("componente processado existe", processed != null, ref passed, ref failed);
            if (processed != null)
            {
                var procedural = database.FindProfile(processed, processed.DefaultState, ProcessType.Calcinatio);
                Check("perfil procedural cobre processado", procedural != null, ref passed, ref failed);
                if (procedural != null)
                    CheckCoverage("silver_dissolved.calcinatio", procedural, ref passed, ref failed);
            }
        }

        static void CheckCoverage(string label, ProcessingProfile profile, ref int passed, ref int failed)
        {
            if (profile.outcomes == null || profile.outcomes.Count == 0)
            {
                Check(label + " tem outcomes", false, ref passed, ref failed);
                return;
            }

            var outcomes = new List<ProcessingOutcome>(profile.outcomes);
            outcomes.Sort((a, b) => a.minProgress.CompareTo(b.minProgress));

            bool contiguous = outcomes.Count > 0 && outcomes[0].minProgress <= 0.0001f;
            for (int i = 0; i < outcomes.Count; i++)
            {
                if (outcomes[i].output == null)
                    contiguous = false;
                if (i > 0 && Mathf.Abs(outcomes[i].minProgress - outcomes[i - 1].maxProgress) > 0.01f)
                    contiguous = false;
            }

            if (outcomes.Count > 0 && outcomes[outcomes.Count - 1].maxProgress < 0.999f)
                contiguous = false;

            Check(label + " cobre [0,1]", contiguous, ref passed, ref failed);
        }

        static void TestReactions(AlchemyDatabase database, ref int passed, ref int failed)
        {
            var ouro = FindRecipe(database, "ouro");
            var teste = FindRecipe(database, "teste_dissolutio");
            var arvore = FindRecipe(database, "arvore");
            Check("receita ouro existe", ouro != null, ref passed, ref failed);
            Check("receita teste existe", teste != null, ref passed, ref failed);
            Check("receita árvore existe", arvore != null, ref passed, ref failed);

            var created = new List<GameObject>();

            var calcinado = MakeItem(database, "sulfur_calcined", created);
            var supercalcined = MakeItem(database, "sulfur_supercalcined", created);
            var incomplete = MakeItem(database, "sulfur_incomplete", created);
            var dissolved = MakeItem(database, "sulfur_dissolved", created);
            var salt = MakeItem(database, "salt", created);
            var dew = MakeItem(database, "dew", created);
            var iron = MakeItem(database, "iron", created);
            var mercury = MakeItem(database, "mercury", created);
            var calcium = MakeItem(database, "dew_crystal_weak", created);
            var silver = MakeItem(database, "silver", created);

            if (ouro != null)
            {
                var success = Resolve(database, "ouro",
                    new[] { AlchemicalElement.Ignis, AlchemicalElement.Terra, AlchemicalElement.Aqua },
                    new[] { calcinado, salt, dew });
                Check("Ouro sucesso", success.success && success.recipe == ouro, ref passed, ref failed);

                var over = Resolve(database, "ouro",
                    new[] { AlchemicalElement.Ignis, AlchemicalElement.Terra, AlchemicalElement.Aqua },
                    new[] { supercalcined, salt, dew });
                Check("Overprocessed", !over.success && over.defect == DefectType.Overprocessed, ref passed, ref failed);
            }

            if (arvore != null)
            {
                var tree = Resolve(database, "ouro",
                    new[] { AlchemicalElement.Ignis, AlchemicalElement.Terra, AlchemicalElement.Aqua, AlchemicalElement.Aer },
                    new[] { salt, mercury, calcium, silver });
                Check("Árvore sucesso", tree.success && tree.recipe == arvore, ref passed, ref failed);
                Check("Árvore tem efeito de sucesso", arvore.successEffectPrefab != null, ref passed, ref failed);
                Check("Árvore tem efeito de posição errada", arvore.failureProfile != null &&
                    arvore.failureProfile.failureEffectPrefab != null, ref passed, ref failed);

                var treeWrong = Resolve(database, "ouro",
                    new[] { AlchemicalElement.Ignis, AlchemicalElement.Terra, AlchemicalElement.Aqua, AlchemicalElement.Aer },
                    new[] { mercury, salt, calcium, silver });
                Check("Árvore posição errada", !treeWrong.success &&
                    treeWrong.defect == DefectType.WrongPlacement, ref passed, ref failed);
                Check("Árvore posição errada usa o balde", treeWrong.failure != null &&
                    treeWrong.failure.cleanupType == CleanupType.WaterBucket, ref passed, ref failed);
            }

            if (teste != null)
            {
                var under = Resolve(database, "ouro",
                    new[] { AlchemicalElement.Ignis, AlchemicalElement.Terra, AlchemicalElement.Aqua, AlchemicalElement.Aer },
                    new[] { incomplete, salt, dew, iron });
                Check("Underprocessed", !under.success && under.defect == DefectType.Underprocessed, ref passed, ref failed);

                var wrongPlacement = Resolve(database, "ouro",
                    new[] { AlchemicalElement.Ignis, AlchemicalElement.Terra, AlchemicalElement.Aqua, AlchemicalElement.Aer },
                    new[] { dissolved, dew, salt, iron });
                Check("WrongPlacement", !wrongPlacement.success && wrongPlacement.defect == DefectType.WrongPlacement, ref passed, ref failed);

                var wrongComponent = Resolve(database, "ouro",
                    new[] { AlchemicalElement.Ignis, AlchemicalElement.Terra, AlchemicalElement.Aqua },
                    new[] { iron, salt, dew });
                Check("WrongComponent", !wrongComponent.success && wrongComponent.defect == DefectType.WrongComponent, ref passed, ref failed);

                var testSuccess = Resolve(database, "ouro",
                    new[] { AlchemicalElement.Ignis, AlchemicalElement.Terra, AlchemicalElement.Aqua, AlchemicalElement.Aer },
                    new[] { dissolved, salt, dew, iron });
                Check("Teste Dissolutio sucesso", testSuccess.success && testSuccess.recipe == teste, ref passed, ref failed);
            }

            for (int i = 0; i < created.Count; i++)
            {
                if (created[i] != null)
                    Object.DestroyImmediate(created[i]);
            }
        }

        static ReactionResult Resolve(
            AlchemyDatabase database,
            string symbolId,
            AlchemicalElement[] anchors,
            AlchemicalItem[] items)
        {
            var request = new ReactionRequest { symbolId = symbolId };
            for (int i = 0; i < anchors.Length && i < items.Length; i++)
                request.placements.Add(new Placement(anchors[i], items[i]));

            return ReactionResolver.Resolve(database, request);
        }

        static AlchemicalItem MakeItem(AlchemyDatabase database, string componentId, List<GameObject> created)
        {
            var component = database.FindComponent(componentId);
            if (component == null)
            {
                Debug.LogError("[Fulliron] Teste: componente não encontrado: " + componentId);
                return null;
            }

            var go = new GameObject("Test_" + componentId);
            created.Add(go);
            var item = go.AddComponent<AlchemicalItem>();
            item.SetData(component, component.DefaultState);
            return item;
        }

        static ReactionRecipe FindRecipe(AlchemyDatabase database, string id)
        {
            if (database.reactionRecipes == null)
                return null;

            for (int i = 0; i < database.reactionRecipes.Count; i++)
            {
                var recipe = database.reactionRecipes[i];
                if (recipe != null && recipe.id == id)
                    return recipe;
            }

            return null;
        }

        static void Check(string label, bool condition, ref int passed, ref int failed)
        {
            if (condition)
            {
                passed++;
                return;
            }

            failed++;
            Debug.LogError("[Fulliron] Teste falhou: " + label);
        }
    }
}
