using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GrimoireBoard : MonoBehaviour
    {
        [SerializeField] GrimoireManager manager;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text reactionsText;
        [SerializeField] TMP_Text componentsText;

        bool subscribed;

        void Awake()
        {
            if (manager == null)
                manager = GrimoireManager.Instance;
            Subscribe();
            Refresh();
        }

        void Start()
        {
            if (manager == null)
                manager = GrimoireManager.Instance;
            Subscribe();
            Refresh();
        }

        void OnDestroy()
        {
            if (manager != null && subscribed)
                manager.Changed -= Refresh;
        }

        void Subscribe()
        {
            if (manager == null || subscribed)
                return;
            manager.Changed += Refresh;
            subscribed = true;
        }

        public void Refresh()
        {
            if (manager == null)
                manager = GrimoireManager.Instance;
            if (manager == null)
                return;

            var database = manager.Database;
            if (titleText != null)
                titleText.text = "Grimório";

            if (reactionsText != null)
                reactionsText.text = BuildReactions(database);
            if (componentsText != null)
                componentsText.text = BuildComponents(database);
        }

        string BuildReactions(AlchemyDatabase database)
        {
            var builder = new StringBuilder();
            builder.AppendLine("Reações:");

            if (database == null || database.reactionRecipes == null || database.reactionRecipes.Count == 0)
            {
                builder.AppendLine("  (sem páginas)");
                return builder.ToString();
            }

            for (int i = 0; i < database.reactionRecipes.Count; i++)
            {
                var recipe = database.reactionRecipes[i];
                if (recipe == null)
                    continue;

                bool known = manager.IsRecipeDiscovered(recipe);
                string resultName = recipe.result != null ? recipe.result.DisplayName : "???";
                builder.AppendLine(known
                    ? "• " + recipe.displayName + " -> " + resultName
                    : "• ??? -> " + resultName);

                if (known)
                    builder.AppendLine("  Símbolo: " + recipe.symbolId);

                if (recipe.requirements == null)
                    continue;

                for (int j = 0; j < recipe.requirements.Count; j++)
                {
                    var requirement = recipe.requirements[j];
                    if (requirement == null)
                        continue;

                    bool positionKnown = manager.IsPlacementRevealed(recipe, requirement.anchorElement);
                    string anchor = positionKnown ? requirement.anchorElement.ToString() : "?";
                    builder.AppendLine("  " + anchor + ": " + RequirementRevealLabel(requirement, database));
                }
            }

            return builder.ToString();
        }

        string BuildComponents(AlchemyDatabase database)
        {
            var builder = new StringBuilder();
            builder.AppendLine("Componentes descobertos:");

            int count = 0;
            var shown = new HashSet<string>();

            if (database != null && database.components != null)
            {
                for (int i = 0; i < database.components.Count; i++)
                {
                    var component = database.components[i];
                    if (component == null || !manager.IsComponentDiscovered(component))
                        continue;
                    builder.AppendLine("- " + component.DisplayName);
                    if (!AppendConstruction(builder, database, component))
                        AppendStoredConstruction(builder, manager.GetComponentConstruction(component.Id));
                    shown.Add(component.Id);
                    count++;
                }
            }

            var runtime = database != null ? database.RuntimeComponents : null;
            if (runtime != null)
            {
                foreach (var component in runtime)
                {
                    if (component == null || !manager.IsComponentDiscovered(component))
                        continue;
                    builder.AppendLine("- " + component.DisplayName);
                    if (!AppendConstruction(builder, database, component))
                        AppendStoredConstruction(builder, manager.GetComponentConstruction(component.Id));
                    shown.Add(component.Id);
                    count++;
                }
            }

            var savedIds = manager.DiscoveredComponentIds;
            if (savedIds != null)
            {
                for (int i = 0; i < savedIds.Count; i++)
                {
                    string id = savedIds[i];
                    if (string.IsNullOrEmpty(id) || shown.Contains(id))
                        continue;

                    string savedName = manager.GetComponentName(id);
                    builder.AppendLine("- " + (string.IsNullOrEmpty(savedName) ? id : savedName));
                    AppendStoredConstruction(builder, manager.GetComponentConstruction(id));
                    shown.Add(id);
                    count++;
                }
            }

            if (count == 0)
                builder.AppendLine("  (nenhum)");

            if (!string.IsNullOrEmpty(manager.LastFailure))
                builder.AppendLine("\nÚltima falha: " + manager.LastFailure);

            var notes = manager.Notes;
            if (notes != null && notes.Count > 0)
            {
                builder.AppendLine("\nNotas:");
                int start = Mathf.Max(0, notes.Count - 3);
                for (int i = start; i < notes.Count; i++)
                    builder.AppendLine("  - " + notes[i]);
            }

            return builder.ToString();
        }

        bool AppendConstruction(StringBuilder builder, AlchemyDatabase database, AlchemicalComponent component)
        {
            if (database == null || component == null || component.IsPrimary)
                return false;

            bool found = AppendConstructionFrom(builder, database.processingProfiles, component);
            found |= AppendConstructionFrom(builder, database.RuntimeProfiles, component);
            return found;
        }

        static bool AppendConstructionFrom(
            StringBuilder builder,
            IEnumerable<ProcessingProfile> profiles,
            AlchemicalComponent component)
        {
            if (profiles == null)
                return false;

            bool found = false;

            foreach (var profile in profiles)
            {
                if (profile == null || profile.outcomes == null)
                    continue;

                for (int j = 0; j < profile.outcomes.Count; j++)
                {
                    var outcome = profile.outcomes[j];
                    if (outcome == null || outcome.output != component)
                        continue;
                    if (outcome.output == profile.input)
                        continue;

                    string input = profile.input != null ? profile.input.DisplayName : "?";
                    int min = Mathf.RoundToInt(outcome.minProgress * 100f);
                    int max = Mathf.RoundToInt(outcome.maxProgress * 100f);
                    builder.AppendLine("    <- " + input + " via " + profile.process + " (" + min + "-" + max + "%)");
                    found = true;
                }
            }

            return found;
        }

        static void AppendStoredConstruction(StringBuilder builder, string construction)
        {
            if (!string.IsNullOrEmpty(construction))
                builder.AppendLine("    <- " + construction);
        }

        string RequirementRevealLabel(ReactionRequirement requirement, AlchemyDatabase database)
        {
            if (!string.IsNullOrEmpty(requirement.requiredComponentId))
            {
                if (!manager.IsComponentIdDiscovered(requirement.requiredComponentId))
                    return "???";

                var component = database != null ? database.FindComponent(requirement.requiredComponentId) : null;
                string storedName = manager.GetComponentName(requirement.requiredComponentId);
                string label = component != null
                    ? component.DisplayName
                    : (!string.IsNullOrEmpty(storedName) ? storedName : requirement.requiredComponentId);
                if (requirement.requireState)
                    label += " (" + requirement.requiredState + ")";
                return label;
            }

            if (requirement.exactComponent != null && manager.IsComponentDiscovered(requirement.exactComponent))
                return RequirementLabel(requirement);

            return "???";
        }

        static string RequirementLabel(ReactionRequirement requirement)
        {
            var builder = new StringBuilder();

            if (!requirement.ignoreComponent && requirement.exactComponent != null)
                builder.Append(requirement.exactComponent.DisplayName);
            else if (requirement.requiredTags != EffectTag.None)
                builder.Append(requirement.requiredTags.ToString());
            else
                builder.Append("???");

            if (requirement.requireState)
                builder.Append(" (").Append(requirement.requiredState).Append(")");

            return builder.ToString();
        }
    }
}
