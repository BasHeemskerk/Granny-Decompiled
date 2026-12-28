using System;
using UnityEngine;
using UnityEngine.XR;

namespace GTM
{
    public static class GTMInput
    {
        public static bool VRActive
        {
            get { return XRSettings.enabled && XRSettings.isDeviceActive; }
        }

        // pose of a tracked hand in world space, relative to the camera rig origin
        public static bool TryPose(XRNode node, Transform origin, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;
            if (!VRActive)
            {
                return false;
            }
            Vector3 localPos = InputTracking.GetLocalPosition(node);
            Quaternion localRot = InputTracking.GetLocalRotation(node);
            if (origin != null)
            {
                pos = origin.TransformPoint(localPos);
                rot = origin.rotation * localRot;
            }
            else
            {
                pos = localPos;
                rot = localRot;
            }
            return true;
        }

        public static float Trigger(bool right)
        {
            try
            {
                return Input.GetAxis(right ? "GTM RTrigger" : "GTM LTrigger");
            }
            catch (ArgumentException)
            {
                return Input.GetKey(right ? KeyCode.JoystickButton15 : KeyCode.JoystickButton14) ? 1f : 0f;
            }
        }

        public static float Grip(bool right)
        {
            try
            {
                return Input.GetAxis(right ? "GTM RGrip" : "GTM LGrip");
            }
            catch (ArgumentException)
            {
                return 0f;
            }
        }
    }
}
