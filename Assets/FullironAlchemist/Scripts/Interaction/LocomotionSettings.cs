using UnityEngine;

namespace Fulliron.Alchemy
{
    public class LocomotionSettings : MonoBehaviour
    {
        [Header("Provedores")]
        [SerializeField] Behaviour teleportProvider;
        [SerializeField] Behaviour continuousMoveProvider;
        [SerializeField] Behaviour continuousTurnProvider;
        [SerializeField] Behaviour snapTurnProvider;

        const string PrefKey = "fulliron.locomotion.teleport";

        [Header("Controle")]
        [SerializeField] SimpleButton modeButton;
        [SerializeField] bool startInTeleport = true;

        public bool IsTeleport { get; private set; }

        void Awake()
        {
            if (modeButton != null)
                modeButton.OnPressed.AddListener(ToggleMode);

            bool teleport = PlayerPrefs.GetInt(PrefKey, startInTeleport ? 1 : 0) == 1;
            SetTeleport(teleport);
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
            if (continuousTurnProvider != null)
                continuousTurnProvider.enabled = false;
            if (snapTurnProvider != null)
                snapTurnProvider.enabled = true;

            PlayerPrefs.SetInt(PrefKey, teleport ? 1 : 0);
            PlayerPrefs.Save();

            PrototypeLog.Log("Locomoção: " + (teleport ? "teleporte" : "movimento contínuo") + ".");
        }

        public void SetSnapTurn(bool enabled)
        {
            if (snapTurnProvider != null)
                snapTurnProvider.enabled = enabled;
            if (continuousTurnProvider != null)
                continuousTurnProvider.enabled = !enabled;
        }
    }
}
