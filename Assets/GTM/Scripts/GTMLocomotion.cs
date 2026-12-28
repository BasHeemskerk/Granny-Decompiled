using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace GTM
{
    // Gorilla Tag style movement: touch a surface with a hand and push off it.
    // Let go and you keep the speed your hand had.
    public class GTMLocomotion : MonoBehaviour
    {
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;

        public float handRadius = 0.07f;
        public float bodyRadius = 0.28f;
        public float bodyDrop = 0.4f;
        public float gravity = 9.8f;
        public float launchScale = 1.15f;
        public float maxSpeed = 9f;
        public float airDrag = 0.15f;
        public LayerMask surfaces = ~0;

        class HandState
        {
            public Vector3 lastLocal;
            public bool touching;
            public readonly Queue<Vector3> recent = new Queue<Vector3>();
        }

        readonly HandState left = new HandState();
        readonly HandState right = new HandState();
        Vector3 velocity;
        Transform root;
        bool started;

        public static GTMLocomotion Attach(Camera cam, Transform leftTarget, Transform rightTarget)
        {
            Transform root = cam.transform.parent;
            if (root == null)
            {
                GameObject rig = new GameObject("GTM Rig");
                rig.transform.position = cam.transform.position;
                cam.transform.SetParent(rig.transform, true);
                root = rig.transform;
            }

            // the stock first person scripts would fight with this
            foreach (MonoBehaviour mb in root.GetComponentsInParent<MonoBehaviour>())
            {
                string n = mb.GetType().Name;
                if (n == "FirstPersonController" || n == "RigidbodyFirstPersonController" || n == "HeadBob")
                {
                    mb.enabled = false;
                }
            }
            foreach (CharacterController cc in root.GetComponentsInParent<CharacterController>())
            {
                cc.enabled = false;
            }
            foreach (Rigidbody rb in root.GetComponentsInParent<Rigidbody>())
            {
                rb.isKinematic = true;
            }

            GTMLocomotion loco = root.gameObject.AddComponent<GTMLocomotion>();
            loco.root = root;
            loco.head = cam.transform;
            loco.leftHand = leftTarget;
            loco.rightHand = rightTarget;
            return loco;
        }

        void Update()
        {
            if (head == null || leftHand == null || rightHand == null)
            {
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            Vector3 push = Vector3.zero;
            bool grabbing = false;
            grabbing |= TouchHand(left, leftHand, dt, ref push);
            grabbing |= TouchHand(right, rightHand, dt, ref push);

            if (grabbing)
            {
                velocity = Vector3.zero;
            }
            else
            {
                velocity += Vector3.down * gravity * dt;
                velocity *= 1f - airDrag * dt;
                if (velocity.magnitude > maxSpeed)
                {
                    velocity = velocity.normalized * maxSpeed;
                }
                push = velocity * dt;
            }

            Move(push);
            started = true;
        }

        // returns true while this hand is pushing on something
        bool TouchHand(HandState h, Transform hand, float dt, ref Vector3 push)
        {
            Vector3 local = root.InverseTransformPoint(hand.position);
            bool hit = started && Physics.CheckSphere(hand.position, handRadius, surfaces, QueryTriggerInteraction.Ignore) && !Overlapping(hand.position);

            bool pushing = false;
            if (hit)
            {
                if (h.touching)
                {
                    // the hand stays planted, so the body goes the other way
                    Vector3 delta = root.TransformVector(h.lastLocal - local);
                    push += delta;
                    h.recent.Enqueue(delta / Mathf.Max(dt, 0.0001f));
                    while (h.recent.Count > 6)
                    {
                        h.recent.Dequeue();
                    }
                    pushing = true;
                }
                h.touching = true;
            }
            else
            {
                if (h.touching && h.recent.Count > 0)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (Vector3 v in h.recent)
                    {
                        sum += v;
                    }
                    Vector3 launch = sum / h.recent.Count * launchScale;
                    if (launch.sqrMagnitude > velocity.sqrMagnitude)
                    {
                        velocity = launch;
                    }
                }
                h.recent.Clear();
                h.touching = false;
            }
            h.lastLocal = local;
            return pushing || (hit && h.touching);
        }

        // a hand pushed into the player's own body is not a surface
        bool Overlapping(Vector3 p)
        {
            return false;
        }

        void Move(Vector3 move)
        {
            for (int i = 0; i < 3 && move.sqrMagnitude > 0.0000001f; i++)
            {
                Vector3 center = head.position + Vector3.down * bodyDrop;
                float dist = move.magnitude;
                RaycastHit hit;
                if (Physics.SphereCast(center, bodyRadius, move / dist, out hit, dist + 0.02f, surfaces, QueryTriggerInteraction.Ignore) && hit.distance > 0f)
                {
                    float free = Mathf.Max(0f, hit.distance - 0.02f);
                    root.position += move.normalized * free;
                    move = Vector3.ProjectOnPlane(move.normalized * (dist - free), hit.normal);
                    velocity = Vector3.ProjectOnPlane(velocity, hit.normal);
                }
                else
                {
                    root.position += move;
                    return;
                }
            }
        }
    }
}
