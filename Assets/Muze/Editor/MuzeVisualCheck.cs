using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Muze.Editor
{
    [InitializeOnLoad]
    public static class MuzeVisualCheck
    {
        static MuzeVisualCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("MuzeVisualCheck", false))
                {
                    SessionState.SetBool("MuzeVisualCheck", false);
                    UnityEngine.Object.FindAnyObjectByType<MuzeMotor>().StartCoroutine(Capture());
                }
            };
        }
        [MenuItem("Tools/Muze/Capture aim and knockout previews %&v")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            MuzeSceneBuilder.Open(); SessionState.SetBool("MuzeVisualCheck", true); EditorApplication.isPlaying = true;
        }
        static IEnumerator Capture()
        {
            yield return new WaitForSeconds(.5f);
            var gun = UnityEngine.Object.FindAnyObjectByType<MuzeShooter>(); gun.motor.Capture(true);
            var mouse = InputSystem.AddDevice<Mouse>(); mouse.MakeCurrent();
            yield return CaptureEnvironment(gun);
            foreach (int slot in new[] { 0, 1, 2, 3, 4 })
            {
                InputSystem.QueueStateEvent(mouse, new MouseState()); gun.Equip(slot); yield return new WaitForSeconds(.55f);
                ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MuzeHip-" + slot + ".png"));
                yield return new WaitForEndOfFrame(); yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 }); yield return new WaitForSeconds(.8f);
                ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MuzeAim-" + slot + ".png"));
                yield return new WaitForEndOfFrame(); yield return new WaitForSeconds(.1f);
            }
            InputSystem.QueueStateEvent(mouse, new MouseState());
            var dummy = UnityEngine.Object.FindAnyObjectByType<MuzeTrainingDummy>();
            if (dummy && dummy.Ready)
            {
                gun.Equip(1); yield return new WaitForSeconds(.35f);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 }); yield return new WaitForSeconds(.7f);
                gun.motor.enabled = false; gun.view.transform.LookAt(dummy.Chest.position);
                yield return new WaitForEndOfFrame(); gun.TryFire();
                yield return new WaitForEndOfFrame(); yield return new WaitForSeconds(.035f);
                ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MuzeHitFeedback.png"));
                yield return new WaitForEndOfFrame(); yield return new WaitForSeconds(.1f);
                gun.motor.enabled = true; InputSystem.QueueStateEvent(mouse, new MouseState());
            }
            gun.GetComponent<MuzeKnockoutRagdoll>().KnockOut(3, -gun.transform.forward * 2);
            yield return new WaitForSeconds(.8f);
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MuzeKnockout.png"));
            yield return new WaitForEndOfFrame(); yield return new WaitForSeconds(.2f);
            InputSystem.RemoveDevice(mouse); EditorApplication.isPlaying = false;
        }
        static IEnumerator CaptureEnvironment(MuzeShooter gun)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MuzeEnvironment-Front.png"));
            yield return new WaitForSeconds(.2f);
            var camera = gun.view; var pose = gun.GetComponent<MuzeBodyPose>(); var hud = gun.GetComponent<MuzeHud>();
            Vector3 position = camera.transform.position; Quaternion rotation = camera.transform.rotation; int mask = camera.cullingMask;
            gun.motor.enabled = gun.enabled = pose.enabled = hud.enabled = false;
            camera.cullingMask = mask & ~(1 << 2);
            camera.transform.SetPositionAndRotation(new Vector3(30, 22, -29), Quaternion.LookRotation(new Vector3(0, 1, 12) - new Vector3(30, 22, -29)));
            yield return new WaitForSeconds(.25f);
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MuzeEnvironment-Overview.png"));
            yield return new WaitForEndOfFrame(); yield return new WaitForSeconds(.15f);
            camera.transform.SetPositionAndRotation(new Vector3(-7, 2, -1), Quaternion.LookRotation(new Vector3(-8, 1, -7) - new Vector3(-7, 2, -1)));
            yield return new WaitForSeconds(.15f);
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MuzeEnvironment-Equipment.png"));
            yield return new WaitForEndOfFrame(); yield return new WaitForSeconds(.15f);
            camera.transform.SetPositionAndRotation(position, rotation); camera.cullingMask = mask;
            gun.motor.enabled = gun.enabled = pose.enabled = hud.enabled = true; gun.motor.Capture(true);
        }
    }
}
