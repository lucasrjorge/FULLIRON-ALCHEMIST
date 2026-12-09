using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class SublimationStation : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] AlchemyDatabase database;
        [SerializeField] ItemSocket itemSocket;
        [SerializeField] PhysicalItemZone itemZone;
        [SerializeField] StationLever heaterToggle;
        [SerializeField] StationLever coolingLever;
        [SerializeField] TMP_Text statusText;
        [SerializeField] Transform crystalSpawn;
        [SerializeField] AlchemicalItem outputItemPrefab;
        [SerializeField] Renderer vaporRenderer;
        [SerializeField] Light vaporLight;
        [SerializeField] StationAlert alert;
        [SerializeField] GrimoireManager grimoire;

        public event Action<AlchemicalItem> CrystalSpawned;

        [Header("Animação")]
        [SerializeField, Min(0f)] float crystalSpawnDelay = 1.4f;

        [Header("Ajustes")]
        [SerializeField, Min(1f)] float heatDuration = 20f;
        [SerializeField] bool resetOnRemove = true;

        AlchemicalItem tracked;
        float exposure;
        bool crystallized;

        public AlchemicalItem TrackedItem => tracked;
        public float Exposure01 => exposure;
        public bool IsHeating => heaterToggle != null && heaterToggle.IsOn;
        public bool IsCrystallized => crystallized;
        public ProcessingOutcome CurrentOutcomePublic => CurrentOutcome;
        public ComponentState CurrentVaporState => CurrentOutcome != null
            ? CurrentOutcome.vaporState
            : ComponentState.Raw;
        public Color CurrentVaporColor => CurrentOutcome != null
            ? VaporColor(CurrentOutcome.vaporState)
            : new Color(0.65f, 0.82f, 1f);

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

            if (vaporRenderer != null)
            {
                vaporRenderer.gameObject.SetActive(false);
                vaporRenderer = null;
            }

            if (vaporLight != null)
            {
                vaporLight.enabled = false;
                vaporLight = null;
            }

            if (coolingLever != null)
                coolingLever.Toggled += OnCoolingToggled;
        }

        void OnCoolingToggled(bool on)
        {
            if (on)
                Crystallize();
        }

        void OnDestroy()
        {
            if (coolingLever != null)
                coolingLever.Toggled -= OnCoolingToggled;
        }

        void Update()
        {
            var zoneItem = itemZone != null
                ? itemZone.CurrentItem
                : itemSocket != null ? itemSocket.CurrentItem : null;

            if (zoneItem != null && zoneItem.Component != null)
            {
                if (tracked != zoneItem)
                {
                    tracked = zoneItem;
                    exposure = 0f;
                    crystallized = false;
                }
            }
            else if (tracked != null)
            {
                bool processing = (heaterToggle != null && heaterToggle.IsOn)
                                  || exposure > 0f
                                  || crystallized;
                if (!processing || ShouldAbandonTracked(tracked))
                {
                    tracked = null;
                    exposure = 0f;
                    crystallized = false;
                }
            }

            if (tracked == null || tracked.Component == null)
            {
                UpdateVisuals(null);
                return;
            }

            bool heating = heaterToggle != null && heaterToggle.IsOn && !crystallized;
            if (heating)
                exposure = Mathf.Clamp01(exposure + Time.deltaTime / heatDuration);

            UpdateVisuals(CurrentOutcome);
        }

        bool ShouldAbandonTracked(AlchemicalItem item)
        {
            if (item == null || !item.gameObject.activeInHierarchy)
                return true;

            if (!resetOnRemove)
                return false;

            return Vector3.Distance(item.transform.position, transform.position) > 2.5f;
        }

        public void Crystallize()
        {
            var outcome = CurrentOutcome;
            if (outcome == null || outcome.output == null)
            {
                SetStatus("Nada para cristalizar.");
                return;
            }

            if (crystallized)
                return;

            if (exposure <= 0f)
                return;

            crystallized = true;
            StartCoroutine(SpawnCrystalAfterDelay(outcome.output, outcome.outputState));
            SetStatus("Cristalizando: " + outcome.output.DisplayName + "...");
        }

        AlchemicalItem Spawn(AlchemicalComponent component, ComponentState state, Transform target)
        {
            var spawnPrefab = component != null && component.VisualPrefab != null
                ? component.VisualPrefab
                : outputItemPrefab;
            if (component == null || spawnPrefab == null || target == null)
            {
                SetStatus("Saída de Sublimatio não configurada.");
                return null;
            }

            var item = Instantiate(spawnPrefab, target.position, target.rotation);
            item.SetData(component, state);
            return item;
        }

        IEnumerator SpawnCrystalAfterDelay(AlchemicalComponent component, ComponentState state)
        {
            if (crystalSpawnDelay > 0f)
                yield return new WaitForSeconds(crystalSpawnDelay);

            var item = Spawn(component, state, crystalSpawn);
            if (item == null)
                yield break;

            grimoire?.DiscoverComponent(component);
            CrystalSpawned?.Invoke(item);
            SetStatus("Cristalizado: " + component.DisplayName + ".");
        }

        public void ConsumeInput()
        {
            var item = tracked;
            tracked = null;
            exposure = 0f;
            crystallized = false;
            heaterToggle?.SetState(false);
            coolingLever?.SetState(false);

            if (itemZone != null)
                itemZone.Release();
            else if (itemSocket != null)
                itemSocket.Release();

            if (item != null)
                item.Consume();

            UpdateVisuals(null);
        }

        public void ResetStation()
        {
            tracked = null;
            exposure = 0f;
            crystallized = false;
            heaterToggle?.SetState(false);
            coolingLever?.SetState(false);
            alert?.SetLevel(0f);
            UpdateVisuals(null);
        }

        public void SetCrystalSpawn(Vector3 position)
        {
            if (crystalSpawn != null)
                crystalSpawn.position = position;
        }

        void UpdateVisuals(ProcessingOutcome outcome)
        {
            alert?.SetLevel(exposure);

            var vaporColor = outcome != null ? VaporColor(outcome.vaporState) : Color.clear;

            if (vaporRenderer != null)
            {
                vaporRenderer.material.SetColor("_BaseColor", vaporColor);
                vaporRenderer.material.SetColor("_Color", vaporColor);
            }

            if (vaporLight != null)
            {
                if (outcome != null)
                {
                    vaporLight.enabled = true;
                    vaporLight.color = vaporColor;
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

            string state = outcome != null ? VaporStageName(outcome.vaporState) : "Aquecendo";
            statusText.text = $"{state}\nAquecimento {exposure * 100f:0}%";
        }

        static string VaporStageName(ComponentState state)
        {
            switch (state)
            {
                case ComponentState.GasWeak: return "Vapor fraco";
                case ComponentState.GasUnstable: return "Vapor instável";
                case ComponentState.GasStable: return "Vapor estável";
                default: return state.ToString();
            }
        }

        static Color VaporColor(ComponentState state)
        {
            switch (state)
            {
                case ComponentState.GasWeak: return new Color(0.72f, 0.78f, 0.86f);
                case ComponentState.GasUnstable: return new Color(0.86f, 0.36f, 0.32f);
                default: return new Color(0.45f, 0.86f, 0.72f);
            }
        }

        void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
            PrototypeLog.Log("Sublimatio: " + message);
        }
    }
}
