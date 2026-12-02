using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Muze.Editor
{
    [InitializeOnLoad]
    public static class MuzeWeaponAudioSetup
    {
        const string Root = "Assets/Muze/";
        const string Marker = Root + "Audio/sounds-v1.txt";
        static readonly string[] Names = { "M1911", "M4_8", "Uzi", "Bennelli_M4", "M107" };
        static MuzeWeaponAudioSetup() { EditorApplication.delayCall += Auto; }
        static void Auto()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Marker)) return;
            foreach (string name in Names)
                if (!File.Exists(Root + "Audio/" + name + "_Shot.wav")) return;
            try { Install(); } catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Muze/Install individual weapon audio")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) return;
            float[] volumes = { .75f, .72f, .62f, .9f, .85f };
            for (int i = 0; i < Names.Length; i++)
            {
                string name = Names[i];
                var data = AssetDatabase.LoadAssetAtPath<MuzeWeaponDefinition>(Root + "Weapons/" + name + ".asset");
                AudioClip Clip(string kind)
                {
                    string path = Root + "Audio/" + name + "_" + kind + ".wav";
                    var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                    if (!importer) throw new InvalidOperationException("Missing audio " + path);
                    var settings = importer.defaultSampleSettings;
                    if (settings.loadType != AudioClipLoadType.DecompressOnLoad || settings.compressionFormat != AudioCompressionFormat.PCM || !importer.forceToMono)
                    {
                        settings.loadType = AudioClipLoadType.DecompressOnLoad; settings.compressionFormat = AudioCompressionFormat.PCM;
                        importer.defaultSampleSettings = settings; importer.forceToMono = true; importer.SaveAndReimport();
                    }
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path) ?? throw new InvalidOperationException("Audio not imported " + path);
                }
                data.fireSound = Clip("Shot"); data.reloadSound = Clip("Reload"); data.emptySound = Clip("Empty");
                data.fireVolume = volumes[i]; data.firePitchVariation = .025f;
                if (name == "Bennelli_M4")
                {
                    data.recoil = 2.2f; data.horizontalRecoil = .18f; data.weaponKickback = .048f;
                    data.weaponMuzzleRise = 4.6f; data.maximumWeaponRise = 5.5f; data.maximumCameraRise = 5.5f;
                    data.cameraRecovery = 10; data.weaponRecovery = 18;
                }
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets(); File.WriteAllText(Marker, "Five distinct shot, reload and empty sounds; stronger shotgun recoil.\n");
            AssetDatabase.Refresh(); Debug.Log("MUZE_WEAPON_AUDIO_INSTALLED");
        }
    }
}
