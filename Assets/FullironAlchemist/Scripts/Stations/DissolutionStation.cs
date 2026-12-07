using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Fulliron.Alchemy
{
    public class DissolutionStation : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] AlchemyDatabase database;
        [SerializeField] ItemSocket itemSocket;
        [SerializeField] PhysicalItemZone itemZone;
        [SerializeField] CrankWheel crank;
        [SerializeField] GaugeBar gauge;
        [SerializeField] TMP_Text statusText;
        [SerializeField] Transform residueSpawn;
        [SerializeField] AlchemicalItem residueItemPrefab;
        [SerializeField] Transform extractedSpawn;
        [SerializeField] StationAlert alert;
        [SerializeField] GrimoireManager grimoire;

        public event Action<AlchemicalItem> ResidueSpawned;

        [Header("Ajustes")]
        [SerializeField, Min(0f)] float dwellTime = 1.5f;
        [SerializeField, Range(0f, 1f)] float minProgress = 0.02f;
        [SerializeField, Range(0f, 1f)] float settleTolerance = 0.02f;
        [SerializeField, Min(1)] int maxResidueItems = 5;
        [SerializeField] bool autoExtract = true;

        AlchemicalItem tracked;
        float dwellTimer;
        float dwellProgress;
        bool finished;

        public AlchemicalItem TrackedItem => tracked;
        public float Progress01 => crank != null ? crank.Progress01 : 0f;
        public float NetCrankDegrees => crank != null ? crank.NetDegrees : 0f;
        public bool IsFinished => finished;

        void Start()
        {
            if (grimoire == null)
                grimoire = GrimoireManager.Instance;
        }

        void Update()
        {
            var item = itemZone != null
                ? itemZone.CurrentItem
                : itemSocket != null ? itemSocket.CurrentItem : null;
            float progress = crank != null ? crank.Progress01 : 0f;

            if (item == null || item.Component == null)
            {
                tracked = null;
                finished = false;
                dwellTimer = 0f;
                UpdateVisuals(progress);
                return;
            }

            if (tracked != item)
            {
                tracked = item;
                finished = false;
                dwellTimer = 0f;
                dwellProgress = progress;
                if (crank != null)
                    crank.ResetCrank();
            }

            if (!finished)
                Tick(progress);

            UpdateVisuals(progress);
        }

        void Tick(float progress)
        {
            if (progress < minProgress)
            {
                dwellTimer = 0f;
                dwellProgress = progress;
                return;
            }

            if (Mathf.Abs(progress - dwellProgress) > settleTolerance)
            {
                dwellProgress = progress;
                dwellTimer = 0f;
                return;
            }

            dwellTimer += Time.deltaTime;
            if (dwellTimer >= dwellTime)
                Finalize(progress);
        }

        void Finalize(float progress)
        {
            if (database == null)
            {
                SetStatus("Banco de alquimia ausente.");
                return;
            }

            var profile = database.FindProfile(tracked.Component, tracked.State, ProcessType.Dissolutio);
            if (profile == null)
            {
                SetStatus("Este componente não tem perfil de Dissolutio.");
                return;
            }

            var outcome = profile.FindOutcome(progress);
            if (outcome == null || outcome.output == null)
            {
                SetStatus("Nenhum resultado de Dissolutio para esta profundidade.");
                return;
            }

            var input = tracked.Component;
            tracked.ApplyProcess(ProcessType.Dissolutio, progress, outcome);
            finished = true;

            SpawnResidue(input, outcome);

            grimoire?.DiscoverComponent(outcome.output);
            SetStatus("Extração: " + outcome.output.DisplayName + ".");

            if (autoExtract)
                Extract();
        }

        void SpawnResidue(AlchemicalComponent input, ProcessingOutcome outcome)
        {
            var residue = input != null ? input.Residue : null;
            var spawnPrefab = residue != null && residue.VisualPrefab != null
                ? residue.VisualPrefab
                : residueItemPrefab;

            int amount = Mathf.Clamp(outcome.residueAmount, 0, maxResidueItems);
            if (amount <= 0 || residue == null || spawnPrefab == null || residueSpawn == null)
                return;

            for (int i = 0; i < amount; i++)
            {
                var item = Instantiate(
                    spawnPrefab,
                    residueSpawn.position + UnityEngine.Random.insideUnitSphere * 0.03f,
                    residueSpawn.rotation);
                item.SetData(residue, ComponentState.Residue);
                ResidueSpawned?.Invoke(item);
            }

            grimoire?.DiscoverComponent(residue);
            PrototypeLog.Log($"Dissolutio: {amount} resíduo(s) de {residue.DisplayName}.");
        }

        void Extract()
        {
            if (tracked == null || extractedSpawn == null)
                return;

            if (itemSocket != null)
            {
                var socket = itemSocket.Socket;
                if (socket != null && socket.interactablesSelected.Count > 0)
                {
                    var interactable = socket.interactablesSelected[0];
                    socket.interactionManager.SelectExit(socket, interactable);
                }
            }

            var target = tracked.transform;
            target.SetPositionAndRotation(extractedSpawn.position, extractedSpawn.rotation);

            if (tracked.TryGetComponent<Rigidbody>(out var body))
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        public void ResetStation()
        {
            tracked = null;
            finished = false;
            dwellTimer = 0f;
            dwellProgress = 0f;
            if (crank != null)
                crank.ResetCrank();
            alert?.SetLevel(0f);
            UpdateVisuals(0f);
        }

        void UpdateVisuals(float progress)
        {
            if (gauge != null)
                gauge.SetValue(progress, $"Dissolutio {progress * 100f:0}%");

            alert?.SetLevel(progress);

            if (statusText == null)
                return;

            if (tracked == null || tracked.Component == null)
            {
                statusText.text = "Coloque um componente no tubo e gire a manivela.";
                return;
            }

            if (finished)
                return;

            if (database != null && database.FindProfile(tracked.Component, tracked.State, ProcessType.Dissolutio) == null)
            {
                statusText.text = "Sem perfil de Dissolutio para " + tracked.DisplayName + ".";
                return;
            }

            if (progress < minProgress)
                statusText.text = "Gire a manivela para filtrar.\n" + tracked.DisplayName;
            else if (dwellTimer > 0.05f)
                statusText.text = $"Mantendo {progress * 100f:0}%...\nretire antes de passar do ponto.";
        }

        void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
            PrototypeLog.Log("Dissolutio: " + message);
        }
    }
}
