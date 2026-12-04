using System;
using UnityEngine;

namespace Fulliron.Alchemy
{
    [Serializable]
    public class FailureProfile
    {
        public DefectType defectType = DefectType.None;

        [Header("Anomalia e correção")]
        public CleanupType cleanupType = CleanupType.None;
        public AnomalyType anomalyType = AnomalyType.None;
        public GameObject failureEffectPrefab;

        [Header("Efeito no jogador")]
        public PlayerEffectFlags playerEffect = PlayerEffectFlags.None;
        [Min(0f)] public float playerEffectDuration;

        [Header("Grimório")]
        public bool recordInGrimoire = true;
        [TextArea(1, 3)] public string failureMessage = "A reação não se completou.";

        public FailureProfile Clone()
        {
            return new FailureProfile
            {
                defectType = defectType,
                cleanupType = cleanupType,
                anomalyType = anomalyType,
                failureEffectPrefab = failureEffectPrefab,
                playerEffect = playerEffect,
                playerEffectDuration = playerEffectDuration,
                recordInGrimoire = recordInGrimoire,
                failureMessage = failureMessage
            };
        }

        public static FailureProfile CreateDefault(DefectType defectType, string message = null)
        {
            var profile = new FailureProfile { defectType = defectType };

            switch (defectType)
            {
                case DefectType.Overprocessed:
                    profile.anomalyType = AnomalyType.Fire;
                    profile.cleanupType = CleanupType.WaterBucket;
                    profile.failureMessage = "Um componente passou do ponto: o laboratório pegou fogo.";
                    break;
                case DefectType.Underprocessed:
                    profile.anomalyType = AnomalyType.GravityInversion;
                    profile.cleanupType = CleanupType.CorrectionPapyrus;
                    profile.failureMessage = "Um componente estava cru demais: a gravidade se inverteu.";
                    break;
                case DefectType.WrongComponent:
                    profile.anomalyType = AnomalyType.Golem;
                    profile.cleanupType = CleanupType.WandBlast;
                    profile.failureMessage = "Os componentes estavam errados: um golem surgiu.";
                    break;
                case DefectType.WrongPlacement:
                    profile.anomalyType = AnomalyType.None;
                    profile.cleanupType = CleanupType.TableCleanup;
                    profile.failureMessage = "Os componentes estavam nas âncoras erradas: o efeito saiu torto.";
                    break;
                default:
                    profile.failureMessage = "A reação não se completou.";
                    break;
            }

            if (!string.IsNullOrWhiteSpace(message))
                profile.failureMessage = message;

            return profile;
        }
    }
}
