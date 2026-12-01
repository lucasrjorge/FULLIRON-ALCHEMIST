using System;
using UnityEngine;

namespace Fulliron.Alchemy
{
    [Serializable]
    public class ReactionRequirement
    {
        public AlchemicalElement anchorElement;
        public AlchemicalComponent exactComponent;
        public bool ignoreComponent;
        public bool requireState;
        public ComponentState requiredState = ComponentState.Raw;
        public EffectTag requiredTags;
        public bool matchAllTags = true;

        [Header("Classificação de defeito (opcional)")]
        [Tooltip("Se vazio, usa a linhagem do exactComponent.")]
        public string requiredLineageId;
        [Tooltip("Estágio mínimo aceito. -1 usa o estágio do exactComponent.")]
        public int requiredMinStage = -1;
        [Tooltip("Estágio máximo aceito. -1 usa o estágio do exactComponent.")]
        public int requiredMaxStage = -1;
        [Tooltip("Ordem de processos esperada para detectar WrongOrder (fase posterior).")]
        public ProcessType[] expectedProcessOrder;

        public string ResolveLineageId()
        {
            if (!string.IsNullOrWhiteSpace(requiredLineageId))
                return requiredLineageId;
            return exactComponent != null ? exactComponent.LineageId : null;
        }

        public int ResolveMinStage()
        {
            if (requiredMinStage >= 0)
                return requiredMinStage;
            return exactComponent != null ? exactComponent.ProcessStage : 0;
        }

        public int ResolveMaxStage()
        {
            if (requiredMaxStage >= 0)
                return requiredMaxStage;
            return exactComponent != null ? exactComponent.ProcessStage : int.MaxValue;
        }

        public bool Matches(AlchemicalItem item)
        {
            if (item == null || item.Component == null)
                return false;

            if (!ignoreComponent && exactComponent != null && item.Component != exactComponent)
                return false;

            if (requireState && item.State != requiredState)
                return false;

            if (requiredTags != EffectTag.None)
            {
                if (matchAllTags)
                {
                    if ((item.Tags & requiredTags) != requiredTags)
                        return false;
                }
                else if ((item.Tags & requiredTags) == EffectTag.None)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
