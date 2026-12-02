using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Muze
{
    [DefaultExecutionOrder(60)]
    [RequireComponent(typeof(MuzeBodyPose))]
    public class MuzeKnockoutRagdoll : MonoBehaviour
    {
        public Mesh firstPersonBodyMesh;
        public float defaultKnockoutSeconds = 3;
        public bool IsKnockedOut { get; private set; }
        public bool Ready => parts.Count == 16;
        public IReadOnlyList<Rigidbody> Bodies => parts.Select(p => p.body).ToArray();
        public Transform VisibleCharacter => IsKnockedOut ? fallen : pose.character;
        class Part { public Transform target; public Rigidbody body; public Collider collider; }
        readonly List<Part> parts = new List<Part>();
        MuzeBodyPose pose;
        MuzeMotor motor;
        MuzeShooter gun;
        Animator animator;
        Transform fallen;
        GameObject physicsRoot;
        Renderer[] renderers;
        bool[] rendererStates;
        float wakeAt;
        Vector3 safePosition;
        static readonly string[] Names = { "Hips", "Spine_01", "Spine_03", "Head", "Shoulder_R", "Elbow_R", "Hand_R",
            "Shoulder_L", "Elbow_L", "Hand_L", "UpperLeg_R", "LowerLeg_R", "Ankle_R", "UpperLeg_L", "LowerLeg_L", "Ankle_L" };
        protected virtual void Start()
        {
            pose = GetComponent<MuzeBodyPose>(); motor = pose.motor; gun = pose.shooter;
            animator = pose.character.GetComponent<Animator>();
            physicsRoot = new GameObject("Knockout physics only");
            fallen = Instantiate(pose.character.gameObject, pose.character.position, pose.character.rotation, physicsRoot.transform).transform;
            fallen.name = "Unconscious Polygon body"; fallen.GetComponent<Animator>().enabled = false;
            var bones = fallen.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var targets = pose.character.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            foreach (var t in bones.Values) t.gameObject.layer = 2;
            foreach (var r in fallen.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            foreach (string name in Names)
            {
                Transform bone = bones[name]; var body = bone.gameObject.AddComponent<Rigidbody>();
                body.mass = name == "Hips" ? 10 : name.StartsWith("Spine") ? 6 : name.StartsWith("Hand") ? .7f : 2.5f;
                body.isKinematic = true; body.interpolation = RigidbodyInterpolation.Interpolate;
                body.solverIterations = 12; body.solverVelocityIterations = 8;
                body.linearDamping = .2f; body.angularDamping = .6f;
                Collider shape;
                if (name == "Head") { var head = bone.gameObject.AddComponent<SphereCollider>(); head.radius = .12f; shape = head; }
                else
                {
                    Vector3 segment = bone.childCount > 0 ? bone.GetChild(0).localPosition : Vector3.right * .12f;
                    var capsule = bone.gameObject.AddComponent<CapsuleCollider>();
                    capsule.radius = name == "Hips" || name.StartsWith("Spine") ? .10f : .055f;
                    capsule.center = segment * .5f;
                    Vector3 a = new Vector3(Mathf.Abs(segment.x), Mathf.Abs(segment.y), Mathf.Abs(segment.z));
                    capsule.direction = a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2;
                    capsule.height = Mathf.Max(segment.magnitude, capsule.radius * 2); shape = capsule;
                }
                shape.enabled = false; parts.Add(new Part { target = targets[name], body = body, collider = shape });
            }
            foreach (var p in parts.Skip(1))
            {
                Transform ancestor = p.body.transform.parent; Part parent = null;
                while (ancestor && (parent = parts.FirstOrDefault(q => q.body.transform == ancestor)) == null) ancestor = ancestor.parent;
                var joint = p.body.gameObject.AddComponent<CharacterJoint>(); joint.connectedBody = parent?.body;
                joint.enableProjection = true;
                joint.lowTwistLimit = new SoftJointLimit { limit = -65 }; joint.highTwistLimit = new SoftJointLimit { limit = 65 };
                joint.swing1Limit = joint.swing2Limit = new SoftJointLimit { limit = 75 };
            }
            foreach (var a in parts)
            {
                foreach (var b in parts) if (a != b) Physics.IgnoreCollision(a.collider, b.collider);
                Physics.IgnoreCollision(a.collider, GetComponent<CharacterController>());
            }
            fallen.gameObject.SetActive(false);
            var skin = pose.character.GetComponentsInChildren<SkinnedMeshRenderer>().First();
            if (firstPersonBodyMesh)
            {
                var shadowObject = new GameObject("Complete animated body shadow"); shadowObject.transform.SetParent(skin.transform, false);
                var shadow = shadowObject.AddComponent<SkinnedMeshRenderer>(); shadow.sharedMesh = skin.sharedMesh;
                shadow.sharedMaterials = skin.sharedMaterials; shadow.bones = skin.bones; shadow.rootBone = skin.rootBone;
                shadow.shadowCastingMode = ShadowCastingMode.ShadowsOnly; shadow.updateWhenOffscreen = true;
                skin.sharedMesh = firstPersonBodyMesh;
            }
            foreach (var r in pose.character.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            pose.RefreshVisibility();
            renderers = pose.character.GetComponentsInChildren<Renderer>(); rendererStates = renderers.Select(r => r.enabled).ToArray();
        }
        protected virtual void Update()
        {
            if (!Ready) return;
            if (!IsKnockedOut && motor.Captured && MuzeInput.Pressed(Key.K)) KnockOut(defaultKnockoutSeconds, -transform.forward * 2);
            if (IsKnockedOut && (Time.time >= wakeAt || MuzeInput.Pressed(Key.Backspace) || parts[0].body.position.y < motor.fallResetHeight)) WakeUp();
        }
        public void KnockOut(float seconds, Vector3 impulse)
        {
            if (!Ready || IsKnockedOut) return;
            safePosition = transform.position;
            Vector3 velocity = motor.PlanarVelocity;
            fallen.SetPositionAndRotation(pose.character.position, pose.character.rotation);
            fallen.gameObject.SetActive(true);
            foreach (var p in parts)
            {
                p.body.position = p.target.position; p.body.rotation = p.target.rotation;
                p.collider.enabled = true; p.body.isKinematic = false;
                p.body.linearVelocity = velocity; p.body.angularVelocity = Vector3.zero;
            }
            IsKnockedOut = true; wakeAt = Time.time + Mathf.Max(.2f, seconds);
            pose.enabled = false; animator.enabled = false;
            foreach (var r in renderers) r.enabled = false;
            gun.CancelActions(); gun.weaponRoot.gameObject.SetActive(false); motor.SetKnockedOut(true, safePosition);
            parts[0].body.AddForce(impulse, ForceMode.Impulse);
            UpdateCamera(true);
        }
        public void WakeUp()
        {
            if (!IsKnockedOut) return;
            Vector3 recovery = safePosition;
            Vector3 pelvis = parts[0].body.position;
            if (Physics.Raycast(pelvis + Vector3.up, Vector3.down, out RaycastHit floor, 4, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                Vector3 candidate = floor.point + Vector3.up * .04f;
                if (!Physics.CheckCapsule(candidate + Vector3.up * .31f, candidate + Vector3.up * 1.54f, .29f,
                    ~(1 << 2), QueryTriggerInteraction.Ignore)) recovery = candidate;
            }
            foreach (var p in parts) { p.body.isKinematic = true; p.collider.enabled = false; }
            fallen.gameObject.SetActive(false); IsKnockedOut = false;
            motor.SetKnockedOut(false, recovery); animator.enabled = true; animator.Rebind(); animator.Update(0); pose.enabled = true;
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = rendererStates[i];
            gun.weaponRoot.gameObject.SetActive(true); gun.Equip(gun.Index);
        }
        protected virtual void LateUpdate() { if (IsKnockedOut) UpdateCamera(false); }
        void UpdateCamera(bool snap)
        {
            Vector3 focus = parts[0].body.position + Vector3.up * .25f;
            Vector3 offset = -transform.forward * 3 + Vector3.up * 1.5f;
            if (Physics.SphereCast(focus, .15f, offset.normalized, out RaycastHit wall, offset.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore))
                offset = offset.normalized * Mathf.Max(.4f, wall.distance - .2f);
            var camera = motor.view.transform;
            camera.position = snap ? focus + offset : Vector3.Lerp(camera.position, focus + offset, 1 - Mathf.Exp(-8 * Time.deltaTime));
            camera.rotation = Quaternion.LookRotation(focus - camera.position); motor.view.fieldOfView = 70;
        }
        protected virtual void OnDestroy() { if (physicsRoot) Destroy(physicsRoot); }
    }
}
