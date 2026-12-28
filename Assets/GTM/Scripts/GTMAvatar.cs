using System.Collections.Generic;
using UnityEngine;

namespace GTM
{
    // Rigid head and body with stretchy arms. The arms are stretched from the
    // shoulder to wherever the hand is, so the reach can be as long as you like.
    public class GTMAvatar : MonoBehaviour
    {
        public Transform headTarget;
        public Transform leftTarget;
        public Transform rightTarget;
        public float size = 1f;
        public Vector3 wristOffset = new Vector3(0f, 0f, -0.05f);
        public float bodyTurnSpeed = 6f;

        AvatarInfo info;
        Transform head, body, armL, armR, handL, handR;
        readonly List<Renderer> tintable = new List<Renderer>();
        float yaw;
        bool placed;

        public string CharacterId
        {
            get { return info == null ? null : info.id; }
        }

        public AvatarInfo Info
        {
            get { return info; }
        }

        public static GTMAvatar Create(string id, float size)
        {
            AvatarInfo data = GTMCharacters.LoadInfo(id);
            if (data == null)
            {
                return null;
            }
            GameObject go = new GameObject("Avatar " + id);
            GTMAvatar a = go.AddComponent<GTMAvatar>();
            a.size = size;
            a.Build(data);
            return a;
        }

        void Build(AvatarInfo data)
        {
            info = data;
            head = Part("Head");
            body = Part("Body");
            armL = Part("ArmL");
            armR = Part("ArmR");
            handL = Part("HandL");
            handR = Part("HandR");

            foreach (PieceInfo piece in info.pieces)
            {
                Mesh mesh = GTMCharacters.LoadMesh(info.id, piece.mesh);
                if (mesh == null)
                {
                    continue;
                }
                Transform parent = PartByName(piece.part);
                GameObject go = new GameObject(piece.mesh);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                Color tint = new Color(piece.tint[0], piece.tint[1], piece.tint[2], 1f);
                mr.sharedMaterial = GTMCharacters.MakeMaterial(GTMCharacters.LoadTexture(info.id, piece.tex), tint);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (piece.colorable)
                {
                    tintable.Add(mr);
                }
            }
            SetColor(GTMCharacters.SelectedTint);
        }

        Transform Part(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.transform;
        }

        Transform PartByName(string name)
        {
            switch (name)
            {
                case "head": return head;
                case "body": return body;
                case "armL": return armL;
                case "armR": return armR;
                case "handL": return handL;
                default: return handR;
            }
        }

        public void SetColor(Color c)
        {
            foreach (Renderer r in tintable)
            {
                r.sharedMaterial.color = c;
            }
        }

        public void SetHeadVisible(bool visible)
        {
            foreach (Renderer r in head.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = visible;
            }
        }

        public void SetLayer(int layer)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = layer;
            }
        }

        void LateUpdate()
        {
            if (info == null || headTarget == null || leftTarget == null || rightTarget == null)
            {
                return;
            }

            head.SetPositionAndRotation(headTarget.position, headTarget.rotation);
            head.localScale = Vector3.one * size;

            Vector3 flat = Vector3.ProjectOnPlane(headTarget.forward, Vector3.up);
            if (flat.sqrMagnitude < 0.05f)
            {
                flat = Vector3.ProjectOnPlane(headTarget.up, Vector3.up);
            }
            if (flat.sqrMagnitude > 0.0001f)
            {
                float want = Quaternion.LookRotation(flat, Vector3.up).eulerAngles.y;
                yaw = placed ? Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-bodyTurnSpeed * Time.deltaTime)) : want;
                placed = true;
            }
            body.SetPositionAndRotation(headTarget.position, Quaternion.Euler(0f, yaw, 0f));
            body.localScale = Vector3.one * size;

            PoseArm(armL, handL, leftTarget, info.shoulderL, info.armLenL);
            PoseArm(armR, handR, rightTarget, info.shoulderR, info.armLenR);
        }

        void PoseArm(Transform arm, Transform hand, Transform target, Vector3 shoulderLocal, float restLength)
        {
            Vector3 wrist = target.TransformPoint(wristOffset);
            hand.SetPositionAndRotation(wrist, target.rotation);
            hand.localScale = Vector3.one * size;

            Vector3 shoulder = body.TransformPoint(shoulderLocal);
            Vector3 toHand = wrist - shoulder;
            float len = toHand.magnitude;
            if (len < 0.001f)
            {
                return;
            }
            Vector3 dir = toHand / len;
            Vector3 hint = Mathf.Abs(Vector3.Dot(dir, body.forward)) > 0.9f ? body.up : body.forward;
            arm.SetPositionAndRotation(shoulder, Quaternion.LookRotation(dir, hint));
            float stretch = len / (restLength * size);
            arm.localScale = new Vector3(size, size, size * stretch);
        }
    }
}
