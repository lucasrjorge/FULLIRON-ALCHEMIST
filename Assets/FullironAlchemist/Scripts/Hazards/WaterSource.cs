using UnityEngine;

namespace Fulliron.Alchemy
{
    public class WaterSource : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (other == null)
                return;

            var bucket = other.GetComponentInParent<WaterBucket>();
            if (bucket != null)
                bucket.Fill();
        }
    }
}
