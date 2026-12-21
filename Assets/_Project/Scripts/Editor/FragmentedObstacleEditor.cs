using Radial.Obstacles;
using UnityEditor;
using UnityEngine;

namespace Radial.Editor
{
    [CustomEditor(typeof(FragmentedObstacle))]
    public sealed class FragmentedObstacleEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var obstacle = (FragmentedObstacle)target;
            EditorGUILayout.HelpBox($"{obstacle.FragmentCount} fragments baked.", MessageType.Info);
            if (GUILayout.Button("Slice"))
                WallSlicer.Slice(obstacle);
        }
    }
}
