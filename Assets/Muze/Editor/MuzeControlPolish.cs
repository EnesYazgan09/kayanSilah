using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Muze.Editor
{
    [InitializeOnLoad]
    public static class MuzeControlPolish
    {
        const string Root = "Assets/Muze";
        const string Marker = Root + "/Animations/controls-v4.txt";
        const string Kay = Root + "/Animations/KayKit/";
        static MuzeControlPolish() { EditorApplication.delayCall += Auto; }
        static void Auto()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Marker) || !File.Exists(Kay + "Rig_Medium_MovementAdvanced.fbx")) return;
            if (SceneManager.GetActiveScene().isDirty) return;
            try { Install(); } catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Muze/Install aligned aim and knockout controls")]
        public static void Install()
        {
            foreach (string name in new[] { "Rig_Medium_MovementAdvanced", "Rig_Medium_MovementBasic" })
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(Kay + name + ".fbx");
                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    importer.animationType = ModelImporterAnimationType.Human; importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.importAnimation = true; importer.SaveAndReimport();
                }
                if (importer.clipAnimations.Length == 0)
                {
                    var definitions = importer.defaultClipAnimations;
                    foreach (var d in definitions) { d.loopTime = true; d.lockRootRotation = d.lockRootPositionXZ = d.lockRootHeightY = true; d.keepOriginalPositionY = true; }
                    importer.clipAnimations = definitions; importer.SaveAndReimport();
                }
            }
            var all = new[] { Kay + "Rig_Medium_MovementAdvanced.fbx", Kay + "Rig_Medium_MovementBasic.fbx", Root + "/Animations/Quaternius/UAL1_Standard.fbx" }
                .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()).Where(c => !c.name.StartsWith("__preview")).ToArray();
            Directory.CreateDirectory("Temp"); File.WriteAllLines("Temp/MuzeDirectionalClips.txt", all.Select(c => c.name + " human=" + c.humanMotion));
            AnimationClip Clip(string name) => all.FirstOrDefault(c => c.name == name || c.name.EndsWith("|" + name))
                ?? throw new InvalidOperationException("Missing movement clip " + name);
            string path = Root + "/Animations/MuzeDirectional.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                foreach (string p in new[] { "Speed", "MoveX", "MoveZ", "PlaybackRate" }) controller.AddParameter(p, AnimatorControllerParameterType.Float);
                foreach (string p in new[] { "Crouch", "Airborne", "Reloading" }) controller.AddParameter(p, AnimatorControllerParameterType.Bool);
                var machine = controller.layers[0].stateMachine;
                BlendTree Tree(string name, bool low)
                {
                    var tree = new BlendTree { name = name, blendType = BlendTreeType.FreeformDirectional2D, blendParameter = "MoveX", blendParameterY = "MoveZ", useAutomaticThresholds = false };
                    AssetDatabase.AddObjectToAsset(tree, controller);
                    float radius = low ? 2.4f / 4.6f : 1;
                    tree.AddChild(Clip(low ? "Crouch_Idle_Loop" : "Idle_Loop"), Vector2.zero);
                    tree.AddChild(Clip(low ? "Crouch_Fwd_Loop" : "Jog_Fwd_Loop"), Vector2.up * radius);
                    tree.AddChild(Clip("Walking_Backwards"), Vector2.down * radius);
                    tree.AddChild(Clip("Running_Strafe_Left"), Vector2.left * radius);
                    tree.AddChild(Clip("Running_Strafe_Right"), Vector2.right * radius);
                    if (!low) tree.AddChild(Clip("Sprint_Loop"), Vector2.up * (7.5f / 4.6f));
                    return tree;
                }
                var locomotion = machine.AddState("Directional locomotion"); locomotion.motion = Tree("Forward back left right", false); machine.defaultState = locomotion;
                var crouch = machine.AddState("Directional crouch"); crouch.motion = Tree("Crouch directions", true);
                foreach (var state in new[] { locomotion, crouch }) { state.speedParameterActive = true; state.speedParameter = "PlaybackRate"; }
                var air = machine.AddState("Airborne"); air.motion = Clip("Jump_Loop");
                Switch(locomotion, crouch, "Crouch", true); Switch(crouch, locomotion, "Crouch", false);
                Switch(locomotion, air, "Airborne", true); Switch(crouch, air, "Airborne", true); Switch(air, locomotion, "Airborne", false);
                var mask = new AvatarMask { name = "Weapon arms" };
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                foreach (var part in new[] { AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers }) mask.SetHumanoidBodyPartActive(part, true);
                AssetDatabase.AddObjectToAsset(mask, controller); controller.AddLayer("Weapon posture"); var layers = controller.layers;
                layers[1].avatarMask = mask; layers[1].defaultWeight = 1; controller.layers = layers;
                var upper = layers[1].stateMachine; var hold = upper.AddState("Hold"); hold.motion = Clip("Pistol_Idle_Loop"); upper.defaultState = hold;
                var reload = upper.AddState("Reload"); reload.motion = Clip("Pistol_Reload"); Switch(hold, reload, "Reloading", true); Switch(reload, hold, "Reloading", false);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:MuzeWeaponDefinition", new[] { Root + "/Weapons" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<MuzeWeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid)); CalibrateSight(data); EditorUtility.SetDirty(data);
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Physics/FirstPersonBody.asset");
            string prefabPath = Root + "/Prefabs/MuzePlayer.prefab"; var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try { Bind(prefab, controller, mesh); PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects()) foreach (var pose in root.GetComponentsInChildren<MuzeBodyPose>()) Bind(pose.gameObject, controller, mesh);
            if (scene.path == MuzeSceneBuilder.ScenePath) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets(); File.WriteAllText(Marker, "Aligned sights, directional speed-matched animation, knockout-only ragdoll.\n");
            AssetDatabase.Refresh(); Debug.Log("MUZE_CONTROLS_V3_INSTALLED");
        }
        static void Switch(AnimatorState from, AnimatorState to, string parameter, bool value)
        {
            var t = from.AddTransition(to); t.hasExitTime = false; t.duration = .1f; t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, parameter);
        }
        static void Bind(GameObject player, RuntimeAnimatorController controller, Mesh mesh)
        {
            var old = player.GetComponent<MuzeActiveRagdoll>(); if (old) UnityEngine.Object.DestroyImmediate(old);
            var ragdoll = player.GetComponent<MuzeKnockoutRagdoll>(); if (!ragdoll) ragdoll = player.AddComponent<MuzeKnockoutRagdoll>();
            ragdoll.firstPersonBodyMesh = mesh;
            var animator = player.GetComponent<MuzeBodyPose>().character.GetComponent<Animator>(); animator.enabled = true; animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
            EditorUtility.SetDirty(animator); EditorUtility.SetDirty(ragdoll); PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        }
        static void CalibrateSight(MuzeWeaponDefinition data)
        {
            var instance = UnityEngine.Object.Instantiate(data.model);
            try
            {
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); instance.transform.localScale = Vector3.one;
                var filters = instance.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh).ToArray();
                var rear = filters.FirstOrDefault(f => f.name == "Rear_Sight");
                Vector3[] points = (rear ? new[] { rear } : filters).SelectMany(f => f.sharedMesh.vertices.Select(v => instance.transform.InverseTransformPoint(f.transform.TransformPoint(v)))).ToArray();
                float back = points.Max(p => p.z), front = points.Min(p => p.z);
                var top = points.Where(p => p.z > front + (back - front) * .55f).ToArray();
                float y = top.Max(p => p.y) - .003f;
                var sightPoints = top.Where(p => p.y > y - .003f).ToArray();
                data.sightLocal = new Vector3(0, y, sightPoints.Average(p => p.z)); data.calibratedSight = true;
                data.aimEyeRelief = data.displayName == "M1911" ? .28f : .21f; data.aimFieldOfView = data.displayName == "M107" ? 32 : 55;
                data.useScope = data.displayName == "M107";
                data.scopePrefab = data.useScope ? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Weapons VOL.1/Prefabs/SR_Scope_00.prefab") : null;
                data.hipPosition.y = data.displayName == "M1911" ? -.14f : -.17f;
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
