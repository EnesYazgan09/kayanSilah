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
    public static class MuzeEnvironmentUpgrade
    {
        const string Folder = "Assets/Muze/Environment/";
        const string Starter = "Assets/Synty/PolygonStarter/Prefabs/";
        const string RootName = "Range Environment";
        const string Marker = Folder + "environment-v1.txt";
        const string HeaderMarker = Folder + "environment-v2.txt";
        const string CourseMarker = Folder + "environment-v3.txt";
        const string TreesMarker = Folder + "environment-v5.txt";
        static MuzeEnvironmentUpgrade() { EditorApplication.delayCall += Auto; }
        static void Auto()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(TreesMarker)) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MuzeSceneBuilder.ScenePath || scene.isDirty) return;
            try
            {
                if (!File.Exists(Marker)) Install();
                if (!File.Exists(HeaderMarker)) AdjustHeader(scene);
                if (!File.Exists(CourseMarker)) AdjustCourseRocks(scene);
                if (!File.Exists(TreesMarker)) ClearCourseTrees(scene);
            }
            catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Muze/Polish island and training range")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MuzeSceneBuilder.ScenePath) return;
            var original = scene.GetRootGameObjects();
            if (original.Any(g => g.name == RootName)) return;
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var root = new GameObject(RootName).transform;
            Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(root, false); return t; }
            var lanes = Group("Shooting lanes"); var shelter = Group("Shooting shelter");
            var coast = Group("Beach and ocean"); var forest = Group("Forest and distant hills");
            var course = Group("Movement course"); var service = Group("Equipment bay");
            Material turf = Mat("Island grass", new Color(.29f, .39f, .21f));
            Material sand = Mat("Range sand", new Color(.51f, .42f, .29f));
            Material beach = Mat("Beach sand", new Color(.75f, .68f, .48f));
            Material water = Mat("Ocean", new Color(.10f, .42f, .49f), .78f);
            Material timber = Mat("Warm timber", new Color(.28f, .20f, .13f));
            Material trim = Mat("Light timber", new Color(.47f, .35f, .21f));
            Material dark = Mat("Slate", new Color(.09f, .16f, .17f));
            Material paint = Mat("Lane paint", new Color(.78f, .75f, .55f));
            Material orange = Mat("Safety amber", new Color(.95f, .54f, .19f));
            Material path = Mat("Course gravel", new Color(.40f, .43f, .35f));
            GameObject Find(string name) => original.FirstOrDefault(g => g.name == name);
            void Surface(string name, Material material)
            {
                var obj = Find(name); if (obj) foreach (var r in obj.GetComponentsInChildren<Renderer>()) r.sharedMaterial = material;
            }
            Surface("Island", turf); Surface("Range deck", sand); Surface("Lagoon", water); Surface("Backstop", dark);
            foreach (var obj in original.Where(g => g.name == "Lane line" || g.name.StartsWith("Sign "))) obj.SetActive(false);

            // The five target centres and the dummy remain clear from the firing line.
            float[] centres = { -7.4f, -3.7f, 0, 3.7f, 7.4f };
            Box(lanes, "Firing line", new Vector3(0, .208f, 1), new Vector3(21.5f, .008f, .12f), orange, false);
            for (int lane = 0; lane < centres.Length; lane++)
            {
                float x = centres[lane];
                for (int dash = 0; dash < 9; dash++)
                    Box(lanes, "Lane guide", new Vector3(x, .207f, 3 + dash * 2.5f), new Vector3(.035f, .006f, .65f), paint, false);
                var number = Text(lanes, "Lane " + (lane + 1), (lane + 1).ToString("00"), new Vector3(x, .215f, .45f), .65f, .65f, new Color(.88f, .84f, .65f));
                number.rotation = Quaternion.Euler(90, 0, 0);
                int distance = 12 + Mathf.Abs(lane - 2) * 4;
                float z = 14.2f + Mathf.Abs(lane - 2) * 4;
                Board(lanes, "Distance plate " + distance, distance + " m", new Vector3(x, 3.15f, z), 1.35f, .43f, dark, trim, true);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int post = 0; post < 5; post++)
                    Box(lanes, "Fence post", new Vector3(side * 11.8f, .68f, 4 + post * 6), new Vector3(.13f, 1.35f, .13f), timber);
                foreach (float height in new[] { .55f, 1.05f })
                    Box(lanes, "Fence rail", new Vector3(side * 11.8f, height, 16), new Vector3(.10f, .12f, 24), trim);
            }
            for (int row = 0; row < 6; row++)
                Box(lanes, "Backstop facing", new Vector3(0, .48f + row * .65f, 28.60f), new Vector3(22.1f, .12f, .12f), trim, false);
            foreach (float x in new[] { -11, -7.4f, -3.7f, 0, 3.7f, 7.4f, 11 })
                Box(lanes, "Backstop support", new Vector3(x, 2.1f, 28.57f), new Vector3(.13f, 4.2f, .16f), timber, false);

            foreach (float x in new[] { -10.5f, 10.5f }) foreach (float z in new[] { -3.6f, .4f })
                Box(shelter, "Shelter post", new Vector3(x, 1.9f, z), new Vector3(.20f, 3.4f, .20f), timber);
            Box(shelter, "Shelter roof", new Vector3(0, 3.70f, -1.6f), new Vector3(22, .18f, 4.8f), dark);
            foreach (float x in new[] { -10.5f, -5.25f, 0, 5.25f, 10.5f })
                Box(shelter, "Roof beam", new Vector3(x, 3.52f, -1.6f), new Vector3(.14f, .16f, 4.6f), trim);
            Board(shelter, "Range entrance", "MÜZE   /   ATIŞ ALANI", new Vector3(0, 4.65f, 28.5f), 13.8f, .55f, dark, trim, false);
            var fill = new GameObject("Shelter fill light").AddComponent<Light>(); fill.transform.SetParent(shelter);
            fill.transform.position = new Vector3(0, 3.25f, -1.5f); fill.type = LightType.Point;
            fill.color = new Color(1, .86f, .69f); fill.range = 10; fill.intensity = 1.2f; fill.shadows = LightShadows.None;

            foreach (float x in new[] { 1.85f, 4.15f })
                Box(lanes, "Dummy bay edge", new Vector3(x, .209f, 7), new Vector3(.07f, .008f, 2.2f), orange, false);
            foreach (float z in new[] { 5.9f, 8.1f })
                Box(lanes, "Dummy bay edge", new Vector3(3, .209f, z), new Vector3(2.37f, .008f, .07f), orange, false);

            Box(service, "Equipment pad", new Vector3(-7.5f, .1f, -6), new Vector3(6, .2f, 4.5f), path);
            var crates = original.Where(g => g.GetComponent<Rigidbody>() && g.name.Contains("Crate")).ToArray();
            for (int i = 0; i < crates.Length; i++)
            {
                crates[i].transform.SetPositionAndRotation(new Vector3(-9.1f + (i % 2) * 1.3f, .25f, -4.8f - (i / 2) * 1.3f), Quaternion.Euler(0, i % 2 * 90, 0));
                Ground(crates[i], .2f); if (!crates[i].GetComponent<MuzeRangeProp>()) crates[i].AddComponent<MuzeRangeProp>();
            }
            Board(service, "Equipment sign", "EKİPMAN", new Vector3(-7.5f, 1.55f, -8.1f), 2.7f, .5f, dark, trim, true, 180);
            Box(service, "Bench seat", new Vector3(-7.5f, .64f, -7.3f), new Vector3(3.2f, .13f, .65f), trim);
            foreach (float x in new[] { -8.8f, -6.2f }) Box(service, "Bench leg", new Vector3(x, .41f, -7.3f), new Vector3(.15f, .46f, .5f), timber);

            Box(course, "Crouch course floor", new Vector3(-14, .005f, 1), new Vector3(5.4f, .01f, 7), path);
            Surface("Low passage roof", timber);
            foreach (var post in original.Where(g => g.name == "Passage post")) post.GetComponent<Renderer>().sharedMaterial = trim;
            Board(course, "Crouch course sign", "EĞİLEREK GEÇ\nCTRL / C", new Vector3(-17.7f, 2.2f, -1.5f), 3.5f, .8f, dark, trim, true, -100);
            Box(course, "Stairs course floor", new Vector3(14, .005f, 7), new Vector3(5, .01f, 16), path);
            for (int i = 0; i < 5; i++)
            {
                var step = Find("Step " + i); if (!step) continue;
                float height = (i + 1) * .22f;
                step.transform.position = new Vector3(14, height * .5f, 2 + i * .7f);
                step.transform.localScale = new Vector3(3, height, .7f); step.GetComponent<Renderer>().sharedMaterial = trim;
            }
            Box(course, "Stair landing", new Vector3(14, .55f, 5.825f), new Vector3(3, 1.1f, 1.35f), timber);
            var ramp = Find("Movement ramp");
            if (ramp)
            {
                ramp.transform.SetPositionAndRotation(new Vector3(14, .5f, 9.5f), Quaternion.Euler(10, 0, 0));
                ramp.transform.localScale = new Vector3(3, .15f, 6); ramp.GetComponent<Renderer>().sharedMaterial = trim;
            }
            Board(course, "Stairs course sign", "HAREKET PARKURU\nMERDİVEN / RAMPA", new Vector3(17.7f, 2, .1f), 4, .8f, dark, trim, true, 85);
            foreach (float z in new[] { -2.6f, -2.0f, -1.4f })
                Box(course, "Crouch course approach", new Vector3(-14, .018f, z), new Vector3(.45f, .006f, .2f), orange, false);

            Beach(coast, beach);
            foreach (var tree in original.Where(g => g.name.StartsWith("SM_Generic_Tree_"))) Trunk(tree);
            for (int i = 0; i < 12; i++)
            {
                float x = -28 + i * 5.1f, z = 35 + Mathf.Sin(i * 2.1f) * 3;
                var tree = Prop(forest, "SM_Generic_Tree_0" + (i % 4 + 1), new Vector3(x, 0, z), 6.5f + i % 4, i * 57);
                Trunk(tree);
            }
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                var tree = Prop(forest, "SM_Generic_Tree_0" + (i % 4 + 1), new Vector3(side * (24 + i % 3), 0, -13 + (i / 2) * 13), 7 + i % 3, i * 83);
                Trunk(tree);
                Prop(coast, "SM_Generic_Small_Rocks_0" + (i % 5 + 1), new Vector3(side * 32, -.12f, -10 + (i / 2) * 14), 1 + (i % 3) * .3f, i * 39);
            }
            Prop(forest, "SM_Generic_Mountains_Grass_02", new Vector3(-25, -4, 84), 20, 15);
            Prop(forest, "SM_Generic_Mountains_Soft_01", new Vector3(30, -5, 95), 24, 185);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.68f, .78f, .83f); RenderSettings.ambientEquatorColor = new Color(.53f, .61f, .54f);
            RenderSettings.ambientGroundColor = new Color(.34f, .33f, .25f); RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.60f, .75f, .77f); RenderSettings.fogStartDistance = 45; RenderSettings.fogEndDistance = 160;
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader)
            {
                var sky = new Material(skyShader) { name = "Island sky" };
                sky.SetColor("_SkyTint", new Color(.53f, .67f, .76f)); sky.SetColor("_GroundColor", new Color(.43f, .52f, .43f));
                sky.SetFloat("_SunSize", .025f); sky.SetFloat("_AtmosphereThickness", .8f); sky.SetFloat("_Exposure", 1.1f);
                AssetDatabase.CreateAsset(sky, Folder + "Island sky.mat"); RenderSettings.skybox = sky;
            }
            if (RenderSettings.sun) { RenderSettings.sun.intensity = 1.35f; RenderSettings.sun.color = new Color(1, .92f, .80f); }
            foreach (var player in original.SelectMany(g => g.GetComponentsInChildren<MuzeMotor>()))
            {
                player.fallResetHeight = -2; player.view.clearFlags = CameraClearFlags.Skybox; player.view.farClipPlane = 190;
                EditorUtility.SetDirty(player); EditorUtility.SetDirty(player.view);
            }
            string playerPath = "Assets/Muze/Prefabs/MuzePlayer.prefab"; var prefab = PrefabUtility.LoadPrefabContents(playerPath);
            try
            {
                var motor = prefab.GetComponent<MuzeMotor>(); motor.fallResetHeight = -2;
                motor.view.clearFlags = CameraClearFlags.Skybox; motor.view.farClipPlane = 190; PrefabUtility.SaveAsPrefabAsset(prefab, playerPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText(Marker, "Shelter, marked lanes, true distances, forest, coast, equipment bay and walkable movement course.\n");
            AssetDatabase.Refresh(); AdjustHeader(scene); AdjustCourseRocks(scene); ClearCourseTrees(scene); Debug.Log("MUZE_ENVIRONMENT_UPGRADED");
        }
        static void ClearCourseTrees(Scene scene)
        {
            var environment = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            var sign = environment ? environment.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Crouch course sign assembly") : null;
            if (sign) sign.position = new Vector3(-17.7f, 2.2f, -1.5f);
            foreach (var tree in scene.GetRootGameObjects().Where(g => g.name.StartsWith("SM_Generic_Tree_") || g.name.StartsWith("SM_Generic_Small_Rocks_")))
            {
                Bounds bounds = BoundsOf(tree);
                float shift = tree.transform.position.x > 0 ? Mathf.Max(0, 18 - bounds.min.x) : Mathf.Min(0, -18 - bounds.max.x);
                tree.transform.position += Vector3.right * shift;
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            File.WriteAllText(TreesMarker, "Tree and rock bounds and colliders are outside the movement-course corridors.\n");
            AssetDatabase.Refresh(); Debug.Log("MUZE_COURSE_TREES_CLEARED");
        }
        static void AdjustCourseRocks(Scene scene)
        {
            int index = 0;
            foreach (var rock in scene.GetRootGameObjects().Where(g => g.name.StartsWith("SM_Generic_Small_Rocks_") && Mathf.Abs(g.transform.position.x) < 17))
            {
                Vector3 position = rock.transform.position; position.x = Mathf.Sign(position.x) * (21 + index++ % 3);
                rock.transform.position = position; Ground(rock, 0);
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            File.WriteAllText(CourseMarker, "Original rock colliders are clear of stairs, ramp and crouch passage.\n");
            AssetDatabase.Refresh(); Debug.Log("MUZE_COURSE_OBSTRUCTIONS_CLEARED");
        }
        static void AdjustHeader(Scene scene)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName); if (!root) return;
            var header = root.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Range entrance assembly");
            if (header) header.position = new Vector3(0, 4.65f, 28.5f);
            if (!root.GetComponentsInChildren<Transform>().Any(t => t.name == "Range header support"))
            {
                var timber = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Warm timber.mat");
                foreach (float x in new[] { -5.4f, 5.4f })
                    Box(root.transform, "Range header support", new Vector3(x, 4.3f, 28.62f), new Vector3(.15f, .9f, .15f), timber);
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            File.WriteAllText(HeaderMarker, "Range header is mounted above the backstop, clear of the player's view.\n");
            AssetDatabase.Refresh(); Debug.Log("MUZE_ENVIRONMENT_HEADER_ALIGNED");
        }
        static Material Mat(string name, Color color, float smoothness = .12f)
        {
            string path = Folder + name + ".mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            material.SetFloat("_Smoothness", smoothness); AssetDatabase.CreateAsset(material, path); return material;
        }
        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = true)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name; obj.transform.SetParent(parent, false);
            obj.transform.position = position; obj.transform.localScale = size; obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) { obj.GetComponent<Collider>().enabled = false; obj.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
            obj.isStatic = true; return obj;
        }
        static Transform Text(Transform parent, string name, string text, Vector3 position, float width, float height, Color color)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.position = position;
            var mesh = obj.AddComponent<TextMesh>(); mesh.text = text; mesh.fontSize = 64; mesh.characterSize = .08f;
            mesh.anchor = TextAnchor.MiddleCenter; mesh.alignment = TextAlignment.Center; mesh.color = color;
            var renderer = obj.GetComponent<Renderer>(); renderer.shadowCastingMode = ShadowCastingMode.Off;
            Vector3 size = renderer.bounds.size; obj.transform.localScale *= Mathf.Min(width / Mathf.Max(.001f, size.x), height / Mathf.Max(.001f, size.y));
            return obj.transform;
        }
        static void Board(Transform parent, string name, string text, Vector3 position, float width, float height, Material board, Material wood, bool legs, float yaw = 0)
        {
            var assembly = new GameObject(name + " assembly").transform; assembly.SetParent(parent, false); assembly.position = position;
            Box(assembly, name, position, new Vector3(width, height, .12f), board);
            Text(assembly, name + " lettering", text, position + Vector3.back * .067f, width * .88f, height * .73f, new Color(.94f, .90f, .73f));
            if (legs)
            {
                float legHeight = position.y - height * .5f;
                foreach (float x in new[] { position.x - width * .39f, position.x + width * .39f })
                    Box(assembly, name + " post", new Vector3(x, legHeight * .5f, position.z + .035f), new Vector3(.07f, legHeight, .07f), wood);
            }
            assembly.rotation = Quaternion.Euler(0, yaw, 0);
        }
        static Bounds BoundsOf(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<Renderer>(); Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds); return bounds;
        }
        static void Ground(GameObject obj, float y) { obj.transform.position += Vector3.up * (y - BoundsOf(obj).min.y); }
        static GameObject Prop(Transform parent, string name, Vector3 position, float height, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Starter + name + ".prefab");
            if (!asset) throw new InvalidOperationException("Missing scenery prefab " + name);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent); obj.transform.rotation = Quaternion.Euler(0, yaw, 0);
            obj.transform.localScale *= height / Mathf.Max(.01f, BoundsOf(obj).size.y);
            Bounds b = BoundsOf(obj); obj.transform.position += new Vector3(position.x - b.center.x, position.y - b.min.y, position.z - b.center.z);
            foreach (var c in obj.GetComponentsInChildren<Collider>()) c.enabled = false;
            if (name.Contains("Rocks"))
            {
                Bounds rockBounds = BoundsOf(obj); var solid = new GameObject("Rock collider").transform; solid.SetParent(obj.transform, false);
                solid.SetPositionAndRotation(rockBounds.center, Quaternion.identity);
                solid.localScale = new Vector3(1 / obj.transform.lossyScale.x, 1 / obj.transform.lossyScale.y, 1 / obj.transform.lossyScale.z);
                solid.gameObject.AddComponent<BoxCollider>().size = rockBounds.size;
            }
            return obj;
        }
        static void Trunk(GameObject tree)
        {
            foreach (var c in tree.GetComponentsInChildren<Collider>()) c.enabled = false;
            Bounds bounds = BoundsOf(tree); var trunk = new GameObject("Tree trunk collider");
            trunk.transform.SetParent(tree.transform, false); trunk.transform.position = new Vector3(bounds.center.x, bounds.min.y + 1.1f, bounds.center.z);
            trunk.transform.rotation = Quaternion.identity;
            trunk.transform.localScale = new Vector3(1 / tree.transform.lossyScale.x, 1 / tree.transform.lossyScale.y, 1 / tree.transform.lossyScale.z);
            var collider = trunk.AddComponent<CapsuleCollider>(); collider.radius = .26f; collider.height = 2.2f;
        }
        static void Beach(Transform parent, Material material)
        {
            var inner = new[] { new Vector2(-31,-24), new Vector2(0,-24), new Vector2(31,-24), new Vector2(31,10),
                new Vector2(31,44), new Vector2(0,44), new Vector2(-31,44), new Vector2(-31,10) };
            var outer = new[] { new Vector2(-34,-32), new Vector2(0,-34), new Vector2(34,-32), new Vector2(41,10),
                new Vector2(34,52), new Vector2(0,54), new Vector2(-34,52), new Vector2(-41,10) };
            var vertices = inner.Select(p => new Vector3(p.x, -.02f, p.y)).Concat(outer.Select(p => new Vector3(p.x, -1.30f, p.y))).ToArray();
            var triangles = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 8; i++) { int n = (i + 1) % 8; triangles.AddRange(new[] { i, n, i + 8, n, n + 8, i + 8 }); }
            var mesh = new Mesh { name = "Walkable island shore" }; mesh.vertices = vertices; mesh.triangles = triangles.ToArray(); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Folder + "Island shore.asset"); var obj = new GameObject("Walkable beach"); obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh; obj.AddComponent<MeshRenderer>().sharedMaterial = material; obj.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }
}
