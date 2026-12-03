using System.Collections;
using TMPro;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class SymbolTable : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] AlchemyDatabase database;
        [SerializeField] ItemSocket[] sockets;
        [SerializeField] SimpleButton castButton;
        [SerializeField] GrimoireManager grimoire;
        [SerializeField] AlchemicalItem resultItemPrefab;
        [SerializeField] Transform resultSpawn;
        [SerializeField] TMP_Text feedbackText;
        [SerializeField] FailureDirector failureDirector;

        [Header("WrongPlacement")]
        [SerializeField] Transform wrongPlacementSpawn;
        [SerializeField] FireHazard wrongPlacementFire;
        [SerializeField, Min(0f)] float wrongPlacementFireDelay = 3f;

        [Header("Símbolo")]
        [SerializeField] SymbolDrawingSurface drawingSurface;
        [SerializeField] SymbolTemplate[] symbolTemplates;
        [SerializeField] CastGestureDetector castGesture;

        [Header("Símbolo demo")]
        [SerializeField] string symbolId = "ouro";

        readonly LayaSymbolValidator validator = new LayaSymbolValidator();

        void Start()
        {
            if (grimoire == null)
                grimoire = GrimoireManager.Instance;
            if (castButton != null)
                castButton.OnPressed.AddListener(Cast);
            if (castGesture != null)
                castGesture.OnCast += Cast;
        }

        void OnDestroy()
        {
            if (castButton != null)
                castButton.OnPressed.RemoveListener(Cast);
            if (castGesture != null)
                castGesture.OnCast -= Cast;
        }

        public void ReleaseItems(Transform discardPoint = null)
        {
            if (sockets == null)
                return;

            for (int i = 0; i < sockets.Length; i++)
                sockets[i]?.Release(discardPoint);
        }

        public void Cast()
        {
            if (database == null)
            {
                Feedback("Banco de alquimia ausente.");
                return;
            }

            string effectiveSymbol = ResolveSymbol();
            if (effectiveSymbol == null)
                return;

            var request = new ReactionRequest { symbolId = effectiveSymbol };
            if (sockets != null)
            {
                for (int i = 0; i < sockets.Length; i++)
                {
                    var socket = sockets[i];
                    if (socket == null)
                        continue;
                    var item = socket.CurrentItem;
                    if (item != null)
                    {
                        request.placements.Add(new Placement(socket.Element, item));
                        grimoire?.DiscoverComponent(item.Component);
                    }
                }
            }

            var result = ReactionResolver.Resolve(database, request);
            if (result.success)
            {
                var recipe = result.recipe;
                if (recipe.consumeComponents)
                {
                    for (int i = 0; i < request.placements.Count; i++)
                    {
                        var item = request.placements[i].item;
                        if (item != null)
                            item.Consume();
                    }
                }

                var resultComponent = recipe.result;
                if (resultComponent == null && !string.IsNullOrEmpty(recipe.resultComponentId))
                    resultComponent = database.FindComponent(recipe.resultComponentId);

                var spawnPrefab = resultComponent != null && resultComponent.VisualPrefab != null
                    ? resultComponent.VisualPrefab
                    : resultItemPrefab;

                if (spawnPrefab != null && resultSpawn != null && resultComponent != null)
                {
                    var resultItem = Instantiate(spawnPrefab, resultSpawn.position, resultSpawn.rotation);
                    var resultState = recipe.result != null ? recipe.resultState : resultComponent.DefaultState;
                    resultItem.SetData(resultComponent, resultState);
                }

                grimoire?.DiscoverRecipe(recipe);
                grimoire?.RevealPlacements(recipe, result.matchedAnchors);
                Feedback("Reação concluída: " + recipe.displayName + ".");
                PrototypeLog.Log("Símbolo: reação concluída: " + recipe.displayName + ".");
            }
            else
            {
                PrototypeLog.Log($"Símbolo: falha ({result.defect}): {result.message}");
                grimoire?.RecordFailure(result.recipe, result.message, result.failure);
                grimoire?.RevealPlacements(result.recipe, result.matchedAnchors);
                failureDirector?.Apply(result.failure);

                if (result.defect == DefectType.WrongPlacement)
                    PlayWrongPlacement(result.recipe);

                Feedback($"Falha ({result.defect}): {result.message}");
            }
        }

        void PlayWrongPlacement(ReactionRecipe recipe)
        {
            var spawn = wrongPlacementSpawn != null ? wrongPlacementSpawn : resultSpawn;
            var visualComponent = recipe != null ? recipe.result : null;
            if (recipe != null && visualComponent == null && !string.IsNullOrEmpty(recipe.resultComponentId))
                visualComponent = database.FindComponent(recipe.resultComponentId);

            var spawnPrefab = visualComponent != null && visualComponent.VisualPrefab != null
                ? visualComponent.VisualPrefab
                : resultItemPrefab;

            if (spawn != null && spawnPrefab != null && visualComponent != null)
            {
                var item = Instantiate(spawnPrefab, spawn.position, spawn.rotation);
                var state = recipe.result != null ? recipe.resultState : visualComponent.DefaultState;
                item.SetData(visualComponent, state);
            }

            if (wrongPlacementFire != null)
                StartCoroutine(IgniteAfterDelay(wrongPlacementFireDelay));

            PrototypeLog.Log("Símbolo: efeito adverso de posição errada.");
        }

        IEnumerator IgniteAfterDelay(float delay)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, delay));
            wrongPlacementFire?.Ignite();
        }

        string ResolveSymbol()
        {
            if (drawingSurface == null || symbolTemplates == null || symbolTemplates.Length == 0)
                return symbolId;

            if (!drawingSurface.HasDrawing)
            {
                Feedback("Desenhe o símbolo antes de conjurar.");
                return null;
            }

            var result = validator.Validate(drawingSurface.Capture, symbolTemplates);
            if (result == null || !result.valid)
            {
                string reason = result != null ? result.reason : "desenho inválido";
                PrototypeLog.Log("Símbolo: magia não se concentra (" + reason + ").");
                Feedback("Magia não se concentra: " + reason);
                drawingSurface.ClearDrawing();
                return null;
            }

            drawingSurface.ClearDrawing();
            PrototypeLog.Log("Símbolo: template reconhecido: " + result.template.id + ".");
            return string.IsNullOrEmpty(result.template.id) ? symbolId : result.template.id;
        }

        void Feedback(string message)
        {
            if (feedbackText != null)
                feedbackText.text = message;
            PrototypeLog.Log("Símbolo: " + message);
        }
    }
}
