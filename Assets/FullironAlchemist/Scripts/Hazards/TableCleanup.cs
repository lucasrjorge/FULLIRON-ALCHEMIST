using UnityEngine;

namespace Fulliron.Alchemy
{
    public class TableCleanup : MonoBehaviour
    {
        [SerializeField] ParticleSystem cleanVfx;

        public void Clean()
        {
            if (cleanVfx != null)
                cleanVfx.Play();

            PrototypeLog.Log("Mesa limpa (WrongPlacement).");
        }
    }
}
