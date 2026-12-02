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
    public static class MuzeRigUpgrade
    {
        const string Root = "Assets/Muze";
        const string Library = Root + "/Animations/Quaternius/UAL1_Standard.fbx";
        const string ControllerPath = Root + "/Animations/MuzeHumanoid.controller";
        const string Marker = Root + "/Animations/rig-upgrade-v2.txt";
        static MuzeRigUpgrade() { EditorApplication.delayCall += Auto; }
        static void Auto()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Marker) || !File.Exists(Library)) return;
            if (SceneManager.GetActiveScene().isDirty) { Debug.Log("Muze: save your scene, then Tools/Muze/Upgrade weapon and animation rig."); return; }
            try { Upgrade(); } catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Muze/Upgrade weapon and animation rig %&u")]
        public static void Upgrade()
        {
            if (EditorApplication.isPlaying) return;
            Directory.CreateDirectory(Root + "/Animations");
            foreach (string guid in AssetDatabase.FindAssets("t:MuzeWeaponDefinition", new[] { Root + "/Weapons" }))
            {
                var weapon = AssetDatabase.LoadAssetAtPath<MuzeWeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Calibrate(weapon); EditorUtility.SetDirty(weapon);
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(Library);
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.bakeAxisConversion = true; importer.importAnimation = true;
                importer.SaveAndReimport();
            }
            var clips = importer.defaultClipAnimations;
            if (importer.clipAnimations.Length == 0)
            {
                foreach (var clip in clips)
                {
                    clip.loopTime = clip.name.Contains("Loop");
                    clip.lockRootRotation = true; clip.lockRootHeightY = true; clip.lockRootPositionXZ = true;
                    clip.keepOriginalPositionY = true;
                }
                importer.clipAnimations = clips; importer.SaveAndReimport();
            }
            var allClips = AssetDatabase.LoadAllAssetsAtPath(Library).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview")).ToArray();
            Directory.CreateDirectory("Temp");
            File.WriteAllLines("Temp/MuzeAnimationClips.txt", allClips.Select(c => c.name + " length=" + c.length + " human=" + c.humanMotion));
            AnimationClip Clip(string name) => allClips.FirstOrDefault(c => c.name == name || c.name.EndsWith("|" + name))
                ?? throw new InvalidOperationException("Missing animation: " + name);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                controller.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
                controller.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
                controller.AddParameter("Reloading", AnimatorControllerParameterType.Bool);
                var machine = controller.layers[0].stateMachine;
                var move = machine.AddState("Locomotion"); machine.defaultState = move;
                var blend = new BlendTree { name = "Idle walk sprint", blendParameter = "Speed", useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(blend, controller);
                blend.AddChild(Clip("Idle_Loop"), 0); blend.AddChild(Clip("Walk_Loop"), 4.6f); blend.AddChild(Clip("Sprint_Loop"), 7.5f);
                move.motion = blend;
                var crouch = machine.AddState("Crouch");
                var low = new BlendTree { name = "Crouch motion", blendParameter = "Speed", useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(low, controller); low.AddChild(Clip("Crouch_Idle_Loop"), 0); low.AddChild(Clip("Crouch_Fwd_Loop"), 2.4f);
                crouch.motion = low;
                var jump = machine.AddState("Airborne"); jump.motion = Clip("Jump_Loop");
                Switch(move, crouch, "Crouch", true); Switch(crouch, move, "Crouch", false);
                Switch(move, jump, "Airborne", true); Switch(crouch, jump, "Airborne", true);
                Switch(jump, move, "Airborne", false);
                var mask = new AvatarMask { name = "Weapon arms and fingers" };
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                foreach (var part in new[] { AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                    mask.SetHumanoidBodyPartActive(part, true);
                AssetDatabase.AddObjectToAsset(mask, controller);
                controller.AddLayer("Weapon posture"); var layers = controller.layers;
                layers[1].defaultWeight = 1; layers[1].avatarMask = mask; controller.layers = layers;
                var upper = controller.layers[1].stateMachine;
                var hold = upper.AddState("Pistol hold"); hold.motion = Clip("Pistol_Idle_Loop"); upper.defaultState = hold;
                var reload = upper.AddState("Magazine reload"); reload.motion = Clip("Pistol_Reload");
                Switch(hold, reload, "Reloading", true); Switch(reload, hold, "Reloading", false);
                EditorUtility.SetDirty(controller);
            }
            string prefabPath = Root + "/Prefabs/MuzePlayer.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try { Bind(prefab.GetComponent<MuzeBodyPose>(), controller); PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            foreach (var pose in UnityEngine.Object.FindObjectsByType<MuzeBodyPose>())
            {
                Bind(pose, controller);
                EditorSceneManager.MarkSceneDirty(pose.gameObject.scene);
            }
            var scene = SceneManager.GetActiveScene();
            if (scene.path == MuzeSceneBuilder.ScenePath) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Marker, "Quaternius CC0 humanoid animations and model-space barrel calibration installed.\n");
            AssetDatabase.Refresh(); Debug.Log("MUZE_RIG_UPGRADE_OK: " + allClips.Length + " animation clips; five barrel exits calibrated.");
        }
        static void Bind(MuzeBodyPose pose, RuntimeAnimatorController controller)
        {
            if (!pose) return;
            var animator = pose.character.GetComponent<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isHuman || !animator.avatar.isValid)
                throw new InvalidOperationException("Polygon character must have its existing valid Humanoid avatar.");
            animator.enabled = true; animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.runtimeAnimatorController = controller;
            EditorUtility.SetDirty(animator); PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        }
        static void Switch(AnimatorState from, AnimatorState to, string parameter, bool value)
        {
            var transition = from.AddTransition(to); transition.hasExitTime = false; transition.duration = .12f;
            transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, parameter);
        }
        static void Calibrate(MuzeWeaponDefinition data)
        {
            var instance = UnityEngine.Object.Instantiate(data.model);
            try
            {
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); instance.transform.localScale = Vector3.one;
                var points = instance.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh)
                    .SelectMany(f => f.sharedMesh.vertices.Select(v => instance.transform.InverseTransformPoint(f.transform.TransformPoint(v)))).ToArray();
                // These imported guns point down local -Z. The forward-most ring of
                // actual barrel vertices gives its centre, independent of bounds origin.
                float front = points.Min(p => p.z), length = points.Max(p => p.z) - front;
                var ring = points.Where(p => p.z < front + Mathf.Max(.0001f, length * .002f)).ToArray();
                data.muzzleLocal = new Vector3(ring.Average(p => p.x), ring.Average(p => p.y), front - .001f);
                data.calibratedMuzzle = true;
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
