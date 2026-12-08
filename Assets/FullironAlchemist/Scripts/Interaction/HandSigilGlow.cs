using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Fulliron.Alchemy
{
    public class HandSigilGlow : MonoBehaviour
    {
        [SerializeField] XRNode node = XRNode.RightHand;
        [SerializeField] float pulseSpeed = 1.6f;
        [SerializeField, Range(0f, 0.5f)] float pulseAmount = 0.12f;
        [SerializeField] float gripBoost = 0.7f;

        readonly List<Material> sigilMaterials = new List<Material>();
        readonly List<float> baseStrengths = new List<float>();
        InputDevice device;

        public void Configure(XRNode hand) { node = hand; }

        void Awake()
        {
            CacheMaterials();
        }

        void CacheMaterials()
        {
            sigilMaterials.Clear();
            baseStrengths.Clear();
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.materials)
                {
                    if (material == null || !material.HasProperty("_EmissionStrength"))
                        continue;
                    if (!material.name.Contains("Sigilo"))
                        continue;
                    sigilMaterials.Add(material);
                    baseStrengths.Add(material.GetFloat("_EmissionStrength"));
                }
            }
        }

        void Update()
        {
            if (sigilMaterials.Count == 0)
                return;

            if (!device.isValid)
                device = InputDevices.GetDeviceAtXRNode(node);
            float grip = 0f;
            if (device.isValid)
                device.TryGetFeatureValue(CommonUsages.grip, out grip);

            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            for (int i = 0; i < sigilMaterials.Count; i++)
            {
                float strength = baseStrengths[i] * pulse + grip * gripBoost;
                sigilMaterials[i].SetFloat("_EmissionStrength", strength);
            }
        }
    }
}
