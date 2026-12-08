using System;
using TMPro;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class CalcinationStation : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] AlchemyDatabase database;
        [SerializeField] ItemSocket itemSocket;
        [SerializeField] PhysicalItemZone itemZone;
        [SerializeField] SimpleButton pumpButton;
        [SerializeField] PumpHandle pumpHandle;
        [SerializeField] SimpleButton sealButton;
        [SerializeField] GaugeBar heatGauge;
        [SerializeField] TMP_Text statusText;
        [SerializeField] Light fireLight;
        [SerializeField] Renderer fireRenderer;
        [SerializeField] int fireMaterialIndex = 4;
        [SerializeField] Transform residueSpawn;
        [SerializeField] AlchemicalItem residueItemPrefab;
        [SerializeField] StationAlert alert;
        [SerializeField] GrimoireManager grimoire;

        public event Action<AlchemicalItem> ResidueSpawned;

        [Header("Ajustes")]
        [SerializeField, Min(1f)] float maxHeat = 100f;
        [SerializeField, Min(0f)] float heatGain = 15f;
        [SerializeField, Min(0f)] float heatDecay = 8f;
        [SerializeField, Min(0.001f)] float exposureRate = 0.1f;
        [SerializeField, Range(0f, 1f)] float stage1 = 0.15f;
        [SerializeField, Range(0f, 1f)] float stage2 = 0.45f;
        [SerializeField, Range(0f, 1f)] float stage3 = 0.75f;

        float heat;
        float exposure;
        AlchemicalItem tracked;
        bool finished;
        Material fireMaterial;

        float NormalizedHeat => maxHeat > 0f ? Mathf.Clamp01(heat / maxHeat) : 0f;

        public AlchemicalItem TrackedItem => tracked;
        public float Heat01 => NormalizedHeat;
        public float Exposure01 => exposure;
        public bool IsFinished => finished;

        public int CurrentStage
        {
            get
            {
                if (exposure < stage1) return 0;
                if (exposure < stage2) return 1;
                if (exposure < stage3) return 2;
                return 3;
            }
        }

        void Start()
        {
            if (grimoire == null)
                grimoire = GrimoireManager.Instance;

            if (fireRenderer != null)
            {
                var materials = fireRenderer.materials;
                if (fireMaterialIndex >= 0 && fireMaterialIndex < materials.Length)
                    fireMaterial = materials[fireMaterialIndex];
            }

            if (pumpButton != null)
                pumpButton.OnPressed.AddListener(AddHeat);
            if (pumpHandle != null)
                pumpHandle.OnPumped.AddListener(AddHeat);
            if (sealButton != null)
                sealButton.OnPressed.AddListener(Seal);

            UpdateVisuals();
        }

        void OnDestroy()
        {
            if (pumpButton != null)
                pumpButton.OnPressed.RemoveListener(AddHeat);
            if (pumpHandle != null)
                pumpHandle.OnPumped.RemoveListener(AddHeat);
            if (sealButton != null)
                sealButton.OnPressed.RemoveListener(Seal);
        }

        void Update()
        {
            heat = Mathf.Max(0f, heat - heatDecay * Time.deltaTime);

            var item = itemZone != null
                ? itemZone.CurrentItem
                : itemSocket != null ? itemSocket.CurrentItem : null;
            if (item == null)
            {
                tracked = null;
                exposure = 0f;
                finished = false;
                UpdateVisuals();
                return;
            }

            if (tracked != item)
            {
                tracked = item;
                exposure = 0f;
                finished = false;
            }

            if (!finished)
            {
                exposure += NormalizedHeat * exposureRate * Time.deltaTime;
                if (exposure >= 1f)
                {
                    exposure = 1f;
                    ApplyStage(true);
                }
            }

            UpdateVisuals();
        }

        public void AddHeat()
        {
            heat = Mathf.Min(maxHeat, heat + heatGain);
            PrototypeLog.Log($"Calcinatio: fole acionado. Calor = {heat:0}.");
        }

        public void Seal()
        {
            ApplyStage(false);
        }

        void ApplyStage(bool automatic)
        {
            if (tracked == null || tracked.Component == null)
            {
                SetStatus("Coloque um componente na plataforma do forno.");
                return;
            }

            if (finished)
                return;

            if (database == null)
            {
                SetStatus("Banco de alquimia ausente.");
                return;
            }

            var profile = database.FindProfile(tracked.Component, tracked.State, ProcessType.Calcinatio);
            if (profile == null)
            {
                SetStatus("Este componente não tem perfil de Calcinatio.");
                PrototypeLog.Log($"Calcinatio: sem perfil para {tracked.DisplayName}.");
                return;
            }

            var outcome = profile.FindOutcome(exposure);
            if (outcome == null || outcome.output == null)
            {
                SetStatus("Nenhum resultado de Calcinatio para este estágio.");
                return;
            }

            if (outcome.outputState == ComponentState.Raw)
            {
                SetStatus("O componente ainda está cru.");
                return;
            }

            var input = tracked.Component;
            var residue = input.Residue;

            float intensity = NormalizedHeat;
            tracked.ApplyProcess(ProcessType.Calcinatio, intensity, outcome);
            finished = true;

            var spawnPrefab = residue != null && residue.VisualPrefab != null
                ? residue.VisualPrefab
                : residueItemPrefab;
            if (residue != null && spawnPrefab != null && residueSpawn != null)
            {
                var residueItem = Instantiate(
                    spawnPrefab,
                    residueSpawn.position + UnityEngine.Random.insideUnitSphere * 0.03f,
                    residueSpawn.rotation);
                residueItem.SetData(residue, ComponentState.Residue);
                ResidueSpawned?.Invoke(residueItem);
                grimoire?.DiscoverComponent(residue);
                PrototypeLog.Log($"Calcinatio: resíduo gerado: {residue.DisplayName}.");
            }

            grimoire?.DiscoverComponent(outcome.output);
            SetStatus((automatic ? "Passou do ponto: " : "Selado: ") + outcome.output.DisplayName + ". Retire o componente.");
        }

        public void ResetStation()
        {
            tracked = null;
            finished = false;
            exposure = 0f;
            heat = 0f;
            alert?.SetLevel(0f);
            UpdateVisuals();
        }

        void UpdateVisuals()
        {
            float normalized = NormalizedHeat;
            float pumpCompression = pumpHandle != null ? pumpHandle.Compression01 : 0f;
            float fireLevel = Mathf.Clamp01(Mathf.Max(normalized, pumpCompression * 0.35f));

            if (heatGauge != null)
                heatGauge.SetValue(normalized, $"Calor {heat:0}\n{StageName()}");

            alert?.SetLevel(exposure);

            if (fireLight != null)
            {
                fireLight.intensity = fireLevel * 3f;
                fireLight.color = Color.Lerp(new Color(1f, 0.35f, 0.08f), new Color(1f, 0.8f, 0.35f), fireLevel);
            }

            if (fireMaterial != null)
            {
                var baseColor = new Color(1f, 0.28f, 0.04f, fireLevel);
                fireMaterial.SetColor("_BaseColor", baseColor);
                fireMaterial.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.05f) * (fireLevel * 3f));
            }

            if (statusText == null)
                return;

            if (tracked == null || tracked.Component == null)
            {
                statusText.text = "Coloque um componente na plataforma do forno.\nBOMBEAR aquece; SELAR recolhe.";
                return;
            }

            if (finished)
                return;

            if (database != null && database.FindProfile(tracked.Component, tracked.State, ProcessType.Calcinatio) == null)
            {
                statusText.text = "Sem perfil de Calcinatio para " + tracked.DisplayName + ".";
                return;
            }

            if (exposure < 0.001f && heat < 1f)
            {
                statusText.text = "BOMBEAR o soprador para aquecer.\n" + StageName();
                return;
            }

            statusText.text = StageName() + "\nExposição " + (exposure * 100f).ToString("0") + "%";
        }

        string StageName()
        {
            if (exposure < stage1) return "Cru";
            if (exposure < stage2) return "Calcinado";
            if (exposure < stage3) return "Supercalcinado";
            return "Cinza";
        }

        void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
            PrototypeLog.Log("Calcinatio: " + message);
        }
    }
}
