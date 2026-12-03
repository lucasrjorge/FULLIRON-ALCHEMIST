using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Fulliron.Alchemy
{
    public static class HapticFeedback
    {
        public static void Pulse(IXRInteractor interactor, float amplitude = 0.3f, float duration = 0.05f)
        {
            if (interactor is XRBaseControllerInteractor controller)
                controller.SendHapticImpulse(Mathf.Clamp01(amplitude), Mathf.Max(0f, duration));
        }

        public static void Pulse(SelectEnterEventArgs args, float amplitude = 0.3f, float duration = 0.05f)
        {
            if (args != null)
                Pulse(args.interactorObject, amplitude, duration);
        }

        public static void Pulse(ActivateEventArgs args, float amplitude = 0.4f, float duration = 0.06f)
        {
            if (args != null)
                Pulse(args.interactorObject, amplitude, duration);
        }
    }
}
