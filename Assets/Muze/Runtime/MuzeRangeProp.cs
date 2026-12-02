using UnityEngine;

namespace Muze
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class MuzeRangeProp : MonoBehaviour
    {
        public float fallResetHeight = -2;
        Rigidbody body;
        Vector3 start;
        Quaternion rotation;
        void Start() { body = GetComponent<Rigidbody>(); start = body.position; rotation = body.rotation; }
        void FixedUpdate()
        {
            if (body.position.y >= fallResetHeight) return;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = start; body.rotation = rotation; body.Sleep();
        }
    }
}
