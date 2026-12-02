using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Muze
{
    [DefaultExecutionOrder(40)]
    public sealed class MuzeBodyPose : MonoBehaviour
    {
        public MuzeMotor motor;
        public MuzeShooter shooter;
        public Transform character;
        public Mesh firstPersonHandsMesh;
        public SkinnedMeshRenderer HandsRenderer { get; private set; }
        Transform upperR, lowerR, handR, upperL, lowerL, handL, legR, legL, head;
        Quaternion legRRest, legLRest;
        Quaternion upperRRest, lowerRRest, upperLRest, lowerLRest;
        Vector3 upperRPosition, upperLPosition, palmR, palmL;
        Vector3 handRScale, handLScale;
        Quaternion palmFrameR, palmFrameL;
        Transform[] fingersR, fingersL;
        Quaternion[] fingersRRest, fingersLRest;
        Transform sleeveR, sleeveL;
        Mesh sleeveMeshR, sleeveMeshL;
        Material sleeveMaterial;
        Material gloveMaterial, gloveTrimMaterial;
        public Vector3 RightPalmContact => handR.TransformPoint(palmR);
        public Vector3 LeftPalmContact => handL.TransformPoint(palmL);
        public Vector3 LeftPoseTarget { get; private set; }
        public Quaternion LeftHandRotation => handL.rotation;
        public Quaternion LeftPoseRotation { get; private set; }
        public bool UsesAnimation => animator && animator.enabled && animator.runtimeAnimatorController;
        Animator animator;
        Transform Bone(string name) => character.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == name);
        void Start()
        {
            animator = character.GetComponent<Animator>();
            if (animator && !animator.runtimeAnimatorController) animator.enabled = false;
            upperR = Bone("Shoulder_R"); lowerR = Bone("Elbow_R"); handR = Bone("Hand_R");
            upperL = Bone("Shoulder_L"); lowerL = Bone("Elbow_L"); handL = Bone("Hand_L");
            legR = Bone("UpperLeg_R"); legL = Bone("UpperLeg_L"); head = Bone("Head");
            if (legR) legRRest = legR.localRotation; if (legL) legLRest = legL.localRotation;
            if (upperR) upperRRest = upperR.localRotation; if (lowerR) lowerRRest = lowerR.localRotation;
            if (upperL) upperLRest = upperL.localRotation; if (lowerL) lowerLRest = lowerL.localRotation;
            upperRPosition = upperR.localPosition; upperLPosition = upperL.localPosition;
            handRScale = handR.localScale * .76f; handLScale = handL.localScale * .76f;
            PalmBasis(handR, out palmR, out palmFrameR); PalmBasis(handL, out palmL, out palmFrameL);
            fingersR = handR.GetComponentsInChildren<Transform>().Where(t => t != handR).ToArray();
            fingersL = handL.GetComponentsInChildren<Transform>().Where(t => t != handL).ToArray();
            fingersRRest = fingersR.Select(t => t.localRotation).ToArray(); fingersLRest = fingersL.Select(t => t.localRotation).ToArray();
            if (head && !GetComponent<MuzeKnockoutRagdoll>()) head.localScale = Vector3.one * .001f;
            if (!UsesAnimation) { CurlFingers(handR, 1); CurlFingers(handL, -1); }
            foreach (var r in character.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            foreach (var r in character.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen = true;
                r.localBounds = new Bounds(Vector3.up, Vector3.one * 4);
            }
            if (firstPersonHandsMesh)
            {
                var source = character.GetComponentsInChildren<SkinnedMeshRenderer>().First();
                var handsObject = new GameObject("First person hands only"); handsObject.layer = 2;
                handsObject.transform.SetParent(source.transform, false);
                HandsRenderer = handsObject.AddComponent<SkinnedMeshRenderer>();
                gloveMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                gloveMaterial.color = new Color(.19f, .27f, .36f); gloveMaterial.SetFloat("_Smoothness", .16f);
                gloveTrimMaterial = new Material(gloveMaterial);
                gloveTrimMaterial.color = new Color(.10f, .15f, .21f);
                HandsRenderer.sharedMesh = firstPersonHandsMesh;
                HandsRenderer.sharedMaterials = new[] { gloveMaterial, gloveTrimMaterial };
                HandsRenderer.bones = source.bones; HandsRenderer.rootBone = source.rootBone;
                HandsRenderer.updateWhenOffscreen = true; HandsRenderer.localBounds = new Bounds(Vector3.up, Vector3.one * 4);
                sleeveR = Sleeve(source, handR, out sleeveMeshR);
                sleeveL = Sleeve(source, handL, out sleeveMeshL);
                RefreshVisibility();
            }
        }
        public void RefreshVisibility()
        {
            foreach (var r in character.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = r == HandsRenderer || r.transform == sleeveR || r.transform == sleeveL ? ShadowCastingMode.Off : ShadowCastingMode.ShadowsOnly;
        }
        void Update()
        {
            if (!UsesAnimation) return;
            animator.SetFloat("Speed", motor.Speed, .1f, Time.deltaTime);
            animator.SetBool("Crouch", motor.IsCrouching);
            animator.SetBool("Airborne", !motor.Grounded);
            animator.SetBool("Reloading", shooter.Reloading);
            Vector3 local = transform.InverseTransformDirection(motor.PlanarVelocity);
            animator.SetFloat("MoveX", local.x / motor.walkSpeed, .06f, Time.deltaTime);
            animator.SetFloat("MoveZ", local.z / motor.walkSpeed, .06f, Time.deltaTime);
            float nominal = motor.IsCrouching ? 1.6f : motor.IsSprinting ? 6 : local.z < -.1f && Mathf.Abs(local.z) > Mathf.Abs(local.x) ? 2.2f : 3.2f;
            animator.SetFloat("PlaybackRate", motor.Speed < .15f ? 1 : Mathf.Clamp(motor.Speed / nominal, .4f, 2.8f));
        }
        void LateUpdate()
        {
            if (!character || !shooter.weaponRoot) return;
            character.localPosition = new Vector3(0, !UsesAnimation && motor.IsCrouching ? -.45f : 0, -.09f);
            float stride = Mathf.Sin(Time.time * 10) * Mathf.Min(motor.Speed / 7.5f, 1) * 28;
            if (!UsesAnimation)
            {
                if (legR) legR.localRotation = legRRest * Quaternion.Euler(stride, 0, 0);
                if (legL) legL.localRotation = legLRest * Quaternion.Euler(-stride, 0, 0);
            }
            // Solve from a fixed basis every frame. Never feed yesterday's IK result
            // back into today's solve: free twist otherwise accumulates on recoil.
            if (upperR) upperR.localRotation = upperRRest;
            if (upperR) upperR.localPosition = upperRPosition;
            if (lowerR) lowerR.localRotation = lowerRRest;
            if (upperL) upperL.localRotation = upperLRest;
            if (upperL) upperL.localPosition = upperLPosition;
            if (lowerL) lowerL.localRotation = lowerLRest;
            var root = shooter.weaponRoot;
            handR.localScale = handRScale; handL.localScale = handLScale;
            upperR.position = shooter.view.transform.TransformPoint(new Vector3(.30f, -.72f, -.1f));
            upperL.position = shooter.view.transform.TransformPoint(new Vector3(-.30f, -.72f, -.1f));
            var data = shooter.Current;
            Quaternion rightRotation = root.rotation * Quaternion.Euler(data.rightPalmEuler) * Quaternion.Inverse(palmFrameR);
            Quaternion leftRotation = root.rotation * Quaternion.Euler(data.leftPalmEuler) * Quaternion.Inverse(palmFrameL);
            Grip(upperR, lowerR, handR, shooter.RightPalmTarget, rightRotation, palmR, root.right * .35f - root.up * 1.4f);
            PoseFingers(fingersR, fingersRRest, data.rightFingerCurl, 1, true);
            LeftPoseTarget = shooter.LeftPalmTarget; LeftPoseRotation = leftRotation;
            if (shooter.Reloading) ReloadPose(root, ref leftRotation);
            LeftPoseRotation = leftRotation;
            Grip(upperL, lowerL, handL, LeftPoseTarget, leftRotation, palmL, -root.right * .35f - root.up * 1.4f);
            PoseFingers(fingersL, fingersLRest, data.leftFingerCurl, -1, false, data.displayName != "M1911");
            PlaceSleeve(sleeveR, handR, .30f, palmFrameR); PlaceSleeve(sleeveL, handL, -.30f, palmFrameL);
        }
        void ReloadPose(Transform root, ref Quaternion rotation)
        {
            float p = shooter.ReloadProgress;
            Vector3 support = shooter.LeftPalmTarget, grab = shooter.ReloadPalmTarget;
            Vector3 removed = grab - root.up * .16f - root.right * .015f;
            Vector3 pocket = shooter.view.transform.TransformPoint(new Vector3(-.26f, -.52f, .22f));
            Quaternion supportRotation = rotation;
            // This quarter turn keeps the supporting palm facing the magazine,
            // instead of flipping its wrist through the generic Humanoid clip.
            Quaternion grabRotation = root.rotation * Quaternion.LookRotation(Vector3.down, Vector3.right) * Quaternion.Inverse(palmFrameL);
            float t;
            if (shooter.Current.pellets > 1)
            {
                if (p < .25f)
                {
                    t = Ease(p / .25f); LeftPoseTarget = Vector3.Lerp(support, pocket, t);
                    rotation = Quaternion.Slerp(supportRotation, grabRotation, t);
                }
                else if (p < .65f)
                {
                    t = Ease((p - .25f) / .4f); LeftPoseTarget = Vector3.Lerp(pocket, grab, t); rotation = grabRotation;
                }
                else if (p < .78f)
                {
                    LeftPoseTarget = grab + root.up * (Mathf.Sin((p - .65f) / .13f * Mathf.PI) * .012f); rotation = grabRotation;
                }
                else
                {
                    t = Ease((p - .78f) / .22f); LeftPoseTarget = Vector3.Lerp(grab, support, t);
                    rotation = Quaternion.Slerp(grabRotation, supportRotation, t);
                }
                return;
            }
            if (p < .16f)
            {
                t = Ease(p / .16f); LeftPoseTarget = Vector3.Lerp(support, grab, t);
                rotation = Quaternion.Slerp(supportRotation, grabRotation, t);
            }
            else if (p < .35f)
            {
                t = Ease((p - .16f) / .19f); LeftPoseTarget = Vector3.Lerp(grab, removed, t); rotation = grabRotation;
            }
            else if (p < .5f)
            {
                t = Ease((p - .35f) / .15f); LeftPoseTarget = Vector3.Lerp(removed, pocket, t); rotation = grabRotation;
            }
            else if (p < .68f)
            {
                t = Ease((p - .5f) / .18f); LeftPoseTarget = Vector3.Lerp(pocket, removed, t); rotation = grabRotation;
            }
            else if (p < .82f)
            {
                t = Ease((p - .68f) / .14f); LeftPoseTarget = Vector3.Lerp(removed, grab, t); rotation = grabRotation;
            }
            else
            {
                t = Ease((p - .82f) / .18f); LeftPoseTarget = Vector3.Lerp(grab, support, t);
                rotation = Quaternion.Slerp(grabRotation, supportRotation, t);
            }
        }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        Transform Sleeve(SkinnedMeshRenderer skin, Transform hand, out Mesh mesh)
        {
            // Imported character meshes are GPU-only in a build. Keep the closed
            // sleeves independent of CPU access to that mesh or its colour atlas.
            if (!sleeveMaterial)
            {
                sleeveMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                sleeveMaterial.color = new Color(.24f, .39f, .58f);
            }
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            var sections = new[] { new Vector3(.045f,.037f,0), new Vector3(.041f,.033f,.55f),
                new Vector3(.030f,.024f,.88f), new Vector3(.025f,.018f,1) };
            Vector3 Ring(Vector3 p, Vector3 section) => new Vector3(p.x * section.x, p.y * section.y, section.z);
            for (int side = 0; side < 8; side++)
            {
                float a = side * Mathf.PI / 4, b = (side + 1) * Mathf.PI / 4;
                Vector3 p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0), q = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                for (int section = 0; section < sections.Length - 1; section++)
                {
                    int start = vertices.Count;
                    vertices.Add(Ring(p, sections[section])); vertices.Add(Ring(q, sections[section]));
                    vertices.Add(Ring(q, sections[section + 1])); vertices.Add(Ring(p, sections[section + 1]));
                    triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                }
                int n = vertices.Count; vertices.Add(Vector3.zero); vertices.Add(Ring(q, sections[0])); vertices.Add(Ring(p, sections[0]));
                triangles.AddRange(new[] { n, n + 1, n + 2 });
                n = vertices.Count; vertices.Add(Vector3.forward); vertices.Add(Ring(p, sections[3])); vertices.Add(Ring(q, sections[3]));
                triangles.AddRange(new[] { n, n + 1, n + 2 });
            }
            mesh = new Mesh { name = "Closed Polygon first person sleeve" };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var obj = new GameObject(hand.name + " first person sleeve"); obj.layer = 2; obj.transform.SetParent(character, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh; obj.AddComponent<MeshRenderer>().sharedMaterial = sleeveMaterial;
            return obj.transform;
        }
        void PlaceSleeve(Transform sleeve, Transform hand, float side, Quaternion palmFrame)
        {
            if (!sleeve) return;
            Vector3 start = shooter.view.transform.TransformPoint(new Vector3(side, -.67f, -.08f));
            Vector3 end = hand.TransformPoint(palmFrame * new Vector3(0, -.007f, -.018f));
            Vector3 up = hand.TransformDirection(palmFrame * Vector3.up);
            sleeve.SetPositionAndRotation(start, Quaternion.LookRotation(end - start, up));
            sleeve.localScale = Vector3.one;
            sleeve.localScale = new Vector3(1 / character.lossyScale.x, 1 / character.lossyScale.y, (end - start).magnitude / character.lossyScale.z);
        }
        void OnDestroy()
        {
            if (sleeveMeshR) Destroy(sleeveMeshR); if (sleeveMeshL) Destroy(sleeveMeshL);
            if (sleeveMaterial) Destroy(sleeveMaterial); if (gloveMaterial) Destroy(gloveMaterial);
            if (gloveTrimMaterial) Destroy(gloveTrimMaterial);
        }
        static void PalmBasis(Transform hand, out Vector3 point, out Quaternion frame)
        {
            var middle = hand.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("Finger_01"));
            var index = hand.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("IndexFinger_01"));
            Vector3 m = hand.InverseTransformPoint(middle.position), i = hand.InverseTransformPoint(index.position);
            Vector3 forward = (m + i).normalized;
            Vector3 normal = Vector3.Cross(forward, i - m).normalized;
            frame = Quaternion.LookRotation(forward, normal);
            point = (m + i) * .275f + normal * .009f;
        }
        static void Grip(Transform upper, Transform lower, Transform hand, Vector3 contact, Quaternion rotation, Vector3 palm, Vector3 outward)
        {
            Vector3 wrist = contact - rotation * Vector3.Scale(palm, hand.lossyScale);
            // The hidden shoulder can follow the view at steep pitch without pulling
            // the visible palm away from the weapon or stretching the forearm.
            float reach = (Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position)) * .999f;
            Vector3 delta = wrist - upper.position;
            if (delta.magnitude > reach) upper.position += delta.normalized * (delta.magnitude - reach);
            Arm(upper, lower, hand, wrist, outward); hand.rotation = rotation;
        }
        static void PoseFingers(Transform[] fingers, Quaternion[] rest, float curl, float side, bool trigger, bool supportLongGun = false)
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                var finger = fingers[i]; float amount = curl;
                if (finger.name.Contains("04")) amount = 0;
                else if (finger.name.StartsWith("Thumb")) amount = supportLongGun
                    ? (finger.name.Contains("01") ? 8 : finger.name.Contains("02") ? 22 : 16)
                    : (finger.name.Contains("01") ? 16 : 28);
                else if (trigger && finger.name.StartsWith("Index")) amount = finger.name.Contains("01") ? 12 : 38;
                else amount *= finger.name.Contains("01") ? .9f : finger.name.Contains("02") ? 1.05f : .85f;
                float thumbFold = finger.name.StartsWith("Thumb_01") ? (supportLongGun ? -95 : -28) : 0;
                finger.localRotation = rest[i] * Quaternion.Euler(0, thumbFold, amount * side);
            }
        }
        static void CurlFingers(Transform hand, float side)
        {
            if (!hand) return;
            foreach (var finger in hand.GetComponentsInChildren<Transform>())
            {
                if (finger == hand || finger.name.Contains("04")) continue;
                float curl = finger.name.StartsWith("Index") ? 24 : finger.name.StartsWith("Finger") ? 58 : 0;
                finger.localRotation *= Quaternion.Euler(0, 0, curl * side);
            }
        }
        static void Arm(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 outward)
        {
            if (!upper || !lower || !hand) return;
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
            Vector3 direction = target - upper.position;
            float distance = Mathf.Clamp(direction.magnitude, .05f, (a + b) * .9995f);
            Vector3 forward = direction.normalized;
            target = upper.position + forward * distance;
            Vector3 bend = Vector3.ProjectOnPlane(outward, forward).normalized;
            float along = (a * a - b * b + distance * distance) / (2 * distance);
            Vector3 elbow = upper.position + forward * along + bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
        }
    }
}


