using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Muze
{
    [DefaultExecutionOrder(20)]
    public sealed class MuzeShooter : MonoBehaviour
    {
        public MuzeMotor motor;
        public Camera view;
        public Transform weaponRoot;
        public MuzeWeaponDefinition[] weapons;
        public LayerMask hitMask = ~(1 << 2);
        public MuzeWeaponDefinition Current => weapons != null && weapons.Length > 0 ? weapons[index] : null;
        public int Ammo => magazines != null ? magazines[index] : 0;
        public int Reserve => reserves != null ? reserves[index] : 0;
        public int Index => index;
        public bool Reloading { get; private set; }
        public float ReloadProgress => Reloading ? 1 - Mathf.Clamp01((reloadEnd - Time.time) / Current.reloadSeconds) : 0;
        public bool Aiming { get; private set; }
        public int ShotsFired { get; private set; }
        public int Hits { get; private set; }
        public int Kills { get; private set; }
        public float HitUntil { get; private set; }
        public float HitStarted { get; private set; }
        public Vector3 LastHitPoint { get; private set; }
        public float LastHitDamage { get; private set; }
        public bool LastHitKilled { get; private set; }
        public int HitFeedbackCount { get; private set; }
        public string Message { get; private set; }
        public float MessageUntil { get; private set; }
        public Transform Muzzle => muzzle;
        public Transform Model => model ? model.transform : null;
        public Vector3 RightPalmTarget => Current.calibratedGrips ? Model.TransformPoint(Current.rightPalmLocal) : weaponRoot.TransformPoint(Current.rightGrip);
        public Vector3 LeftPalmTarget => Current.calibratedGrips ? Model.TransformPoint(Current.leftPalmLocal) : weaponRoot.TransformPoint(Current.leftGrip);
        public Vector3 ReloadPalmTarget => Model ? Model.TransformPoint(reloadPalmLocal) : LeftPalmTarget;
        public float WeaponKickback => kick;
        public Vector3 WeaponRecoil => modelRecoil;
        public Vector3 BoreDirection => muzzle ? muzzle.forward : view.transform.forward;
        public Vector3 LastShotOrigin { get; private set; }
        public Vector3 LastShotDirection { get; private set; }
        public int LastShotFrame { get; private set; } = -1;
        public Vector3 AimPoint { get; private set; }
        public MuzeShotTrace LastTrace { get; private set; }
        public Transform Sight => sight;
        public bool ScopeView => Current && Current.useScope && Aiming && aimBlend > .95f;
        int index;
        int[] magazines, reserves;
        float nextShot, reloadEnd, switchEnd, kick, muzzleUntil, dryUntil;
        GameObject model;
        Transform muzzle;
        Transform sight;
        Vector3 sightOffset;
        Vector3 reloadPalmLocal;
        Quaternion aimAlignment = Quaternion.identity;
        float aimBlend;
        int cameraMask;
        GameObject scopeModel;
        Light muzzleLight;
        AudioSource source, shotSource, feedbackSource;
        public AudioClip LastShotClip { get; private set; }
        public bool ShotAudioPlaying => shotSource && shotSource.isPlaying;
        AudioClip shotClip, reloadClip, emptyClip, hitClip, killClip;
        Material traceMaterial, impactMaterial;
        Vector3 modelRecoil, modelRecoilTarget, modelRecoilVelocity, posePosition;
        Quaternion poseRotation;
        float kickTarget, kickVelocity, lastShotTime = -10;
        int burstShots;
        bool pendingShot;
        float pendingSpread;

        void Awake()
        {
            if (weapons == null || weapons.Length == 0) { enabled = false; return; }
            cameraMask = view.cullingMask;
            magazines = new int[weapons.Length]; reserves = new int[weapons.Length];
            for (int i = 0; i < weapons.Length; i++) { magazines[i] = weapons[i].magazineSize; reserves[i] = weapons[i].startingReserve; }
            source = gameObject.AddComponent<AudioSource>(); source.spatialBlend = 0; source.volume = .32f;
            shotSource = gameObject.AddComponent<AudioSource>(); shotSource.spatialBlend = 0; shotSource.volume = .65f;
            feedbackSource = gameObject.AddComponent<AudioSource>(); feedbackSource.spatialBlend = 0; feedbackSource.volume = .48f;
            shotClip = MakeSound("Shot", .13f, 70, 17);
            reloadClip = MakeSound("Magazine", .16f, 430, 7);
            emptyClip = MakeSound("Empty", .045f, 950, 3);
            hitClip = MakeConfirmation(false); killClip = MakeConfirmation(true);
            traceMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            traceMaterial.color = new Color(1, .74f, .29f);
            impactMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            impactMaterial.color = new Color(1, .56f, .12f);
            Equip(0);
        }
        public bool Equip(int slot)
        {
            if (weapons == null || slot < 0 || slot >= weapons.Length) return false;
            source.Stop(); shotSource.Stop();
            if (model) Destroy(model);
            if (scopeModel) Destroy(scopeModel);
            if (muzzleLight) Destroy(muzzleLight.gameObject);
            index = slot; Reloading = false; Aiming = false; motor.IsAiming = false;
            switchEnd = Time.time + .26f;
            nextShot = switchEnd;
            kick = kickTarget = kickVelocity = 0;
            modelRecoil = modelRecoilTarget = modelRecoilVelocity = Vector3.zero;
            burstShots = 0; lastShotTime = -10; motor.ResetRecoil();
            pendingShot = false;
            aimBlend = 0;
            model = Instantiate(Current.model, weaponRoot);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(Current.modelEuler);
            model.transform.localScale = Vector3.one;
            if (Current.surfaceMaterial)
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                    r.sharedMaterials = System.Linq.Enumerable.Repeat(Current.surfaceMaterial, r.sharedMaterials.Length).ToArray();
            foreach (var c in model.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var t in model.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            // Imported weapons use different origins. Fit their combined bounds once.
            Bounds bounds = LocalModelBounds(model);
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            float scale = Current.modelLength / Mathf.Max(.01f, size);
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = -(model.transform.localRotation * (bounds.center * scale));
            // Locate this model's magazine without reading its GPU-only vertices.
            var magazine = model.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f =>
                f.sharedMesh && (f.name == "Mag" || f.name == "Magazin" || f.name == "Magazine"));
            reloadPalmLocal = Current.rightPalmLocal + new Vector3(.05f, .015f, -.075f);
            if (magazine && Current.pellets == 1)
            {
                Bounds meshBounds = magazine.sharedMesh.bounds; var magazineBounds = new Bounds();
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 point = model.transform.InverseTransformPoint(magazine.transform.TransformPoint(corner));
                    if (i == 0) magazineBounds = new Bounds(point, Vector3.zero); else magazineBounds.Encapsulate(point);
                }
                reloadPalmLocal = new Vector3(magazineBounds.max.x + .012f / scale,
                    magazineBounds.center.y - magazineBounds.size.y * .22f, magazineBounds.center.z);
            }
            var flashObject = new GameObject("Muzzle light");
            if (Current.calibratedMuzzle)
            {
                flashObject.transform.SetParent(model.transform, false);
                flashObject.transform.localPosition = Current.muzzleLocal;
                flashObject.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            }
            else
            {
                flashObject.transform.SetParent(weaponRoot, false);
                flashObject.transform.localPosition = new Vector3(0, .025f, Current.modelLength * .5f);
            }
            muzzle = flashObject.transform;
            var sightObject = new GameObject("Sight reference"); sight = sightObject.transform;
            sight.SetParent(model.transform, false);
            sight.localPosition = Current.calibratedSight ? Current.sightLocal : Current.muzzleLocal + Vector3.up * .035f;
            muzzleLight = flashObject.AddComponent<Light>(); muzzleLight.type = LightType.Point;
            muzzleLight.color = new Color(1, .66f, .2f); muzzleLight.range = 3; muzzleLight.intensity = 0;
            weaponRoot.localPosition = Current.hipPosition;
            weaponRoot.localRotation = Quaternion.identity;
            posePosition = Current.hipPosition; poseRotation = Quaternion.identity;
            sightOffset = weaponRoot.InverseTransformPoint(sight.position);
            aimAlignment = Quaternion.FromToRotation(weaponRoot.InverseTransformDirection(muzzle.forward), Vector3.forward);
            if (Current.scopePrefab)
            {
                scopeModel = Instantiate(Current.scopePrefab, weaponRoot);
                scopeModel.transform.localRotation = Quaternion.Euler(0, 180, 0); scopeModel.transform.localScale = Vector3.one;
                Bounds scopeBounds = LocalModelBounds(scopeModel);
                float scopeScale = .28f / Mathf.Max(scopeBounds.size.x, scopeBounds.size.y, scopeBounds.size.z);
                scopeModel.transform.localScale = Vector3.one * scopeScale;
                Vector3 roof = model.transform.localPosition + model.transform.localRotation * new Vector3(0, bounds.max.y * scale, 0);
                scopeModel.transform.localPosition = new Vector3(0, roof.y + .045f, -.035f) - scopeModel.transform.localRotation * (scopeBounds.center * scopeScale);
                foreach (var t in scopeModel.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
                foreach (var c in scopeModel.GetComponentsInChildren<Collider>()) c.enabled = false;
                foreach (var r in scopeModel.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(Current.surfaceMaterial, r.sharedMaterials.Length).ToArray();
            }
            return true;
        }
        static Bounds LocalModelBounds(GameObject obj)
        {
            var bounds = new Bounds(); bool first = true;
            foreach (var filter in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh) continue;
                Bounds mesh = filter.sharedMesh.bounds;
                Matrix4x4 matrix = obj.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mesh.center + Vector3.Scale(mesh.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 point = matrix.MultiplyPoint3x4(corner);
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; } else bounds.Encapsulate(point);
                }
            }
            return bounds;
        }
        void Update()
        {
            if (Reloading && Time.time >= reloadEnd) CompleteReload();
            if (!motor.AcceptsInput) { Aiming = false; motor.IsAiming = false; return; }
            for (int i = 0; i < Mathf.Min(weapons.Length, 5); i++)
                if (MuzeInput.Pressed((Key)((int)Key.Digit1 + i)) && i != index) Equip(i);
            if (MuzeInput.Scroll != 0) Equip((index + (MuzeInput.Scroll > 0 ? -1 : 1) + weapons.Length) % weapons.Length);
            Aiming = MuzeInput.Aim && !Reloading && Time.time >= switchEnd;
            motor.IsAiming = Aiming;
            motor.AimFieldOfView = Current.aimFieldOfView;
            if (MuzeInput.Pressed(Key.R)) BeginReload();
            if (Current.automatic ? MuzeInput.Fire : MuzeInput.FirePressed) TryFire();
            if (Ammo == 0 && Reserve > 0 && Time.time > nextShot + .25f) BeginReload();
        }
        public bool BeginReload()
        {
            if (!motor.AcceptsInput || Reloading || Ammo >= Current.magazineSize || Reserve <= 0 || Time.time < switchEnd) return false;
            Reloading = true; reloadEnd = Time.time + Current.reloadSeconds;
            Aiming = false; motor.IsAiming = false; source.pitch = 1;
            source.PlayOneShot(Current.reloadSound ? Current.reloadSound : reloadClip, .9f); return true;
        }
        void CompleteReload()
        {
            int transfer = Mathf.Min(Current.magazineSize - Ammo, Reserve);
            magazines[index] += transfer; reserves[index] -= transfer; Reloading = false;
            if (!Current.reloadSound) source.PlayOneShot(reloadClip, .4f);
        }
        public bool TryFire()
        {
            if (!motor.CanFire || Reloading || Time.time < nextShot || Time.time < switchEnd || motor.IsSprinting) return false;
            if (Ammo <= 0)
            {
                if (Time.time >= dryUntil) { source.PlayOneShot(Current.emptySound ? Current.emptySound : emptyClip); dryUntil = Time.time + .2f; }
                return false;
            }
            magazines[index]--; ShotsFired++; nextShot = Time.time + 60 / Current.roundsPerMinute;
            if (Time.time - lastShotTime > .25f) burstShots = 0;
            float control = (Aiming ? Current.aimedRecoilMultiplier : 1) * (motor.IsCrouching ? .78f : 1);
            float climb = 1 + Mathf.Min(burstShots * .015f, .12f);
            float horizontal = Mathf.Sin((burstShots + 1) * 1.73f) * Current.horizontalRecoil * control;
            kickTarget = Mathf.Min(Current.weaponKickback * 1.65f, kickTarget + Current.weaponKickback * control);
            modelRecoilTarget += new Vector3(-Current.weaponMuzzleRise * control, horizontal * .6f, -horizontal * .8f);
            modelRecoilTarget.x = Mathf.Max(-Current.maximumWeaponRise * control, modelRecoilTarget.x);
            modelRecoilTarget.y = Mathf.Clamp(modelRecoilTarget.y, -.6f, .6f);
            modelRecoilTarget.z = Mathf.Clamp(modelRecoilTarget.z, -.8f, .8f);
            kick = Mathf.Lerp(kick, kickTarget, .7f);
            modelRecoil = Vector3.Lerp(modelRecoil, modelRecoilTarget, .7f);
            lastShotTime = Time.time; burstShots++; muzzleUntil = Time.time + .045f;
            LastShotClip = Current.fireSound ? Current.fireSound : shotClip;
            shotSource.pitch = Random.Range(1 - Current.firePitchVariation, 1 + Current.firePitchVariation);
            shotSource.PlayOneShot(LastShotClip, Current.fireVolume);
            float spread = Aiming ? Current.aimSpread : Current.hipSpread;
            if (!motor.Grounded) spread *= 1.65f;
            if (motor.Speed > .5f) spread *= 1.35f;
            pendingSpread = spread; pendingShot = true;
            motor.AddRecoil(Current.recoil * control * climb, horizontal,
                Current.cameraRecovery, Current.maximumCameraRise);
            return true;
        }
        void ResolveShot()
        {
            pendingShot = false;
            // Freeze the shot only after the camera and weapon finish this frame.
            Vector3 origin = muzzle.position, bore = muzzle.forward;
            // A weapon clipping into cover must not fire from the far side of it.
            bool blocked = Physics.Linecast(view.transform.position, origin, out RaycastHit obstruction,
                hitMask, QueryTriggerInteraction.Ignore);
            if (blocked) origin = obstruction.point - (origin - view.transform.position).normalized * .01f;
            LastShotOrigin = origin; LastShotDirection = bore; LastShotFrame = Time.frameCount;
            float confirmedDamage = 0; bool confirmedKill = false; Vector3 confirmedPoint = origin;
            for (int i = 0; i < Current.pellets; i++)
            {
                Vector2 cone = Random.insideUnitCircle * Mathf.Tan(pendingSpread * Mathf.Deg2Rad);
                Vector3 direction = (bore + muzzle.right * cone.x + muzzle.up * cone.y).normalized;
                Vector3 end = origin + direction * Current.range;
                RaycastHit hit = obstruction;
                if (blocked || Physics.Raycast(origin, direction, out hit, Current.range, hitMask, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    var target = hit.collider.GetComponentInParent<MuzeTarget>();
                    var dummy = hit.collider.GetComponentInParent<MuzeTrainingDummy>();
                    if (target && !target.Down)
                    {
                        Hits++; confirmedDamage += Mathf.Min(Current.damage, target.Health); confirmedPoint = hit.point;
                        bool down = target.Hit(Current.damage, hit.point, direction, Current.impulse);
                        if (down) { Kills++; confirmedKill = true; Message = "HEDEF TAMAM"; MessageUntil = Time.time + 1.1f; }
                    }
                    else if (dummy && !dummy.Down)
                    {
                        Hits++; confirmedDamage += Mathf.Min(Current.damage, dummy.Health); confirmedPoint = hit.point;
                        if (dummy.Hit(Current.damage, hit.point, direction, Current.impulse))
                        { Kills++; confirmedKill = true; Message = "KUKLA BAYILDI"; MessageUntil = Time.time + 1.1f; }
                    }
                    else if (hit.rigidbody && !hit.rigidbody.isKinematic)
                        hit.rigidbody.AddForceAtPosition(direction * Current.impulse, hit.point, ForceMode.Impulse);
                    MuzeImpactEffect.Spawn(hit, dummy != null, impactMaterial);
                }
                Trace(origin, end);
            }
            if (confirmedDamage > 0)
            {
                LastHitPoint = confirmedPoint; LastHitDamage = confirmedDamage; LastHitKilled = confirmedKill;
                HitStarted = Time.time; HitUntil = Time.time + (confirmedKill ? .38f : .24f); HitFeedbackCount++;
                feedbackSource.PlayOneShot(confirmedKill ? killClip : hitClip);
            }
        }
        void LateUpdate()
        {
            if (!Current) return;
            if (!motor.Captured || motor.KnockedOut) pendingShot = false;
            float dt = Time.deltaTime;
            if (Time.time - lastShotTime > .045f)
            {
                float recover = Mathf.Exp(-Current.weaponRecovery * dt);
                kickTarget *= recover; modelRecoilTarget *= recover;
            }
            kick = Mathf.SmoothDamp(kick, kickTarget, ref kickVelocity, .025f);
            modelRecoil = Vector3.SmoothDamp(modelRecoil, modelRecoilTarget, ref modelRecoilVelocity, .025f);
            float moveBob = motor.Grounded ? Mathf.Min(motor.Speed / 7, 1) : 0;
            float t = Time.time * (motor.IsSprinting ? 15 : 10);
            aimBlend = Mathf.MoveTowards(aimBlend, Aiming ? 1 : 0, dt * 9);
            Vector3 alignedPosition = new Vector3(0, 0, Current.aimEyeRelief) - aimAlignment * sightOffset;
            Vector3 pos = Vector3.Lerp(Current.hipPosition, alignedPosition, aimBlend);
            Vector2 look = MuzeInput.Look;
            pos += new Vector3(-Mathf.Clamp(look.x * .00016f, -.018f, .018f),
                Mathf.Sin(t * 2) * .008f * moveBob, 0) * (1 - aimBlend);
            float angle = motor.IsSprinting ? 32 : 0;
            if (Time.time < switchEnd) { pos.y -= (switchEnd - Time.time) * .8f; angle += (switchEnd - Time.time) * 110; }
            if (Reloading) { float wave = Mathf.Sin(ReloadProgress * Mathf.PI); angle += wave * 16; pos.y -= wave * .08f; }
            posePosition = Vector3.Lerp(posePosition, pos, 1 - Mathf.Exp(-16 * dt));
            poseRotation = Quaternion.Slerp(poseRotation,
                aimAlignment * Quaternion.Euler(0, -angle * .4f, angle), 1 - Mathf.Exp(-18 * dt));
            weaponRoot.localPosition = posePosition + Vector3.back * kick + Vector3.up * (-modelRecoil.x * .003f);
            weaponRoot.localRotation = poseRotation * Quaternion.Euler(modelRecoil * (Current.useScope ? 1 - aimBlend : 1));
            view.cullingMask = ScopeView ? cameraMask & ~(1 << 2) : cameraMask;
            UpdateAim();
            if (pendingShot) ResolveShot();
            muzzleLight.intensity = Time.time < muzzleUntil ? 3 : 0;
        }
        void UpdateAim()
        {
            // Only the camera centre chooses aim. No target search or attraction.
            Vector3 eye = view.transform.position, forward = view.transform.forward;
            float distance = Physics.Raycast(eye, forward, out RaycastHit hit, Current.range, hitMask,
                QueryTriggerInteraction.Ignore) ? hit.distance : Current.range;
            AimPoint = eye + forward * distance;
            if (Reloading || motor.IsSprinting || Time.time < switchEnd) return;
            // Avoid turning the model backwards when cover is inside the weapon.
            Vector3 pivot = Vector3.Lerp(weaponRoot.position, sight.position, aimBlend);
            Vector3 toAim = eye + forward * Mathf.Max(1.25f, distance) - pivot;
            Vector3 barrelOffset = muzzle.position - pivot;
            float alongBarrel = Vector3.Dot(barrelOffset, muzzle.forward);
            float travel = Mathf.Sqrt(Mathf.Max(0, toAim.sqrMagnitude - barrelOffset.sqrMagnitude +
                alongBarrel * alongBarrel)) - alongBarrel;
            if (travel <= 0) return;
            // Rotate the whole model and its grips together, keeping its actual
            // muzzle axis on the centre point even during recoil and weapon sway.
            Quaternion correction = Quaternion.FromToRotation(barrelOffset + muzzle.forward * travel, toAim);
            Vector3 rootOffset = weaponRoot.position - pivot;
            weaponRoot.rotation = correction * weaponRoot.rotation;
            weaponRoot.position = pivot + correction * rootOffset;
        }
        public void CancelActions() { Reloading = false; pendingShot = false; Aiming = false; motor.IsAiming = false; source.Stop(); }
        void Trace(Vector3 origin, Vector3 to)
        {
            var obj = new GameObject("Shot tracer"); var line = obj.AddComponent<LineRenderer>();
            line.sharedMaterial = traceMaterial; line.positionCount = 2; line.startWidth = .012f; line.endWidth = .002f;
            line.SetPosition(0, origin); line.SetPosition(1, origin);
            var trace = obj.AddComponent<MuzeShotTrace>(); trace.Initialize(origin, to); LastTrace = trace;
        }
        static AudioClip MakeConfirmation(bool kill)
        {
            const int rate = 22050; float duration = kill ? .19f : .065f;
            var samples = new float[(int)(duration * rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float frequency = kill ? (t < .07f ? 1150 : 1650) : 1450;
                samples[i] = Mathf.Sin(t * frequency * Mathf.PI * 2) * Mathf.Exp(-t * (kill ? 15 : 65)) * .4f;
            }
            var clip = AudioClip.Create(kill ? "Knockout confirmation" : "Hit confirmation", samples.Length, 1, rate, false);
            clip.SetData(samples, 0); return clip;
        }
        static AudioClip MakeSound(string name, float duration, float frequency, int seed)
        {
            const int rate = 22050; var samples = new float[(int)(rate * duration)]; var random = new System.Random(seed);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate, envelope = Mathf.Exp(-t / duration * 9);
                samples[i] = ((float)random.NextDouble() * 1.4f - .7f + Mathf.Sin(t * frequency * 6.283f) * .3f) * envelope;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false); clip.SetData(samples, 0); return clip;
        }
        void OnDestroy()
        {
            if (traceMaterial) Destroy(traceMaterial); if (impactMaterial) Destroy(impactMaterial);
            if (shotClip) Destroy(shotClip); if (reloadClip) Destroy(reloadClip); if (emptyClip) Destroy(emptyClip);
            if (hitClip) Destroy(hitClip); if (killClip) Destroy(killClip);
        }
    }
}
