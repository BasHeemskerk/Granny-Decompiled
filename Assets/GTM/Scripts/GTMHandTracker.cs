using UnityEngine;
using UnityEngine.XR;

namespace GTM
{
    // keeps two transforms on the controllers; without a headset they just hang in front of the camera
    public class GTMHandTracker : MonoBehaviour
    {
        public Transform head;
        public Transform left;
        public Transform right;

        public static GTMHandTracker Create(Transform head)
        {
            GameObject go = new GameObject("Hand Tracker");
            GTMHandTracker t = go.AddComponent<GTMHandTracker>();
            t.head = head;
            t.left = new GameObject("Left Hand Target").transform;
            t.right = new GameObject("Right Hand Target").transform;
            t.left.SetParent(go.transform, false);
            t.right.SetParent(go.transform, false);
            t.Refresh();
            return t;
        }

        void Update()
        {
            Refresh();
        }

        void Refresh()
        {
            if (head == null)
            {
                return;
            }
            Place(left, XRNode.LeftHand, -1f);
            Place(right, XRNode.RightHand, 1f);
        }

        void Place(Transform t, XRNode node, float side)
        {
            Vector3 pos;
            Quaternion rot;
            if (GTMInput.TryPose(node, head.parent, out pos, out rot))
            {
                t.SetPositionAndRotation(pos, rot);
                return;
            }
            Quaternion yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            t.position = head.position + yaw * new Vector3(0.3f * side, -0.45f, 0.35f);
            t.rotation = yaw * Quaternion.Euler(50f, 0f, 0f);
        }
    }
}
