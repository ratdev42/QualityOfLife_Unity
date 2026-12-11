using UnityEditor;

namespace RD42.Audio.EditorTools
{
    /// <summary>Shows only the SoundEmitter fields that apply to the current source and trigger.</summary>
    [CustomEditor(typeof(SoundEmitter))]
    [CanEditMultipleObjects]
    public class SoundEmitterEditor : UnityEditor.Editor
    {
        private SerializedProperty source, track, tags, match;
        private SerializedProperty playOn, triggerLayers;
        private SerializedProperty attachToTransform, overrideSpatial, spatialOverride, stopOnDisable;

        private void OnEnable()
        {
            source = serializedObject.FindProperty("source");
            track = serializedObject.FindProperty("track");
            tags = serializedObject.FindProperty("tags");
            match = serializedObject.FindProperty("match");
            playOn = serializedObject.FindProperty("playOn");
            triggerLayers = serializedObject.FindProperty("triggerLayers");
            attachToTransform = serializedObject.FindProperty("attachToTransform");
            overrideSpatial = serializedObject.FindProperty("overrideSpatial");
            spatialOverride = serializedObject.FindProperty("spatialOverride");
            stopOnDisable = serializedObject.FindProperty("stopOnDisable");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("Script", MonoScript.FromMonoBehaviour((SoundEmitter)target), typeof(MonoScript), false);
            }

            EditorGUILayout.LabelField("Sound", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(source);
            if (source.hasMultipleDifferentValues || source.enumValueIndex == (int)EmitterSource.Track)
            {
                EditorGUILayout.PropertyField(track);
            }
            if (source.hasMultipleDifferentValues || source.enumValueIndex == (int)EmitterSource.Tags)
            {
                EditorGUILayout.PropertyField(tags);
                EditorGUILayout.PropertyField(match);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Trigger", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(playOn);
            int on = playOn.enumValueIndex;
            if (playOn.hasMultipleDifferentValues || on == (int)PlayOn.TriggerEnter || on == (int)PlayOn.CollisionEnter)
            {
                EditorGUILayout.PropertyField(triggerLayers);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Placement", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(attachToTransform);
            EditorGUILayout.PropertyField(overrideSpatial);
            if (overrideSpatial.hasMultipleDifferentValues || overrideSpatial.boolValue)
            {
                EditorGUILayout.PropertyField(spatialOverride, true);
            }
            EditorGUILayout.PropertyField(stopOnDisable);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
