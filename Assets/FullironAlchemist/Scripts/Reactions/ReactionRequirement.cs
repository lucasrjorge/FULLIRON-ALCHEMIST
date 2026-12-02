using System;
using UnityEngine;

namespace Fulliron.Alchemy
{
    [Serializable]
    public class ReactionRequirement
    {
        public AlchemicalElement anchorElement;
        public AlchemicalComponent exactComponent;
        [Tooltip("ID do componente exigido (para componentes procedurais sem asset).")]
        public string requiredComponentId;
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

            if (!ignoreComponent)
            {
                if (!string.IsNullOrEmpty(requiredComponentId))
                {
                    if (item.Component == null || item.Component.Id != requiredComponentId)
                        return false;
                }
                else if (exactComponent != null && !SameComponent(item.Component, exactComponent))
                {
                    return false;
                }
            }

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

        static bool SameComponent(AlchemicalComponent a, AlchemicalComponent b)
        {
            if (a == null || b == null)
                return a == b;

            if (string.IsNullOrEmpty(a.Id) || string.IsNullOrEmpty(b.Id))
                return a == b;

            return a.Id == b.Id;
        }
    }
}
