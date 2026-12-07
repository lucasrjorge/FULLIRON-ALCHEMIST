using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace Fulliron.Alchemy
{
    public class LocomotionSettings : MonoBehaviour
    {
        [Header("Provedores")]
        [SerializeField] Behaviour teleportProvider;
        [SerializeField] Behaviour continuousMoveProvider;
        [SerializeField] Behaviour continuousTurnProvider;
        [SerializeField] Behaviour snapTurnProvider;

        const string PrefKey = "fulliron.locomotion.teleport.v2";

        [Header("Controle")]
        [SerializeField] SimpleButton modeButton;
        [SerializeField] bool startInTeleport;
        [SerializeField] bool allowSnapTurn;

        [Header("Alcance de pega")]
        [SerializeField, Min(0.5f)] float maxGrabDistance = 2.5f;

        public bool IsTeleport { get; private set; }

        void Awake()
        {
            if (modeButton != null)
                modeButton.OnPressed.AddListener(ToggleMode);

            ConfigureRightStickTurn();

            bool teleport = PlayerPrefs.GetInt(PrefKey, startInTeleport ? 1 : 0) == 1;
            SetTeleport(teleport);
        }

        void Start()
        {
            ConfigureInteractionRange();
            ApplyPhysicalRelease();
        }

        void OnDestroy()
        {
            if (modeButton != null)
                modeButton.OnPressed.RemoveListener(ToggleMode);
        }

        public void ToggleMode()
        {
            SetTeleport(!IsTeleport);
        }

        public void SetTeleport(bool teleport)
        {
            IsTeleport = teleport;

            if (teleportProvider != null)
                teleportProvider.enabled = teleport;
            if (continuousMoveProvider != null)
                continuousMoveProvider.enabled = !teleport;

            bool useSnapTurn = allowSnapTurn || continuousTurnProvider == null;
            if (continuousTurnProvider != null)
                continuousTurnProvider.enabled = !useSnapTurn;
            if (snapTurnProvider != null)
                snapTurnProvider.enabled = useSnapTurn;

            PlayerPrefs.SetInt(PrefKey, teleport ? 1 : 0);
            PlayerPrefs.Save();

            PrototypeLog.Log("Locomoção: " + (teleport ? "teleporte" : "movimento contínuo") + ".");
        }

        public void SetSnapTurn(bool enabled)
        {
            allowSnapTurn = enabled;

            if (snapTurnProvider != null)
                snapTurnProvider.enabled = enabled;
            if (continuousTurnProvider != null)
                continuousTurnProvider.enabled = !enabled;
        }

        void ConfigureRightStickTurn()
        {
            if (continuousMoveProvider is ContinuousMoveProvider move)
                move.rightHandMoveInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;

            if (!(continuousTurnProvider is ContinuousTurnProvider turn))
                return;

            var rightTurn = new XRInputValueReader<Vector2>("Fulliron Right Hand Turn",
                XRInputValueReader.InputSourceMode.InputAction);
            rightTurn.inputAction.AddBinding("<XRController>{RightHand}/{Primary2DAxis}");
            rightTurn.EnableDirectActionIfModeUsed();
            turn.rightHandTurnInput = rightTurn;

            turn.leftHandTurnInput = new XRInputValueReader<Vector2>("Fulliron Left Hand Turn",
                XRInputValueReader.InputSourceMode.Unused);
        }

        void ConfigureInteractionRange()
        {
            var origin = Object.FindAnyObjectByType<XROrigin>();
            if (origin == null)
                return;

            var interactors = origin.GetComponentsInChildren<NearFarInteractor>(true);
            for (int i = 0; i < interactors.Length; i++)
            {
                var interactor = interactors[i];
                if (interactor == null)
                    continue;

                interactor.farAttachMode = InteractorFarAttachMode.Near;

                if (interactor.interactionAttachController is InteractionAttachController attach)
                    attach.useManipulationInput = false;

                if (interactor.farInteractionCaster is CurveInteractionCaster caster)
                    caster.castDistance = maxGrabDistance;

                var visuals = interactor.GetComponentsInChildren<CurveVisualController>(true);
                for (int j = 0; j < visuals.Length; j++)
                {
                    if (visuals[j] != null)
                        visuals[j].maxVisualCurveDistance = maxGrabDistance;
                }
            }
        }

        void ApplyPhysicalRelease()
        {
            var grabs = Object.FindObjectsByType<XRGrabInteractable>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int i = 0; i < grabs.Length; i++)
            {
                var grab = grabs[i];
                if (grab == null || IsControl(grab))
                    continue;

                if (grab.GetComponent<PhysicalOnRelease>() == null)
                    grab.gameObject.AddComponent<PhysicalOnRelease>();
            }
        }

        static bool IsControl(XRGrabInteractable grab)
        {
            return grab.GetComponent<StationLever>() != null
                || grab.GetComponent<PumpHandle>() != null
                || grab.GetComponent<CrankWheel>() != null;
        }
    }
}
