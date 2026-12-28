using UnityEditor;
using UnityEngine;

namespace GTM
{
    // adds the trigger and grip axes to the input manager the first time the project opens
    [InitializeOnLoad]
    public static class GTMInputSetup
    {
        static GTMInputSetup()
        {
            Add("GTM LTrigger", 8);
            Add("GTM RTrigger", 9);
            Add("GTM LGrip", 10);
            Add("GTM RGrip", 11);
        }

        static void Add(string name, int axis)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (assets == null || assets.Length == 0)
            {
                return;
            }
            SerializedObject manager = new SerializedObject(assets[0]);
            SerializedProperty axes = manager.FindProperty("m_Axes");
            for (int i = 0; i < axes.arraySize; i++)
            {
                if (axes.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name").stringValue == name)
                {
                    return;
                }
            }
            axes.arraySize++;
            SerializedProperty p = axes.GetArrayElementAtIndex(axes.arraySize - 1);
            p.FindPropertyRelative("m_Name").stringValue = name;
            p.FindPropertyRelative("descriptiveName").stringValue = "";
            p.FindPropertyRelative("descriptiveNegativeName").stringValue = "";
            p.FindPropertyRelative("negativeButton").stringValue = "";
            p.FindPropertyRelative("positiveButton").stringValue = "";
            p.FindPropertyRelative("altNegativeButton").stringValue = "";
            p.FindPropertyRelative("altPositiveButton").stringValue = "";
            p.FindPropertyRelative("gravity").floatValue = 0f;
            p.FindPropertyRelative("dead").floatValue = 0.19f;
            p.FindPropertyRelative("sensitivity").floatValue = 1f;
            p.FindPropertyRelative("snap").boolValue = false;
            p.FindPropertyRelative("invert").boolValue = false;
            p.FindPropertyRelative("type").intValue = 2;
            p.FindPropertyRelative("axis").intValue = axis;
            p.FindPropertyRelative("joyNum").intValue = 0;
            manager.ApplyModifiedProperties();
        }
    }
}
