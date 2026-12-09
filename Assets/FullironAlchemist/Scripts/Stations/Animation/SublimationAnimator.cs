using System.Collections;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class SublimationAnimator : StationAnimatorBase
    {
        [Header("Ligações")]
        [SerializeField] SublimationStation station;
        [SerializeField] Transform flowRoot;
        [SerializeField] Transform[] flowPath;

        Transform window;
        Transform windowPane;
        Transform topLid;
        Transform bottomDoor;
        Transform rightDoor;
        Transform crystals;

        Vector3 heatingPoint;
        Vector3 coolingPoint;
        Vector3 loadingPoint;
        AlchemicalItem placedItem;
        bool hasEnteredHeating;
        bool hasAnchors;

        Quaternion windowRest;
        Quaternion topRest;
        Quaternion bottomRest;
        Quaternion rightRest;
        Vector3 crystalRestScale;

        float exposure;
        bool heating;
        bool crystallized;
        bool sequenceRunning;
        bool crystalsGrown;

        ParticleSystem smoke;
        ParticleSystem topSmoke;
        ParticleSystem flow;
        GameObject glow;
        Light glowLight;
        AlchemicalItem scaledItem;
        Transform itemVisual;
        Vector3 itemRestScale;
        bool cached;
        ComponentState lastVaporState = ComponentState.Raw;
        SublimationStation subscribedStation;

        void Awake()
        {
            ResolveReferences();
            CacheParts();
        }

        void CacheParts()
        {
            if (cached || artRoot == null)
                return;

            window = FindPart("Pivot_Janela_Sublimatio");
            windowPane = FindPart("Sublimation_Janela");
            topLid = FindPart("Pivot_Tampa_Sublimatio");
            bottomDoor = FindPart("Pivot_Porta_Sublimatio");
            rightDoor = FindPart("Pivot_Porta_Direita_Sublimatio");
            crystals = FindPart("Cristais_Base");

            if (windowPane != null && crystals != null)
            {
                var front = HorizontalFront(artRoot);
                heatingPoint = windowPane.position - front * 0.025f;
                coolingPoint = crystals.position + Vector3.up * 0.18f;
                hasAnchors = true;
            }
            else if (Application.isPlaying)
            {
                Debug.LogWarning("[Fulliron] Sublimatio: janela ou Cristais_Base não encontrados; movimento do componente desativado.", this);
            }

            if (window != null) windowRest = window.localRotation;
            if (topLid != null) topRest = topLid.localRotation;
            if (bottomDoor != null) bottomRest = bottomDoor.localRotation;
            if (rightDoor != null) rightRest = rightDoor.localRotation;
            if (crystals != null) crystalRestScale = crystals.localScale;

            cached = true;
        }

        void Start()
        {
            if (crystals != null)
                crystals.localScale = crystalRestScale * 0.01f;

            if (station != null && crystals != null)
                station.SetCrystalSpawn(crystals.position + Vector3.up * 0.03f);
        }

        void OnEnable()
        {
            ResolveReferences();
            CacheParts();
            SubscribeStation();
        }

        void OnDisable()
        {
            if (subscribedStation != null)
                subscribedStation.CrystalSpawned -= OnCrystalSpawned;
            subscribedStation = null;
            StopSmoke();
        }

        void ResolveReferences()
        {
            if (station == null)
                station = Object.FindAnyObjectByType<SublimationStation>();

            if (artRoot == null)
            {
                var art = GameObject.Find("SublimationTable");
                if (art != null)
                {
                    artRoot = art.transform;
                    cached = false;
                }
            }

            SubscribeStation();
        }

        void SubscribeStation()
        {
            if (subscribedStation == station)
                return;

            if (subscribedStation != null)
                subscribedStation.CrystalSpawned -= OnCrystalSpawned;

            subscribedStation = station;
            if (subscribedStation != null)
                subscribedStation.CrystalSpawned += OnCrystalSpawned;
        }

        void OnCrystalSpawned(AlchemicalItem item)
        {
            if (item == null)
                return;
            StationVfx.Sparkle(item.transform.position + Vector3.up * 0.08f,
                item.Component != null ? item.Component.Tint : Color.cyan);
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

            heating = station.IsHeating;
            exposure = station.Exposure01;
            bool nowCrystallized = station.IsCrystallized;
            UpdateItemPlacement(item, heating, nowCrystallized);
            var vaporState = station.CurrentVaporState;
            if (vaporState != lastVaporState)
            {
                if (lastVaporState != ComponentState.Raw && item != null)
                    item.GetComponent<ComponentStateVfx>()?.PlayPulse();
                lastVaporState = vaporState;
            }

            if (nowCrystallized && !crystallized)
                StartCoroutine(CrystalSequence());

            crystallized = nowCrystallized;
            if (!nowCrystallized && item == null && !sequenceRunning)
                crystalsGrown = false;
            ScaleItem(item);

            bool openWindow = !heating || crystallized;
            bool openTop = heating && !crystallized;

            if (window != null)
                RotateLocal(window, Angle(windowRest, openWindow ? -105f : 0f, Vector3.forward), 200f);
            if (topLid != null)
                RotateLocal(topLid, Angle(topRest, openTop ? -105f : 0f, Vector3.right), 200f);
            if (bottomDoor != null)
                RotateLocal(bottomDoor, Angle(bottomRest, crystallized ? -105f : 0f, Vector3.forward), 180f);
            if (rightDoor != null)
                RotateLocal(rightDoor, Angle(rightRest, crystalsGrown ? -105f : 0f, Vector3.forward), 180f);

            float scale = crystalsGrown ? 1f : 0.01f;
            if (crystals != null)
                crystals.localScale = Vector3.MoveTowards(crystals.localScale,
                    crystalRestScale * scale, 1.4f * Time.deltaTime);

            UpdateSmoke(item);
            UpdateGlow();
        }

        void ScaleItem(AlchemicalItem item)
        {
            if (item == null)
            {
                if (scaledItem != null && itemVisual != null)
                    itemVisual.localScale = itemRestScale;
                scaledItem = null;
                itemVisual = null;
                return;
            }

            if (scaledItem != item)
            {
                scaledItem = item;
                itemVisual = item.transform.Find("Visual");
                if (itemVisual == null)
                    itemVisual = item.transform;
                itemRestScale = itemVisual.localScale;
            }

            if (itemVisual == null)
                return;

            float factor = crystallized
                ? 0.08f
                : Mathf.Lerp(1f, 0.24f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(exposure)));
            itemVisual.localScale = Vector3.Lerp(itemVisual.localScale,
                itemRestScale * factor, 1.8f * Time.deltaTime);
        }

        void UpdateItemPlacement(AlchemicalItem item, bool heatingState, bool crystallizedState)
        {
            if (item == null || !hasAnchors)
            {
                placedItem = null;
                hasEnteredHeating = false;
                return;
            }

            if (placedItem != item)
            {
                placedItem = item;
                loadingPoint = item.transform.position;
                hasEnteredHeating = false;
            }

            var grab = item.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            if (grab != null && grab.isSelected)
                return;

            if (heatingState)
                hasEnteredHeating = true;

            var target = crystallizedState
                ? coolingPoint
                : hasEnteredHeating ? heatingPoint : loadingPoint;

            if (crystallizedState || hasEnteredHeating)
            {
                var body = item.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.isKinematic = true;
                    body.useGravity = false;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }

            float speed = crystallizedState ? 0.9f : 1.1f;
            item.transform.position = Vector3.MoveTowards(item.transform.position, target,
                speed * Time.deltaTime);
        }

        void UpdateSmoke(AlchemicalItem item)
        {
            if (!Application.isPlaying)
                return;

            if (smoke == null)
            {
                var origin = item != null ? item.transform.position + Vector3.up * 0.12f :
                    window != null ? window.position + Vector3.up * 0.15f : transform.position;
                smoke = StationVfx.Smoke(transform, origin, new Color(0.6f, 0.8f, 1f));
            }

            if (topSmoke == null && topLid != null)
            {
                topSmoke = StationVfx.Smoke(transform, topLid.position + Vector3.up * 0.15f,
                    new Color(0.6f, 0.8f, 1f));
            }

            Color color = station != null ? station.CurrentVaporColor : new Color(0.65f, 0.82f, 1f);

            float rate = crystallized ? 8f : heating ? 14f + exposure * 30f : 0f;
            if (smoke != null)
            {
                var emission = smoke.emission;
                emission.rateOverTime = rate;
                var main = smoke.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(color.r, color.g, color.b, 0.55f));
                if (rate > 0f && !smoke.isPlaying) smoke.Play();
                if (rate <= 0f && smoke.isPlaying) smoke.Stop();
                if (scaledItem != null) smoke.transform.position = scaledItem.transform.position + Vector3.up * 0.12f;
            }

            if (topSmoke != null)
            {
                var emission = topSmoke.emission;
                emission.rateOverTime = heating && !crystallized ? 8f + exposure * 12f : 0f;
                var main = topSmoke.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(color.r, color.g, color.b, 0.5f));
                if (heating && !crystallized && !topSmoke.isPlaying) topSmoke.Play();
                if ((!heating || crystallized) && topSmoke.isPlaying) topSmoke.Stop();
            }
        }

        void UpdateGlow()
        {
            if (!Application.isPlaying)
                return;

            if (glow == null)
            {
                var position = window != null ? window.position : transform.position;
                glow = new GameObject("VFX_Brasa_Sublimatio");
                glow.transform.SetParent(transform, true);
                glow.transform.position = position;
                glowLight = glow.AddComponent<Light>();
                glowLight.type = LightType.Point;
                glowLight.range = 1.6f;
                glowLight.color = new Color(1f, 0.5f, 0.2f);
                glowLight.shadows = LightShadows.None;
            }

            if (glowLight != null)
            {
                glowLight.intensity = heating ? 0.8f + exposure * 4.2f : 0.15f;
                glowLight.color = Color.Lerp(new Color(1f, 0.35f, 0.1f),
                    new Color(1f, 0.75f, 0.3f), exposure);
            }
        }

        IEnumerator CrystalSequence()
        {
            if (sequenceRunning)
                yield break;
            sequenceRunning = true;

            yield return new WaitForSeconds(0.35f);

            if (flowRoot != null && flowPath != null && flowPath.Length > 1)
            {
                if (flow == null)
                {
                    flow = StationVfx.Flow(transform, flowPath[0].position,
                        new Color(0.65f, 0.9f, 1f));
                    flow.transform.SetParent(flowRoot, true);
                }

                var emission = flow.emission;
                emission.rateOverTime = 40f;
                flow.Play();

                float duration = 1.6f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration) * (flowPath.Length - 1);
                    int index = Mathf.Min(Mathf.FloorToInt(t), flowPath.Length - 2);
                    float local = t - index;
                    flow.transform.position = Vector3.Lerp(flowPath[index].position,
                        flowPath[index + 1].position, local);
                    yield return null;
                }

                emission.rateOverTime = 0f;
            }

            crystalsGrown = true;
            var sparklePosition = flowPath != null && flowPath.Length > 0 && flowPath[flowPath.Length - 1] != null
                ? flowPath[flowPath.Length - 1].position
                : transform.position;
            StationVfx.Sparkle(sparklePosition, new Color(0.6f, 0.9f, 1f));
            yield return new WaitForSeconds(1.6f);

            if (station != null)
                station.ConsumeInput();

            sequenceRunning = false;
        }

        void StopSmoke()
        {
            if (smoke != null) smoke.Stop();
            if (topSmoke != null) topSmoke.Stop();
        }

        [ContextMenu("Preview/Parado")]
        void PreviewIdle()
        {
            CacheParts();
            ApplyPreview(false, 0f, false, false);
        }

        [ContextMenu("Preview/Aquecendo")]
        void PreviewHeating()
        {
            CacheParts();
            ApplyPreview(true, 0.6f, false, false);
        }

        [ContextMenu("Preview/Cristalizando")]
        void PreviewCrystal()
        {
            CacheParts();
            ApplyPreview(true, 1f, true, true);
        }

        void ApplyPreview(bool heatingState, float exposureValue, bool crystalState, bool grown)
        {
            if (window != null)
                window.localRotation = Angle(windowRest, !heatingState || crystalState ? -105f : 0f, Vector3.forward);
            if (topLid != null)
                topLid.localRotation = Angle(topRest, heatingState && !crystalState ? -105f : 0f, Vector3.right);
            if (bottomDoor != null)
                bottomDoor.localRotation = Angle(bottomRest, crystalState ? -105f : 0f, Vector3.forward);
            if (rightDoor != null)
                rightDoor.localRotation = Angle(rightRest, grown ? -105f : 0f, Vector3.forward);
            if (crystals != null)
                crystals.localScale = crystalRestScale * (grown ? 1f : 0.01f);
        }
    }
}
