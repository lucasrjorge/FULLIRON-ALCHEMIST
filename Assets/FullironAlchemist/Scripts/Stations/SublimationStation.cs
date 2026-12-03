using TMPro;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class SublimationStation : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] AlchemyDatabase database;
        [SerializeField] ItemSocket itemSocket;
        [SerializeField] ToggleButton heaterToggle;
        [SerializeField] ToggleButton fanToggle;
        [SerializeField] SimpleButton extractButton;
        [SerializeField] TMP_Text statusText;
        [SerializeField] Transform gasSpawn;
        [SerializeField] Transform crystalSpawn;
        [SerializeField] AlchemicalItem outputItemPrefab;
        [SerializeField] Renderer vaporRenderer;
        [SerializeField] Light vaporLight;
        [SerializeField] StationAlert alert;
        [SerializeField] GrimoireManager grimoire;

        [Header("Ajustes")]
        [SerializeField, Min(1f)] float heatDuration = 20f;
        [SerializeField] bool resetOnRemove = true;

        AlchemicalItem tracked;
        float exposure;
        bool gasExtracted;
        bool crystallized;

        ProcessingOutcome CurrentOutcome
        {
            get
            {
                if (database == null || tracked == null || tracked.Component == null)
                    return null;

                var profile = database.FindProfile(tracked.Component, tracked.State, ProcessType.Sublimatio);
                return profile != null ? profile.FindOutcome(exposure) : null;
            }
        }

        void Start()
        {
            if (grimoire == null)
                grimoire = GrimoireManager.Instance;

            if (extractButton != null)
                extractButton.OnPressed.AddListener(ExtractGas);
            if (fanToggle != null)
                fanToggle.Toggled += OnFanToggled;
        }

        void OnDestroy()
        {
            if (extractButton != null)
                extractButton.OnPressed.RemoveListener(ExtractGas);
            if (fanToggle != null)
                fanToggle.Toggled -= OnFanToggled;
        }

        void Update()
        {
            var item = itemSocket != null ? itemSocket.CurrentItem : null;

            if (item == null || item.Component == null)
            {
                if (resetOnRemove)
                {
                    tracked = null;
                    exposure = 0f;
                    gasExtracted = false;
                    crystallized = false;
                }

                UpdateVisuals(null);
                return;
            }

            if (tracked != item)
            {
                tracked = item;
                exposure = 0f;
                gasExtracted = false;
                crystallized = false;
            }

            bool heating = heaterToggle != null && heaterToggle.IsOn;
            if (heating)
                exposure = Mathf.Clamp01(exposure + Time.deltaTime / heatDuration);

            UpdateVisuals(CurrentOutcome);
        }

        void OnFanToggled(bool on)
        {
            if (on)
                Crystallize();
        }

        public void ExtractGas()
        {
            var outcome = CurrentOutcome;
            if (outcome == null || outcome.output == null)
            {
                SetStatus("Nada para extrair ainda.");
                return;
            }

            if (crystallized)
            {
                SetStatus("Este gás já foi cristalizado.");
                return;
            }

            if (gasExtracted)
            {
                SetStatus("O gás deste estado já foi extraído.");
                return;
            }

            Spawn(outcome.output, outcome.outputState, gasSpawn);
            gasExtracted = true;
            grimoire?.DiscoverComponent(outcome.output);
            SetStatus("Gás extraído: " + outcome.output.DisplayName + ".");
        }

        public void Crystallize()
        {
            var outcome = CurrentOutcome;
            if (outcome == null || outcome.crystalOutput == null)
            {
                SetStatus("Não há gás para cristalizar.");
                return;
            }

            if (gasExtracted)
            {
                SetStatus("Este gás já foi extraído.");
                return;
            }

            if (crystallized)
            {
                SetStatus("Este gás já foi cristalizado.");
                return;
            }

            Spawn(outcome.crystalOutput, outcome.crystalState, crystalSpawn);
            crystallized = true;
            grimoire?.DiscoverComponent(outcome.crystalOutput);
            SetStatus("Cristalizado: " + outcome.crystalOutput.DisplayName + ".");
        }

        bool CanOutput(ProcessingOutcome outcome)
        {
            return outcome != null && tracked != null && tracked.Component != null;
        }

        void Spawn(AlchemicalComponent component, ComponentState state, Transform target)
        {
            var spawnPrefab = component != null && component.VisualPrefab != null
                ? component.VisualPrefab
                : outputItemPrefab;
            if (component == null || spawnPrefab == null || target == null)
            {
                SetStatus("Saída de Sublimatio não configurada.");
                return;
            }

            var item = Instantiate(spawnPrefab, target.position, target.rotation);
            item.SetData(component, state);
        }

        public void ResetStation()
        {
            tracked = null;
            exposure = 0f;
            gasExtracted = false;
            crystallized = false;
            heaterToggle?.SetState(false);
            fanToggle?.SetState(false);
            alert?.SetLevel(0f);
            UpdateVisuals(null);
        }

        void UpdateVisuals(ProcessingOutcome outcome)
        {
            alert?.SetLevel(exposure);

            if (vaporRenderer != null)
            {
                var color = outcome != null && outcome.output != null ? outcome.output.Tint : Color.clear;
                vaporRenderer.material.SetColor("_BaseColor", color);
                vaporRenderer.material.SetColor("_Color", color);
            }

            if (vaporLight != null)
            {
                if (outcome != null && outcome.output != null)
                {
                    vaporLight.enabled = true;
                    vaporLight.color = outcome.output.Tint;
                    vaporLight.intensity = 0.5f + exposure * 2f;
                }
                else
                {
                    vaporLight.enabled = false;
                }
            }

            if (statusText == null)
                return;

            if (tracked == null || tracked.Component == null)
            {
                statusText.text = "Coloque um componente no aquecedor.";
                return;
            }

            if (CurrentOutcome == null)
            {
                statusText.text = "Sem perfil de Sublimatio para " + tracked.DisplayName + ".";
                return;
            }

            string state = outcome != null ? outcome.outputState.ToString() : "aquecendo";
            statusText.text = $"{state}\nAquecimento {exposure * 100f:0}%";
        }

        void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
            PrototypeLog.Log("Sublimatio: " + message);
        }
    }
}
