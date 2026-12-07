using UnityEngine;

namespace Fulliron.Alchemy
{
    public class BreakableGlassStrikeZone : MonoBehaviour
    {
        [SerializeField] BreakableGlassCase breakable;

        public bool TryStrike()
        {
            if (breakable == null)
                breakable = GetComponentInParent<BreakableGlassCase>();

            if (breakable == null || breakable.IsBroken)
                return false;

            breakable.Break();
            return true;
        }
    }
}
