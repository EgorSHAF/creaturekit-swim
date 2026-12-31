using UnityEditor;
using UnityEngine;

namespace CreatureKit.Swim.Editor
{
    public static class RigTools
    {
        public static bool FromTip(Transform root, Transform tip, out Transform first)
        {
            first = null;
            if (!root || !tip || root == tip || !tip.IsChildOf(root)) return false;
            first = tip;
            while (first.parent != root) first = first.parent;
            return true;
        }

        public static GameObject SaveFresh(SwimRig rig, string path)
        {
            if (!rig || !rig.Validate(out _) || rig.IsBound || Application.isPlaying ||
                !path.StartsWith("Assets/") || !path.EndsWith(".prefab") || path.Contains("..") ||
                AssetDatabase.LoadMainAssetAtPath(path) || System.IO.File.Exists(path)) return null;
            return PrefabUtility.SaveAsPrefabAsset(rig.gameObject, path);
        }

        [MenuItem("Tools/CreatureKit/Bind selected tail tip")]
        static void Setup()
        {
            var tail = Selection.activeTransform;
            if (!tail || EditorUtility.IsPersistent(tail) || Application.isPlaying)
            {
                Debug.LogWarning("Select the last bone in a scene instance in Edit Mode.");
                return;
            }
            var root = tail.root;
            if (!FromTip(root, tail, out var first) ||
                !SwimRig.TryTrace(root, first, tail, out _, out _))
            {
                Debug.LogWarning("Expected a root with two pivots and a tip. Check scales and bone lengths.");
                return;
            }
            var existing = root.GetComponent<SwimRig>();
            if (existing)
            {
                Selection.activeGameObject = root.gameObject;
                Debug.Log("Existing rig selected. Edit First and Tip to change the path.", existing);
                return;
            }
            if (!EditorUtility.DisplayDialog("CreatureKit Swim",
                $"Driver: {root.name}\nFirst: {first.name}\nTip: {tail.name}\nCheck the driver is the creature root.", "Add rig", "Cancel")) return;
            var rig = Undo.AddComponent<SwimRig>(root.gameObject);
            rig.first = first;
            rig.tip = tail;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
            Selection.activeGameObject = root.gameObject;
        }
    }

    [CustomEditor(typeof(SwimRig))]
    sealed class RigInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var rig = (SwimRig)target;
            if (!rig.Validate(out var error))
            {
                EditorGUILayout.HelpBox(error, MessageType.Error);
                return;
            }
            SwimRig.TryTrace(rig.transform, rig.first, rig.tip, out var path, out _);
            float length = 0;
            for (int i = 1; i < path.Length; i++)
                length += Vector3.Distance(path[i].position, path[i - 1].position);
            EditorGUILayout.HelpBox($"{path.Length-1} pivots, length {length:0.###} world units", MessageType.Info);
            if (rig.GetComponentInChildren<Animator>(true))
                EditorGUILayout.HelpBox("Use a single writer. Disable tracks that animate these bones.", MessageType.Warning);
            if (Application.isPlaying)
            {
                if (GUILayout.Button("Rebind chain")) rig.Bind(out _);
                return;
            }
            if (EditorUtility.IsPersistent(rig) || rig.IsBound) return;
            if (GUILayout.Button("Save as new prefab"))
            {
                string pathName = EditorUtility.SaveFilePanelInProject("New swim prefab", "Swimmer", "prefab", "Choose an unused path.");
                if (!string.IsNullOrEmpty(pathName) && !RigTools.SaveFresh(rig, pathName))
                    Debug.LogWarning("No prefab written. Choose a new path in Assets.", rig);
            }
        }

        void OnSceneGUI()
        {
            var rig = (SwimRig)target;
            if (!SwimRig.TryTrace(rig.transform, rig.first, rig.tip, out var chain, out _)) return;
            using (new Handles.DrawingScope(new Color(.1f, .9f, .75f)))
                for (int i = 1; i < chain.Length; i++)
                    Handles.DrawLine(chain[i - 1].position, chain[i].position, 3f);
        }
    }
}
