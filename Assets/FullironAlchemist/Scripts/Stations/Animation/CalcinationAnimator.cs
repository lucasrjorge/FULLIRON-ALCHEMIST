using UnityEngine;

namespace Fulliron.Alchemy
{
    public class CalcinationAnimator : StationAnimatorBase
    {
        [Header("Ligações")]
        [SerializeField] CalcinationStation station;
        [SerializeField] PumpHandle pump;
        [SerializeField] SimpleButton sealButton;
        [SerializeField] Transform residueStart;
        [SerializeField] Transform residueEnd;

        Transform blower;
        Transform artButton;
        Transform tubeCap;
        Transform tubeHatch;
        Transform furnaceDoor;

        Vector3 blowerRest;
        Vector3 buttonRest;
        Vector3 buttonPressDirection;
        Quaternion capRest;
        Quaternion hatchRest;
        Quaternion doorOpen;
        Quaternion doorClosed;

        float buttonTimer;
        ParticleSystem embers;
        bool cached;

        void Awake()
        {
            CacheParts();
        }

        void CacheParts()
        {
            if (cached || artRoot == null)
                return;

            blower = FindPart("Soprador");
            artButton = FindPart("Botao_Calcinatio");
            tubeCap = FindPart("Pivot_Tampa_Tubo");
            tubeHatch = FindPart("Pivot_Portinhola_Tubo");
            furnaceDoor = FindPart("Pivot_Porta_Forno");

            if (blower != null)
                blowerRest = blower.position;
            if (artButton != null)
            {
                buttonRest = artButton.position;
                buttonPressDirection = -HorizontalFront(artRoot);
            }
            if (tubeCap != null)
                capRest = tubeCap.localRotation;
            if (tubeHatch != null)
                hatchRest = tubeHatch.localRotation;
            if (furnaceDoor != null)
            {
                doorOpen = furnaceDoor.localRotation;
                doorClosed = Angle(doorOpen, 100f, Vector3.forward);
            }

            if (Application.isPlaying && embers == null && station != null)
            {
                var origin = furnaceDoor != null
                    ? furnaceDoor.position
                      + Vector3.ProjectOnPlane(station.transform.position - furnaceDoor.position, Vector3.up).normalized * 0.3f
                      + HorizontalFront(station.transform) * 0.12f + Vector3.up * 0.18f
                    : station.transform.position + Vector3.up * 0.8f;
                embers = StationVfx.Flow(transform, origin, new Color(1f, 0.45f, 0.1f));
            }

            cached = true;
        }

        void OnEnable()
        {
            CacheParts();
            if (sealButton != null)
                sealButton.OnPressed.AddListener(OnSealPressed);
            if (station != null)
                station.ResidueSpawned += OnResidueSpawned;
        }

        void OnDisable()
        {
            if (sealButton != null)
                sealButton.OnPressed.RemoveListener(OnSealPressed);
            if (station != null)
                station.ResidueSpawned -= OnResidueSpawned;
        }

        void OnSealPressed()
        {
            buttonTimer = 0.22f;
        }

        void OnResidueSpawned(AlchemicalItem residue)
        {
            if (residue == null || residueStart == null || residueEnd == null)
                return;

            var travel = residue.gameObject.AddComponent<ResidueTravel>();
            travel.Configure(residueStart.position, residueEnd.position, 1.5f, 0.10f);
        }

        void Update()
        {
            if (station == null)
                return;

            var item = station.TrackedItem;
            WatchItem(item);

            float heat = station.Heat01;
            bool finished = station.IsFinished;
            bool loaded = item != null;
            bool heating = loaded && !finished && heat > 0.05f;
            bool open = loaded && !heating;
            bool complete = loaded && finished;

            float pump01 = pump != null ? pump.Compression01 : 0f;

            if (blower != null)
            {
                var target = blowerRest + Vector3.down * (0.11f * pump01);
                blower.position = Vector3.MoveTowards(blower.position, target, 0.9f * Time.deltaTime);
            }

            if (tubeCap != null)
                RotateLocal(tubeCap, Angle(capRest, open || complete ? -105f : 0f, Vector3.right), 220f);
            if (tubeHatch != null)
                RotateLocal(tubeHatch, Angle(hatchRest, open || complete ? -105f : 0f, Vector3.right), 220f);
            if (furnaceDoor != null)
                RotateLocal(furnaceDoor, finished ? doorClosed : doorOpen, 140f);

            buttonTimer = Mathf.Max(0f, buttonTimer - Time.deltaTime);
            if (artButton != null)
                artButton.position = Vector3.MoveTowards(artButton.position,
                    buttonRest + (buttonTimer > 0f ? buttonPressDirection * 0.02f : Vector3.zero),
                    0.6f * Time.deltaTime);

            if (embers != null)
            {
                var emission = embers.emission;
                emission.rateOverTime = heat * 24f;
                if (heat > 0.05f && !embers.isPlaying)
                    embers.Play();
                if (heat <= 0.05f && embers.isPlaying)
                    embers.Stop();
            }
        }

        [ContextMenu("Preview/Parado")]
        void PreviewIdle()
        {
            CacheParts();
            SetPreview(false, false, false);
        }

        [ContextMenu("Preview/Carregado")]
        void PreviewLoaded()
        {
            CacheParts();
            SetPreview(true, false, false);
        }

        [ContextMenu("Preview/Concluido")]
        void PreviewComplete()
        {
            CacheParts();
            SetPreview(true, true, true);
        }

        void SetPreview(bool loaded, bool finished, bool complete)
        {
            if (tubeCap != null)
                tubeCap.localRotation = Angle(capRest, loaded ? -105f : 0f, Vector3.right);
            if (tubeHatch != null)
                tubeHatch.localRotation = Angle(hatchRest, loaded ? -105f : 0f, Vector3.right);
            if (furnaceDoor != null)
                furnaceDoor.localRotation = finished ? doorClosed : doorOpen;
            if (blower != null)
                blower.position = blowerRest;
            if (artButton != null)
                artButton.position = buttonRest;
        }
    }
}
