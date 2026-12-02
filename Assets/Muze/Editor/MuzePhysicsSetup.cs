using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Muze.Editor
{
    [InitializeOnLoad]
    public static class MuzePhysicsSetup
    {
        const string Root = "Assets/Muze/Physics";
        static MuzePhysicsSetup() { EditorApplication.delayCall += InstallOnce; }
        static void InstallOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Root + "/installed.txt")) return;
            if (SceneManager.GetActiveScene().isDirty) { Debug.Log("Muze: save scene and use Tools/Muze/Install active ragdoll."); return; }
            try { Install(); } catch (Exception error) { Debug.LogException(error); }
        }
        [MenuItem("Tools/Muze/Install active ragdoll %&g")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) return;
            Directory.CreateDirectory(Root); AssetDatabase.Refresh();
            string path = "Assets/Muze/Prefabs/MuzePlayer.prefab";
            var player = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/FirstPersonBody.asset");
                if (!mesh)
                {
                    var renderer = player.GetComponent<MuzeBodyPose>().character.GetComponentsInChildren<SkinnedMeshRenderer>().First();
                    mesh = UnityEngine.Object.Instantiate(renderer.sharedMesh); mesh.name = "Polygon body without first-person head";
                    var headBones = new HashSet<int>(renderer.bones.Select((b, i) => (b, i)).Where(p => p.b.name == "Head" || p.b.name == "Neck").Select(p => p.i));
                    BoneWeight[] weights = mesh.boneWeights;
                    bool Hidden(int v)
                    {
                        var w = weights[v]; float sum = 0;
                        if (headBones.Contains(w.boneIndex0)) sum += w.weight0;
                        if (headBones.Contains(w.boneIndex1)) sum += w.weight1;
                        if (headBones.Contains(w.boneIndex2)) sum += w.weight2;
                        if (headBones.Contains(w.boneIndex3)) sum += w.weight3;
                        return sum > .45f;
                    }
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        int[] triangles = mesh.GetTriangles(sub); var kept = new List<int>();
                        for (int i = 0; i < triangles.Length; i += 3)
                            if (!Hidden(triangles[i]) && !Hidden(triangles[i + 1]) && !Hidden(triangles[i + 2]))
                            { kept.Add(triangles[i]); kept.Add(triangles[i + 1]); kept.Add(triangles[i + 2]); }
                        mesh.SetTriangles(kept, sub);
                    }
                    AssetDatabase.CreateAsset(mesh, Root + "/FirstPersonBody.asset");
                }
                Bind(player, mesh); PrefabUtility.SaveAsPrefabAsset(player, path);
                var scene = SceneManager.GetActiveScene();
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var pose in root.GetComponentsInChildren<MuzeBodyPose>()) Bind(pose.gameObject, mesh);
                if (scene.path == MuzeSceneBuilder.ScenePath) EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets(); File.WriteAllText(Root + "/installed.txt", "16 driven physical bones; animation target is hidden.\n");
                AssetDatabase.Refresh(); Debug.Log("MUZE_PHYSICS_INSTALLED");
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }
        static void Bind(GameObject player, Mesh mesh)
        {
            var ragdoll = player.GetComponent<MuzeActiveRagdoll>();
            if (!ragdoll) ragdoll = player.AddComponent<MuzeActiveRagdoll>();
            ragdoll.firstPersonBodyMesh = mesh; EditorUtility.SetDirty(ragdoll);
        }
    }
}
