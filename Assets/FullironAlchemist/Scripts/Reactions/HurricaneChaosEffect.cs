using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class HurricaneChaosEffect : ReactionEffect, ICorrectableHazard
    {
        [Header("Alvos")]
        [SerializeField] LayerMask affectedLayers = ~0;
        [SerializeField] Transform playerRoot;
        [SerializeField, Min(0f)] float liftForce = 0.7f;
        [SerializeField, Min(0f)] float spinForce = 18f;

        [Header("Duração")]
        [SerializeField, Min(0f)] float maxDuration;

        [Header("Visual")]
        [SerializeField] Transform vortexRoot;
        [SerializeField] ParticleSystem wind;
        [SerializeField] AudioSource audioSource;
        [SerializeField] Light windLight;

        readonly List<Rigidbody> targets = new List<Rigidbody>();
        Coroutine timer;
        bool active;

        public bool IsActive => active;

        void Awake()
        {
            if (playerRoot == null)
            {
                var origin = Object.FindAnyObjectByType<XROrigin>();
                if (origin != null)
                    playerRoot = origin.transform;
            }
        }

        public override void PlaySuccess(ReactionEffectContext context)
        {
            gameObject.SetActive(false);
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            Begin();
        }

        void Begin()
        {
            CollectTargets();
            active = true;

            if (wind != null)
                wind.Play();
            if (audioSource != null)
            {
                audioSource.clip = EffectAudio.Wind();
                audioSource.loop = true;
                audioSource.Play();
            }
            if (windLight != null)
                windLight.enabled = true;

            if (maxDuration > 0f)
                timer = StartCoroutine(AutoEnd(maxDuration));

            PrototypeLog.Log($"Furacão: {targets.Count} objeto(s) girando.");
        }

        public void Correct()
        {
            if (!active)
                return;

            if (timer != null)
            {
                StopCoroutine(timer);
                timer = null;
            }

            active = false;

            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null && !targets[i].isKinematic)
                    targets[i].angularVelocity *= 0.15f;
            }

            if (wind != null)
                wind.Stop();
            if (audioSource != null)
                audioSource.Stop();
            if (windLight != null)
                windLight.enabled = false;

            PrototypeLog.Log("Furacão contido pelo Papiro de Correção.");
            Destroy(gameObject, 0.5f);
        }

        void FixedUpdate()
        {
            if (!active)
                return;

            if (vortexRoot != null)
                vortexRoot.Rotate(Vector3.up, 380f * Time.fixedDeltaTime, Space.Self);

            for (int i = 0; i < targets.Count; i++)
            {
                var body = targets[i];
                if (body == null || body.isKinematic)
                    continue;

                float distance = Vector3.Distance(body.worldCenterOfMass, transform.position);
                if (distance > 7f)
                    continue;

                Vector3 tangent = Vector3.Cross(Vector3.up, body.worldCenterOfMass - transform.position);
                tangent.y = 0f;
                if (tangent.sqrMagnitude > 0.0001f)
                    body.AddForce(tangent.normalized * liftForce, ForceMode.Acceleration);

                body.AddTorque(Random.onUnitSphere * spinForce, ForceMode.Acceleration);
            }
        }

        IEnumerator AutoEnd(float duration)
        {
            yield return new WaitForSeconds(duration);
            Correct();
            timer = null;
        }

        void CollectTargets()
        {
            targets.Clear();

            var bodies = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
            for (int i = 0; i < bodies.Length; i++)
            {
                var body = bodies[i];
                if (body == null || body.isKinematic)
                    continue;
                if ((affectedLayers.value & (1 << body.gameObject.layer)) == 0)
                    continue;
                if (playerRoot != null && body.transform.IsChildOf(playerRoot))
                    continue;
                targets.Add(body);
            }
        }
    }
}
