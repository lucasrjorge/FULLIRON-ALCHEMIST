using UnityEngine;

namespace Fulliron.Alchemy
{
    public class TableCleanup : MonoBehaviour
    {
        [SerializeField] ParticleSystem cleanVfx;
        [SerializeField] SymbolTable symbolTable;
        [SerializeField] Transform discardPoint;

        public void Clean()
        {
            if (symbolTable != null)
                symbolTable.ReleaseItems(discardPoint);

            if (cleanVfx != null)
                cleanVfx.Play();

            PrototypeLog.Log("Mesa limpa (WrongPlacement).");
        }
    }
}
