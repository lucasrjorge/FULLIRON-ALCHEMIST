using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GrimoireCatalogEntry
    {
        public string Id;
        public string Name;
        public string Description;
        public string Construction;
        public Color Tint;
        public AlchemicalComponent Component;
    }

    public class GrimoireManager : MonoBehaviour
    {
        public static GrimoireManager Instance { get; private set; }

        const string SaveKey = "fulliron.grimoire.v2";
        const string LegacySaveKey = "fulliron.grimoire.v1";

        [SerializeField] AlchemyDatabase database;

        [Serializable]
        class SaveData
        {
            public List<string> components = new List<string>();
            public List<string> componentNames = new List<string>();
            public List<string> componentDescriptions = new List<string>();
            public List<string> componentConstructions = new List<string>();
            public List<string> recipes = new List<string>();
            public List<string> placements = new List<string>();
            public List<string> notes = new List<string>();
            public string lastFailure;
        }

        SaveData state = new SaveData();

        public AlchemyDatabase Database => database;
        public string LastFailure => state.lastFailure;
        public IReadOnlyList<string> Notes => state.notes;
        public IReadOnlyList<string> DiscoveredComponentIds => state.components;
        public event Action Changed;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Load();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool IsComponentDiscovered(AlchemicalComponent component)
        {
            if (component == null)
                return false;

            return state.components.Contains(ComponentKey(component));
        }

        public string GetComponentName(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || state.components == null || state.componentNames == null)
                return null;

            int index = state.components.IndexOf(id);
            if (index < 0 || index >= state.componentNames.Count)
                return null;

            return state.componentNames[index];
        }

        public string GetComponentConstruction(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || state.components == null || state.componentConstructions == null)
                return null;

            int index = state.components.IndexOf(id);
            if (index < 0 || index >= state.componentConstructions.Count)
                return null;

            return state.componentConstructions[index];
        }

        public string GetComponentDescription(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || state.components == null || state.componentDescriptions == null)
                return null;

            int index = state.components.IndexOf(id);
            if (index < 0 || index >= state.componentDescriptions.Count)
                return null;

            return state.componentDescriptions[index];
        }

        public bool IsRecipeComplete(ReactionRecipe recipe)
        {
            if (recipe == null || !IsRecipeDiscovered(recipe) || recipe.requirements == null)
                return false;

            for (int i = 0; i < recipe.requirements.Count; i++)
            {
                var requirement = recipe.requirements[i];
                if (requirement == null)
                    continue;

                if (!IsPlacementRevealed(recipe, requirement.anchorElement))
                    return false;

                var component = ResolveRequirementComponent(requirement);
                if (component != null && !IsComponentDiscovered(component))
                    return false;
            }

            return true;
        }

        public AlchemicalComponent ResolveRequirementComponent(ReactionRequirement requirement)
        {
            if (requirement == null)
                return null;

            if (requirement.exactComponent != null)
                return requirement.exactComponent;

            if (!string.IsNullOrWhiteSpace(requirement.requiredComponentId) && database != null)
                return database.FindComponent(requirement.requiredComponentId);

            return null;
        }

        public List<GrimoireCatalogEntry> GetCatalogEntries()
        {
            var entries = new List<GrimoireCatalogEntry>();
            var seen = new HashSet<string>();

            if (database != null && database.components != null)
            {
                for (int i = 0; i < database.components.Count; i++)
                {
                    var component = database.components[i];
                    if (component == null || !IsComponentDiscovered(component))
                        continue;

                    AddCatalogEntry(entries, seen, component);
                }
            }

            var runtime = database != null ? database.RuntimeComponents : null;
            if (runtime != null)
            {
                foreach (var component in runtime)
                {
                    if (component == null || !IsComponentDiscovered(component))
                        continue;

                    AddCatalogEntry(entries, seen, component);
                }
            }

            if (state.components != null)
            {
                for (int i = 0; i < state.components.Count; i++)
                {
                    string id = state.components[i];
                    if (string.IsNullOrWhiteSpace(id) || seen.Contains(id))
                        continue;

                    var component = database != null ? database.FindComponent(id) : null;
                    if (component != null)
                    {
                        AddCatalogEntry(entries, seen, component);
                        continue;
                    }

                    entries.Add(new GrimoireCatalogEntry
                    {
                        Id = id,
                        Name = GetComponentName(id) ?? id,
                        Description = GetComponentDescription(id),
                        Construction = GetComponentConstruction(id),
                        Tint = new Color(0.58f, 0.56f, 0.52f),
                        Component = null
                    });
                    seen.Add(id);
                }
            }

            entries.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return entries;
        }

        public string GetComponentHint(AlchemicalComponent component)
        {
            if (component == null)
                return "Componente desconhecido. Compare as descrições com o catálogo.";

            var builder = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(component.Description))
                builder.Append(component.Description.Trim());

            if (component.IsPrimary)
            {
                if (builder.Length > 0)
                    builder.Append(' ');
                builder.Append("Dica: é um componente primário; não precisa passar por estação.");
                return builder.ToString();
            }

            string processHint = FindProcessHint(component);
            if (!string.IsNullOrEmpty(processHint))
            {
                if (builder.Length > 0)
                    builder.Append(' ');
                builder.Append(processHint);
            }
            else if (component.ProcessedBy != ProcessType.None)
            {
                if (builder.Length > 0)
                    builder.Append(' ');
                builder.Append("Dica: nasce de um processo de ").Append(component.ProcessedBy).Append('.');
            }
            else
            {
                if (builder.Length > 0)
                    builder.Append(' ');
                builder.Append("Dica: compare esta descrição com o catálogo de componentes.");
            }

            return builder.ToString();
        }

        void AddCatalogEntry(List<GrimoireCatalogEntry> entries, HashSet<string> seen, AlchemicalComponent component)
        {
            string key = ComponentKey(component);
            if (string.IsNullOrEmpty(key) || !seen.Add(key))
                return;

            string construction = GetComponentConstruction(key);
            if (string.IsNullOrEmpty(construction))
                construction = BuildConstruction(component);

            string description = !string.IsNullOrWhiteSpace(component.Description)
                ? component.Description
                : GetComponentDescription(key);

            entries.Add(new GrimoireCatalogEntry
            {
                Id = key,
                Name = component.DisplayName,
                Description = description,
                Construction = DescribeConstruction(construction, component),
                Tint = component.Tint,
                Component = component
            });
        }

        string DescribeConstruction(string construction, AlchemicalComponent component)
        {
            if (!string.IsNullOrEmpty(construction))
                return construction;

            if (component == null)
                return null;

            if (component.IsPrimary)
                return "Primário — encontrado nas estantes.";

            var recipe = FindRecipeFor(component);
            if (recipe != null)
                return "Obtido pela " + recipe.displayName + ".";

            if (component.ProcessedBy != ProcessType.None)
                return "Obtido por " + component.ProcessedBy + ".";

            return "Sem registro de como confeccionar.";
        }

        ReactionRecipe FindRecipeFor(AlchemicalComponent component)
        {
            if (component == null || database == null || database.reactionRecipes == null)
                return null;

            for (int i = 0; i < database.reactionRecipes.Count; i++)
            {
                var recipe = database.reactionRecipes[i];
                if (recipe == null)
                    continue;

                if (recipe.result == component)
                    return recipe;
                if (!string.IsNullOrWhiteSpace(recipe.resultComponentId) && recipe.resultComponentId == component.Id)
                    return recipe;
            }

            return null;
        }

        string FindProcessHint(AlchemicalComponent component)
        {
            if (component == null)
                return null;

            string hint = FindProcessHintIn(database != null ? database.processingProfiles : null, component);
            if (!string.IsNullOrEmpty(hint))
                return hint;

            return FindProcessHintIn(database != null ? database.RuntimeProfiles : null, component);
        }

        static string FindProcessHintIn(IEnumerable<ProcessingProfile> profiles, AlchemicalComponent component)
        {
            if (profiles == null || component == null)
                return null;

            foreach (var profile in profiles)
            {
                if (profile == null || profile.outcomes == null)
                    continue;

                for (int i = 0; i < profile.outcomes.Count; i++)
                {
                    var outcome = profile.outcomes[i];
                    if (outcome == null || outcome.output == null)
                        continue;
                    if (outcome.output == profile.input)
                        continue;
                    if (outcome.output != component && outcome.output.Id != component.Id)
                        continue;

                    string input = profile.input != null ? profile.input.DisplayName : "outro componente";
                    return "Dica: passa por " + profile.process + " a partir de " + input
                        + " e chega ao estado " + ComponentStateLabel.Of(outcome.outputState) + ".";
                }
            }

            return null;
        }

        public bool IsComponentIdDiscovered(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && state.components.Contains(id);
        }

        public bool IsRecipeDiscovered(ReactionRecipe recipe)
        {
            if (recipe == null)
                return false;

            return state.recipes.Contains(RecipeKey(recipe));
        }

        public bool IsPlacementRevealed(ReactionRecipe recipe, AlchemicalElement element)
        {
            if (recipe == null)
                return false;

            return state.placements.Contains(PlacementKey(recipe, element));
        }

        public void RevealPlacement(ReactionRecipe recipe, AlchemicalElement element)
        {
            if (recipe == null)
                return;

            string key = PlacementKey(recipe, element);
            if (string.IsNullOrEmpty(key) || state.placements.Contains(key))
                return;

            state.placements.Add(key);
            Save();
            Changed?.Invoke();
            PrototypeLog.Log($"Grimório: posição revelada em {recipe.displayName}: {element}.");
        }

        public void RevealPlacements(ReactionRecipe recipe, IEnumerable<AlchemicalElement> elements)
        {
            if (recipe == null || elements == null)
                return;

            bool changed = false;
            foreach (var element in elements)
            {
                if (element == AlchemicalElement.None)
                    continue;

                string key = PlacementKey(recipe, element);
                if (string.IsNullOrEmpty(key) || state.placements.Contains(key))
                    continue;

                state.placements.Add(key);
                changed = true;
            }

            if (!changed)
                return;

            Save();
            Changed?.Invoke();
            PrototypeLog.Log($"Grimório: posições reveladas em {recipe.displayName}.");
        }

        public void DiscoverComponent(AlchemicalComponent component)
        {
            if (component == null)
                return;

            string key = ComponentKey(component);
            if (string.IsNullOrEmpty(key))
                return;

            EnsureComponentNames();

            string construction = BuildConstruction(component);
            int index = state.components.IndexOf(key);
            if (index >= 0)
            {
                bool changed = false;
                if (state.componentNames[index] != component.DisplayName)
                {
                    state.componentNames[index] = component.DisplayName;
                    changed = true;
                }
                if (state.componentDescriptions[index] != component.Description)
                {
                    state.componentDescriptions[index] = component.Description;
                    changed = true;
                }
                if (!string.IsNullOrEmpty(construction) && state.componentConstructions[index] != construction)
                {
                    state.componentConstructions[index] = construction;
                    changed = true;
                }

                if (changed)
                {
                    Save();
                    Changed?.Invoke();
                }
                return;
            }

            state.components.Add(key);
            state.componentNames.Add(component.DisplayName);
            state.componentDescriptions.Add(component.Description);
            state.componentConstructions.Add(construction);
            Save();
            Changed?.Invoke();
            PrototypeLog.Log("Grimório: componente descoberto: " + component.DisplayName + ".");
        }

        public void DiscoverRecipe(ReactionRecipe recipe)
        {
            if (recipe == null)
                return;

            string key = RecipeKey(recipe);
            if (string.IsNullOrEmpty(key) || state.recipes.Contains(key))
                return;

            state.recipes.Add(key);

            if (recipe.result != null)
            {
                DiscoverComponent(recipe.result);
            }
            else if (!string.IsNullOrEmpty(recipe.resultComponentId))
            {
                var component = database != null ? database.FindComponent(recipe.resultComponentId) : null;
                if (component != null)
                    DiscoverComponent(component);
            }

            Save();
            Changed?.Invoke();
            PrototypeLog.Log("Grimório: reação descoberta: " + recipe.displayName + ".");
        }

        public void RecordFailure(ReactionRecipe recipe, string message, FailureProfile profile)
        {
            if (profile != null && !profile.recordInGrimoire)
                return;

            state.lastFailure = message;

            if (state.notes == null)
                state.notes = new List<string>();

            string note = profile != null && profile.defectType != DefectType.None
                ? "[" + profile.defectType + "] " + message
                : message;
            state.notes.Add(note);
            if (state.notes.Count > 20)
                state.notes.RemoveAt(0);

            Save();
            Changed?.Invoke();
            PrototypeLog.Log("Grimório: falha registrada: " + message);
        }

        [ContextMenu("Reset Save")]
        public void ResetSave()
        {
            state = new SaveData();
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(LegacySaveKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
            PrototypeLog.Log("Grimório: save resetado.");
        }

        void Load()
        {
            string json = null;
            if (PlayerPrefs.HasKey(SaveKey))
                json = PlayerPrefs.GetString(SaveKey);
            else if (PlayerPrefs.HasKey(LegacySaveKey))
                json = PlayerPrefs.GetString(LegacySaveKey);

            if (string.IsNullOrEmpty(json))
                return;

            var loaded = JsonUtility.FromJson<SaveData>(json);
            if (loaded == null)
                return;

            state = loaded;
            if (state.components == null)
                state.components = new List<string>();
            if (state.componentDescriptions == null)
                state.componentDescriptions = new List<string>();
            if (state.recipes == null)
                state.recipes = new List<string>();
            if (state.placements == null)
                state.placements = new List<string>();
            if (state.notes == null)
                state.notes = new List<string>();
            EnsureComponentNames();
        }

        void EnsureComponentNames()
        {
            if (state.components == null)
                state.components = new List<string>();
            if (state.componentNames == null)
                state.componentNames = new List<string>();
            if (state.componentDescriptions == null)
                state.componentDescriptions = new List<string>();
            if (state.componentConstructions == null)
                state.componentConstructions = new List<string>();

            while (state.componentNames.Count < state.components.Count)
                state.componentNames.Add(null);
            while (state.componentDescriptions.Count < state.components.Count)
                state.componentDescriptions.Add(null);
            while (state.componentConstructions.Count < state.components.Count)
                state.componentConstructions.Add(null);

            while (state.componentNames.Count > state.components.Count)
                state.componentNames.RemoveAt(state.componentNames.Count - 1);
            while (state.componentDescriptions.Count > state.components.Count)
                state.componentDescriptions.RemoveAt(state.componentDescriptions.Count - 1);
            while (state.componentConstructions.Count > state.components.Count)
                state.componentConstructions.RemoveAt(state.componentConstructions.Count - 1);
        }

        string BuildConstruction(AlchemicalComponent component)
        {
            if (component == null || database == null || component.IsPrimary)
                return null;

            string construction = FindConstruction(database.processingProfiles, component);
            if (!string.IsNullOrEmpty(construction))
                return construction;

            return FindConstruction(database.RuntimeProfiles, component);
        }

        static string FindConstruction(IEnumerable<ProcessingProfile> profiles, AlchemicalComponent component)
        {
            if (profiles == null || component == null)
                return null;

            foreach (var profile in profiles)
            {
                if (profile == null || profile.outcomes == null)
                    continue;

                for (int i = 0; i < profile.outcomes.Count; i++)
                {
                    var outcome = profile.outcomes[i];
                    if (outcome == null || outcome.output == null)
                        continue;
                    if (outcome.output == profile.input)
                        continue;
                    if (outcome.output != component && outcome.output.Id != component.Id)
                        continue;

                    string input = profile.input != null ? profile.input.DisplayName : "?";
                    int min = Mathf.RoundToInt(outcome.minProgress * 100f);
                    int max = Mathf.RoundToInt(outcome.maxProgress * 100f);
                    return input + " via " + profile.process + " (" + min + "-" + max + "%)";
                }
            }

            return null;
        }

        void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        static string ComponentKey(AlchemicalComponent component)
        {
            if (component == null)
                return null;
            return string.IsNullOrWhiteSpace(component.Id) ? component.name : component.Id;
        }

        static string RecipeKey(ReactionRecipe recipe)
        {
            if (recipe == null)
                return null;
            return string.IsNullOrWhiteSpace(recipe.id) ? recipe.name : recipe.id;
        }

        static string PlacementKey(ReactionRecipe recipe, AlchemicalElement element)
        {
            string recipeKey = RecipeKey(recipe);
            if (string.IsNullOrEmpty(recipeKey))
                return null;
            return recipeKey + "|" + element;
        }
    }
}
