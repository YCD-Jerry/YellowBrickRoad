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

        const string k_WalkerName = "Walker";

        /// <summary>
        /// Adds the type the people walk on (<see cref="YBR.Gameplay.WalkerMesh"/>): as wide as a person with his arms
        /// down and as tall as one, so nobody's legs go through what Toto can trot past. Returns its ID.
        /// </summary>
        public static int Walker()
        {
            Dog();
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0];
            var serialized = new SerializedObject(asset);
            var settings = serialized.FindProperty("m_Settings");
            var names = serialized.FindProperty("m_SettingNames");
            int index = -1;
            for (int i = 0; i < names.arraySize; i++)
                if (names.GetArrayElementAtIndex(i).stringValue == k_WalkerName)
                    index = i;
            if (index < 0)
            {
                index = settings.arraySize;
                settings.InsertArrayElementAtIndex(index);
                names.InsertArrayElementAtIndex(index);
                names.GetArrayElementAtIndex(index).stringValue = k_WalkerName;
                settings.GetArrayElementAtIndex(index).FindPropertyRelative("agentTypeID").intValue = YBR.Gameplay.WalkerMesh.k_TypeId;
            }
            var walker = settings.GetArrayElementAtIndex(index);
            walker.FindPropertyRelative("agentRadius").floatValue = YBR.Gameplay.WalkerMesh.k_Radius;
            walker.FindPropertyRelative("agentHeight").floatValue = 1.7f;
            walker.FindPropertyRelative("agentSlope").floatValue = 45f;
            walker.FindPropertyRelative("agentClimb").floatValue = 0.3f;
            walker.FindPropertyRelative("minRegionArea").floatValue = 0.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return YBR.Gameplay.WalkerMesh.k_TypeId;
        }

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
