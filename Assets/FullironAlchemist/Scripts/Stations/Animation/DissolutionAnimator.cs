using UnityEngine;

namespace Fulliron.Alchemy
{
    public class DissolutionAnimator : StationAnimatorBase
    {
        [Header("Ligações")]
        [SerializeField] DissolutionStation station;
        [SerializeField] CrankWheel crank;
        [SerializeField] Transform residueStart;
        [SerializeField] Transform residueEnd;

        Transform manivela;
        Transform water;
        Transform cap;
        Transform artButton;
        Transform grade1;
        Transform grade2;
        Transform grade3;

        Quaternion manivelaRest;
        Quaternion capRest;
        Vector3 waterRestScale;
        Vector3[] gradeRest;
        Vector3 buttonRest;
        Vector3 buttonPressDirection;
        Vector3 bubbleStart;
        Vector3 tubeBottom;

        float buttonTimer;
        GameObject bubble;
        AlchemicalItem renderedItem;
        Renderer[] itemRenderers;
        bool itemHidden;
        bool cached;
        ParticleSystem waterStream;
        float debrisTimer;
        float lastDebrisProgress;
        DissolutionStation subscribedStation;

        void Awake()
        {
            ResolveReferences();
            CacheParts();
        }

        void ResolveReferences()
        {
            if (station == null)
                station = Object.FindAnyObjectByType<DissolutionStation>();

            if (artRoot == null)
            {
                var art = GameObject.Find("DissolutioStation");
                if (art != null)
                {
                    artRoot = art.transform;
                    cached = false;
                }
            }

            if (crank == null)
            {
                var crankObject = GameObject.Find("Mecanica_CrankHandle");
                if (crankObject != null)
                    crank = crankObject.GetComponent<CrankWheel>();
            }

            if (subscribedStation != station)
            {
                if (subscribedStation != null)
                    subscribedStation.ResidueSpawned -= OnResidueSpawned;
                subscribedStation = station;
                if (subscribedStation != null)
                    subscribedStation.ResidueSpawned += OnResidueSpawned;
            }
        }

