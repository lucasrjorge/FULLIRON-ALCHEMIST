using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    [CreateAssetMenu(menuName = "Fulliron/Alchemy Database", fileName = "AlchemyDatabase")]
    public class AlchemyDatabase : ScriptableObject
    {
        [Header("Componentes")]
        public List<AlchemicalComponent> components = new List<AlchemicalComponent>();

        [Header("Perfis de processo")]
        public List<ProcessingProfile> processingProfiles = new List<ProcessingProfile>();

        [Header("Receitas de reação")]
        public List<ReactionRecipe> reactionRecipes = new List<ReactionRecipe>();

        [Header("Nomes de componentes procedurais")]
        public ComponentNameTable componentNames;

        [System.NonSerialized] Dictionary<string, AlchemicalComponent> runtimeComponents;
        [System.NonSerialized] Dictionary<string, ProcessingProfile> runtimeProfiles;

        public AlchemicalComponent FindComponent(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || components == null)
                return null;

            for (int i = 0; i < components.Count; i++)
            {
                var component = components[i];
                if (component != null && component.Id == id)
                    return component;
            }

            if (runtimeComponents != null && runtimeComponents.TryGetValue(id, out var runtime))
                return runtime;

            return null;
        }

        public IEnumerable<AlchemicalComponent> RuntimeComponents
        {
            get
            {
                return runtimeComponents != null
                    ? (IEnumerable<AlchemicalComponent>)runtimeComponents.Values
                    : null;
            }
        }

        public IEnumerable<ProcessingProfile> RuntimeProfiles
        {
            get
            {
                return runtimeProfiles != null
                    ? (IEnumerable<ProcessingProfile>)runtimeProfiles.Values
                    : null;
            }
        }

        public ProcessingProfile FindProfile(
            AlchemicalComponent input,
            ComponentState state,
            ProcessType process)
        {
            if (input == null || process == ProcessType.None)
                return null;

            if (processingProfiles != null)
            {
                for (int i = 0; i < processingProfiles.Count; i++)
                {
                    var profile = processingProfiles[i];
                    if (profile == null || profile.input != input || profile.process != process)
                        continue;
                    if (!profile.anyInputState && profile.inputState != state)
                        continue;
                    return profile;
                }
            }

            return GetOrCreateProceduralProfile(input, process);
        }

        public bool TryGetOutcome(
            AlchemicalComponent input,
            ComponentState state,
            ProcessType process,
            float progress,
            out ProcessingOutcome outcome)
        {
            outcome = null;
            var profile = FindProfile(input, state, process);
            if (profile == null)
                return false;

            outcome = profile.FindOutcome(progress);
            return outcome != null;
        }

        public AlchemicalComponent GetOrCreateRuntimeComponent(
            string id,
            string displayName,
            string description,
            ComponentState state,
            EffectTag tags,
            Color tint,
            string lineageId,
            int stage,
            ProcessType processedBy)
        {
            var existing = FindComponent(id);
            if (existing != null)
                return existing;

            if (runtimeComponents == null)
                runtimeComponents = new Dictionary<string, AlchemicalComponent>();

            if (runtimeComponents.TryGetValue(id, out var cached))
                return cached;

            string resolvedName = componentNames != null
                ? componentNames.Resolve(id, displayName)
                : displayName;

            var component = ScriptableObject.CreateInstance<AlchemicalComponent>();
            component.name = id;
            component.ConfigureRuntime(
                id, resolvedName, description, false, state, tags, tint,
                lineageId, stage, processedBy);

            runtimeComponents[id] = component;
            return component;
        }

        ProcessingProfile GetOrCreateProceduralProfile(AlchemicalComponent input, ProcessType process)
        {
            if (input == null || process == ProcessType.None)
                return null;

            string key = (string.IsNullOrEmpty(input.Id) ? input.name : input.Id) + "|" + process;

            if (runtimeProfiles == null)
                runtimeProfiles = new Dictionary<string, ProcessingProfile>();

            if (runtimeProfiles.TryGetValue(key, out var cached))
                return cached;

            var profile = ScriptableObject.CreateInstance<ProcessingProfile>();
            profile.name = "Procedural_" + key.Replace('|', '_');
            profile.input = input;
            profile.anyInputState = true;
            profile.inputState = input.DefaultState;
            profile.process = process;
            profile.outcomes = BuildProceduralOutcomes(input, process);

            runtimeProfiles[key] = profile;
            return profile;
        }

        List<ProcessingOutcome> BuildProceduralOutcomes(AlchemicalComponent input, ProcessType process)
        {
            var outcomes = new List<ProcessingOutcome>();
            string processName = ProcessName(process);
            string lineage = input.Id + "_" + processName;

            if (process == ProcessType.Dissolutio)
            {
                AddOutcome(outcomes, 0f, 0.35f, input, "incomplete", "Incompleto",
                    ComponentState.Incomplete, EffectTag.Moist | EffectTag.Dry, 1, lineage, process,
                    new Color(0.75f, 0.75f, 0.62f), 0.2f, 1);
                AddOutcome(outcomes, 0.35f, 0.7f, input, "dissolved", "Dissolvido",
                    ComponentState.Dissolved, EffectTag.Moist, 2, lineage, process,
                    new Color(0.7f, 0.85f, 0.95f), 0.35f, 1);
                AddOutcome(outcomes, 0.7f, 1f, input, "superdissolved", "Superdissolvido",
                    ComponentState.Superdissolved, EffectTag.Moist, 3, lineage, process,
                    new Color(0.45f, 0.55f, 0.65f), 0.5f, 2);
            }
            else if (process == ProcessType.Calcinatio)
            {
                outcomes.Add(new ProcessingOutcome
                {
                    minProgress = 0f,
                    maxProgress = 0.15f,
                    output = input,
                    outputState = ComponentState.Raw,
                    residueAmount = 0,
                    message = "Ainda cru."
                });

                AddOutcome(outcomes, 0.15f, 0.45f, input, "calcined", "Calcinado",
                    ComponentState.Calcined, EffectTag.Heat | EffectTag.Dry, 1, lineage, process,
                    new Color(0.8f, 0.4f, 0.15f), 0.5f, 1);
                AddOutcome(outcomes, 0.45f, 0.75f, input, "supercalcined", "Supercalcinado",
                    ComponentState.Supercalcined, EffectTag.Heat | EffectTag.Dry, 2, lineage, process,
                    new Color(0.6f, 0.25f, 0.05f), 0.6f, 1);
                AddOutcome(outcomes, 0.75f, 1f, input, "ash", "Cinza",
                    ComponentState.Ash, EffectTag.Dry, 3, lineage, process,
                    new Color(0.3f, 0.3f, 0.3f), 0.7f, 1);
            }
            else if (process == ProcessType.Sublimatio)
            {
                AddGasOutcome(outcomes, 0f, 0.33f, input, "gas_weak", "crystal_weak", "Gás Fraco", "Cristal Fraco",
                    ComponentState.GasWeak, 1, lineage, new Color(0.95f, 0.95f, 0.8f), 0.4f);
                AddGasOutcome(outcomes, 0.33f, 0.66f, input, "gas_stable", "crystal_stable", "Gás Estável", "Cristal Estável",
                    ComponentState.GasStable, 2, lineage, new Color(0.85f, 0.85f, 0.7f), 0.2f);
                AddGasOutcome(outcomes, 0.66f, 1f, input, "gas_unstable", "crystal_unstable", "Gás Instável", "Cristal Instável",
                    ComponentState.GasUnstable, 3, lineage, new Color(0.55f, 0.5f, 0.45f), 0.3f);
            }

            return outcomes;
        }

        void AddOutcome(
            List<ProcessingOutcome> outcomes,
            float min,
            float max,
            AlchemicalComponent input,
            string suffix,
            string label,
            ComponentState state,
            EffectTag tags,
            int stage,
            string lineage,
            ProcessType process,
            Color target,
            float blend,
            int residue)
        {
            string id = input.Id + "_" + suffix;
            var output = GetOrCreateRuntimeComponent(
                id,
                input.DisplayName + " " + label,
                "Variante de " + input.DisplayName + ".",
                state,
                input.Tags | tags,
                Color.Lerp(input.Tint, target, blend),
                lineage,
                stage,
                process);

            outcomes.Add(new ProcessingOutcome
            {
                minProgress = min,
                maxProgress = max,
                output = output,
                outputState = state,
                residueAmount = residue,
                message = label + "."
            });
        }

        void AddGasOutcome(
            List<ProcessingOutcome> outcomes,
            float min,
            float max,
            AlchemicalComponent input,
            string gasSuffix,
            string crystalSuffix,
            string gasLabel,
            string crystalLabel,
            ComponentState gasState,
            int stage,
            string lineage,
            Color target,
            float blend)
        {
            var gas = GetOrCreateRuntimeComponent(
                input.Id + "_" + gasSuffix,
                input.DisplayName + " " + gasLabel,
                "Gás obtido de " + input.DisplayName + ".",
                gasState,
                input.Tags | EffectTag.Volatile,
                Color.Lerp(input.Tint, target, blend),
                lineage,
                stage,
                ProcessType.Sublimatio);

            var crystal = GetOrCreateRuntimeComponent(
                input.Id + "_" + crystalSuffix,
                input.DisplayName + " " + crystalLabel,
                "Cristal obtido de " + input.DisplayName + ".",
                ComponentState.Crystallized,
                input.Tags | EffectTag.Pure,
                Color.Lerp(input.Tint, Color.white, 0.35f),
                input.Id + "_crystal",
                stage,
                ProcessType.Sublimatio);

            outcomes.Add(new ProcessingOutcome
            {
                minProgress = min,
                maxProgress = max,
                output = gas,
                outputState = gasState,
                residueAmount = 0,
                crystalOutput = crystal,
                crystalState = ComponentState.Crystallized,
                message = gasLabel + "."
            });
        }

        static string ProcessName(ProcessType process)
        {
            switch (process)
            {
                case ProcessType.Dissolutio: return "dissolutio";
                case ProcessType.Calcinatio: return "calcinatio";
                case ProcessType.Sublimatio: return "sublimatio";
                default: return "none";
            }
        }

        [ContextMenu("Validar banco")]
        public void Validate()
        {
            var ids = new HashSet<string>();

            if (components != null)
            {
                for (int i = 0; i < components.Count; i++)
                {
                    var component = components[i];
                    if (component == null)
                    {
                        Debug.LogWarning($"[Fulliron] AlchemyDatabase '{name}': componente {i} nulo.", this);
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(component.Id))
                        Debug.LogWarning($"[Fulliron] AlchemyDatabase '{name}': componente '{component.name}' sem id.", this);
                    else if (!ids.Add(component.Id))
                        Debug.LogWarning($"[Fulliron] AlchemyDatabase '{name}': id duplicado '{component.Id}'.", this);

                    if (component.ProcessedBy != ProcessType.None && !component.HasLineage)
                        Debug.LogWarning($"[Fulliron] AlchemyDatabase '{name}': componente processado '{component.name}' sem lineageId.", this);
                }
            }

            if (processingProfiles != null)
            {
                for (int i = 0; i < processingProfiles.Count; i++)
                {
                    var profile = processingProfiles[i];
                    if (profile == null)
                    {
                        Debug.LogWarning($"[Fulliron] AlchemyDatabase '{name}': perfil {i} nulo.", this);
                        continue;
                    }
                    profile.Validate();
                }
            }

            Debug.Log($"[Fulliron] AlchemyDatabase '{name}': validação concluída.", this);
        }
    }
}
