using UnityEngine;

namespace Muze
{
    [CreateAssetMenu(menuName = "Muze/Weapon")]
    public sealed class MuzeWeaponDefinition : ScriptableObject
    {
        public string displayName;
        public GameObject model;
        public Material surfaceMaterial;
        public bool automatic;
        public int magazineSize = 12, startingReserve = 96, pellets = 1;
        public float damage = 24, roundsPerMinute = 360, reloadSeconds = 1.5f;
        public float range = 140, hipSpread = 1.2f, aimSpread = .1f, recoil = .65f, impulse = 5;
        public Vector3 hipPosition = new Vector3(.24f, -.24f, .5f);
        public Vector3 aimPosition = new Vector3(0, -.13f, .4f);
        public Vector3 modelEuler = new Vector3(0, 180, 0);
        public float modelLength = .7f;
        [Tooltip("Barrel exit in the original prefab's local coordinates. Calibrated in the editor.")]
        public Vector3 muzzleLocal;
        public bool calibratedMuzzle;
        public Vector3 rightGrip = new Vector3(.025f, -.055f, -.12f);
        public Vector3 leftGrip = new Vector3(-.045f, -.045f, .12f);
        [Header("Hand contact (original model space)")]
        public bool calibratedGrips;
        public Vector3 rightPalmLocal, leftPalmLocal;
        public Vector3 rightPalmEuler, leftPalmEuler;
        [Range(0, 90)] public float rightFingerCurl = 60, leftFingerCurl = 65;
        [Header("Sight alignment")]
        public Vector3 sightLocal;
        public bool calibratedSight;
        public float aimEyeRelief = .22f;
        public float aimFieldOfView = 52;
        public bool useScope;
        public GameObject scopePrefab;
        [Header("Weapon audio")]
        public AudioClip fireSound, reloadSound, emptySound;
        [Range(0, 1)] public float fireVolume = .75f;
        [Range(0, .1f)] public float firePitchVariation = .025f;
        [Header("Recoil")]
        [Min(0)] public float horizontalRecoil = .1f;
        [Min(0)] public float cameraRecovery = 12;
        [Min(1)] public float maximumCameraRise = 3;
        [Range(.1f, 1)] public float aimedRecoilMultiplier = .5f;
        [Min(0)] public float weaponKickback = .018f;
        [Min(0)] public float weaponMuzzleRise = 1.2f;
        [Min(1)] public float weaponRecovery = 21;
        [Min(.5f)] public float maximumWeaponRise = 3;
    }
}
