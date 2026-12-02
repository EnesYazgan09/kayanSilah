using UnityEngine;

namespace Muze
{
    public sealed class MuzeImpactEffect : MonoBehaviour
    {
        LineRenderer[] streaks;
        Vector3[] directions;
        float born;
        Vector3 point;
        public static void Spawn(RaycastHit hit, bool character, Material material)
        {
            var obj = new GameObject(character ? "Character hit burst" : "Surface hit sparks");
            obj.transform.position = hit.point;
            var effect = obj.AddComponent<MuzeImpactEffect>(); effect.born = Time.time;
            effect.point = hit.point + hit.normal * .012f;
            effect.streaks = new LineRenderer[5]; effect.directions = new Vector3[5];
            Quaternion frame = Quaternion.LookRotation(hit.normal);
            for (int i = 0; i < 5; i++)
            {
                float angle = (i * 72 + Random.Range(-18, 18)) * Mathf.Deg2Rad;
                effect.directions[i] = frame * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), .6f);
                var line = new GameObject("Impact streak").AddComponent<LineRenderer>(); line.transform.SetParent(obj.transform);
                line.sharedMaterial = material; line.positionCount = 2; line.startWidth = .018f; line.endWidth = .003f;
                line.SetPosition(0, effect.point); line.SetPosition(1, effect.point);
                effect.streaks[i] = line;
            }
            if (!character)
            {
                var mark = GameObject.CreatePrimitive(PrimitiveType.Quad); mark.name = "Bullet mark";
                var collider = mark.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
                mark.transform.SetPositionAndRotation(hit.point + hit.normal * .003f, Quaternion.LookRotation(-hit.normal));
                mark.transform.localScale = Vector3.one * .035f;
                mark.transform.SetParent(hit.collider.transform, true);
                var renderer = mark.GetComponent<Renderer>(); renderer.sharedMaterial = material;
                var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", new Color(.09f, .07f, .045f)); renderer.SetPropertyBlock(block);
                mark.AddComponent<MuzeImpactMark>().target = hit.collider.GetComponentInParent<MuzeTarget>();
                Destroy(mark, 5);
            }
            Destroy(obj, .16f);
        }
        void Update()
        {
            float t = Time.time - born, fade = Mathf.Clamp01(1 - t / .16f);
            for (int i = 0; i < streaks.Length; i++)
            {
                streaks[i].SetPosition(0, point + directions[i] * t * .7f);
                streaks[i].SetPosition(1, point + directions[i] * (t * .7f + .055f * fade));
                streaks[i].widthMultiplier = fade;
            }
        }
    }
    public sealed class MuzeImpactMark : MonoBehaviour
    {
        public MuzeTarget target;
        void Update() { if (target && target.Down) Destroy(gameObject); }
    }
}
