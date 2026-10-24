using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// NavMesh agent types kept in ProjectSettings/NavMeshAreas.asset. The default Humanoid type
    /// (radius 0.5) cannot fit through the farmhouse's 1.2 m door, so Toto bakes and walks on his own type.
    /// </summary>
    public static class NavAgents
    {
        const string k_DogName = "Dog";
        const int k_DogId = 7001;

        /// <summary>Adds the dog agent type if it is missing and returns its agent type ID.</summary>
        public static int Dog()
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0];
            var serialized = new SerializedObject(asset);
            var settings = serialized.FindProperty("m_Settings");
            var names = serialized.FindProperty("m_SettingNames");

            int index = -1;
            for (int i = 0; i < names.arraySize; i++)
                if (names.GetArrayElementAtIndex(i).stringValue == k_DogName)
                    index = i;
            if (index < 0)
            {
                index = settings.arraySize;
                settings.InsertArrayElementAtIndex(index);   // copies the previous entry, then overridden below
                names.InsertArrayElementAtIndex(index);
                names.GetArrayElementAtIndex(index).stringValue = k_DogName;
                settings.GetArrayElementAtIndex(index).FindPropertyRelative("agentTypeID").intValue = k_DogId;
            }

            var dog = settings.GetArrayElementAtIndex(index);
            dog.FindPropertyRelative("agentRadius").floatValue = 0.2f;
            dog.FindPropertyRelative("agentHeight").floatValue = 0.5f;
            dog.FindPropertyRelative("agentSlope").floatValue = 45f;
            dog.FindPropertyRelative("agentClimb").floatValue = 0.3f;
            dog.FindPropertyRelative("minRegionArea").floatValue = 0.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return dog.FindPropertyRelative("agentTypeID").intValue;
        }
    }
}
