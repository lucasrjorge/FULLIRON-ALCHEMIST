using UnityEngine;

namespace Fulliron.Alchemy
{
    public abstract class ReactionEffect : MonoBehaviour
    {
        public abstract void PlaySuccess(ReactionEffectContext context);

        public virtual void PlayFailure(ReactionEffectContext context)
        {
            PlaySuccess(context);
        }
    }
}
