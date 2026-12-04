using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Lab07.EditorTools
{
    /// <summary>
    /// Builds everything Assignment 05 adds: the door clips and controller, the door and pickup prefabs,
    /// five lit levels and two benchmark scenes. Re-running it rebuilds the same files.
    /// </summary>
    public static class LevelBuilder
    {
        const string Root = "Assets/Lab07";
        const string Anim = Root + "/Animations";
        const string Mats = Root + "/Materials";
        const string Prefabs = Root + "/Prefabs";
        const string Scenes = Root + "/Scenes";

        // wall, floor, door, accent, then six prop families
        static readonly Color[][] Palettes =
        {
            null,
            new[] { C("D9CBB0"), C("8F8372"), C("7A4B2A"), C("E8B04A"), C("C9895B"), C("8C6A4F"), C("9AA48C"), C("B5A58F"), C("6F7F5E"), C("A8896B") },
            new[] { C("C79B6B"), C("7A5A3E"), C("5B3A22"), C("F0A04B"), C("B87A4A"), C("8A5E3B"), C("A5784E"), C("D2A06F"), C("7C6244"), C("946B45") },
            new[] { C("3A4358"), C("232A38"), C("3E2A1C"), C("FF7A2E"), C("4E566B"), C("3A4256"), C("2F3648"), C("5C6580"), C("2A3040"), C("454E66") },
            new[] { C("7FA8C8"), C("5E86A6"), C("2E4A66"), C("9FE4FF"), C("A8D4EE"), C("86B8D8"), C("6A9CBC"), C("C4E6F8"), C("5A8CAC"), C("93C3E0") },
            new[] { C("59606B"), C("3C4249"), C("2E3238"), C("D8E2F0"), C("6A727E"), C("535A66"), C("474D58"), C("7C8492"), C("40464F"), C("626A77") },
        };

        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        // ------------------------------------------------------------------ entry points
        [MenuItem("Lab07/Build Levels And Door Assets")]
        public static void BuildAll()
        {
            Ensure(Anim); Ensure(Mats); Ensure(Prefabs); Ensure(Scenes); Ensure(Scenes + "/Bench");
            BuildDoorAssets();
            BuildPickupPrefab();
            for (int n = 1; n <= 5; n++) BuildLevel(n);
            BuildBench(false);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Lab07: levels, door assets and bench scenes built.");
        }

        public static void BuildBenchBefore() { Ensure(Scenes + "/Bench"); BuildBench(false); AssetDatabase.SaveAssets(); }
        public static void BuildBenchAfter() { Ensure(Scenes + "/Bench"); BuildBench(true); AssetDatabase.SaveAssets(); }

        static void Ensure(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void UpdateBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(Scenes + "/Menu.unity", true),
                new EditorBuildSettingsScene(Scenes + "/Flight.unity", true),
            };
            for (int n = 1; n <= 5; n++) list.Add(new EditorBuildSettingsScene(Scenes + "/Level" + n + ".unity", true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------------ door: clips and controller
        static void BuildDoorAssets()
        {
            // Door_Open: an ease with a small overshoot. 92 deg swing over 0.6 s (36 frames at 60 fps).
            // 68.7 deg at 0.15 s, 94.3 at 0.30 s, peak 96.9 at 0.38 s, settling to 92 at 0.60 s.
            var open = new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(.15f, 68.7f), new Keyframe(.30f, 94.3f),
                new Keyframe(.38f, 96.9f), new Keyframe(.60f, 92f));
            for (int i = 0; i < open.length; i++) open.SmoothTangents(i, 0f);
            var k = open.keys; k[3].inTangent = 0f; k[3].outTangent = 0f; k[4].inTangent = 0f; k[4].outTangent = 0f; open.keys = k;

            // Door_Close: the same keys, reversed.
            var rev = new Keyframe[open.length];
            for (int i = 0; i < open.length; i++)
            {
                var key = open.keys[open.length - 1 - i];
                rev[i] = new Keyframe(.6f - key.time, key.value, -key.outTangent, -key.inTangent);
            }
            var close = new AnimationCurve(rev);

            var openClip = MakeClip("Door_Open", open, .02f, "door-open");
            var closeClip = MakeClip("Door_Close", close, .58f, "door-shut");

            string ctrlPath = Anim + "/Door.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Open", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var closed = sm.AddState("Closed", new Vector3(250, 0));
            var opening = sm.AddState("Opening", new Vector3(500, -60));
            var opened = sm.AddState("Open", new Vector3(750, 0));
            var closing = sm.AddState("Closing", new Vector3(500, 60));
            opening.motion = openClip; closing.motion = closeClip;
            foreach (var s in new[] { closed, opening, opened, closing }) s.writeDefaultValues = false;
            sm.defaultState = closed;

            Link(closed, opening, true, false);    // Open == true,  no exit time
            Link(opening, opened, null, true);     // at the clip's end only
            Link(opened, closing, false, false);   // Open == false, no exit time
            Link(closing, closed, null, true);     // at the clip's end only
            EditorUtility.SetDirty(ctrl);
        }

        static void Link(AnimatorState from, AnimatorState to, bool? whenOpen, bool exitTime)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = exitTime; t.exitTime = 1f;
            t.hasFixedDuration = true; t.duration = .08f; t.offset = 0f;
            if (whenOpen.HasValue) t.AddCondition(whenOpen.Value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "Open");
        }

        static AnimationClip MakeClip(string name, AnimationCurve curve, float eventTime, string tag)
        {
            string path = Anim + "/" + name + ".anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { frameRate = 60f };
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Hinge", typeof(Transform), "localEulerAnglesRaw.y"), curve);
            AnimationUtility.SetAnimationEvents(clip, new[] { new AnimationEvent { time = eventTime, functionName = "OnDoorEvent", stringParameter = tag } });
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = false; AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        // ------------------------------------------------------------------ materials
        static Material Mat(string name, Color color, float emission = 0f)
        {
            string path = Mats + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", .25f);
            if (emission > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ prefabs
        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void BuildPickupPrefab()
        {
            var coin = Mat("Coin", C("FFC93C"), 1.6f);
            var root = new GameObject("Pickup");
            var visual = new GameObject("Visual"); visual.transform.SetParent(root.transform, false); visual.transform.localPosition = new Vector3(0, .0f, 0);
            Prim(PrimitiveType.Cylinder, "Coin", visual.transform, Vector3.zero, new Vector3(.5f, .04f, .5f), coin, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var pickup = root.AddComponent<Pickup>();
            pickup.visual = visual.transform;
            PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/Pickup.prefab");
            Object.DestroyImmediate(root);
        }

        static GameObject BuildDoorPrefab(Material leaf, Material frame)
        {
            var root = new GameObject("Door");
            root.transform.position = new Vector3(0, 0, 5f);
            // frame: jambs and lintel
            Prim(PrimitiveType.Cube, "JambL", root.transform, new Vector3(-.9f, 1.2f, 0), new Vector3(.2f, 2.4f, .4f), frame);
            Prim(PrimitiveType.Cube, "JambR", root.transform, new Vector3(.9f, 1.2f, 0), new Vector3(.2f, 2.4f, .4f), frame);
            Prim(PrimitiveType.Cube, "Lintel", root.transform, new Vector3(0, 2.5f, 0), new Vector3(2f, .2f, .4f), frame);
            foreach (Transform t in root.transform) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);

            var hinge = new GameObject("Hinge");
            hinge.transform.SetParent(root.transform, false);
            hinge.transform.localPosition = new Vector3(.8f, 0, 0);
            var door = Prim(PrimitiveType.Cube, "Leaf", hinge.transform, new Vector3(-.76f, 1.15f, 0), new Vector3(1.52f, 2.3f, .09f), leaf);
            door.GetComponent<Collider>().enabled = true;

            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(Anim + "/Door.controller");
            animator.applyRootMotion = false;
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 1f; source.maxDistance = 20f;
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Resources/Lab08Audio/MainMixer.mixer");
            if (mixer) source.outputAudioMixerGroup = mixer.FindMatchingGroups("SFX")[0];
            var script = root.AddComponent<Door>();
            script.animator = animator; script.audioSource = source;
            script.latch = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Lab08Audio/click.wav");
            script.thud = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Lab08Audio/hit.wav");
            return root;
        }

        // ------------------------------------------------------------------ scenes
        class Options
        {
            public int level;
            public string path;
            public int props = 60;
            public bool staticProps = true, sharedMaterials = true, stress, stressPool, intro = true, hud = true, backButton = true;
            public bool playerOutside;
        }

        static void BuildLevel(int n)
        {
            BuildScene(new Options { level = n, path = Scenes + "/Level" + n + ".unity", props = 60 });
        }

        static void BuildBench(bool fixApplied)
        {
            BuildScene(new Options
            {
                level = 3, path = Scenes + "/Bench/Bench" + (fixApplied ? "After" : "Before") + ".unity",
                props = 140, staticProps = fixApplied, sharedMaterials = fixApplied, stress = true, stressPool = fixApplied,
                intro = false, backButton = false, playerOutside = true,
            });
        }

        static void BuildScene(Options o)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var look = Looks.Row(o.level);
            var pal = Palettes[o.level];
            Color wallC = pal[0], floorC = pal[1], doorC = pal[2], accent = pal[3];
            string tag = (o.stress ? "Bench" : "L" + o.level) + "_";
            var wall = Mat(tag + "Wall", wallC); var floor = Mat(tag + "Floor", floorC);
            var doorMat = Mat(tag + "Door", doorC); var accentMat = Mat(tag + "Accent", accent, 1.2f);

            // environment (also written at runtime by LevelLighting)
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = look.ambient;
            RenderSettings.fog = look.fogDensity > 0f; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = look.fog; RenderSettings.fogDensity = look.fogDensity;
            RenderSettings.skybox = null;

            // sun: Directional, Realtime (scripts change it; a Mixed sun would keep its baked half)
            var sunGo = new GameObject("Sun");
            var rots = new[] { Vector3.zero, new Vector3(28, 62, 0), new Vector3(38, -115, 0), new Vector3(52, 24, 0), new Vector3(46, -30, 0), new Vector3(64, 140, 0) };
            sunGo.transform.rotation = Quaternion.Euler(rots[o.level]);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = look.sun; sun.intensity = look.intensity;
            sun.lightmapBakeType = LightmapBakeType.Realtime; sun.shadows = LightShadows.Soft; sun.shadowStrength = .9f;

            // room, doorway, ground
            var geo = new GameObject("Geometry").transform;
            var statics = new List<GameObject>();
            statics.Add(Prim(PrimitiveType.Cube, "Ground", geo, new Vector3(0, -.1f, 12f), new Vector3(34, .2f, 42), floor));
            statics.Add(Prim(PrimitiveType.Cube, "WallBack", geo, new Vector3(0, 1.6f, -5f), new Vector3(10.6f, 3.2f, .3f), wall));
            statics.Add(Prim(PrimitiveType.Cube, "WallLeft", geo, new Vector3(-5.15f, 1.6f, 0), new Vector3(.3f, 3.2f, 10f), wall));
            statics.Add(Prim(PrimitiveType.Cube, "WallRight", geo, new Vector3(5.15f, 1.6f, 0), new Vector3(.3f, 3.2f, 10f), wall));
            statics.Add(Prim(PrimitiveType.Cube, "WallFrontL", geo, new Vector3(-3.05f, 1.6f, 5f), new Vector3(4.1f, 3.2f, .3f), wall));
            statics.Add(Prim(PrimitiveType.Cube, "WallFrontR", geo, new Vector3(3.05f, 1.6f, 5f), new Vector3(4.1f, 3.2f, .3f), wall));
            statics.Add(Prim(PrimitiveType.Cube, "WallFrontTop", geo, new Vector3(0, 2.9f, 5f), new Vector3(2f, .6f, .3f), wall));
            if (o.level == 4) statics.Add(Prim(PrimitiveType.Cube, "Ceiling", geo, new Vector3(0, 3.35f, 0), new Vector3(10.6f, .3f, 10.6f), wall));
            // something for the light to find: a plinth at the back wall, an accent block by the lamp
            statics.Add(Prim(PrimitiveType.Cube, "Plinth", geo, new Vector3(-3.4f, .4f, -3.6f), new Vector3(1.6f, .8f, 1.6f), accentMat));
            statics.Add(Prim(PrimitiveType.Cube, "Bench", geo, new Vector3(3.2f, .35f, 1.5f), new Vector3(2.2f, .7f, .8f), Mat(tag + "Bench", doorC * 1.2f)));
            LevelExtras(o.level, geo, accentMat, statics);
            foreach (var g in statics) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);

            // lamps
            var lamps = BuildLamps(o.level, look);

            // door
            var doorRoot = BuildDoorPrefab(doorMat, wall);
            string doorPrefab = Prefabs + "/Door_" + tag.TrimEnd('_') + ".prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(doorRoot, doorPrefab);
            Object.DestroyImmediate(doorRoot);
            var doorInstance = (GameObject)PrefabUtility.InstantiatePrefab(saved);
            var doorScript = doorInstance.GetComponent<Door>();

            // player
            var player = new GameObject("Player");
            player.transform.position = o.playerOutside ? new Vector3(0, .1f, 6.6f) : new Vector3(0, .1f, -3.6f);
            var cc = player.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = .3f; cc.center = new Vector3(0, .9f, 0); cc.stepOffset = .3f;
            var eye = new GameObject("Eye"); eye.transform.SetParent(player.transform, false); eye.transform.localPosition = new Vector3(0, 1.6f, 0);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); cam.tag = "MainCamera";
            cam.transform.SetParent(eye.transform, false);
            var camera = cam.GetComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = look.fog; camera.fieldOfView = 70f; camera.nearClipPlane = .1f; camera.farClipPlane = 120f;
            var walker = player.AddComponent<PlayerWalker>(); walker.eye = eye.transform;
            doorScript.player = player.transform;

            // lighting driver
            var driver = new GameObject("Level");
            var lighting = driver.AddComponent<LevelLighting>();
            lighting.level = o.level; lighting.sun = sun; lighting.lamps = lamps.ToArray(); lighting.door = doorScript; lighting.playIntro = o.intro;

            // pickups: a pool of 12 prewarmed, a row on slots outside the door
            var prefab = AssetDatabase.LoadAssetAtPath<Pickup>(Prefabs + "/Pickup.prefab");
            var poolGo = new GameObject("PickupPool"); poolGo.SetActive(false);
            var pool = poolGo.AddComponent<PickupPool>(); pool.prefab = prefab; pool.prewarm = 12;
            poolGo.SetActive(true);
            var rowGo = new GameObject("PickupRow");
            var slots = new Transform[12];
            for (int i = 0; i < 12; i++) { var s = new GameObject("Slot" + i).transform; s.SetParent(rowGo.transform, false); s.position = new Vector3(-5.5f + i, 1f, 9f); slots[i] = s; }
            var row = rowGo.AddComponent<PickupRow>(); row.pool = pool; row.slots = slots; row.player = player.transform;

            BuildProps(o, new Vector3(0, 0, 0));

            if (o.stress)
            {
                var sg = new GameObject("PickupStress"); sg.transform.position = new Vector3(0, 1.8f, 15f);
                var st = sg.AddComponent<PickupStress>(); st.usePool = o.stressPool; st.prefab = prefab; st.pool = pool;
            }

            // light probes where a baked lamp must reach something that moves (the door leaf, the player)
            var probes = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = -4f; x <= 4f; x += 2f) for (float z = -4f; z <= 5.5f; z += 2.25f) { pts.Add(new Vector3(x, .6f, z)); pts.Add(new Vector3(x, 1.8f, z)); }
            pts.Add(new Vector3(0, 1.2f, 5.8f)); pts.Add(new Vector3(0, 1.2f, 4.2f)); pts.Add(new Vector3(1.2f, 1.2f, 6.2f));
            probes.probePositions = pts.ToArray();

            if (o.hud) BuildHud(o, row);

            // lighting settings (CPU lightmapper, modest resolution: five small rooms)
            var ls = new LightingSettings
            {
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU, bakedGI = true, realtimeGI = false, autoGenerate = false,
                lightmapResolution = 12f, lightmapMaxSize = 1024, directSampleCount = 32, indirectSampleCount = 64, environmentSampleCount = 64,
                maxBounces = 2, mixedBakeMode = MixedLightingMode.IndirectOnly, compressLightmaps = false,
            };
            string lsPath = Scenes + "/" + Path.GetFileNameWithoutExtension(o.path) + "_Lighting.lighting";
            AssetDatabase.DeleteAsset(lsPath);
            AssetDatabase.CreateAsset(ls, lsPath);
            Lightmapping.lightingSettings = ls;

            EditorSceneManager.SaveScene(scene, o.path);
        }

        static List<Light> BuildLamps(int level, Look look)
        {
            var list = new List<Light>();
            var points = new Vector3[0]; LightmapBakeType[] bake = new LightmapBakeType[0];
            Color[] colors = new Color[0]; float[] intensity = new float[0];
            switch (level)
            {
                case 1: points = new[] { new Vector3(-3.4f, 2.4f, -2.2f) }; bake = new[] { LightmapBakeType.Baked }; colors = new[] { C("FFD9A0") }; intensity = new[] { 6f }; break;
                case 2: points = new[] { new Vector3(-3.2f, 2.5f, -2f), new Vector3(3.3f, 2.4f, 2f) }; bake = new[] { LightmapBakeType.Mixed, LightmapBakeType.Mixed }; colors = new[] { C("FFB566"), C("FF9A4D") }; intensity = new[] { 6f, 4.5f }; break;
                case 3: points = new[] { new Vector3(0, 1.1f, -1f) }; bake = new[] { LightmapBakeType.Realtime }; colors = new[] { C("FF7A2E") }; intensity = new[] { 7f }; break;
                case 4: points = new[] { new Vector3(0, 2.7f, 0f) }; bake = new[] { LightmapBakeType.Baked }; colors = new[] { C("8FD8FF") }; intensity = new[] { 7f }; break;
                case 5: points = new[] { new Vector3(0, 3.0f, 0f) }; bake = new[] { LightmapBakeType.Realtime }; colors = new[] { C("DCE6FF") }; intensity = new[] { 12f }; break;
            }
            for (int i = 0; i < points.Length; i++)
            {
                var go = new GameObject("Lamp" + (i + 1)); go.transform.position = points[i];
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = colors[i]; l.intensity = intensity[i]; l.range = look.lampRanges[i];
                l.lightmapBakeType = bake[i];
                // one lamp keeps realtime shadows where the level can afford them; the rest stay shadowless or baked
                l.shadows = (bake[i] == LightmapBakeType.Realtime || (bake[i] == LightmapBakeType.Mixed && i == 0) || bake[i] == LightmapBakeType.Baked) ? LightShadows.Soft : LightShadows.None;
                if (bake[i] == LightmapBakeType.Realtime && level == 3)
                {
                    var f = go.AddComponent<LampFlicker>(); f.lamp = l; f.baseIntensity = l.intensity; f.seed = 7.3f;
                }
                list.Add(l);
            }
            return list;
        }

        static void LevelExtras(int level, Transform parent, Material accent, List<GameObject> statics)
        {
            if (level == 3)
            {   // the fire: three logs and an ember bed
                statics.Add(Prim(PrimitiveType.Cylinder, "Log1", parent, new Vector3(0, .15f, -1f), new Vector3(.2f, .7f, .2f), accent, false)); statics[statics.Count - 1].transform.localRotation = Quaternion.Euler(0, 0, 80);
                statics.Add(Prim(PrimitiveType.Cylinder, "Log2", parent, new Vector3(0, .15f, -1f), new Vector3(.2f, .7f, .2f), accent, false)); statics[statics.Count - 1].transform.localRotation = Quaternion.Euler(80, 0, 0);
                statics.Add(Prim(PrimitiveType.Sphere, "Embers", parent, new Vector3(0, .25f, -1f), new Vector3(.5f, .3f, .5f), accent, false));
            }
            if (level == 4)
            {   // ice crystals
                for (int i = 0; i < 5; i++)
                {
                    var g = Prim(PrimitiveType.Cube, "Crystal" + i, parent, new Vector3(-4.2f + i * .5f, .6f, 3.5f - i * .5f), new Vector3(.3f, 1.2f, .3f), accent, false);
                    g.transform.localRotation = Quaternion.Euler(0, i * 20f, i * 6f - 10f); statics.Add(g);
                }
            }
            if (level == 5)
                statics.Add(Prim(PrimitiveType.Cube, "Beacon", parent, new Vector3(0, 3.0f, 0), new Vector3(.25f, .25f, .25f), accent, false));
        }

        static void BuildProps(Options o, Vector3 origin)
        {
            var parent = new GameObject("Props").transform;
            var pal = Palettes[o.level];
            var shared = new Material[6];
            for (int f = 0; f < 6; f++) shared[f] = Mat((o.stress ? "Bench" : "L" + o.level) + "_Prop" + f, pal[4 + f]);
            var types = new[] { PrimitiveType.Cube, PrimitiveType.Cylinder, PrimitiveType.Sphere, PrimitiveType.Cylinder, PrimitiveType.Capsule, PrimitiveType.Cube };
            var scales = new[] { new Vector3(.9f, .9f, .9f), new Vector3(.6f, .5f, .6f), new Vector3(.8f, .8f, .8f), new Vector3(.45f, 1.3f, .45f), new Vector3(.5f, .7f, .5f), new Vector3(1.4f, .2f, .9f) };
            var rnd = new System.Random(o.level * 31 + 5);
            int made = 0, guard = 0;
            while (made < o.props && guard++ < o.props * 40)
            {
                float x = (float)(rnd.NextDouble() * 30 - 15), z = 11f + (float)(rnd.NextDouble() * 15);
                int fam = made % 6;
                float y = scales[fam].y * (types[fam] == PrimitiveType.Cube ? .5f : types[fam] == PrimitiveType.Sphere ? .5f : 1f) ;
                var go = Prim(types[fam], "Prop" + made, parent, new Vector3(x, y, z), scales[fam], shared[fam]);
                go.transform.localRotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                if (!o.sharedMaterials)
                {   // the mistake the "before" scene makes: a material per prop
                    var inst = new Material(shared[fam]) { name = "Prop" + made + "_Material" };
                    go.GetComponent<Renderer>().sharedMaterial = inst;
                }
                if (o.staticProps) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                made++;
            }
        }

        // ------------------------------------------------------------------ HUD
        static TextMeshProUGUI Label(Transform parent, string name, string text, int size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = box;
            var t = go.GetComponent<TextMeshProUGUI>(); t.text = text; t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false;
            return t;
        }

        static void BuildHud(Options o, PickupRow row)
        {
            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;

            var title = Label(canvasGo.transform, "Title", "", 40, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(40, -30), new Vector2(1000, 60));
            var coins = Label(canvasGo.transform, "Coins", "", 34, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(40, -90), new Vector2(600, 50));
            coins.color = new Color(1f, .79f, .24f);
            Label(canvasGo.transform, "Hint", "WASD move  ·  hold right mouse to look  ·  Q / R turn  ·  E door  ·  Esc menu", 28, TextAlignmentOptions.BottomLeft, new Vector2(0, 0), new Vector2(40, 30), new Vector2(1400, 50)).color = new Color(1, 1, 1, .75f);
            var statsLabel = Label(canvasGo.transform, "FrameStats", "", 30, TextAlignmentOptions.TopRight, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(520, 130));
            statsLabel.color = new Color(.6f, 1f, .75f);
            var stats = canvasGo.AddComponent<FrameStats>(); stats.label = statsLabel;

            var hud = canvasGo.AddComponent<LevelHud>(); hud.title = title; hud.level = o.level;
            var pc = canvasGo.AddComponent<PickupHud>(); pc.label = coins; pc.row = row;

            if (o.backButton)
            {
                var b = new GameObject("MenuButton", typeof(RectTransform), typeof(Image), typeof(Button)); b.transform.SetParent(canvasGo.transform, false);
                var rt = (RectTransform)b.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0); rt.anchoredPosition = new Vector2(-40, 30); rt.sizeDelta = new Vector2(220, 70);
                b.GetComponent<Image>().color = new Color(0, 0, 0, .5f);
                var t = Label(b.transform, "Text", "MENU", 32, TextAlignmentOptions.Center, new Vector2(.5f, .5f), Vector2.zero, new Vector2(220, 70));
                hud.back = b.GetComponent<Button>();
            }
        }
    }
}
