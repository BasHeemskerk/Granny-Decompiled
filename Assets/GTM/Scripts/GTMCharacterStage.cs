using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace GTM
{
    public class GTMStageButton : MonoBehaviour
    {
        public Action onClick;
        public Renderer view;
        public Color baseColor = Color.white;
        public bool selected;
        public bool hovered;

        void Update()
        {
            if (view == null)
            {
                return;
            }
            Color c = baseColor;
            if (selected)
            {
                c = Color.Lerp(baseColor, new Color(0.6f, 1f, 0.3f), 0.8f);
            }
            if (hovered)
            {
                c = Color.Lerp(c, Color.white, 0.5f);
            }
            view.material.color = c;
        }
    }

    // A little room where you walk up to a pedestal and point at the character you want.
    public class GTMCharacterStage : MonoBehaviour
    {
        static GTMCharacterStage current;

        Camera cam;
        LineRenderer laser;
        GTMStageButton hover;
        readonly List<GTMStageButton> pedestals = new List<GTMStageButton>();
        readonly List<GTMStageButton> swatches = new List<GTMStageButton>();
        readonly List<GTMAvatar> previews = new List<GTMAvatar>();
        readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        bool triggerWasDown;

        public static void Open()
        {
            if (current != null)
            {
                return;
            }
            GameObject go = new GameObject("GTM Character Stage");
            go.transform.position = new Vector3(0f, -400f, 0f);
            current = go.AddComponent<GTMCharacterStage>();
        }

        void Awake()
        {
            foreach (Canvas c in FindObjectsOfType<Canvas>())
            {
                if (c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    c.enabled = false;
                    hiddenCanvases.Add(c);
                }
            }

            GameObject camGo = new GameObject("Stage Camera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.07f, 0.1f);
            cam.depth = 100f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;

            BuildRoom();
            BuildPedestals();
            BuildSwatches();
            BuildPlayButton();
            BuildLaser();
        }

        // ---------------------------------------------------------------- building

        static Material Flat(Color c)
        {
            Material m = new Material(Shader.Find("Sprites/Default"));
            m.color = c;
            return m;
        }

        GameObject Prim(PrimitiveType type, Vector3 pos, Vector3 scale, Color color, string name)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Flat(color);
            return go;
        }

        TextMesh Label(string text, Vector3 pos, float size, Color color)
        {
            GameObject go = new GameObject("Label " + text);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = text;
            tm.characterSize = size;
            tm.fontSize = 64;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = color;
            return tm;
        }

        void BuildRoom()
        {
            GameObject floor = Prim(PrimitiveType.Cube, new Vector3(0f, -0.1f, 2f), new Vector3(9f, 0.2f, 9f), new Color(0.16f, 0.16f, 0.2f), "Floor");
            Destroy(floor.GetComponent<Collider>());
            Label("Pick your character", new Vector3(0f, 3.1f, 3.5f), 0.06f, Color.white);
        }

        void BuildPedestals()
        {
            string selected = GTMCharacters.SelectedId;
            for (int i = 0; i < GTMCharacters.Ids.Length; i++)
            {
                string id = GTMCharacters.Ids[i];
                float angle = (i - 1) * 34f * Mathf.Deg2Rad;
                Vector3 spot = new Vector3(Mathf.Sin(angle) * 2.6f, 0f, Mathf.Cos(angle) * 2.6f);
                Quaternion face = Quaternion.LookRotation(new Vector3(-spot.x, 0f, -spot.z));

                GameObject ped = Prim(PrimitiveType.Cylinder, spot + Vector3.up * 0.4f, new Vector3(0.9f, 0.4f, 0.9f), new Color(0.3f, 0.3f, 0.36f), "Pedestal " + id);
                GTMStageButton b = ped.AddComponent<GTMStageButton>();
                b.view = ped.GetComponent<Renderer>();
                b.baseColor = new Color(0.3f, 0.3f, 0.36f);
                b.selected = id == selected;
                string captured = id;
                b.onClick = delegate { Choose(captured); };
                pedestals.Add(b);

                AvatarInfo info = GTMCharacters.LoadInfo(id);
                if (info != null)
                {
                    BuildPreview(id, info, spot, face);
                    Label(info.displayName, spot + new Vector3(0f, 2.05f, 0f), 0.045f, Color.white).transform.rotation = Quaternion.LookRotation(new Vector3(spot.x, 0f, spot.z));
                }
            }
        }

        void BuildPreview(string id, AvatarInfo info, Vector3 spot, Quaternion face)
        {
            GTMAvatar avatar = GTMAvatar.Create(id, 1f);
            if (avatar == null)
            {
                return;
            }
            float drop = Mathf.Max(0.3f, -Mathf.Min(info.wristL.y, info.wristR.y));
            float size = Mathf.Min(0.7f, 0.55f / drop);
            avatar.size = size;

            GameObject holder = new GameObject("Preview " + id);
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = spot + new Vector3(0f, 0.8f + drop * size + 0.08f, 0f);
            holder.transform.localRotation = face;
            avatar.transform.SetParent(holder.transform, false);

            Transform head = new GameObject("head").transform;
            Transform left = new GameObject("left").transform;
            Transform right = new GameObject("right").transform;
            head.SetParent(holder.transform, false);
            left.SetParent(holder.transform, false);
            right.SetParent(holder.transform, false);

            // hands sit where the model has them, in the pose they were baked in
            left.localPosition = info.wristL * size;
            right.localPosition = info.wristR * size;
            left.localRotation = info.handRestL;
            right.localRotation = info.handRestR;
            avatar.wristOffset = Vector3.zero;
            avatar.headTarget = head;
            avatar.leftTarget = left;
            avatar.rightTarget = right;
            previews.Add(avatar);
        }

        void BuildSwatches()
        {
            int selected = GTMCharacters.SelectedColor;
            for (int i = 0; i < GTMCharacters.Palette.Length; i++)
            {
                Vector3 pos = new Vector3((i - 2.5f) * 0.28f, 0.45f, 1.6f);
                GameObject s = Prim(PrimitiveType.Sphere, pos, Vector3.one * 0.2f, GTMCharacters.Palette[i], "Colour " + i);
                GTMStageButton b = s.AddComponent<GTMStageButton>();
                b.view = s.GetComponent<Renderer>();
                b.baseColor = GTMCharacters.Palette[i];
                b.selected = i == selected;
                int captured = i;
                b.onClick = delegate { PickColor(captured); };
                swatches.Add(b);
            }
            Label("Fur colour", new Vector3(0f, 0.82f, 1.6f), 0.03f, new Color(0.8f, 0.8f, 0.8f));
        }

        void BuildPlayButton()
        {
            GameObject btn = Prim(PrimitiveType.Cube, new Vector3(0f, 2.5f, 3.4f), new Vector3(1.4f, 0.4f, 0.1f), new Color(0.2f, 0.55f, 0.25f), "Play");
            GTMStageButton b = btn.AddComponent<GTMStageButton>();
            b.view = btn.GetComponent<Renderer>();
            b.baseColor = new Color(0.2f, 0.55f, 0.25f);
            b.onClick = Close;
            Label("PLAY", new Vector3(0f, 2.5f, 3.33f), 0.05f, Color.white);
        }

        void BuildLaser()
        {
            GameObject go = new GameObject("Laser");
            go.transform.SetParent(transform, false);
            laser = go.AddComponent<LineRenderer>();
            laser.positionCount = 2;
            laser.startWidth = 0.008f;
            laser.endWidth = 0.004f;
            laser.sharedMaterial = Flat(new Color(1f, 1f, 1f, 0.8f));
            laser.useWorldSpace = true;
            laser.enabled = false;
        }

        // ---------------------------------------------------------------- choosing

        void Choose(string id)
        {
            GTMCharacters.SelectedId = id;
            for (int i = 0; i < pedestals.Count; i++)
            {
                pedestals[i].selected = GTMCharacters.Ids[i] == id;
            }
        }

        void PickColor(int index)
        {
            GTMCharacters.SelectedColor = index;
            for (int i = 0; i < swatches.Count; i++)
            {
                swatches[i].selected = i == index;
            }
            foreach (GTMAvatar a in previews)
            {
                a.SetColor(GTMCharacters.Palette[index]);
            }
        }

        public void Close()
        {
            foreach (Canvas c in hiddenCanvases)
            {
                if (c != null)
                {
                    c.enabled = true;
                }
            }
            current = null;
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- pointing

        void Update()
        {
            Ray ray;
            bool click;
            bool haveRay = GetRay(out ray, out click);

            GTMStageButton hit = null;
            RaycastHit info;
            float reach = 8f;
            if (haveRay && Physics.Raycast(ray, out info, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                hit = info.collider.GetComponent<GTMStageButton>();
                reach = info.distance;
            }

            if (hover != null && hover != hit)
            {
                hover.hovered = false;
            }
            hover = hit;
            if (hover != null)
            {
                hover.hovered = true;
                if (click && hover.onClick != null)
                {
                    Action act = hover.onClick;
                    act();
                    if (this == null || current != this)
                    {
                        return;
                    }
                }
            }

            laser.enabled = haveRay && GTMInput.VRActive;
            if (laser.enabled)
            {
                laser.SetPosition(0, ray.origin);
                laser.SetPosition(1, ray.origin + ray.direction * reach);
            }

            // slow turntable on whatever you point at
            for (int i = 0; i < previews.Count; i++)
            {
                Transform holder = previews[i].transform.parent;
                bool over = hover == pedestals[i];
                holder.Rotate(0f, over ? 40f * Time.deltaTime : 0f, 0f, Space.Self);
            }
        }

        bool GetRay(out Ray ray, out bool click)
        {
            click = false;
            Vector3 pos;
            Quaternion rot;
            if (GTMInput.TryPose(XRNode.RightHand, cam.transform.parent, out pos, out rot))
            {
                ray = new Ray(pos, rot * Vector3.forward);
                bool down = GTMInput.Trigger(true) > 0.6f;
                click = down && !triggerWasDown;
                triggerWasDown = down;
                return true;
            }
            ray = cam.ScreenPointToRay(Input.mousePosition);
            click = Input.GetMouseButtonDown(0);
            return true;
        }
    }
}
