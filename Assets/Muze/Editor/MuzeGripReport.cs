using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Muze.Editor
{
    public static class MuzeGripReport
    {
        [MenuItem("Tools/Muze/Inspect weapon and hand geometry")]
        static void Report()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var report = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:MuzeWeaponDefinition", new[] { "Assets/Muze/Weapons" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<MuzeWeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var obj = Object.Instantiate(data.model); obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                report.AppendLine(data.displayName);
                foreach (var f in obj.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh))
                {
                    var points = f.sharedMesh.vertices.Select(v => obj.transform.InverseTransformPoint(f.transform.TransformPoint(v))).ToArray();
                    var bounds = new Bounds(points[0], Vector3.zero); foreach (var p in points) bounds.Encapsulate(p);
                    report.AppendLine($" {f.name} center={bounds.center:F4} size={bounds.size:F4} min={bounds.min:F4} max={bounds.max:F4}");
                }
                Object.DestroyImmediate(obj);
            }
            var player = PrefabUtility.LoadPrefabContents("Assets/Muze/Prefabs/MuzePlayer.prefab");
            var character = player.GetComponent<MuzeBodyPose>().character.gameObject;
            var animator = character.GetComponent<Animator>();
            foreach (var bone in new[] { HumanBodyBones.RightHand, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightThumbProximal, HumanBodyBones.LeftHand, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftThumbProximal })
            {
                var t = animator.GetBoneTransform(bone); if (!t) { report.AppendLine(bone + " unmapped"); continue; } report.AppendLine(bone + " " + t.name + " local=" + t.localPosition.ToString("F4") + " rot=" + t.localEulerAngles);
                var hand = animator.GetBoneTransform(bone.ToString().StartsWith("Right") ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                report.AppendLine(" hand relative " + hand.InverseTransformPoint(t.position).ToString("F4"));
            }
            foreach (var hand in character.GetComponentsInChildren<Transform>().Where(t => t.name == "Hand_R" || t.name == "Hand_L"))
                foreach (var t in hand.GetComponentsInChildren<Transform>()) report.AppendLine(hand.name + "/" + t.name + " local=" + t.localPosition.ToString("F4") + " wristRelative=" + hand.InverseTransformPoint(t.position).ToString("F4"));
            PrefabUtility.UnloadPrefabContents(player); Directory.CreateDirectory("Temp"); File.WriteAllText("Temp/MuzeGripGeometry.txt", report.ToString());
        }
    }
}



