using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class WandWeapon : MonoBehaviour
    {
        [Header("Disparo")]
        [SerializeField] Transform muzzle;
        [SerializeField, Min(0.1f)] float range = 6f;
        [SerializeField] LayerMask hitMask = ~0;
        [SerializeField, Min(0f)] float cooldown = 0.3f;

        [Header("Visual")]
        [SerializeField] GameObject beamVfx;
        [SerializeField] Light beamLight;

        XRGrabInteractable grab;
        float nextShotTime;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
        }

        void OnEnable()
        {
            if (grab == null)
                grab = GetComponent<XRGrabInteractable>();
            if (grab != null)
                grab.activated.AddListener(OnActivated);
        }

        void OnDisable()
        {
            if (grab != null)
                grab.activated.RemoveListener(OnActivated);
        }

        void OnActivated(ActivateEventArgs args)
        {
            Fire();
        }

        public void Fire()
        {
            if (Time.time < nextShotTime)
                return;

            nextShotTime = Time.time + cooldown;

            Vector3 origin = muzzle != null ? muzzle.position : transform.position;
            Vector3 direction = muzzle != null ? muzzle.forward : transform.forward;

            ShowBeam(origin + direction * range);

            if (!Physics.Raycast(origin, direction, out var hit, range, hitMask, QueryTriggerInteraction.Ignore))
                return;

            var golem = hit.collider != null ? hit.collider.GetComponentInParent<GolemController>() : null;
            if (golem != null)
            {
                golem.Defeat();
                PrototypeLog.Log("Arma Varinha: golem atingido.");
            }
        }

        void ShowBeam(Vector3 end)
        {
            if (beamVfx != null)
            {
                beamVfx.SetActive(true);
                beamVfx.transform.position = (transform.position + end) * 0.5f;
                beamVfx.transform.forward = (end - transform.position).normalized;
            }

            if (beamLight != null)
                beamLight.enabled = true;
        }
    }
}
