using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Muze
{
    public sealed class MuzeTrainingDummy : MonoBehaviour
    {
        public Transform character;
        public TextMesh label;
        public float maxHealth = 100, resetSeconds = 4;
        public float Health { get; private set; }
        public bool Down { get; private set; }
        public bool Ready => parts.Count == 16;
        public Transform Chest => parts.FirstOrDefault(p => p.body.name == "Spine_03")?.body.transform;
        public IReadOnlyList<Rigidbody> Bodies => parts.Select(p => p.body).ToArray();
        class Part { public Rigidbody body; }
        readonly List<Part> parts = new List<Part>();
        Transform[] bones;
        Vector3[] positions;
        Quaternion[] rotations;
        Animator animator;
        Vector3 start;
        Quaternion startRotation;
        Transform reactionBone;
        Quaternion reactionBase;
        Vector3 hitRotation;
        float reactionUntil, flashUntil;
        bool reactionApplied;
        SkinnedMeshRenderer[] skins;
        MaterialPropertyBlock flashBlock;
        public float LastReactionStrength { get; private set; }
        static readonly string[] Names = { "Hips", "Spine_01", "Spine_03", "Head", "Shoulder_R", "Elbow_R", "Hand_R",
            "Shoulder_L", "Elbow_L", "Hand_L", "UpperLeg_R", "LowerLeg_R", "Ankle_R", "UpperLeg_L", "LowerLeg_L", "Ankle_L" };
        void Start()
        {
            start = transform.position; startRotation = transform.rotation;
            animator = character.GetComponent<Animator>();
            skins = character.GetComponentsInChildren<SkinnedMeshRenderer>(); flashBlock = new MaterialPropertyBlock();
            bones = character.GetComponentsInChildren<Transform>();
            positions = bones.Select(b => b.localPosition).ToArray(); rotations = bones.Select(b => b.localRotation).ToArray();
            foreach (var b in bones) b.gameObject.layer = 0;
            foreach (var r in character.GetComponentsInChildren<Renderer>())
            {
                r.enabled = true; r.shadowCastingMode = ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
            }
            foreach (string name in Names)
            {
                Transform bone = bones.First(b => b.name == name);
                var body = bone.gameObject.AddComponent<Rigidbody>(); body.isKinematic = true;
                body.mass = name == "Hips" ? 10 : name.StartsWith("Spine") ? 6 : 2;
                body.interpolation = RigidbodyInterpolation.Interpolate; body.solverIterations = 12; body.solverVelocityIterations = 8;
                body.angularDamping = .5f; body.linearDamping = .15f;
                if (name == "Head") bone.gameObject.AddComponent<SphereCollider>().radius = .12f;
                else
                {
                    Vector3 segment = bone.childCount > 0 ? bone.GetChild(0).localPosition : Vector3.right * .12f;
                    var capsule = bone.gameObject.AddComponent<CapsuleCollider>();
                    capsule.radius = name == "Hips" || name.StartsWith("Spine") ? .105f : .055f;
                    capsule.center = segment * .5f;
                    var a = new Vector3(Mathf.Abs(segment.x), Mathf.Abs(segment.y), Mathf.Abs(segment.z));
                    capsule.direction = a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2;
                    capsule.height = Mathf.Max(segment.magnitude, capsule.radius * 2);
                }
                parts.Add(new Part { body = body });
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
            foreach (var a in parts) foreach (var b in parts)
                if (a != b) Physics.IgnoreCollision(a.body.GetComponent<Collider>(), b.body.GetComponent<Collider>());
            Health = maxHealth;
        }
        public bool Hit(float damage, Vector3 point, Vector3 direction, float impulse)
        {
            if (!Ready || Down) return false;
            Health = Mathf.Max(0, Health - damage);
            flashUntil = Time.time + .09f;
            if (Health > 0)
            {
                animator.SetTrigger("Hit");
                ClearReaction();
                reactionBone = parts.Where(p => p.body.name == "Head" || p.body.name == "Spine_03" || p.body.name.StartsWith("Shoulder"))
                    .OrderBy(p => (p.body.worldCenterOfMass - point).sqrMagnitude).First().body.transform;
                Vector3 local = character.InverseTransformDirection(direction);
                LastReactionStrength = Mathf.Clamp(impulse * 1.8f + damage * .14f, 5, 14);
                hitRotation = new Vector3(local.z, 0, -local.x) * LastReactionStrength;
                reactionUntil = Time.time + .23f; return false;
            }
            ClearReaction();
            Down = true; animator.enabled = false;
            foreach (var p in parts) p.body.isKinematic = false;
            var nearest = parts.OrderBy(p => (p.body.worldCenterOfMass - point).sqrMagnitude).First().body;
            nearest.AddForceAtPosition(direction * impulse, point, ForceMode.Impulse);
            StartCoroutine(ResetAfterDelay()); return true;
        }
        IEnumerator ResetAfterDelay() { yield return new WaitForSeconds(resetSeconds); ResetDummy(); }
        public void ResetDummy()
        {
            if (!Ready) return;
            StopAllCoroutines();
            ClearReaction(); reactionUntil = flashUntil = 0;
            foreach (var p in parts)
            {
                if (!p.body.isKinematic) p.body.linearVelocity = p.body.angularVelocity = Vector3.zero;
                p.body.isKinematic = true;
            }
            transform.SetPositionAndRotation(start, startRotation);
            for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i]; }
            animator.enabled = true; animator.Rebind(); animator.Update(0); Health = maxHealth; Down = false;
        }
        void LateUpdate()
        {
            if (!Down && reactionBone && Time.time < reactionUntil)
            {
                float t = 1 - (reactionUntil - Time.time) / .23f;
                float strength = Mathf.Sin(Mathf.Clamp01(t / .2f) * Mathf.PI * .5f) * Mathf.Pow(1 - t, 2);
                reactionBase = reactionBone.localRotation;
                reactionBone.localRotation *= Quaternion.Euler(hitRotation * strength); reactionApplied = true;
            }
            foreach (var skin in skins)
            {
                skin.GetPropertyBlock(flashBlock);
                flashBlock.SetColor("_BaseColor", Time.time < flashUntil ? new Color(1, .72f, .48f) : Color.white);
                skin.SetPropertyBlock(flashBlock);
            }
            if (!label) return;
            label.text = Down ? "KUKLA / BAYILDI" : $"KUKLA / {Mathf.CeilToInt(Health)} CAN";
            label.transform.position = Down && Ready ? parts[0].body.position + Vector3.up * .8f : transform.position + Vector3.up * 2.15f;
            if (Camera.main) label.transform.rotation = Quaternion.LookRotation(label.transform.position - Camera.main.transform.position);
        }
        void Update() { ClearReaction(); }
        void ClearReaction()
        {
            if (reactionApplied && reactionBone) reactionBone.localRotation = reactionBase;
            reactionApplied = false;
        }
    }
}
