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
        [SerializeField] LineRenderer beam;
        [SerializeField, Min(0.01f)] float beamDuration = 0.08f;

        XRGrabInteractable grab;
        float nextShotTime;
        float beamUntil;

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
            HapticFeedback.Pulse(args, 0.6f, 0.08f);
            Fire();
        }

        public void Fire()
        {
            if (Time.time < nextShotTime)
                return;

            nextShotTime = Time.time + cooldown;

            Vector3 origin = muzzle != null ? muzzle.position : transform.position;
            Vector3 direction = muzzle != null ? muzzle.forward : transform.forward;
            Vector3 end = origin + direction * range;

            if (Physics.Raycast(origin, direction, out var hit, range, hitMask, QueryTriggerInteraction.Ignore))
                end = hit.point;

            ShowBeam(origin, end);

            var golem = hit.collider != null ? hit.collider.GetComponentInParent<GolemController>() : null;
            if (golem != null)
            {
                golem.Defeat();
                PrototypeLog.Log("Arma Varinha: golem atingido.");
            }
        }

        void Update()
        {
            if (beam != null && beam.enabled && Time.time >= beamUntil)
                beam.enabled = false;
            if (beamLight != null && beamLight.enabled && Time.time >= beamUntil)
                beamLight.enabled = false;
        }

        void ShowBeam(Vector3 origin, Vector3 end)
        {
            beamUntil = Time.time + beamDuration;

            if (beam != null)
            {
                beam.enabled = true;
                beam.positionCount = 2;
                beam.SetPosition(0, origin);
                beam.SetPosition(1, end);
            }

            if (beamVfx != null)
            {
                beamVfx.SetActive(true);
                beamVfx.transform.position = (origin + end) * 0.5f;
                beamVfx.transform.forward = (end - origin).normalized;
            }

            if (beamLight != null)
            {
                beamLight.transform.position = end;
                beamLight.enabled = true;
            }
        }
    }
}
