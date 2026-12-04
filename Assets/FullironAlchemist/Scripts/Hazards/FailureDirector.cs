using UnityEngine;

namespace Fulliron.Alchemy
{
    public class FailureDirector : MonoBehaviour
    {
        [Header("Anomalias")]
        [SerializeField] FireHazard fire;
        [SerializeField] GravityInversion gravity;
        [SerializeField] GolemSpawner golem;
        [SerializeField] TableCleanup tableCleanup;

        [Header("Jogador")]
        [SerializeField] PlayerEffectController playerEffect;

        public PlayerEffectController PlayerEffect => playerEffect;
        public FireHazard Fire => fire;

        public void Apply(FailureProfile profile)
        {
            if (profile == null)
                return;

            switch (profile.anomalyType)
            {
                case AnomalyType.Fire:
                    fire?.Ignite();
                    break;
                case AnomalyType.GravityInversion:
                    gravity?.Begin();
                    break;
                case AnomalyType.Golem:
                    golem?.Spawn();
                    break;
            }

            if (profile.cleanupType == CleanupType.TableCleanup)
                tableCleanup?.Clean();

            if (profile.playerEffect != PlayerEffectFlags.None && profile.playerEffectDuration > 0f)
                playerEffect?.Apply(profile.playerEffect, profile.playerEffectDuration);

            PrototypeLog.Log($"FailureDirector: {profile.defectType} -> {profile.anomalyType}.");
        }
    }
}
