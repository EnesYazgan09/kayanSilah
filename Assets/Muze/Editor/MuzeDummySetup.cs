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
    public static class MuzeDummySetup
    {
        const string Root = "Assets/Muze";
        static MuzeDummySetup() { EditorApplication.delayCall += Auto; }
        static void Auto()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Root + "/Prefabs/TrainingDummy.prefab") || SceneManager.GetActiveScene().isDirty) return;
            try { Install(); } catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Muze/Add training dummy")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.GetRootGameObjects().Any(g => g.GetComponent<MuzeTrainingDummy>())) return;
            const string controllerPath = Root + "/Animations/TrainingDummy.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
            {
                var clips = AssetDatabase.LoadAllAssetsAtPath(Root + "/Animations/Quaternius/UAL1_Standard.fbx").OfType<AnimationClip>().ToArray();
                AnimationClip Clip(string name) => clips.First(c => c.name.EndsWith("|" + name) || c.name == name);
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
                var machine = controller.layers[0].stateMachine;
                var idle = machine.AddState("Idle"); idle.motion = Clip("Idle_Loop"); machine.defaultState = idle;
                var hit = machine.AddState("Hit reaction"); hit.motion = Clip("Hit_Chest");
                var enter = idle.AddTransition(hit); enter.hasExitTime = false; enter.duration = .04f; enter.AddCondition(AnimatorConditionMode.If, 0, "Hit");
                var exit = hit.AddTransition(idle); exit.hasExitTime = true; exit.exitTime = .9f; exit.duration = .1f;
            }
            var root = new GameObject("Training Dummy"); root.transform.position = new Vector3(3, .215f, 7);
            root.transform.rotation = Quaternion.Euler(0, 180, 0);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Synty/PolygonStarter/Prefabs/Characters/SM_Chr_Male_01.prefab");
            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            character.transform.localPosition = Vector3.zero; character.transform.localRotation = Quaternion.identity;
            var animator = character.GetComponent<Animator>(); animator.runtimeAnimatorController = controller; animator.enabled = true;
            animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var label = new GameObject("Dummy label").AddComponent<TextMesh>(); label.transform.SetParent(root.transform);
            label.transform.localPosition = Vector3.up * 2.15f; label.text = "KUKLA / 100 CAN";
            label.fontSize = 40; label.characterSize = .045f; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
            label.color = new Color(.65f, 1, .78f);
            var dummy = root.AddComponent<MuzeTrainingDummy>(); dummy.character = character.transform; dummy.label = label;
            PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/TrainingDummy.prefab");
            EditorSceneManager.MarkSceneDirty(scene);
            if (scene.path == MuzeSceneBuilder.ScenePath) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets(); Debug.Log("MUZE_TRAINING_DUMMY_INSTALLED");
        }
    }
}