        void CacheParts()
        {
            if (cached || artRoot == null)
                return;

            manivela = FindPart("Manivela");
            water = FindPart("Dissolutio_Agua");
            cap = FindPart("Pivot_Tampa_Dissolutio");
            artButton = FindPart("Botao_Dissolutio");
            grade1 = FindPart("Grade_1");
            grade2 = FindPart("Grade_2");
            grade3 = FindPart("Grade_3");

            if (manivela != null) manivelaRest = manivela.localRotation;
            if (cap != null) capRest = cap.localRotation;
            if (water != null) waterRestScale = water.localScale;
            if (artButton != null)
            {
                buttonRest = artButton.position;
                buttonPressDirection = -HorizontalFront(artRoot);
            }
            gradeRest = new[]
            {
                grade1 != null ? grade1.localPosition : Vector3.zero,
                grade2 != null ? grade2.localPosition : Vector3.zero,
                grade3 != null ? grade3.localPosition : Vector3.zero
            };
            if (water != null)
            {
                var renderer = water.GetComponent<Renderer>();
                tubeBottom = renderer != null
                    ? new Vector3(water.position.x, renderer.bounds.min.y + 0.06f, water.position.z)
                    : water.position + Vector3.down * 0.35f;
                if (Application.isPlaying)
                    waterStream = StationVfx.Water(transform, tubeBottom);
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
            if (subscribedStation != null)
                subscribedStation.ResidueSpawned -= OnResidueSpawned;
            subscribedStation = null;
            RestoreItem();
            DestroyBubble();
        }

        void OnResidueSpawned(AlchemicalItem residue)
        {
            if (residue == null || residueStart == null || residueEnd == null)
                return;
            var travel = residue.gameObject.AddComponent<ResidueTravel>();
            travel.Configure(residueStart.position, residueEnd.position, 1.1f, 0.16f);
        }

        protected override void OnComponentSwapped(AlchemicalItem item, AlchemicalComponent previous)
        {
            var position = bubble != null
                ? bubble.transform.position
                : item.transform.position + Vector3.up * 0.08f;
            PlayBurst(position, item.Component != null ? item.Component.Tint : Color.white);
            buttonTimer = 0.22f;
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
            TrackItem(item);

            float progress = station.Progress01;
            bool finished = station.IsFinished;
            bool loaded = item != null;

            if (manivela != null)
                RotateLocal(manivela, Angle(manivelaRest, -station.NetCrankDegrees, Vector3.forward), 720f);

            if (water != null)
            {
                float level = loaded ? Mathf.Lerp(1f, 0.10f, Mathf.Clamp01(progress * 1.1f)) : 1f;
                water.localScale = new Vector3(waterRestScale.x, waterRestScale.y, waterRestScale.z * level);
            }

            float retract = loaded ? Mathf.Clamp01(progress) : 0f;
            Slide(grade1, 0, retract);
            Slide(grade2, 1, retract);
            Slide(grade3, 2, retract);

            if (cap != null)
            {
                bool open = !loaded || finished;
                RotateLocal(cap, Angle(capRest, open ? -105f : 0f, Vector3.right), 220f);
            }

            buttonTimer = Mathf.Max(0f, buttonTimer - Time.deltaTime);
            if (artButton != null)
                artButton.position = Vector3.MoveTowards(artButton.position,
                    buttonRest + (buttonTimer > 0f ? buttonPressDirection * 0.02f : Vector3.zero),
                    0.6f * Time.deltaTime);

            if (waterStream != null)
            {
                var emission = waterStream.emission;
                float rate = loaded && progress > 0.02f ? 30f : 0f;
                emission.rateOverTime = rate;
                if (rate > 0f && !waterStream.isPlaying) waterStream.Play();
                if (rate <= 0f && waterStream.isPlaying) waterStream.Stop();
            }

            if (item != null)
            {
                if (progress > 0.03f && !itemHidden)
                    HideItem(true);

                if (bubble != null)
                {
                    float travel = Mathf.Clamp01(progress * 1.15f);
                    bubble.transform.position = Vector3.Lerp(bubbleStart, tubeBottom, travel);
                }

                if (!finished && progress > lastDebrisProgress + 0.06f)
                {
                    debrisTimer -= Time.deltaTime;
                    if (debrisTimer <= 0f)
                    {
                        SpawnDebris(item, progress);
                        lastDebrisProgress = progress;
                        debrisTimer = 0.16f;
                    }
                }

                if (finished)
                    RestoreItem();
            }
            else
            {
                lastDebrisProgress = 0f;
                debrisTimer = 0f;
                RestoreItem();
            }
        }

        void SpawnDebris(AlchemicalItem item, float progress)
        {
            if (item == null)
                return;

            var tint = item.Component != null ? item.Component.Tint : Color.cyan;
            var origin = bubble != null ? bubble.transform.position : item.transform.position;
            var surface = new Vector3(
                item.transform.position.x,
                item.transform.position.y - 0.05f,
                item.transform.position.z);

            StationVfx.DebrisBurst(origin, surface, tint, 2, 0.7f + progress * 0.4f, 10f);
        }

        void Slide(Transform grade, int index, float progress)
        {
            if (grade == null)
                return;
            grade.localPosition = Vector3.MoveTowards(grade.localPosition,
                gradeRest[index] + Vector3.right * (0.22f * progress), 0.8f * Time.deltaTime);
        }

        void TrackItem(AlchemicalItem item)
        {
            if (renderedItem == item)
                return;

            RestoreItem();
            renderedItem = item;
            lastDebrisProgress = 0f;
            debrisTimer = 0f;
            if (item == null)
                return;

            itemRenderers = item.GetComponentsInChildren<Renderer>(true);
            bubbleStart = item.transform.position;
            bubble = StationVfx.Orb(transform, bubbleStart,
                item.Component != null ? item.Component.Tint : Color.cyan, 0.065f);
            itemHidden = false;
        }

        void HideItem(bool hidden)
        {
            itemHidden = hidden;
            if (itemRenderers == null)
                return;
            foreach (var renderer in itemRenderers)
                if (renderer != null)
                    renderer.enabled = !hidden;
        }

        void RestoreItem()
        {
            if (itemHidden)
                HideItem(false);
            DestroyBubble();
            renderedItem = null;
            itemRenderers = null;
        }

        void DestroyBubble()
        {
            if (bubble != null)
                Destroy(bubble);
            bubble = null;
        }

        [ContextMenu("Preview/Parado")]
        void PreviewIdle()
        {
            CacheParts();
            ApplyPreview(false, 0f);
        }

        [ContextMenu("Preview/Processando")]
        void PreviewProcessing()
        {
            CacheParts();
            ApplyPreview(true, 0.6f);
        }

        [ContextMenu("Preview/Concluido")]
        void PreviewComplete()
        {
            CacheParts();
            ApplyPreview(true, 1f);
        }

        void ApplyPreview(bool loaded, float progress)
        {
            if (manivela != null)
                manivela.localRotation = Angle(manivelaRest, -360f * progress, Vector3.forward);
            if (water != null)
                water.localScale = new Vector3(waterRestScale.x, waterRestScale.y,
                    waterRestScale.z * (loaded ? Mathf.Lerp(1f, 0.1f, progress) : 1f));
            if (cap != null)
                cap.localRotation = Angle(capRest, loaded && progress < 0.99f ? 0f : -105f, Vector3.right);
            if (grade1 != null)
                grade1.localPosition = gradeRest[0] + Vector3.right * (0.22f * progress);
            if (grade2 != null)
                grade2.localPosition = gradeRest[1] + Vector3.right * (0.22f * progress);
            if (grade3 != null)
                grade3.localPosition = gradeRest[2] + Vector3.right * (0.22f * progress);
            if (artButton != null)
                artButton.position = buttonRest;
        }
    }
}
