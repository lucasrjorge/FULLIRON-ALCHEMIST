using System.Collections;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class SublimationAnimator : StationAnimatorBase
    {
        [Header("Ligações")]
        [SerializeField] SublimationStation station;
        [SerializeField] ToggleButton heater;
        [SerializeField] ToggleButton fan;
        [SerializeField] Transform flowRoot;
        [SerializeField] Transform[] flowPath;

        Transform redLever;
        Transform blueLever;
        Transform window;
        Transform topLid;
        Transform bottomDoor;
        Transform rightDoor;
        Transform crystals;

        Quaternion redRest;
        Quaternion blueRest;
        Quaternion windowRest;
        Quaternion topRest;
        Quaternion bottomRest;
        Quaternion rightRest;
        Vector3 crystalRestScale;

        float redAngle;
        float blueAngle;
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

        void Awake()
        {
            CacheParts();
        }

        void CacheParts()
        {
            if (cached || artRoot == null)
                return;

            redLever = FindPart("Alavanca_Vermelha");
            blueLever = FindPart("Alavanca_Azul");
            window = FindPart("Pivot_Janela_Sublimatio");
            topLid = FindPart("Pivot_Tampa_Sublimatio");
            bottomDoor = FindPart("Pivot_Porta_Sublimatio");
            rightDoor = FindPart("Pivot_Porta_Direita_Sublimatio");
            crystals = FindPart("Cristais_Base");

            if (redLever != null) redRest = redLever.localRotation;
            if (blueLever != null) blueRest = blueLever.localRotation;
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
        }

        void OnEnable()
        {
            CacheParts();
            if (station != null)
                station.CrystalSpawned += OnCrystalSpawned;
        }

        void OnDisable()
        {
            if (station != null)
                station.CrystalSpawned -= OnCrystalSpawned;
            StopSmoke();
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
                return;

            var item = station.TrackedItem;
            WatchItem(item);

            heating = station.IsHeating;
            exposure = station.Exposure01;
            bool nowCrystallized = station.IsCrystallized;

            if (nowCrystallized && !crystallized)
                StartCoroutine(CrystalSequence());

            crystallized = nowCrystallized;
            if (!nowCrystallized && item == null && !sequenceRunning)
                crystalsGrown = false;
            ScaleItem(item);

            float targetRed = heating ? -32f : 6f;
            float targetBlue = fan != null && fan.IsOn ? -30f : 6f;
            redAngle = Mathf.MoveTowards(redAngle, targetRed, 110f * Time.deltaTime);
            blueAngle = Mathf.MoveTowards(blueAngle, targetBlue, 110f * Time.deltaTime);

            if (redLever != null)
                redLever.localRotation = Angle(redRest, redAngle, Vector3.right);
            if (blueLever != null)
                blueLever.localRotation = Angle(blueRest, blueAngle, Vector3.right);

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

            float factor = crystallized ? 0.05f : Mathf.Lerp(1f, 0.18f, Mathf.Clamp01(exposure));
            itemVisual.localScale = Vector3.Lerp(itemVisual.localScale,
                itemRestScale * factor, 2.5f * Time.deltaTime);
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

            float rate = heating && !crystallized ? 14f + exposure * 30f : 0f;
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
            if (redLever != null)
                redLever.localRotation = Angle(redRest, heatingState ? -32f : 6f, Vector3.right);
            if (blueLever != null)
                blueLever.localRotation = Angle(blueRest, crystalState ? -30f : 6f, Vector3.right);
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
