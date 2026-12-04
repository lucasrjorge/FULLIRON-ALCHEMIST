using UnityEngine;

namespace Fulliron.Alchemy
{
    public class ReactionEffectContext
    {
        public ReactionRecipe recipe;
        public Transform spawn;
        public FailureProfile failure;
        public FailureDirector failureDirector;
        public PlayerEffectController playerEffect;
        public FireHazard labFire;
        public AlchemicalItem resultItem;
    }
}
