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
        ParticleSystem itemFire;
        AlchemicalItem fireItem;
        float debrisTimer;
        int lastStage = -1;
        bool cached;
        CalcinationStation subscribedStation;
        SimpleButton subscribedSeal;

        void Awake()
        {
            ResolveReferences();
            CacheParts();
        }

        void ResolveReferences()
        {
            if (station == null)
                station = Object.FindAnyObjectByType<CalcinationStation>();

            if (artRoot == null)
            {
                var art = GameObject.Find("CalcinationStation");
                if (art != null)
                {
                    artRoot = art.transform;
                    cached = false;
                }
            }

            if (pump == null)
            {
                var pumpObject = GameObject.Find("Mecanica_PumpHandle");
                if (pumpObject != null)
                    pump = pumpObject.GetComponent<PumpHandle>();
            }

            if (sealButton == null)
            {
                var sealObject = GameObject.Find("SealButton");
                if (sealObject != null)
                    sealButton = sealObject.GetComponent<SimpleButton>();
            }

            if (subscribedStation != station)
            {
                if (subscribedStation != null)
                    subscribedStation.ResidueSpawned -= OnResidueSpawned;
                subscribedStation = station;
                if (subscribedStation != null)
                    subscribedStation.ResidueSpawned += OnResidueSpawned;
            }

            if (subscribedSeal != sealButton)
            {
                if (subscribedSeal != null)
                    subscribedSeal.OnPressed.RemoveListener(OnSealPressed);
                subscribedSeal = sealButton;
                if (subscribedSeal != null)
                    subscribedSeal.OnPressed.AddListener(OnSealPressed);
            }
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
            ResolveReferences();
            CacheParts();
        }

        void OnDisable()
        {
            if (subscribedSeal != null)
                subscribedSeal.OnPressed.RemoveListener(OnSealPressed);
            subscribedSeal = null;
            if (subscribedStation != null)
                subscribedStation.ResidueSpawned -= OnResidueSpawned;
            subscribedStation = null;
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
                ResolveReferences();
            if (station == null)
                return;
            if (!cached)
                CacheParts();
            if (!cached)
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

            UpdateItemFire(item, heating, heat);
            if (heating)
            {
                debrisTimer -= Time.deltaTime;
                if (debrisTimer <= 0f)
                {
                    SpawnItemDebris(item);
                    debrisTimer = 0.55f;
                }
            }

            int stage = item != null ? station.CurrentStage : -1;
            if (stage != lastStage)
            {
                if (lastStage >= 0 && stage > lastStage && item != null)
                    item.GetComponent<ComponentStateVfx>()?.PlayPulse();
                lastStage = stage;
            }
        }

        void UpdateItemFire(AlchemicalItem item, bool burning, float heat)
        {
            if (!burning || item == null)
            {
                if (itemFire != null)
                {
                    Destroy(itemFire.gameObject);
                    itemFire = null;
                }
                fireItem = null;
                return;
            }

            if (fireItem != item || itemFire == null)
            {
                if (itemFire != null)
                    Destroy(itemFire.gameObject);

                var bounds = GetItemBounds(item);
                itemFire = StationVfx.Fire(item.transform, bounds.center);
                fireItem = item;
            }

            if (itemFire != null)
            {
                var emission = itemFire.emission;
                emission.rateOverTime = Mathf.Lerp(7f, 28f, heat);
                var light = itemFire.GetComponent<Light>();
                if (light != null)
                    light.intensity = Mathf.Lerp(0.25f, 1.1f, heat);
            }
        }

        void SpawnItemDebris(AlchemicalItem item)
        {
            if (item == null)
                return;

            var bounds = GetItemBounds(item);
            var tint = item.Component != null
                ? Color.Lerp(item.Component.Tint, new Color(1f, 0.55f, 0.18f), 0.35f)
                : new Color(1f, 0.55f, 0.2f);
            var surface = new Vector3(bounds.center.x, bounds.min.y + 0.005f, bounds.center.z);
            StationVfx.DebrisBurst(bounds.center, surface, tint, 2, 0.85f, 4f);
        }

        Bounds GetItemBounds(AlchemicalItem item)
        {
            bool hasBounds = false;
            var bounds = new Bounds(item.transform.position, Vector3.one * 0.1f);
            foreach (var renderer in item.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || renderer.GetComponent<ParticleSystemRenderer>() != null
                    || renderer.transform.name == "Label")
                    continue;

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            return bounds;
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
