using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Fulliron.Alchemy
{
    public class CastGestureDetector : MonoBehaviour
    {
        [Header("Controles")]
        [SerializeField] XRBaseController leftController;
        [SerializeField] XRBaseController rightController;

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

            var controllers = UnityEngine.Object.FindObjectsByType<XRBaseController>(FindObjectsSortMode.None);
            if (controllers == null || controllers.Length < 2)
                return;

            if (leftController == null)
                leftController = controllers[0];
            if (rightController == null && controllers.Length > 1)
                rightController = controllers[1];
        }

        void Update()
        {
            EnsureControllers();
            if (leftController == null || rightController == null)
                return;

            Vector3 left = leftController.transform.position;
            Vector3 right = rightController.transform.position;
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
