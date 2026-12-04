using UnityEngine;

namespace Fulliron.Alchemy
{
    public class HappyGolemEffect : ReactionEffect
    {
        [SerializeField] GolemController golem;
        [SerializeField, Min(0f)] float lifetime = 90f;
        [SerializeField, Min(0f)] float failureScale = 2f;

        public override void PlaySuccess(ReactionEffectContext context)
        {
            if (golem == null)
                golem = GetComponent<GolemController>();
            if (golem == null)
                return;

            golem.SetScaleMultiplier(1f);
            golem.Begin(lifetime);
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            if (golem == null)
                golem = GetComponent<GolemController>();
            if (golem == null)
                return;

            golem.SetScaleMultiplier(failureScale);
            golem.Begin(lifetime);
        }
    }
}
