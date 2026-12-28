using System;
using System.IO;
using UnityEngine;

namespace GTM
{
    [Serializable]
    public class PieceInfo
    {
        public string part;
        public string mesh;
        public string tex;
        public float[] tint;
        public bool colorable;
    }

    [Serializable]
    public class AvatarInfo
    {
        public string id;
        public string displayName;
        public Vector3 shoulderL;
        public Vector3 shoulderR;
        public Vector3 wristL;
        public Vector3 wristR;
        public Quaternion handRestL;
        public Quaternion handRestR;
        public float armLenL;
        public float armLenR;
        public PieceInfo[] pieces;
    }

    // list of playable characters, the saved choice and the loading of their meshes
    public static class GTMCharacters
    {
        public static readonly string[] Ids = { "GorillaTag", "AnimalCompany", "Gilla" };

        public static readonly Color[] Palette =
        {
            new Color(0.93f, 0.45f, 0.08f),
            new Color(0.85f, 0.15f, 0.15f),
            new Color(0.95f, 0.8f, 0.15f),
            new Color(0.2f, 0.6f, 0.9f),
            new Color(0.55f, 0.3f, 0.8f),
            new Color(0.75f, 0.75f, 0.75f)
        };

        const string CharacterKey = "GTM.Character";
        const string ColorKey = "GTM.Color";
        const string Root = "GTM/Characters/";

        public static string SelectedId
        {
            get { return PlayerPrefs.GetString(CharacterKey, Ids[0]); }
            set { PlayerPrefs.SetString(CharacterKey, value); PlayerPrefs.Save(); }
        }

        public static int SelectedColor
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(ColorKey, 0), 0, Palette.Length - 1); }
            set { PlayerPrefs.SetInt(ColorKey, value); PlayerPrefs.Save(); }
        }

        public static Color SelectedTint
        {
            get { return Palette[SelectedColor]; }
        }

        public static AvatarInfo LoadInfo(string id)
        {
            TextAsset json = Resources.Load<TextAsset>(Root + id + "/info");
            if (json == null)
            {
                Debug.LogWarning("GTM: no character called " + id);
                return null;
            }
            return JsonUtility.FromJson<AvatarInfo>(json.text);
        }

        public static Mesh LoadMesh(string id, string name)
        {
            TextAsset raw = Resources.Load<TextAsset>(Root + id + "/" + name);
            if (raw == null)
            {
                return null;
            }
            using (BinaryReader r = new BinaryReader(new MemoryStream(raw.bytes)))
            {
                r.ReadBytes(4);
                int vertexCount = r.ReadInt32();
                int indexCount = r.ReadInt32();
                Vector3[] verts = ReadVectors(r, vertexCount);
                Vector3[] normals = ReadVectors(r, vertexCount);
                Vector2[] uvs = new Vector2[vertexCount];
                for (int i = 0; i < vertexCount; i++)
                {
                    uvs[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                }
                int[] tris = new int[indexCount];
                for (int i = 0; i < indexCount; i++)
                {
                    tris[i] = r.ReadInt32();
                }
                Mesh mesh = new Mesh();
                mesh.name = name;
                mesh.vertices = verts;
                mesh.normals = normals;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        static Vector3[] ReadVectors(BinaryReader r, int count)
        {
            Vector3[] v = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            }
            return v;
        }

        public static Texture2D LoadTexture(string id, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            return Resources.Load<Texture2D>(Root + id + "/" + name);
        }

        static Shader furShader;

        public static Material MakeMaterial(Texture2D tex, Color tint)
        {
            if (furShader == null)
            {
                furShader = Shader.Find("GTM/Fur Character");
                if (furShader == null)
                {
                    furShader = Shader.Find("Sprites/Default");
                }
            }
            Material m = new Material(furShader);
            if (tex != null)
            {
                m.mainTexture = tex;
            }
            m.color = tint;
            return m;
        }
    }
}
