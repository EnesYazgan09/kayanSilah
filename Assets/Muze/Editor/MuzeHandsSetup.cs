using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Muze.Editor
{
    [InitializeOnLoad]
    public static class MuzeHandsSetup
    {
        const string Path = "Assets/Muze/Physics/FirstPersonHands.asset";
        const string Marker = "Assets/Muze/Physics/hands-v6.txt";
        static MuzeHandsSetup() { EditorApplication.delayCall += Auto; }
        static void Auto()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Marker) || SceneManager.GetActiveScene().isDirty) return;
            try { Install(); } catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Muze/Install first person hands")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) return;
            const string prefabPath = "Assets/Muze/Prefabs/MuzePlayer.prefab";
            var player = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Path);
                if (!mesh || !File.Exists(Marker))
                {
                    var skin = player.GetComponent<MuzeBodyPose>().character.GetComponentsInChildren<SkinnedMeshRenderer>().First();
                    var rebuilt = MuzeGloveMesh.Build(skin);
                    if (rebuilt.triangles.Length == 0) throw new InvalidOperationException("No arm or hand triangles found.");
                    Directory.CreateDirectory("Assets/Muze/Physics");
                    if (mesh) { EditorUtility.CopySerialized(rebuilt, mesh); UnityEngine.Object.DestroyImmediate(rebuilt); EditorUtility.SetDirty(mesh); }
                    else { mesh = rebuilt; AssetDatabase.CreateAsset(mesh, Path); }
                }
                player.GetComponent<MuzeBodyPose>().firstPersonHandsMesh = mesh;
                foreach (var data in player.GetComponent<MuzeShooter>().weapons)
                    if (data.displayName != "M1911") FitSupportGrip(data);
                PrefabUtility.SaveAsPrefabAsset(player, prefabPath);
                var scene = SceneManager.GetActiveScene();
                foreach (var root in scene.GetRootGameObjects()) foreach (var pose in root.GetComponentsInChildren<MuzeBodyPose>())
                { pose.firstPersonHandsMesh = mesh; EditorUtility.SetDirty(pose); }
                if (scene.path == MuzeSceneBuilder.ScenePath) EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets(); File.WriteAllText(Marker, "Fitted five-finger FPS gloves on original Polygon bones; closed wrist cuff.\n");
                Debug.Log("MUZE_HANDS_INSTALLED: " + mesh.triangles.Length / 3 + " arm/hand triangles.");
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }
        internal static void FitSupportGrip(MuzeWeaponDefinition data)
        {
            var model = UnityEngine.Object.Instantiate(data.model);
            try
            {
                Vector3 point = data.leftPalmLocal; float underside = float.PositiveInfinity;
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
                {
                    if (!filter.sharedMesh) continue;
                    Matrix4x4 matrix = model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    var vertices = filter.sharedMesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
                    var triangles = filter.sharedMesh.triangles;
                    // Intersect an upward ray with the original fore-end geometry.
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                        float den = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                        if (Mathf.Abs(den) < .0000001f) continue;
                        float u = ((b.z - c.z) * (point.x - c.x) + (c.x - b.x) * (point.z - c.z)) / den;
                        float v = ((c.z - a.z) * (point.x - c.x) + (a.x - c.x) * (point.z - c.z)) / den;
                        if (u >= -.0001f && v >= -.0001f && u + v <= 1.0001f)
                            underside = Mathf.Min(underside, u * a.y + v * b.y + (1 - u - v) * c.y);
                    }
                }
                if (!float.IsInfinity(underside))
                {
                    data.leftPalmLocal = new Vector3(point.x, underside - .001f, point.z);
                    EditorUtility.SetDirty(data);
                    Debug.Log("MUZE_SUPPORT_FIT " + data.displayName + " " + data.leftPalmLocal.ToString("F4"));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
        }
    }
}
