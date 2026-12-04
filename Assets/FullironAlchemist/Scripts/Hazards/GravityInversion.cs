using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GravityInversion : MonoBehaviour, ICorrectableHazard
    {
        [Header("Alvos")]
        [Tooltip("Somente Rigidbodies nestas layers flutuam. Nunca inclua o jogador/XR Origin.")]
        [SerializeField] LayerMask affectedLayers = ~0;
        [SerializeField] Transform playerRoot;

        [Header("Efeito")]
        [SerializeField, Min(0f)] float upwardAcceleration = 2.5f;
        [SerializeField, Min(0f)] float maxDuration;

        readonly List<Rigidbody> floating = new List<Rigidbody>();
        Coroutine timer;

        public bool IsActive { get; private set; }

        void Awake()
        {
            SetFloating(false);
        }

        public void Begin(float duration = 0f)
        {
            if (IsActive)
                End();

            CollectTargets();
            SetFloating(true);
            IsActive = true;

            float wait = duration > 0f ? duration : maxDuration;
            if (wait > 0f)
                timer = StartCoroutine(AutoEnd(wait));

            PrototypeLog.Log($"Gravidade invertida ({floating.Count} objeto(s)).");
        }

        public void Correct()
        {
            End();
        }

        public void End()
        {
            if (!IsActive)
                return;

            if (timer != null)
            {
                StopCoroutine(timer);
                timer = null;
            }

            SetFloating(false);
            IsActive = false;
            PrototypeLog.Log("Gravidade normalizada.");
        }

        void FixedUpdate()
        {
            if (!IsActive)
                return;

            for (int i = 0; i < floating.Count; i++)
            {
                var body = floating[i];
                if (body == null || body.isKinematic)
                    continue;
                body.AddForce(Vector3.up * upwardAcceleration, ForceMode.Acceleration);
            }
        }

        IEnumerator AutoEnd(float duration)
        {
            yield return new WaitForSeconds(duration);
            End();
            timer = null;
        }

        void CollectTargets()
        {
            floating.Clear();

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
                floating.Add(body);
            }
        }

        void SetFloating(bool on)
        {
            for (int i = 0; i < floating.Count; i++)
            {
                var body = floating[i];
                if (body != null)
                    body.useGravity = !on;
            }
        }
    }
}
