using System.IO;
using UnityEditor;
using UnityEditorInternal.VR;
using UnityEngine.Rendering;

namespace GTM
{
    public static class GTMQuestBuild
    {
        [MenuItem("GTM/1 Set up for Quest")]
        public static void Setup()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.granny.gtm");
            PlayerSettings.productName = "Granny GTM";
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel21;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new GraphicsDeviceType[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.virtualRealitySupported = true;
            VREditor.SetVREnabledDevicesOnTargetGroup(BuildTargetGroup.Android, new string[] { "Oculus" });
            AssetDatabase.SaveAssets();
        }

        [MenuItem("GTM/2 Build Quest APK")]
        public static void Build()
        {
            Setup();
            string[] scenes = new string[EditorBuildSettings.scenes.Length];
            for (int i = 0; i < scenes.Length; i++)
            {
                scenes[i] = EditorBuildSettings.scenes[i].path;
            }
            Directory.CreateDirectory("Builds");
            BuildPipeline.BuildPlayer(scenes, "Builds/GrannyGTM.apk", BuildTarget.Android, BuildOptions.None);
        }
    }
}
