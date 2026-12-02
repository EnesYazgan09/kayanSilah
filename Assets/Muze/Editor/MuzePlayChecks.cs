using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Muze.Editor
{
    [InitializeOnLoad]
    public static class MuzePlayChecks
    {
        static IEnumerator flow;
        static readonly Stack<IEnumerator> nestedFlows = new Stack<IEnumerator>();
        static double next;
        static readonly List<string> results = new List<string>();
        static Keyboard keyboard;
        static Mouse mouse;
        static bool failed;
        static MuzePlayChecks()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("MuzeChecks", false))
                {
                    results.Clear(); failed = false; flow = SessionState.GetBool("MuzeEnvironmentOnly", false) ? EnvironmentOnly() : Checks(); next = EditorApplication.timeSinceStartup + 1;
                    EditorApplication.update += Tick;
                }
                if (state == PlayModeStateChange.ExitingPlayMode) Cleanup();
            };
        }
        [MenuItem("Tools/Muze/Run play checks %&t")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool("MuzeEnvironmentOnly", false);
            MuzeSceneBuilder.Open(); SessionState.SetBool("MuzeChecks", true); EditorApplication.isPlaying = true;
        }
        [MenuItem("Tools/Muze/Run environment checks %&y")]
        public static void RunEnvironment()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool("MuzeEnvironmentOnly", true);
            MuzeSceneBuilder.Open(); SessionState.SetBool("MuzeChecks", true); EditorApplication.isPlaying = true;
        }
        static IEnumerator EnvironmentOnly()
        {
            var motor = UnityEngine.Object.FindAnyObjectByType<MuzeMotor>(); var gun = motor.GetComponent<MuzeShooter>();
            keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
            mouse = InputSystem.AddDevice<Mouse>(); mouse.MakeCurrent();
            motor.Capture(true); yield return .4f;
            yield return CheckEnvironment(motor, gun);
        }
        static void Tick()
        {
            if (flow == null || EditorApplication.timeSinceStartup < next) return;
            try
            {
                var active = nestedFlows.Count > 0 ? nestedFlows.Peek() : flow;
                if (!active.MoveNext())
                {
                    if (nestedFlows.Count == 0) { Finish(); return; }
                    nestedFlows.Pop(); next = EditorApplication.timeSinceStartup; return;
                }
                if (active.Current is IEnumerator child) { nestedFlows.Push(child); next = EditorApplication.timeSinceStartup; return; }
                next = EditorApplication.timeSinceStartup + (active.Current is float delay ? delay : .1f);
            }
            catch (Exception e) { failed = true; results.Add("FAIL exception: " + e); Finish(); }
        }
        static void Check(bool condition, string description)
        {
            results.Add((condition ? "PASS " : "FAIL ") + description); if (!condition) failed = true;
        }
        static void Keys(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); }
        static IEnumerator Checks()
        {
            var motor = UnityEngine.Object.FindAnyObjectByType<MuzeMotor>();
            var gun = UnityEngine.Object.FindAnyObjectByType<MuzeShooter>();
            Check(motor && gun && gun.weapons.Length == 5, "Player, camera and five weapon definitions loaded");
            Check(gun.weapons.All(w => w.fireSound && w.reloadSound && w.emptySound) &&
                gun.weapons.Select(w => w.fireSound).Distinct().Count() == 5 &&
                gun.weapons.Select(w => w.reloadSound).Distinct().Count() == 5 &&
                gun.weapons.Select(w => w.emptySound).Distinct().Count() == 5,
                "Each weapon has distinct shot, reload and empty audio assets");
            keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
            motor.Capture(true); yield return .4f;
            Check(motor.Grounded, "Player settles on the range floor");
            Vector3 start = motor.transform.position;
            Keys(Key.W); yield return .65f; Keys(); yield return .15f;
            Check(motor.transform.position.z - start.z > 1.5f, "W input moves character forward");
            Keys(Key.W, Key.LeftShift); yield return .5f;
            Check(motor.IsSprinting && motor.Speed > motor.walkSpeed, "Shift increases movement speed");
            Keys(); yield return .25f;
            var animation = motor.GetComponent<MuzeBodyPose>().character.GetComponent<Animator>();
            foreach (var direction in new[] { Key.D, Key.A, Key.S })
            {
                motor.Respawn(); Keys(direction); yield return .5f;
                float x = animation.GetFloat("MoveX"), z = animation.GetFloat("MoveZ");
                string expected = direction == Key.D ? "Running_Strafe_Right" : direction == Key.A ? "Running_Strafe_Left" : "Walking_Backwards";
                var active = animation.GetCurrentAnimatorClipInfo(0).OrderByDescending(c => c.weight).FirstOrDefault();
                Check((direction == Key.D ? x > .8f : direction == Key.A ? x < -.8f : z < -.8f) && active.clip && active.clip.name.Contains(expected),
                    "Movement direction selects authored animation: " + expected);
                Check(animation.GetFloat("PlaybackRate") > 1.2f, "Animation cadence follows actual movement speed: " + direction);
                Keys(); yield return .2f;
            }
            motor.Respawn();
            Keys(Key.LeftCtrl); yield return .45f;
            Check(motor.IsCrouching && motor.GetComponent<CharacterController>().height < 1.3f, "Crouch lowers collision capsule");
            Keys(); yield return .45f;
            Check(!motor.IsCrouching && motor.GetComponent<CharacterController>().height > 1.8f, "Release crouch restores capsule");
            float y = motor.transform.position.y;
            Keys(Key.Space); yield return .18f; Keys();
            Check(!motor.Grounded && motor.transform.position.y > y + .3f, "Jump input lifts character off ground");
            yield return .9f;
            Check(motor.Grounded, "Gravity returns character to floor");
            motor.Respawn(); motor.Capture(true); yield return .4f;
            // Place a broad temporary target in front of the real raycast camera.
            var targetObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            targetObject.name = "Validation target"; targetObject.transform.position = gun.view.transform.position + gun.view.transform.forward * 6;
            targetObject.transform.localScale = new Vector3(2, 2, .3f);
            var target = targetObject.AddComponent<MuzeTarget>(); target.maxHealth = 1000;
            gun.Equip(1); yield return .35f;
            int ammo = gun.Ammo, hits = gun.Hits;
            bool fired = gun.TryFire();
            bool cadenceBlocked = !gun.TryFire(); yield return .05f;
            Check(fired && gun.Ammo == ammo - 1 && gun.Hits > hits, "Rifle spends ammunition and raycast hits a damageable target");
            Check(gun.HitFeedbackCount == 1 && gun.LastHitDamage == gun.Current.damage && !gun.LastHitKilled && gun.HitUntil > Time.time,
                "Confirmed hit triggers damage feedback once, independently of firing recoil");
            Check(cadenceBlocked, "Fire cadence blocks a second shot in the same frame");
            Check(gun.BeginReload(), "Reload starts for a partially used magazine");
            Check(!gun.TryFire(), "Reload blocks firing");
            int reserve = gun.Reserve;
            yield return 2.1f;
            Check(!gun.Reloading && gun.Ammo == gun.Current.magazineSize && gun.Reserve == reserve - 1,
                "Timed reload transfers only the missing rounds from reserve");
            gun.TryFire(); yield return .12f; gun.BeginReload(); gun.Equip(0); yield return .35f;
            Check(!gun.Reloading && gun.Index == 0 && gun.Ammo == 8, "Weapon switch cancels reload and preserves each magazine");
            for (int i = 0; i < 5; i++)
            {
                gun.Equip(i); yield return .3f;
                Check(gun.weaponRoot.GetComponentsInChildren<MeshRenderer>().Length > 0,
                    "Imported weapon model visible: " + gun.Current.displayName);
                Check(gun.Current.calibratedMuzzle && gun.Muzzle.parent == gun.Model &&
                    Vector3.Distance(gun.Muzzle.localPosition, gun.Current.muzzleLocal) < .00001f,
                    "Barrel exit is attached to calibrated model geometry: " + gun.Current.displayName);
            }
            UnityEngine.Object.Destroy(targetObject);
            var pose = motor.GetComponent<MuzeBodyPose>();
            Check(pose && pose.character && pose.character.GetComponentsInChildren<SkinnedMeshRenderer>().Length > 0,
                "Synty Polygon skinned character is bound to player");
            Check(pose.HandsRenderer && pose.HandsRenderer.enabled && pose.HandsRenderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off &&
                pose.character.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r != pose.HandsRenderer).All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly),
                "Hands are visible while torso, head and legs remain hidden");
            Check(gun.Model.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly),
                "Weapon remains visible while the player body is hidden");
            Check(pose.UsesAnimation && pose.character.GetComponent<Animator>().avatar.isHuman,
                "Downloaded Quaternius clips run through Polygon Humanoid avatar");
            Check(pose.character.GetComponent<Animator>().runtimeAnimatorController.animationClips.All(c => c.humanMotion),
                "Installed locomotion and weapon clips are retargetable Humanoid animations");
            foreach (var bone in pose.character.GetComponentsInChildren<Transform>().Where(t =>
                t.name == "Shoulder_R" || t.name == "Elbow_R" || t.name == "Hand_R" || t.name == "Hand_L"))
                results.Add("INFO " + bone.name + " camera local " + gun.view.transform.InverseTransformPoint(bone.position));
            foreach (var renderer in pose.character.GetComponentsInChildren<SkinnedMeshRenderer>())
                results.Add("INFO renderer " + renderer.name + " enabled=" + renderer.enabled + " visible=" + renderer.isVisible + " bounds=" + renderer.bounds);
            mouse = InputSystem.AddDevice<Mouse>(); mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState()); gun.Equip(1); yield return .35f;
            Keys(Key.W); yield return .18f; motor.Capture(false); Keys();
            Vector3 paused = motor.transform.position; yield return .2f;
            Check(motor.Speed < .01f && !motor.IsSprinting && Vector3.Distance(paused, motor.transform.position) < .02f,
                "Releasing the mouse stops movement and locomotion animation speed");
            Check(!gun.TryFire() && !gun.BeginReload(), "Unlocked cursor blocks firing and reload actions");
            int resumeShots = gun.ShotsFired;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 }); yield return .3f;
            Check(motor.Captured && gun.ShotsFired == resumeShots, "Resume click and its held button cannot fire an accidental automatic burst");
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return .1f;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 }); yield return .12f;
            Check(gun.ShotsFired > resumeShots, "A fresh click fires normally after resuming");
            InputSystem.QueueStateEvent(mouse, new MouseState()); motor.Respawn(); yield return .2f;
            gun.Equip(4); yield return .35f; bool slowShot = gun.TryFire(); yield return .03f;
            gun.Equip(1); yield return .3f; bool quickShot = gun.TryFire(); yield return .08f;
            Check(slowShot && quickShot, "Switching from sniper to rifle clears the previous weapon's long fire cooldown");
            motor.Respawn(); yield return .2f;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 }); yield return .4f;
            Check(gun.Aiming && gun.view.fieldOfView < 56, "Right mouse input enters ADS and narrows camera FOV");
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return .25f;
            gun.Equip(0); yield return .35f; int before = gun.ShotsFired;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 }); yield return .65f;
            Check(gun.ShotsFired == before + 1, "Holding left mouse fires semi-automatic pistol only once");
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return .1f;
            gun.Equip(1); yield return .35f; before = gun.ShotsFired;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 }); yield return .65f;
            Check(gun.ShotsFired >= before + 4, "Holding left mouse fires rifle repeatedly");
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return .1f;
            Keys(Key.LeftCtrl); yield return .4f;
            var controller = motor.GetComponent<CharacterController>(); controller.enabled = false;
            motor.transform.position = new Vector3(-14, .025f, 1); controller.enabled = true;
            yield return .2f; Keys(); yield return .4f;
            Check(motor.IsCrouching, "Low passage prevents standing through a roof");
            motor.Respawn(); yield return .5f;
            Check(!motor.IsCrouching, "Leaving low passage permits standing again");
            yield return CheckEnvironment(motor, gun);
            // Lethal damage and target reset use the same component as the range.
            var resetObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            resetObject.transform.position = Vector3.up * 30;
            var reset = resetObject.AddComponent<MuzeTarget>(); reset.respawnSeconds = .3f;
            reset.Hit(200, reset.transform.position, Vector3.forward, 1);
            Check(reset.Down && reset.Health == 0, "Lethal target hit disables further damage");
            yield return .6f;
            Check(!reset.Down && reset.Health == reset.maxHealth && reset.GetComponent<Collider>().enabled,
                "Downed target respawns with restored health and collision");
            UnityEngine.Object.Destroy(resetObject); gun.Equip(0); motor.Respawn();
            yield return .5f;
            bool visualDone = false;
            motor.StartCoroutine(CheckShotVisual(gun, pose, () => visualDone = true));
            float deadline = Time.realtimeSinceStartup + 75;
            while (!visualDone && Time.realtimeSinceStartup < deadline) yield return .1f;
            Check(visualDone, "Recoil and tracer regression checks completed");
        }
        static IEnumerator CheckEnvironment(MuzeMotor motor, MuzeShooter gun)
        {
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            bool environment = roots.Any(g => g.name == "Range Environment");
            Check(environment && RenderSettings.skybox && motor.view.clearFlags == CameraClearFlags.Skybox,
                "Finished range environment and daylight sky are installed");
            Check(roots.SelectMany(g => g.GetComponentsInChildren<Component>(true)).All(c => c != null),
                "Active scene has no missing script components");
            if (!environment) yield break;
            var controller = motor.GetComponent<CharacterController>();
            controller.enabled = false; motor.transform.position = new Vector3(-14, .04f, -2.8f); controller.enabled = true;
            Keys(Key.W, Key.LeftCtrl); yield return 1.2f;
            results.Add("INFO passage entry " + motor.transform.position + " height=" + controller.height + " crouch=" + motor.IsCrouching + " step=" + controller.stepOffset);
            Check(motor.transform.position.z > -.5f && motor.IsCrouching,
                "Player can enter the crouch passage without signs or scenery blocking the route");
            Keys(Key.W); yield return 1.5f; Keys(); yield return .1f;
            results.Add("INFO passage exit " + motor.transform.position + " height=" + controller.height + " crouch=" + motor.IsCrouching);
            Check(motor.transform.position.z > 3.2f && !motor.IsCrouching,
                "Player leaves the crouch passage and stands up safely");
            motor.Respawn(); yield return .2f;
            controller.enabled = false; motor.transform.position = new Vector3(14, .06f, .7f); controller.enabled = true;
            Keys(Key.W); yield return 1.25f; Keys();
            results.Add("INFO stair finish " + motor.transform.position);
            Check(motor.transform.position.z > 5 && motor.transform.position.y > .95f,
                "Player walks up the complete staircase without jumping or getting stuck");
            yield return .2f;
            controller.enabled = false; motor.transform.position = new Vector3(14, 1.16f, 6.3f); controller.enabled = true;
            yield return .2f; Keys(Key.W); yield return 1.2f; Keys(); yield return .12f;
            results.Add("INFO ramp finish " + motor.transform.position + " grounded=" + motor.Grounded);
            Check(motor.transform.position.z > 10 && motor.transform.position.y < .6f && motor.Grounded,
                "Stair landing connects to a walkable descending ramp");
            Check(Mathf.Abs(motor.transform.position.x - 14) < .2f,
                "Ramp corridor does not push the player sideways into scenery");
            motor.Respawn(); yield return .2f;
            Vector3 spawn = motor.transform.position;
            var prop = UnityEngine.Object.FindAnyObjectByType<MuzeRangeProp>();
            if (prop)
            {
                var body = prop.GetComponent<Rigidbody>(); Vector3 start = body.position;
                body.position = new Vector3(0, -4, 0); yield return .15f;
                Check(Vector3.Distance(body.position, start) < .2f, "Equipment crates return safely when they fall off the island");
            }
            else Check(false, "Equipment crates have fall recovery");
            controller.enabled = false; motor.transform.position = new Vector3(48, -3, -10); controller.enabled = true;
            yield return .2f;
            Check(Vector3.Distance(motor.transform.position, spawn) < .3f && motor.Grounded,
                "Falling into the ocean returns the player to a safe spawn");
            gun.Equip(1); yield return .35f; gun.TryFire(); yield return .12f; gun.BeginReload();
            motor.transform.rotation = Quaternion.Euler(0, 65, 0); motor.Respawn(); yield return .15f;
            Check(!gun.Reloading && !motor.IsCrouching && !motor.IsSprinting && Mathf.Abs(motor.Pitch) < .01f &&
                Quaternion.Angle(motor.transform.rotation, Quaternion.identity) < .01f && controller.height > 1.8f,
                "Respawn resets facing, camera, stance and unfinished reload");
        }
        static IEnumerator CheckShotVisual(MuzeShooter gun, MuzeBodyPose pose, Action done)
        {
            yield return CheckCentredAim(gun);
            var hand = pose.character.GetComponentsInChildren<Transform>().First(t => t.name == "Hand_R");
            Quaternion before = Quaternion.Inverse(gun.weaponRoot.rotation) * hand.rotation;
            gun.TryFire(); yield return new WaitForEndOfFrame();
            var trace = gun.LastTrace;
            Check(trace && Vector3.Distance(trace.Origin, gun.LastShotOrigin) < .0001f &&
                Vector3.Angle(gun.LastShotDirection, gun.Muzzle.forward) < .01f,
                "Damage ray and tracer use the final recoiled barrel origin and axis");
            Vector3 traceOrigin = trace ? trace.Origin : Vector3.zero;
            yield return new WaitForEndOfFrame();
            Check(!trace || trace.Origin == traceOrigin, "Fired tracer stays in world space while the weapon moves");
            for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(.18f); gun.TryFire(); }
            yield return new WaitForEndOfFrame();
            Quaternion after = Quaternion.Inverse(gun.weaponRoot.rotation) * hand.rotation;
            Check(Quaternion.Angle(before, after) < .05f,
                "Hand keeps its weapon-relative orientation throughout repeated recoil");
            for (int slot = 0; slot < gun.weapons.Length; slot++)
            {
                gun.Equip(slot); yield return new WaitForSeconds(.32f);
                Check(gun.Current.calibratedGrips && Vector3.Distance(pose.RightPalmContact, gun.RightPalmTarget) < .008f &&
                    Vector3.Distance(pose.LeftPalmContact, gun.LeftPalmTarget) < .008f,
                    "Both palms contact individual weapon grip points at hip: " + gun.Current.displayName);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 }); yield return new WaitForSeconds(.65f);
                Vector3 sight = gun.view.transform.InverseTransformPoint(gun.Sight.position);
                Check(gun.Aiming && Mathf.Abs(sight.x) < .006f && Mathf.Abs(sight.y) < .006f &&
                    Vector3.Angle(gun.BoreDirection, gun.AimPoint - gun.Muzzle.position) < .05f,
                    "ADS centres the real sight and converges the barrel on the centre aim: " + gun.Current.displayName);
                Check(Vector3.Distance(pose.RightPalmContact, gun.RightPalmTarget) < .008f && Vector3.Distance(pose.LeftPalmContact, gun.LeftPalmTarget) < .008f,
                    "Both palms stay seated on the weapon during ADS: " + gun.Current.displayName);
                InputSystem.QueueStateEvent(mouse, new MouseState()); yield return new WaitForSeconds(.25f);
                bool fired = gun.TryFire(); yield return new WaitForEndOfFrame();
                Check(Vector3.Angle(gun.LastShotDirection, gun.Muzzle.forward) < .01f && gun.LastShotFrame == Time.frameCount,
                    "Shot follows barrel direction after recoil: " + gun.Current.displayName);
                Vector3 aimScreen = gun.view.WorldToViewportPoint(gun.AimPoint);
                Check(Mathf.Abs(aimScreen.x - .5f) < .0001f && Mathf.Abs(aimScreen.y - .5f) < .0001f &&
                    Vector3.Angle(gun.LastShotDirection, gun.AimPoint - gun.LastShotOrigin) < .05f,
                    "Recoiling barrel still fires at the fixed screen-centre aim: " + gun.Current.displayName);
                bool shotgun = gun.Current.pellets > 1;
                Check(fired && gun.motor.RecoilOffset.x > .07f && gun.motor.RecoilOffset.x < (shotgun ? 2.5f : 1.8f) &&
                    gun.WeaponKickback > .003f && gun.WeaponRecoil.x < -.1f && gun.WeaponRecoil.magnitude < (shotgun ? 5.6f : 4.2f),
                    "Shot has the intended bounded camera and weapon kick: " + gun.Current.displayName);
                Check(gun.LastShotClip == gun.Current.fireSound && gun.ShotAudioPlaying && gun.LastShotClip.loadState == AudioDataLoadState.Loaded,
                    "Firing plays the equipped weapon's own imported shot: " + gun.Current.displayName);
                if (shotgun) Check(gun.motor.RecoilOffset.x > 1.25f && gun.WeaponKickback > .026f && Mathf.Abs(gun.WeaponRecoil.x) > 2.5f,
                    "Shotgun has a distinctly stronger kick than its previous light profile");
                Check(Vector3.Distance(pose.RightPalmContact, gun.RightPalmTarget) < .008f && Vector3.Distance(pose.LeftPalmContact, gun.LeftPalmTarget) < .008f,
                    "Recoil preserves both hand contacts: " + gun.Current.displayName);
                yield return CheckReloadPose(gun, pose);
                yield return new WaitForSeconds(1.3f);
                Check(gun.motor.RecoilOffset.magnitude < .08f && gun.WeaponKickback < .001f && gun.WeaponRecoil.magnitude < .08f,
                    "Camera and weapon settle after firing: " + gun.Current.displayName);
                Quaternion savedView = gun.view.transform.localRotation; gun.motor.enabled = false;
                bool seatedAtPitch = true;
                foreach (float pitch in new[] { -65f, 60f })
                {
                    gun.view.transform.localRotation = Quaternion.Euler(pitch, 0, 0); yield return new WaitForEndOfFrame();
                    seatedAtPitch &= Vector3.Distance(pose.RightPalmContact, gun.RightPalmTarget) < .008f &&
                        Vector3.Distance(pose.LeftPalmContact, gun.LeftPalmTarget) < .008f;
                }
                gun.view.transform.localRotation = savedView; gun.motor.enabled = true;
                Check(seatedAtPitch, "Hand contacts survive looking steeply up and down: " + gun.Current.displayName);
            }
            gun.Equip(1); yield return new WaitForSeconds(.32f);
            gun.TryFire(); yield return new WaitForEndOfFrame(); float firstRise = gun.motor.RecoilTarget.x;
            for (int shot = 0; shot < 4; shot++) { yield return new WaitForSeconds(.1f); gun.TryFire(); }
            Check(gun.motor.RecoilTarget.x > firstRise * 2 && gun.motor.RecoilTarget.x <= gun.Current.maximumCameraRise,
                "Rifle burst accumulates bounded upward recoil");
            Check(gun.motor.RecoilTarget.x <= 2.3f && Mathf.Abs(gun.WeaponRecoil.x) <= 1.8f,
                "Rifle burst stays below the reduced camera and muzzle-rise limits");
            gun.Equip(1); yield return new WaitForSeconds(.32f);
            gun.TryFire(); float hipRise = gun.motor.RecoilTarget.x;
            gun.Equip(1); yield return new WaitForSeconds(.32f);
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 }); yield return new WaitForSeconds(.15f);
            gun.TryFire();
            Check(gun.Aiming && gun.motor.RecoilTarget.x < hipRise * .8f,
                "Aiming reduces recoil compared with hip fire");
            InputSystem.QueueStateEvent(mouse, new MouseState());
            gun.Equip(0);
            Check(gun.motor.RecoilOffset == Vector2.zero && gun.WeaponKickback == 0,
                "Weapon change clears the previous weapon's recoil");
            gun.Equip(1); yield return new WaitForSeconds(.32f); gun.TryFire(); yield return new WaitForSeconds(.12f);
            gun.BeginReload(); yield return new WaitForSeconds(.35f); gun.Equip(2); yield return new WaitForEndOfFrame();
            Check(!gun.Reloading && Vector3.Distance(pose.LeftPalmContact, gun.LeftPalmTarget) < .008f &&
                Vector3.Distance(pose.RightPalmContact, gun.RightPalmTarget) < .008f,
                "Switching during reload immediately restores the new weapon's two-hand grip");
            gun.Equip(0);
            var ragdoll = gun.GetComponent<MuzeKnockoutRagdoll>();
            Check(ragdoll && ragdoll.Ready && ragdoll.Bodies.All(b => b.isKinematic && !b.GetComponent<Collider>().enabled),
                "Ragdoll physics is dormant during normal animation");
            Check(pose.enabled && pose.character.GetComponent<Animator>().enabled && pose.character.GetComponentsInChildren<Renderer>().Any(r => r.enabled),
                "Normal play animates the hidden player rig");
            if (ragdoll && ragdoll.Ready)
            {
                ragdoll.KnockOut(.9f, -gun.transform.forward * 2);
                Check(ragdoll.IsKnockedOut && gun.motor.KnockedOut && ragdoll.Bodies.All(b => !b.isKinematic),
                    "Knockout switches to a free dynamic ragdoll");
                Check(ragdoll.VisibleCharacter.GetComponentsInChildren<Renderer>().All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly),
                    "Player cannot see its own body during knockout either");
                Check(!gun.TryFire() && !gun.GetComponent<CharacterController>().enabled && !pose.enabled,
                    "Knockout blocks shooting, animation and capsule movement");
                float pelvisY = ragdoll.Bodies[0].position.y;
                yield return new WaitForSeconds(.35f);
                Check(ragdoll.Bodies[0].position.y < pelvisY - .05f, "Unconscious ragdoll falls under gravity");
                yield return new WaitForSeconds(.8f);
                Check(!ragdoll.IsKnockedOut && !gun.motor.KnockedOut && pose.enabled && gun.GetComponent<CharacterController>().enabled,
                    "Knockout timer restores animation and player control");
                Check(ragdoll.Bodies.All(b => b.isKinematic && !b.GetComponent<Collider>().enabled),
                    "Recovered player has no active ragdoll simulation");
                gun.motor.Respawn();
            }
            var dummy = UnityEngine.Object.FindAnyObjectByType<MuzeTrainingDummy>();
            Check(dummy && dummy.Ready && dummy.character.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On),
                "Separate full-body training dummy is visible in the scene");
            if (dummy && dummy.Ready)
            {
                dummy.Hit(18, dummy.Chest.position, gun.transform.forward, 3);
                yield return new WaitForEndOfFrame();
                Check(dummy.LastReactionStrength > 5 && !dummy.Down && dummy.Bodies.All(b => b.isKinematic),
                    "Nonlethal dummy hit reacts visibly while retaining animated, non-ragdoll movement");
                Check(Physics.Raycast(gun.view.transform.position, (dummy.Chest.position - gun.view.transform.position).normalized,
                    out RaycastHit dummyHit, 30, gun.hitMask, QueryTriggerInteraction.Ignore) && dummyHit.collider.GetComponentInParent<MuzeTrainingDummy>() == dummy,
                    "Player weapon ray can reach the visible dummy colliders");
                dummy.Hit(dummy.Health - 1, dummy.Chest.position, Vector3.forward, 0);
                gun.Equip(0); yield return new WaitForSeconds(.35f);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 }); yield return new WaitForSeconds(.65f);
                var data = gun.Current; float savedRecoil = data.recoil, savedRise = data.weaponMuzzleRise, savedSpread = data.aimSpread;
                data.recoil = data.weaponMuzzleRise = data.aimSpread = 0;
                gun.motor.enabled = false; gun.view.transform.LookAt(dummy.Chest.position);
                int kills = gun.Kills; bool firedAtDummy = gun.TryFire(); yield return new WaitForEndOfFrame();
                Check(firedAtDummy && dummy.Down && gun.Kills == kills + 1,
                    "Actual weapon hit damages and knocks down the training dummy");
                Check(gun.LastHitKilled && gun.LastHitDamage == 1 && gun.HitUntil > Time.time,
                    "Lethal hit uses distinct knockout feedback and reports remaining damage");
                data.recoil = savedRecoil; data.weaponMuzzleRise = savedRise; data.aimSpread = savedSpread;
                gun.motor.enabled = true; InputSystem.QueueStateEvent(mouse, new MouseState());
                Check(dummy.Bodies.All(b => !b.isKinematic), "Downed dummy becomes a dynamic ragdoll");
                yield return new WaitForSeconds(dummy.resetSeconds + .2f);
                Check(!dummy.Down && dummy.Health == dummy.maxHealth && dummy.Bodies.All(b => b.isKinematic),
                    "Training dummy stands back up with restored health");
                dummy.ResetDummy(); gun.motor.Respawn(); gun.Equip(0);
            }
            done();
        }
        static IEnumerator CheckCentredAim(MuzeShooter gun)
        {
            gun.Equip(1); yield return new WaitForSeconds(.35f);
            gun.motor.enabled = false;
            Quaternion cameraRotation = gun.view.transform.rotation;
            var targetObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            targetObject.name = "Centred aim validation target";
            targetObject.transform.localScale = new Vector3(.6f, .6f, .2f);
            var target = targetObject.AddComponent<MuzeTarget>();
            foreach (float distance in new[] { 3f, 7f })
            {
                targetObject.transform.position = gun.view.transform.position + gun.view.transform.forward * distance;
                yield return new WaitForSeconds(.15f);
                Check(Vector3.Distance(gun.AimPoint, targetObject.transform.position) < .12f &&
                    Vector3.Angle(gun.BoreDirection, gun.AimPoint - gun.Muzzle.position) < .05f,
                    "Near and far surfaces use the same centred aim and matching barrel: " + distance + "m");
            }
            targetObject.transform.position += gun.view.transform.right * .9f;
            yield return new WaitForSeconds(.15f);
            float health = target.Health;
            bool fired = gun.TryFire(); yield return new WaitForEndOfFrame();
            Check(fired && target.Health == health && Quaternion.Angle(cameraRotation, gun.view.transform.rotation) < .001f &&
                Vector3.Distance(gun.AimPoint, targetObject.transform.position) > .6f,
                "Nearby off-centre targets cannot pull the camera, aim point or shot towards themselves");
            targetObject.transform.position = gun.view.transform.position + gun.view.transform.forward * 3;
            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.name = "Close cover validation";
            cover.transform.position = gun.view.transform.position + gun.view.transform.forward * .25f;
            cover.transform.localScale = new Vector3(3, 3, .08f);
            yield return new WaitForSeconds(.2f);
            fired = gun.TryFire(); yield return new WaitForEndOfFrame();
            Check(fired && target.Health == health && gun.LastTrace &&
                Vector3.Distance(gun.LastTrace.Destination, cover.transform.position) < .2f,
                "Cover between the camera and muzzle blocks shots instead of firing through it");
            UnityEngine.Object.Destroy(cover); UnityEngine.Object.Destroy(targetObject);
            gun.motor.enabled = true; gun.Equip(0); yield return new WaitForSeconds(.35f);
        }
        static IEnumerator CheckReloadPose(MuzeShooter gun, MuzeBodyPose pose)
        {
            bool began = gun.BeginReload();
            Check(began, "Weapon starts a reload pose after firing: " + gun.Current.displayName);
            if (!began) yield break;
            var hand = pose.character.GetComponentsInChildren<Transform>().First(t => t.name == "Hand_L");
            var finger = hand.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("Finger_01"));
            Vector3 scale = hand.localScale;
            Quaternion fingerRotation = finger.localRotation;
            Quaternion previous = Quaternion.Inverse(gun.weaponRoot.rotation) * hand.rotation;
            bool seated = true, stable = true, smooth = true; int captures = 0;
            float timeout = Time.realtimeSinceStartup + gun.Current.reloadSeconds + 2;
            while (gun.Reloading && Time.realtimeSinceStartup < timeout)
            {
                yield return new WaitForEndOfFrame();
                seated &= Vector3.Distance(pose.RightPalmContact, gun.RightPalmTarget) < .008f &&
                    Vector3.Distance(pose.LeftPalmContact, pose.LeftPoseTarget) < .008f &&
                    Quaternion.Angle(pose.LeftHandRotation, pose.LeftPoseRotation) < .05f;
                stable &= Vector3.Distance(hand.localScale, scale) < .0001f && Quaternion.Angle(finger.localRotation, fingerRotation) < .05f;
                Quaternion relative = Quaternion.Inverse(gun.weaponRoot.rotation) * hand.rotation;
                smooth &= Quaternion.Angle(previous, relative) / Mathf.Max(.001f, Time.unscaledDeltaTime) < 1300;
                previous = relative;
                if (gun.Reloading && captures < 3 && gun.ReloadProgress >= new[] { .18f, .52f, .82f }[captures])
                {
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MuzeReload-" + gun.Index + "-" + captures + ".png")); captures++;
                }
            }
            yield return new WaitForEndOfFrame();
            Check(seated, "Reload keeps right grip and solves left palm and wrist every frame: " + gun.Current.displayName);
            Check(stable && smooth, "Reload preserves finger pose, hand scale and continuous wrist rotation: " + gun.Current.displayName);
            Check(!gun.Reloading && Vector3.Distance(pose.LeftPalmContact, gun.LeftPalmTarget) < .008f,
                "Reload returns the support hand to its weapon grip: " + gun.Current.displayName);
        }
        static void Cleanup()
        {
            EditorApplication.update -= Tick; flow = null;
            nestedFlows.Clear();
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            keyboard = null;
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            mouse = null;
        }
        static void Finish()
        {
            Directory.CreateDirectory("Temp");
            string report = SessionState.GetBool("MuzeEnvironmentOnly", false) ? "Temp/MuzeEnvironmentValidation.txt" : "Temp/MuzeValidation.txt";
            File.WriteAllText(report, string.Join("\n", results) + "\nRESULT: " + (failed ? "FAIL" : "PASS"));
            Debug.Log("MUZE_CHECKS_" + (failed ? "FAIL" : "PASS") + ": " + results.Count + " checks; Temp/MuzeValidation.txt");
            SessionState.SetBool("MuzeChecks", false); Cleanup(); EditorApplication.isPlaying = false;
        }
    }
}

