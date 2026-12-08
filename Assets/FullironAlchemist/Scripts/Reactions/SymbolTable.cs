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
        [SerializeField] PhysicalItemZone[] anchorZones;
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
            if (anchorZones != null)
            {
                for (int i = 0; i < anchorZones.Length; i++)
                    anchorZones[i]?.Release(discardPoint);
            }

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
            if (anchorZones != null && anchorZones.Length > 0)
            {
                for (int i = 0; i < anchorZones.Length; i++)
                {
                    var zone = anchorZones[i];
                    if (zone == null)
                        continue;
                    var item = zone.CurrentItem;
                    if (item == null)
                        continue;

                    request.placements.Add(new Placement(zone.Element, item));
                    grimoire?.DiscoverComponent(item.Component);
                }
            }
            else if (sockets != null)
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

                GameObject spawnPrefab = recipe.successEffectPrefab;
                if (spawnPrefab == null && resultComponent != null && resultComponent.VisualPrefab != null)
                    spawnPrefab = resultComponent.VisualPrefab.gameObject;
                if (spawnPrefab == null && resultItemPrefab != null)
                    spawnPrefab = resultItemPrefab.gameObject;

                if (spawnPrefab != null && resultSpawn != null)
                {
                    var instance = Instantiate(spawnPrefab, resultSpawn.position, resultSpawn.rotation);
                    var resultItem = instance.GetComponent<AlchemicalItem>();
                    if (resultItem != null && resultComponent != null)
                    {
                        var resultState = recipe.result != null ? recipe.resultState : resultComponent.DefaultState;
                        resultItem.SetData(resultComponent, resultState);
                    }

                    var effect = instance.GetComponent<ReactionEffect>();
                    if (effect != null)
                        effect.PlaySuccess(BuildContext(recipe, resultSpawn, null, resultItem));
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
            var failure = recipe != null ? recipe.failureProfile : null;
            bool specificEffect = false;

            if (failure != null && failure.failureEffectPrefab != null && spawn != null)
            {
                var instance = Instantiate(failure.failureEffectPrefab, spawn.position, spawn.rotation);
                var effect = instance.GetComponent<ReactionEffect>();
                if (effect != null)
                    effect.PlayFailure(BuildContext(recipe, spawn, failure, null));
                specificEffect = true;
                PrototypeLog.Log("Símbolo: efeito adverso de posição errada.");
            }
            else
            {
                var visualComponent = recipe != null ? recipe.result : null;
                if (recipe != null && visualComponent == null && !string.IsNullOrEmpty(recipe.resultComponentId))
                    visualComponent = database.FindComponent(recipe.resultComponentId);

                GameObject spawnPrefab = visualComponent != null && visualComponent.VisualPrefab != null
                    ? visualComponent.VisualPrefab.gameObject
                    : resultItemPrefab != null ? resultItemPrefab.gameObject : null;

                if (spawn != null && spawnPrefab != null)
                {
                    var instance = Instantiate(spawnPrefab, spawn.position, spawn.rotation);
                    var item = instance.GetComponent<AlchemicalItem>();
                    if (item != null && visualComponent != null)
                    {
                        var state = recipe.result != null ? recipe.resultState : visualComponent.DefaultState;
                        item.SetData(visualComponent, state);
                    }

                    var effect = instance.GetComponent<ReactionEffect>();
                    if (effect != null && failure != null)
                        effect.PlayFailure(BuildContext(recipe, spawn, failure, item));
                }
            }

            if (!specificEffect && wrongPlacementFire != null)
                StartCoroutine(IgniteAfterDelay(wrongPlacementFireDelay));

            PrototypeLog.Log("Símbolo: efeito adverso de posição errada.");
        }

        ReactionEffectContext BuildContext(ReactionRecipe recipe, Transform spawn,
            FailureProfile failure, AlchemicalItem resultItem)
        {
            return new ReactionEffectContext
            {
                recipe = recipe,
                spawn = spawn,
                failure = failure,
                failureDirector = failureDirector,
                playerEffect = failureDirector != null ? failureDirector.PlayerEffect : null,
                labFire = failureDirector != null ? failureDirector.Fire : null,
                resultItem = resultItem
            };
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
