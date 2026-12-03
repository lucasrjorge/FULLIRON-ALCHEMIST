using UnityEngine;

namespace Fulliron.Alchemy
{
    [CreateAssetMenu(menuName = "Fulliron/Alchemical Component", fileName = "Component_")]
    public class AlchemicalComponent : ScriptableObject
    {
        [Header("Identidade")]
        [SerializeField] string id;
        [SerializeField] string displayName;
        [TextArea(2, 5)]
        [SerializeField] string description;

        [Header("Alquimia")]
        [SerializeField] bool primary;
        [SerializeField] ComponentState defaultState = ComponentState.Raw;
        [SerializeField] EffectTag tags = EffectTag.None;

        [Header("Linhagem de processamento")]
        [Tooltip("Família a que este componente pertence (ex.: sal.calcinatio). Vazio para primários/base.")]
        [SerializeField] string lineageId;
        [Tooltip("Posição do componente dentro da linhagem. 0 = cru/base; cresce com o processamento.")]
        [SerializeField, Min(0)] int processStage;
        [Tooltip("Processo que gerou este componente. None para primários/base.")]
        [SerializeField] ProcessType processedBy = ProcessType.None;

        [Header("Resíduos (Terra)")]
        [SerializeField] AlchemicalComponent dissolutionResidue;
        [SerializeField] AlchemicalComponent calcinationResidueWeak;
        [SerializeField] AlchemicalComponent calcinationResidueStrong;

        [Header("Aparência")]
        [SerializeField] AlchemicalItem visualPrefab;
        [SerializeField] Color color = Color.white;
        [ColorUsage(false, true)]
        [SerializeField] Color emissionColor = Color.black;
        [SerializeField, Min(0f)] float emissionIntensity;

        public string Id => id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description;
        public bool IsPrimary => primary;
        public ComponentState DefaultState => defaultState;
        public EffectTag Tags => tags;
        public AlchemicalComponent DissolutionResidue => dissolutionResidue;
        public AlchemicalComponent CalcinationResidueWeak => calcinationResidueWeak;
        public AlchemicalComponent CalcinationResidueStrong => calcinationResidueStrong;
        public AlchemicalItem VisualPrefab => visualPrefab;
        public string LineageId => string.IsNullOrWhiteSpace(lineageId) ? null : lineageId;
        public int ProcessStage => processStage;
        public ProcessType ProcessedBy => processedBy;
        public bool HasLineage => !string.IsNullOrWhiteSpace(lineageId);
        public Color Tint => color;
        public Color EmissionColor => emissionColor;
        public float EmissionIntensity => emissionIntensity;

        public void ConfigureRuntime(
            string newId,
            string newDisplayName,
            string newDescription,
            bool isPrimary,
            ComponentState state,
            EffectTag tagFlags,
            Color tintColor,
            string lineage,
            int stage,
            ProcessType processedByProcess)
        {
            id = newId;
            displayName = newDisplayName;
            description = newDescription;
            primary = isPrimary;
            defaultState = state;
            tags = tagFlags;
            color = tintColor;
            emissionColor = Color.black;
            emissionIntensity = 0f;
            lineageId = lineage;
            processStage = stage;
            processedBy = processedByProcess;
        }

        void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
                id = name;
            if (string.IsNullOrWhiteSpace(displayName))
                displayName = name;
        }
    }
}
