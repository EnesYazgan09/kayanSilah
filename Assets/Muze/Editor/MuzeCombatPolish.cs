using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Muze.Editor
{
    [InitializeOnLoad]
    public static class MuzeCombatPolish
    {
        const string Root = "Assets/Muze/Weapons/";
        const string Marker = Root + "combat-v3.txt";
        const float RecoilScale = 1.10f;
        static MuzeCombatPolish() { EditorApplication.delayCall += Auto; }
        static void Auto()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Marker)) return;
            try { Install(); } catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Muze/Apply weapon feel and hand grips")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) return;
            Tune("M1911", .75f, .09f, .017f, 1.5f, 2.4f, 2.8f,
                new Vector3(-.019f, -.059f, .041f), new Vector3(.029f, -.066f, .028f), true);
            Tune("M4_8", .32f, .06f, .012f, .7f, 1.8f, 2.3f,
                new Vector3(-.020f, -.025f, .170f), new Vector3(.003f, .016f, -.135f));
            Tune("Uzi", .22f, .07f, .010f, .55f, 1.5f, 2,
                new Vector3(-.020f, -.041f, .017f), new Vector3(.003f, -.012f, -.105f));
            Tune("Bennelli_M4", 2.2f, .18f, .048f, 4.6f, 5.5f, 5.5f,
                new Vector3(-.022f, -.063f, .200f), new Vector3(-.008f, -.054f, -.09f));
            Tune("M107", 1.6f, .10f, .032f, 3.2f, 4, 4,
                new Vector3(-.024f, -.061f, .205f), new Vector3(.003f, -.027f, -.245f));
            AssetDatabase.SaveAssets();
            File.WriteAllText(Marker, "Reduced recoil, model-space palm contact and individual support-hand poses.\n");
            AssetDatabase.Refresh(); Debug.Log("MUZE_COMBAT_POLISH_INSTALLED");
        }
        static void Tune(string name, float recoil, float horizontal, float kick, float rise, float maxRise, float cameraCap,
            Vector3 right, Vector3 left, bool pistol = false)
        {
            var data = AssetDatabase.LoadAssetAtPath<MuzeWeaponDefinition>(Root + name + ".asset");
            if (!data) throw new InvalidOperationException("Missing weapon " + name);
            data.recoil = recoil * RecoilScale; data.horizontalRecoil = horizontal * RecoilScale; data.weaponKickback = kick * RecoilScale;
            data.weaponMuzzleRise = rise * RecoilScale; data.maximumWeaponRise = maxRise * RecoilScale; data.maximumCameraRise = cameraCap * RecoilScale;
            data.cameraRecovery = 12; data.weaponRecovery = 22; data.aimedRecoilMultiplier = .45f;
            if (name == "Bennelli_M4") { data.cameraRecovery = 10; data.weaponRecovery = 18; }
            data.calibratedGrips = true; data.rightPalmLocal = right; data.leftPalmLocal = left;
            data.rightPalmEuler = Quaternion.LookRotation(new Vector3(0, .25f, 1), Vector3.left).eulerAngles;
            data.leftPalmEuler = (pistol ? Quaternion.LookRotation(new Vector3(0, .18f, 1), Vector3.right)
                : Quaternion.LookRotation(Vector3.right, Vector3.up)).eulerAngles;
            data.rightFingerCurl = pistol ? 62 : 65; data.leftFingerCurl = pistol ? 60 : 68;
            if (name == "M4_8") data.hipSpread = 1.3f;
            if (name == "Uzi") data.hipSpread = 1.65f;
            if (pistol) data.hipSpread = 1;
            else MuzeHandsSetup.FitSupportGrip(data);
            EditorUtility.SetDirty(data);
        }
    }
}
