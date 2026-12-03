using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Fulliron.Alchemy
{
    public class CastGestureDetector : MonoBehaviour
    {
        [Header("Controles")]
        [SerializeField] Transform leftController;
        [SerializeField] Transform rightController;

        [Header("Zona")]
        [SerializeField] Collider castZone;

        [Header("Gesto")]
        [SerializeField, Min(0.01f)] float maxDistance = 0.15f;
        [SerializeField, Min(0.05f)] float holdTime = 0.3f;
        [SerializeField, Min(0f)] float cooldown = 1f;

        float holdTimer;
        float nextCastTime;

        public event Action OnCast;

        void EnsureControllers()
        {
            if (leftController != null && rightController != null)
                return;

            if (leftController == null || rightController == null)
            {
                var interactors = UnityEngine.Object.FindObjectsByType<XRBaseInputInteractor>(FindObjectsSortMode.None);
                for (int i = 0; i < interactors.Length; i++)
                {
                    var transform = interactors[i] != null ? interactors[i].transform : null;
                    if (transform == null)
                        continue;

                    if (leftController == null && IsController(transform, "Left"))
                        leftController = transform;
                    else if (rightController == null && IsController(transform, "Right"))
                        rightController = transform;
                }
            }

            if (leftController == null)
            {
                var left = GameObject.Find("Left Controller");
                if (left != null)
                    leftController = left.transform;
            }

            if (rightController == null)
            {
                var right = GameObject.Find("Right Controller");
                if (right != null)
                    rightController = right.transform;
            }
        }

        static bool IsController(Transform target, string side)
        {
            for (int i = 0; i < 6 && target != null; i++)
            {
                if (target.name.IndexOf(side, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                target = target.parent;
            }

            return false;
        }

        void Update()
        {
            EnsureControllers();
            if (leftController == null || rightController == null)
                return;

            Vector3 left = leftController.position;
            Vector3 right = rightController.position;
            bool close = Vector3.Distance(left, right) <= maxDistance;
            bool inZone = castZone == null || castZone.bounds.Contains((left + right) * 0.5f);

            if (!close || !inZone)
            {
                holdTimer = 0f;
                return;
            }

            holdTimer += Time.deltaTime;
            if (holdTimer < holdTime || Time.time < nextCastTime)
                return;

            holdTimer = 0f;
            nextCastTime = Time.time + cooldown;
            PrototypeLog.Log("Gesto de conjurar detectado.");
            OnCast?.Invoke();
        }
    }
}
