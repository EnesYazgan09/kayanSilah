using UnityEngine;
using UnityEngine.InputSystem;

namespace Muze
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class MuzeMotor : MonoBehaviour
    {
        public Camera view;
        public float walkSpeed = 4.6f, sprintSpeed = 7.5f, crouchSpeed = 2.4f;
        public float acceleration = 26, airAcceleration = 7, gravity = 24, jumpHeight = 1.2f;
        public float sensitivity = .095f, standingHeight = 1.85f, crouchingHeight = 1.12f;
        public float fallResetHeight = -12;
        public bool IsAiming { get; set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool Grounded => controller != null && controller.isGrounded;
        public Vector3 PlanarVelocity { get; private set; }
        public float Speed => PlanarVelocity.magnitude;
        public bool KnockedOut { get; private set; }
        public float AimFieldOfView { get; set; } = 52;
        public float Pitch => pitch;
        public bool Captured { get; private set; } = true;
        public bool AcceptsInput => Captured && !KnockedOut && Time.frameCount > captureFrame;
        public bool CanFire => AcceptsInput && !blockFireUntilRelease;
        CharacterController controller;
        Vector3 planar, spawn;
        Quaternion spawnRotation;
        float standingStepOffset;
        int captureFrame = -1;
        bool blockFireUntilRelease;
        float vertical, pitch, lastGrounded = -10, lastJump = -10, bob, landing;
        Vector2 recoil, recoilVelocity;
        Vector2 recoilTarget;
        float recoilRecovery = 9, recoilRecoverAfter;
        public Vector2 RecoilOffset => recoil;
        public Vector2 RecoilTarget => recoilTarget;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            standingStepOffset = controller.stepOffset;
            spawn = transform.position;
            spawnRotation = transform.rotation;
            Capture(true);
        }
        public void Capture(bool value)
        {
            Captured = value;
            if (value) { captureFrame = Time.frameCount; blockFireUntilRelease = MuzeInput.Fire; }
            else { planar = PlanarVelocity = Vector3.zero; IsSprinting = IsAiming = false; }
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }
        void OnApplicationFocus(bool focused) { if (!focused) Capture(false); }
        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        public void AddRecoil(float up, float side, float recovery = 9, float maximumRise = 14)
        {
            recoilRecovery = Mathf.Max(1, recovery);
            recoilTarget.x = Mathf.Clamp(recoilTarget.x + up, 0, maximumRise);
            recoilTarget.y = Mathf.Clamp(recoilTarget.y + side, -maximumRise * .4f, maximumRise * .4f);
            recoilRecoverAfter = Time.time + .12f;
            // A fast attack preserves the punch even at high frame rates.
            recoil = Vector2.Lerp(recoil, recoilTarget, .65f);
        }
        public void ResetRecoil()
        {
            recoil = recoilTarget = recoilVelocity = Vector2.zero;
            recoilRecoverAfter = 0;
        }
        public void Respawn()
        {
            var ragdoll = GetComponent<MuzeKnockoutRagdoll>();
            if (ragdoll && ragdoll.IsKnockedOut) { ragdoll.WakeUp(); return; }
            controller.enabled = false;
            transform.SetPositionAndRotation(spawn, spawnRotation);
            controller.height = standingHeight; controller.center = Vector3.up * standingHeight * .5f;
            controller.stepOffset = standingStepOffset;
            controller.enabled = true;
            planar = PlanarVelocity = Vector3.zero; vertical = 0; ResetRecoil();
            IsCrouching = IsSprinting = IsAiming = false; pitch = bob = landing = 0;
            lastGrounded = lastJump = -10;
            view.transform.localPosition = new Vector3(0, standingHeight - .16f, .045f); view.transform.localRotation = Quaternion.identity;
            var gun = GetComponent<MuzeShooter>(); if (gun) gun.CancelActions();
        }
        public void SetKnockedOut(bool value, Vector3 recoveryPosition)
        {
            KnockedOut = value; IsAiming = false; planar = PlanarVelocity = Vector3.zero; vertical = 0; ResetRecoil();
            controller.enabled = false;
            if (!value)
            {
                transform.position = recoveryPosition; controller.height = standingHeight; controller.center = Vector3.up * standingHeight * .5f;
                controller.stepOffset = standingStepOffset;
                IsCrouching = IsSprinting = false; pitch = 0;
                view.transform.localPosition = new Vector3(0, standingHeight - .16f, .045f); view.transform.localRotation = Quaternion.identity;
                controller.enabled = true;
            }
        }
        void Update()
        {
            if (!MuzeInput.Fire) blockFireUntilRelease = false;
            if (MuzeInput.Pressed(Key.Escape)) Capture(!Captured);
            if (KnockedOut) return;
            if (!Captured && MuzeInput.FirePressed) { Capture(true); return; }
            if (!Captured) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            Vector2 look = MuzeInput.Look * sensitivity * (IsAiming ? .58f : 1);
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -86, 86);
            if (Grounded) lastGrounded = Time.time;
            if (MuzeInput.Pressed(Key.Space)) lastJump = Time.time;
            bool wantsCrouch = MuzeInput.Held(Key.LeftCtrl) || MuzeInput.Held(Key.C);
            // Keep the capsule low until there is room for its upper hemisphere.
            Vector3 bottom = transform.position + Vector3.up * (crouchingHeight - controller.radius);
            Vector3 top = transform.position + Vector3.up * (standingHeight - controller.radius);
            float clearanceRadius = Mathf.Max(.05f, controller.radius - controller.skinWidth - .005f);
            bool ceiling = Physics.CheckCapsule(bottom, top, clearanceRadius,
                ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);
            IsCrouching = wantsCrouch || (IsCrouching && ceiling);
            controller.height = Mathf.MoveTowards(controller.height,
                IsCrouching ? crouchingHeight : standingHeight, dt * 5);
            controller.center = Vector3.up * controller.height * .5f;
            controller.stepOffset = IsCrouching ? Mathf.Min(.05f, standingStepOffset) : standingStepOffset;
            Vector2 input = MuzeInput.Move;
            IsSprinting = MuzeInput.Held(Key.LeftShift) && input.y > .1f && !IsCrouching && !IsAiming;
            float speed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : IsAiming ? walkSpeed * .64f : walkSpeed;
            Vector3 desired = (transform.right * input.x + transform.forward * input.y) * speed;
            planar = Vector3.MoveTowards(planar, desired, (Grounded ? acceleration : airAcceleration) * dt);
            if (Grounded && vertical < 0) vertical = -2;
            if (Time.time - lastJump < .13f && Time.time - lastGrounded < .12f && !IsCrouching)
            {
                vertical = Mathf.Sqrt(2 * gravity * jumpHeight);
                lastJump = lastGrounded = -10;
            }
            vertical -= gravity * dt;
            bool wasGrounded = Grounded;
            float falling = vertical;
            Vector3 previousPosition = transform.position;
            var flags = controller.Move((planar + Vector3.up * vertical) * dt);
            PlanarVelocity = Vector3.ProjectOnPlane((transform.position - previousPosition) / Mathf.Max(Time.deltaTime, .0001f), Vector3.up);
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
            if (!wasGrounded && Grounded) landing = Mathf.Clamp(falling * .012f, -.17f, 0);
            if (transform.position.y < fallResetHeight || MuzeInput.Pressed(Key.Backspace)) Respawn();
        }
        void LateUpdate()
        {
            if (!view || KnockedOut) return;
            float dt = Time.deltaTime;
            if (Time.time >= recoilRecoverAfter)
                recoilTarget = Vector2.MoveTowards(recoilTarget, Vector2.zero, recoilRecovery * dt);
            recoil = Vector2.SmoothDamp(recoil, recoilTarget, ref recoilVelocity, .035f);
            landing = Mathf.Lerp(landing, 0, 1 - Mathf.Exp(-11 * dt));
            bob += dt * Speed * 1.8f;
            float amplitude = Grounded && Speed > .2f ? (IsAiming ? .008f : .024f) : 0;
            float eye = controller.height - .16f;
            Vector3 eyePosition = new Vector3(Mathf.Cos(bob) * amplitude * .5f,
                eye + Mathf.Sin(bob * 2) * amplitude + landing, .045f);
            view.transform.localPosition = Vector3.Lerp(view.transform.localPosition, eyePosition, 1 - Mathf.Exp(-18 * dt));
            view.transform.localRotation = Quaternion.Euler(Mathf.Clamp(pitch - recoil.x, -88, 88), recoil.y,
                -Vector3.Dot(planar, transform.right) * .22f);
            float fov = IsAiming ? AimFieldOfView : IsSprinting ? 84 : 76;
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, fov, 1 - Mathf.Exp(-12 * dt));
        }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.rigidbody && !hit.rigidbody.isKinematic && hit.moveDirection.y > -.3f)
                hit.rigidbody.AddForceAtPosition(new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z) * 18,
                    hit.point, ForceMode.Force);
        }
    }
}
