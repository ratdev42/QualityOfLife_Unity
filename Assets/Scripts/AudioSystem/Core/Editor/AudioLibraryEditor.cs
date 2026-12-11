using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RD42.Audio.Editor
{
    [CustomEditor(typeof(AudioLibrary))]
    public class AudioLibraryEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            if (GUILayout.Button("Collect all tracks"))
            {
                Collect((AudioLibrary)target);
            }
        }

        private static void Collect(AudioLibrary library)
        {
            List<AudioTrack> found = new();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioTrack"))
            {
                AudioTrack track = AssetDatabase.LoadAssetAtPath<AudioTrack>(AssetDatabase.GUIDToAssetPath(guid));
                if (track != null) found.Add(track);
            }
            found.Sort((x, y) => string.CompareOrdinal(x.name, y.name));

            Undo.RecordObject(library, "Collect all tracks");
            library.tracks = found;
            EditorUtility.SetDirty(library);
        }
    }
}
