using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Muze.Editor
{
    [InitializeOnLoad]
    public static class MuzeSceneBuilder
    {
        public const string Root = "Assets/Muze";
        public const string ScenePath = Root + "/Scenes/Muze_Playground.unity";
        const string Starter = "Assets/Synty/PolygonStarter/Prefabs/";
        const string Guns = "Assets/Low Poly Weapons VOL.1/Prefabs/";
        static MuzeSceneBuilder() { EditorApplication.delayCall += FirstInstall; }
        static void FirstInstall()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
            if (SceneManager.GetActiveScene().isDirty) { Debug.Log("Muze: use Tools > Muze > Create playground after saving your scene."); return; }
            try { Create(); } catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Muze/Open playground")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) Create(); else EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("Tools/Muze/Create playground")]
        public static void Create()
        {
            if (File.Exists(ScenePath)) { Open(); return; }
            Directory.CreateDirectory(Root + "/Scenes"); Directory.CreateDirectory(Root + "/Prefabs");
            Directory.CreateDirectory(Root + "/Weapons"); Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.66f, .79f, .87f);
            RenderSettings.ambientEquatorColor = new Color(.48f, .59f, .59f);
            RenderSettings.ambientGroundColor = new Color(.27f, .32f, .27f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.58f, .76f, .8f); RenderSettings.fogStartDistance = 65; RenderSettings.fogEndDistance = 135;
            var sun = new GameObject("Afternoon sun").AddComponent<Light>(); sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0); sun.intensity = 1.6f;
            sun.color = new Color(1, .91f, .77f); sun.shadows = LightShadows.Soft; RenderSettings.sun = sun;
            var sand = Material("Warm sand", new Color(.65f, .61f, .42f));
            var water = Material("Water", new Color(.11f, .48f, .57f));
            var dark = Material("Dark timber", new Color(.18f, .25f, .23f));
            var wood = Material("Deck", new Color(.44f, .32f, .20f));
            var mint = Material("Range markings", new Color(.55f, .9f, .68f));
            Box("Island", new Vector3(0, -.6f, 10), new Vector3(62, 1.2f, 68), sand);
            Box("Lagoon", new Vector3(0, -1.35f, 0), new Vector3(240, .2f, 240), water, false);
            Box("Range deck", new Vector3(0, .1f, 12), new Vector3(22, .2f, 32), wood);
            Box("Backstop", new Vector3(0, 2.1f, 29), new Vector3(23, 4.2f, .6f), dark);
            for (int i = -2; i <= 2; i++)
            {
                Box("Lane line", new Vector3(i * 4, .215f, 12), new Vector3(.045f, .015f, 29), mint, false);
                var target = Spawn(Starter + "SM_PolygonPrototype_Prop_Target_03.prefab",
                    new Vector3(i * 3.7f, .22f, 13 + Mathf.Abs(i) * 4), Quaternion.Euler(0, 180, 0));
                target.name = "Target lane " + (i + 3);
                FitHeight(target, 2.5f); Ground(target, .22f);
                EnsureCollider(target); target.AddComponent<MuzeTarget>().moving = i == 2;
            }
            for (int i = 0; i < 10; i++)
            {
                float x = i % 2 == 0 ? -18 - i % 3 : 18 + i % 3;
                var tree = Spawn(Starter + "SM_Generic_Tree_0" + (i % 4 + 1) + ".prefab",
                    new Vector3(x, 0, i * 5 - 12), Quaternion.Euler(0, i * 79, 0));
                FitHeight(tree, 6 + i % 3); Ground(tree, 0); EnsureCollider(tree);
                var rock = Spawn(Starter + "SM_Generic_Small_Rocks_0" + (i % 5 + 1) + ".prefab",
                    new Vector3(x * .8f, 0, i * 5 - 10), Quaternion.Euler(0, i * 43, 0));
                FitHeight(rock, .8f); Ground(rock, 0); EnsureCollider(rock);
            }
            for (int i = 0; i < 4; i++)
            {
                var crate = Spawn(Starter + "SM_PolygonPrototype_Prop_Crate_03.prefab",
                    new Vector3(-7 + i * 1.25f, .3f, 5), Quaternion.Euler(0, i * 13, 0));
                FitHeight(crate, .9f); Ground(crate, .22f); EnsureCollider(crate);
                var rigid = crate.AddComponent<Rigidbody>(); rigid.mass = 12;
            }
            // Movement course: stairs, ramp and a low passage test all capsule modes.
            for (int i = 0; i < 5; i++) Box("Step " + i, new Vector3(14, .15f + i * .15f, 2 + i * .65f), new Vector3(3, .3f + i * .3f, .65f), dark);
            Box("Low passage roof", new Vector3(-14, 1.35f, 1), new Vector3(4, .25f, 4), wood);
            Box("Passage post", new Vector3(-16, .65f, 1), new Vector3(.2f, 1.3f, 4), dark);
            Box("Passage post", new Vector3(-12, .65f, 1), new Vector3(.2f, 1.3f, 4), dark);
            var ramp = Box("Movement ramp", new Vector3(14, .65f, 10), new Vector3(3, .3f, 6), wood);
            ramp.transform.rotation = Quaternion.Euler(-14, 0, 0);
            Sign("MÜZE\nATIŞ ALANI", new Vector3(-10, 3.2f, 6), 35, .13f, mint.color);
            Sign("10 m     /     20 m     /     30 m", new Vector3(0, 3.7f, 28.6f), 32, .08f, mint.color);
            Sign("HAREKET PARKURU  →", new Vector3(12, 2.7f, -3), 30, .07f, Color.white);
            var definitions = new[] {
                Weapon("M1911", "M1911", false, 8, 96, 34, 360, 1.35f, 1, 1.3f, 1.7f, .28f),
                Weapon("M4", "M4_8", true, 30, 180, 23, 650, 1.9f, 1, 1.8f, 1.05f, .76f),
                Weapon("UZI", "Uzi", true, 25, 200, 18, 850, 1.65f, 1, 2.5f, .85f, .47f),
                Weapon("POMPALI", "Bennelli_M4", false, 6, 48, 15, 90, 2.2f, 8, 4.5f, 3.3f, .85f),
                Weapon("M107", "M107", false, 5, 30, 110, 55, 2.5f, 1, 2.5f, 4.2f, 1.0f)
            };
            var player = new GameObject("Muze Player"); player.layer = 2; player.transform.position = new Vector3(0, .25f, -1);
            var capsule = player.AddComponent<CharacterController>(); capsule.height = 1.85f;
            capsule.center = Vector3.up * .925f; capsule.radius = .3f; capsule.stepOffset = .3f; capsule.slopeLimit = 48; capsule.skinWidth = .025f;
            var cameraObject = new GameObject("Player camera"); cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform, false); cameraObject.transform.localPosition = new Vector3(0, 1.69f, .045f);
            var camera = cameraObject.AddComponent<Camera>(); camera.nearClipPlane = .035f; camera.farClipPlane = 180;
            camera.fieldOfView = 76; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = RenderSettings.fogColor;
            cameraObject.AddComponent<AudioListener>();
            var root = new GameObject("Weapon rig").transform; root.SetParent(cameraObject.transform, false);
            var motor = player.AddComponent<MuzeMotor>(); motor.view = camera;
            var shooter = player.AddComponent<MuzeShooter>(); shooter.motor = motor; shooter.view = camera; shooter.weaponRoot = root; shooter.weapons = definitions;
            var character = Spawn(Starter + "Characters/SM_Chr_Male_01.prefab", Vector3.zero, Quaternion.identity);
            character.name = "Polygon player body"; character.transform.SetParent(player.transform, false);
            character.transform.localPosition = new Vector3(0, 0, -.09f);
            foreach (var t in character.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            foreach (var c in character.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            var pose = player.AddComponent<MuzeBodyPose>(); pose.motor = motor; pose.shooter = shooter; pose.character = character.transform;
            var hud = player.AddComponent<MuzeHud>(); hud.motor = motor; hud.shooter = shooter;
            PrefabUtility.SaveAsPrefabAsset(player, Root + "/Prefabs/MuzePlayer.prefab");
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (previous.IsValid() && !previous.isDirty) EditorSceneManager.CloseScene(previous, true);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets(); Selection.activeGameObject = player;
            Debug.Log("MUZE_SETUP_OK: playground and reusable player prefab saved.");
        }
        static MuzeWeaponDefinition Weapon(string display, string prefab, bool auto, int mag, int reserve,
            float damage, float rpm, float reload, int pellets, float spread, float recoil, float length)
        {
            var data = ScriptableObject.CreateInstance<MuzeWeaponDefinition>();
            data.displayName = display; data.model = AssetDatabase.LoadAssetAtPath<GameObject>(Guns + prefab + ".prefab");
            if (!data.model) throw new InvalidOperationException("Weapon prefab missing: " + prefab);
            data.automatic = auto; data.magazineSize = mag; data.startingReserve = reserve; data.damage = damage;
            const string materialPath = Root + "/Materials/Weapons URP.mat";
            data.surfaceMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!data.surfaceMaterial)
            {
                var original = AssetDatabase.LoadAssetAtPath<Material>("Assets/Low Poly Weapons VOL.1/Gun_MAT.mat");
                data.surfaceMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                data.surfaceMaterial.mainTexture = original.mainTexture;
                data.surfaceMaterial.SetFloat("_Smoothness", .25f);
                AssetDatabase.CreateAsset(data.surfaceMaterial, materialPath);
            }
            data.roundsPerMinute = rpm; data.reloadSeconds = reload; data.pellets = pellets;
            data.hipSpread = spread; data.aimSpread = pellets > 1 ? 2.4f : .06f; data.recoil = recoil; data.modelLength = length;
            data.aimPosition = new Vector3(0, prefab == "M1911" ? -.09f : -.10f, .42f);
            if (prefab == "M1911") { data.hipPosition = new Vector3(.18f, -.20f, .4f); data.aimPosition = new Vector3(0, -.07f, .34f); }
            if (prefab == "M107") data.range = 250;
            AssetDatabase.CreateAsset(data, Root + "/Weapons/" + prefab + ".asset"); return data;
        }
        static Material Material(string name, Color color)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = color;
            m.SetFloat("_Smoothness", .12f); AssetDatabase.CreateAsset(m, Root + "/Materials/" + name + ".mat"); return m;
        }
        static GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat, bool solid = true)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name; obj.transform.position = pos;
            obj.transform.localScale = scale; obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>()); return obj;
        }
        static GameObject Spawn(string path, Vector3 pos, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new InvalidOperationException("Asset missing: " + path);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab); obj.transform.SetPositionAndRotation(pos, rot); return obj;
        }
        static Bounds BoundsOf(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<Renderer>(); var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds); return bounds;
        }
        static void FitHeight(GameObject obj, float height) { obj.transform.localScale *= height / Mathf.Max(.01f, BoundsOf(obj).size.y); }
        static void Ground(GameObject obj, float y) { obj.transform.position += Vector3.up * (y - BoundsOf(obj).min.y); }
        static void EnsureCollider(GameObject obj)
        {
            if (obj.GetComponentsInChildren<Collider>().Length > 0) return;
            var b = BoundsOf(obj); var c = obj.AddComponent<BoxCollider>();
            c.center = obj.transform.InverseTransformPoint(b.center);
            c.size = new Vector3(b.size.x / obj.transform.lossyScale.x, b.size.y / obj.transform.lossyScale.y, b.size.z / obj.transform.lossyScale.z);
        }
        static void Sign(string text, Vector3 pos, int size, float scale, Color color)
        {
            var obj = new GameObject("Sign " + text); obj.transform.position = pos;
            var t = obj.AddComponent<TextMesh>(); t.text = text; t.fontSize = size; t.characterSize = scale;
            t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.color = color;
        }
    }
}
