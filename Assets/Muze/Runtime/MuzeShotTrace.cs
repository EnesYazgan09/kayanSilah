using UnityEngine;

namespace Muze
{
    [DefaultExecutionOrder(80)]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class MuzeShotTrace : MonoBehaviour
    {
        public Vector3 Origin { get; private set; }
        public Vector3 Direction { get; private set; }
        public Vector3 Destination { get; private set; }
        public const float Speed = 240, Length = 1.4f;
        LineRenderer line;
        float distance, travelled;
        void Awake() { line = GetComponent<LineRenderer>(); }
        public void Initialize(Vector3 origin, Vector3 destination)
        {
            Origin = origin; Destination = destination;
            distance = Vector3.Distance(origin, destination);
            Direction = distance > .0001f ? (destination - origin) / distance : Vector3.forward;
            line.SetPosition(0, Origin); line.SetPosition(1, Origin);
            Destroy(gameObject, (distance + Length) / Speed + .05f);
        }
        void LateUpdate()
        {
            travelled += Speed * Time.deltaTime;
            float head = Mathf.Min(travelled, distance), tail = Mathf.Clamp(travelled - Length, 0, distance);
            line.SetPosition(0, Origin + Direction * tail); line.SetPosition(1, Origin + Direction * head);
            if (travelled >= distance + Length) Destroy(gameObject);
        }
    }
}
