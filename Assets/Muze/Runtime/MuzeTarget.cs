using System.Collections;
using UnityEngine;

namespace Muze
{
    public sealed class MuzeTarget : MonoBehaviour
    {
        public float maxHealth = 100, respawnSeconds = 3;
        public bool moving;
        public float Health { get; private set; }
        public bool Down { get; private set; }
        Vector3 start;
        Quaternion rotation;
        Renderer[] renderers;
        Collider[] colliders;
        MaterialPropertyBlock block;
        Color[] baseColors;
        float flash;
        Vector3 hitLean;
        void Awake()
        {
            Health = maxHealth; start = transform.position; rotation = transform.rotation;
            renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();
            block = new MaterialPropertyBlock();
            baseColors = System.Array.ConvertAll(renderers, r => r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : Color.white);
        }
        public bool Hit(float amount, Vector3 point, Vector3 direction, float force)
        {
            if (Down) return false;
            Health = Mathf.Max(0, Health - amount); flash = .1f;
            Vector3 localHit = transform.InverseTransformDirection(direction);
            hitLean += new Vector3(localHit.z, 0, -localHit.x) * Mathf.Clamp(force * 1.3f, 2, 8);
            hitLean = Vector3.ClampMagnitude(hitLean, 12);
            var body = GetComponent<Rigidbody>();
            if (body && !body.isKinematic) body.AddForceAtPosition(direction * force, point, ForceMode.Impulse);
            if (Health <= 0) { Down = true; StartCoroutine(ResetTarget()); return true; }
            return false;
        }
        IEnumerator ResetTarget()
        {
            foreach (var c in colliders) c.enabled = false;
            yield return new WaitForSeconds(.1f);
            foreach (var r in renderers) r.enabled = false;
            yield return new WaitForSeconds(respawnSeconds);
            transform.SetPositionAndRotation(start, rotation); hitLean = Vector3.zero; Health = maxHealth; Down = false;
            foreach (var r in renderers) r.enabled = true;
            foreach (var c in colliders) c.enabled = true;
        }
        void Update()
        {
            hitLean = Vector3.Lerp(hitLean, Vector3.zero, 1 - Mathf.Exp(-18 * Time.deltaTime));
            transform.rotation = rotation * Quaternion.Euler(hitLean);
            if (moving && !Down) transform.position = start + Vector3.right * Mathf.Sin(Time.time * 1.3f) * 2;
            if (flash > 0)
            {
                flash -= Time.deltaTime;
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    r.GetPropertyBlock(block);
                    block.SetColor("_EmissionColor", flash > 0 ? new Color(.55f, .17f, .02f) : Color.black);
                    block.SetColor("_BaseColor", flash > 0 ? Color.Lerp(baseColors[i], new Color(1, .73f, .4f), .7f) : baseColors[i]);
                    r.SetPropertyBlock(block);
                }
            }
        }
    }
}
