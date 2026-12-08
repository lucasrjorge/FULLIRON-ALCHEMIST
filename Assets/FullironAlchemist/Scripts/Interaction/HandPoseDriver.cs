using UnityEngine;
using UnityEngine.XR;

namespace Fulliron.Alchemy
{
    public class HandPoseDriver : MonoBehaviour
    {
        [System.Serializable]
        public class Joint
        {
            public Transform target;
            public Vector3 restEuler;
            public float maxAngle;
        }

        [SerializeField] XRNode node = XRNode.RightHand;
        [SerializeField] Joint[] joints = new Joint[0];
        [SerializeField, Min(0.1f)] float smoothing = 14f;
        [SerializeField] bool previewGrip;
        [SerializeField, Range(0f, 1f)] float previewValue;

        InputDevice device;
        float grip;

        public void Configure(XRNode hand) { node = hand; }

        public void AddJoint(Transform target, float maxAngle)
        {
            if (target == null)
                return;
            var list = new Joint[joints.Length + 1];
            joints.CopyTo(list, 0);
            list[joints.Length] = new Joint
            {
                target = target,
                restEuler = target.localEulerAngles,
                maxAngle = maxAngle
            };
            joints = list;
        }

        public void SetPreview(float value)
        {
            previewGrip = true;
            previewValue = Mathf.Clamp01(value);
        }

        public void ClearPreview() { previewGrip = false; }

        void Update()
        {
            float target = 0f;
            if (previewGrip)
            {
                target = previewValue;
            }
            else
            {
                if (!device.isValid)
                    device = InputDevices.GetDeviceAtXRNode(node);
                if (device.isValid)
                    device.TryGetFeatureValue(CommonUsages.grip, out target);
            }

            grip = Mathf.Lerp(grip, Mathf.Clamp01(target), Time.deltaTime * smoothing);
            Apply(grip);
        }

        void Apply(float value)
        {
            for (int i = 0; i < joints.Length; i++)
            {
                var joint = joints[i];
                if (joint == null || joint.target == null)
                    continue;
                var euler = joint.restEuler;
                euler.x += value * joint.maxAngle;
                joint.target.localRotation = Quaternion.Euler(euler);
            }
        }
    }
}
