using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Muze.Editor
{
    // View-only gloves fitted to the original Polygon hand/finger bind poses.
    // The world character and its original mesh remain untouched.
    static class MuzeGloveMesh
    {
        sealed class Builder
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<BoneWeight> weights = new List<BoneWeight>();
            public readonly List<int>[] faces = { new List<int>(), new List<int>() };
            public readonly SkinnedMeshRenderer skin;
            public readonly Matrix4x4[] bind;
            static readonly Vector2[] bevel = {
                new Vector2(-.7f,-1), new Vector2(.7f,-1), new Vector2(1,-.65f), new Vector2(1,.65f),
                new Vector2(.7f,1), new Vector2(-.7f,1), new Vector2(-1,.65f), new Vector2(-1,-.65f)
            };
            public Builder(SkinnedMeshRenderer source) { skin = source; bind = source.sharedMesh.bindposes; }
            public int Bone(Transform t)
            {
                while (t) { int id = System.Array.IndexOf(skin.bones, t); if (id >= 0) return id; t = t.parent; }
                throw new System.InvalidOperationException("Hand bone is missing from the source skin.");
            }
            public Matrix4x4 Rest(Transform t)
            {
                int id = System.Array.IndexOf(skin.bones, t);
                return id >= 0 ? bind[id].inverse : Rest(t.parent) * Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
            }
            int Vertex(Vector3 p, int bone)
            {
                vertices.Add(p); weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1 }); return vertices.Count - 1;
            }
            void Join(int a, int b, int material)
            {
                var tri = faces[material];
                for (int i = 0; i < 8; i++)
                {
                    int j = (i + 1) % 8;
                    tri.AddRange(new[] { a + i, a + j, b + j, a + i, b + j, b + i });
                }
            }
            void Cap(int ring, bool end, int material, int bone)
            {
                Vector3 centre = Vector3.zero; for (int i = 0; i < 8; i++) centre += vertices[ring + i] / 8;
                int c = Vertex(centre, bone); var tri = faces[material];
                for (int i = 0; i < 8; i++)
                {
                    int j = (i + 1) % 8;
                    tri.Add(c); tri.Add(ring + (end ? i : j)); tri.Add(ring + (end ? j : i));
                }
            }
            // Sections: z along the hand, x half-width, y half-thickness, w centre height.
            public void Loft(Matrix4x4 frame, int bone, int material, params Vector4[] sections)
            {
                int first = vertices.Count, previous = -1;
                foreach (var s in sections)
                {
                    int ring = vertices.Count;
                    foreach (var p in bevel) Vertex(frame.MultiplyPoint3x4(new Vector3(p.x * s.x, s.w + p.y * s.y, s.z)), bone);
                    if (previous >= 0) Join(previous, ring, material); previous = ring;
                }
                Cap(first, false, material, bone); Cap(previous, true, material, bone);
            }
            public void Finger(Transform hand, Matrix4x4 frame, string prefix, float width, float length, float radius)
            {
                var nodes = hand.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith(prefix)).OrderBy(t => t.name).ToArray();
                var handInverse = Rest(hand).inverse;
                var centres = nodes.Select(t => handInverse.MultiplyPoint3x4(Rest(t).MultiplyPoint3x4(Vector3.zero))).ToList();
                var bones = nodes.Select(Bone).ToList();
                if (centres.Count == 3)
                {
                    centres.Add(centres[2] + (centres[2] - centres[1]).normalized * .026f); bones.Add(bones[2]);
                }
                Vector3 localRight = frame.GetColumn(0), localUp = frame.GetColumn(1);
                Vector3 origin = centres[0], offset = localRight * (width - Vector3.Dot(origin, localRight));
                for (int i = 0; i < centres.Count; i++) centres[i] = origin + (centres[i] - origin) * length + offset;
                int first = vertices.Count, previous = -1;
                Matrix4x4 handToSkin = Rest(hand);
                for (int i = 0; i < centres.Count; i++)
                {
                    Vector3 forward = (centres[Mathf.Min(i + 1, centres.Count - 1)] - centres[Mathf.Max(i - 1, 0)]).normalized;
                    Vector3 right = Vector3.Cross(localUp, forward).normalized, up = Vector3.Cross(forward, right);
                    float r = radius * (i == 0 ? 1 : i == 1 ? .94f : i == 2 ? .8f : .48f);
                    int ring = vertices.Count;
                    foreach (var p in bevel) Vertex(handToSkin.MultiplyPoint3x4(centres[i] + right * (p.x * r) + up * (p.y * r * .83f)), bones[i]);
                    if (previous >= 0) Join(previous, ring, 0); previous = ring;
                }
                Cap(first, false, 0, bones[0]); Cap(previous, true, 0, bones[bones.Count - 1]);
            }
        }
        public static Mesh Build(SkinnedMeshRenderer skin)
        {
            var b = new Builder(skin);
            foreach (string name in new[] { "Hand_R", "Hand_L" })
            {
                var hand = skin.bones.First(t => t.name == name);
                var fingers = hand.GetComponentsInChildren<Transform>();
                Matrix4x4 inverse = b.Rest(hand).inverse;
                Vector3 middle = inverse.MultiplyPoint3x4(b.Rest(fingers.First(t => t.name.StartsWith("Finger_01"))).MultiplyPoint3x4(Vector3.zero));
                Vector3 index = inverse.MultiplyPoint3x4(b.Rest(fingers.First(t => t.name.StartsWith("IndexFinger_01"))).MultiplyPoint3x4(Vector3.zero));
                Vector3 forward = (middle + index).normalized, normal = Vector3.Cross(forward, index - middle).normalized;
                Matrix4x4 palmFrame = Matrix4x4.Rotate(Quaternion.LookRotation(forward, normal));
                Matrix4x4 frame = b.Rest(hand) * palmFrame;
                int bone = b.Bone(hand);
                b.Loft(frame, bone, 0,
                    new Vector4(.028f,.017f,-.018f,-.007f), new Vector4(.034f,.020f,.022f,-.008f),
                    new Vector4(.045f,.021f,.077f,-.008f), new Vector4(.042f,.017f,.105f,-.005f));
                // A short closed cuff hides the wrist seam without a pointed sleeve cap.
                b.Loft(frame, bone, 1,
                    new Vector4(.032f,.023f,-.031f,-.007f), new Vector4(.034f,.024f,-.025f,-.007f),
                    new Vector4(.033f,.023f,.002f,-.007f));
                b.Finger(hand, palmFrame, "IndexFinger_", .030f, .90f, .0125f);
                b.Finger(hand, palmFrame, "Finger_", .009f, 1, .012f);
                b.Finger(hand, palmFrame, "Finger_", -.012f, .91f, .0115f);
                b.Finger(hand, palmFrame, "Finger_", -.032f, .76f, .0105f);
                // The thumb retains its authored base, on the index side of the palm.
                var thumb = fingers.First(t => t.name.StartsWith("Thumb_01"));
                float thumbWidth = Vector3.Dot(inverse.MultiplyPoint3x4(b.Rest(thumb).MultiplyPoint3x4(Vector3.zero)), palmFrame.GetColumn(0));
                b.Finger(hand, palmFrame, "Thumb_", thumbWidth, .76f, .016f);
                // Low profile padding on the back of the glove.
                b.Loft(frame, bone, 1,
                    new Vector4(.029f,.003f,.034f,-.029f), new Vector4(.034f,.004f,.050f,-.030f),
                    new Vector4(.034f,.003f,.083f,-.030f), new Vector4(.028f,.002f,.091f,-.028f));
            }
            var mesh = new Mesh { name = "Fitted Polygon FPS gloves", bindposes = skin.sharedMesh.bindposes, subMeshCount = 2 };
            mesh.SetVertices(b.vertices); mesh.boneWeights = b.weights.ToArray();
            for (int i = 0; i < 2; i++) mesh.SetTriangles(b.faces[i], i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
    }
}
