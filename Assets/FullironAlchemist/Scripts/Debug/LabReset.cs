using UnityEngine;

namespace Fulliron.Alchemy
{
    public class LabReset : MonoBehaviour
    {
        [Header("Controles")]
        [SerializeField] SimpleButton resetButton;

        [Header("Alvos (auto se vazio)")]
        [SerializeField] SymbolDrawingSurface drawing;
        [SerializeField] DissolutionStation dissolution;
        [SerializeField] CalcinationStation calcination;
        [SerializeField] SublimationStation sublimation;
        [SerializeField] FireHazard fire;
        [SerializeField] GravityInversion gravity;
        [SerializeField] GolemSpawner golem;
        [SerializeField] WaterBucket waterBucket;
        [SerializeField] BreakableGlassCase glassCase;
        [SerializeField] CorrectionPapyrus papyrus;
        [SerializeField] GrimoireManager grimoire;

        [Header("Opções")]
        [SerializeField] bool resetGrimoire;
        [SerializeField] bool destroyLooseItems;

        void Awake()
        {
            if (drawing == null)
                drawing = Object.FindAnyObjectByType<SymbolDrawingSurface>();
            if (dissolution == null)
                dissolution = Object.FindAnyObjectByType<DissolutionStation>();
            if (calcination == null)
                calcination = Object.FindAnyObjectByType<CalcinationStation>();
            if (sublimation == null)
                sublimation = Object.FindAnyObjectByType<SublimationStation>();
            if (fire == null)
                fire = Object.FindAnyObjectByType<FireHazard>();
            if (gravity == null)
                gravity = Object.FindAnyObjectByType<GravityInversion>();
            if (golem == null)
                golem = Object.FindAnyObjectByType<GolemSpawner>();
            if (waterBucket == null)
                waterBucket = Object.FindAnyObjectByType<WaterBucket>();
            if (glassCase == null)
                glassCase = Object.FindAnyObjectByType<BreakableGlassCase>();
            if (papyrus == null)
                papyrus = Object.FindAnyObjectByType<CorrectionPapyrus>();
            if (grimoire == null)
                grimoire = GrimoireManager.Instance;

            if (resetButton != null)
                resetButton.OnPressed.AddListener(ResetLab);
        }

        void OnDestroy()
        {
            if (resetButton != null)
                resetButton.OnPressed.RemoveListener(ResetLab);
        }

        public void ResetLab()
        {
            fire?.Extinguish();
            gravity?.End();
            golem?.ResetSpawner();
            waterBucket?.ResetBucket();
            glassCase?.ResetCase();
            papyrus?.ResetPapyrus();

            dissolution?.ResetStation();
            calcination?.ResetStation();
            sublimation?.ResetStation();

            drawing?.ClearDrawing();

            if (destroyLooseItems)
            {
                var items = Object.FindObjectsByType<AlchemicalItem>(FindObjectsSortMode.None);
                for (int i = 0; i < items.Length; i++)
                {
                    if (items[i] != null)
                        Destroy(items[i].gameObject);
                }
            }

            if (resetGrimoire)
            {
                if (grimoire == null)
                    grimoire = GrimoireManager.Instance;
                grimoire?.ResetSave();
            }

            PrototypeLog.Log("Laboratório resetado.");
        }
    }
}
