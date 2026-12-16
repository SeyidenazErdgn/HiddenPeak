using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HiddenPeak.EditorTools
{
    /// <summary>
    /// Menü: Hidden Peak → Sahneyi Kur. Proje ayarlarını yapar, Blender modellerini içe aktarır,
    /// malzemeleri oluşturur ve Game sahnesini baştan kurar. Komut satırından da çalışır:
    /// Unity -batchmode -quit -projectPath . -executeMethod HiddenPeak.EditorTools.HiddenPeakSetup.BuildAll
    /// </summary>
    public static class HiddenPeakSetup
    {
        const string Root = "Assets/HiddenPeak";
        const string ModelDir = Root + "/Art/Models";
        const string MatDir = Root + "/Art/Materials";
        const string PrefabDir = Root + "/Prefabs";
        const string ScenePath = Root + "/Scenes/Game.unity";
        const string LevelsPath = Root + "/Data/Levels.asset";

        static readonly Color FogColor = new Color(0.13f, 0.08f, 0.26f);

        class Mats
        {
            public Material stone, crystal, arena, ball, wall, splat, particle, shadow, peaks, line, gold, timeCrystal;
        }

        [MenuItem("Hidden Peak/Levelleri Varsayılana Sıfırla")]
        public static void ResetLevels()
        {
            if (!EditorUtility.DisplayDialog("Levelleri sıfırla", "Levels.asset içindeki tüm level ayarları varsayılan 10 levele dönecek. Emin misin?", "Sıfırla", "Vazgeç")) return;
            var set = LoadOrCreateLevels();
            set.FillDefaults();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Levels.asset varsa olduğu gibi kullanır (Naz'ın ayarları korunur), yoksa varsayılanlarla oluşturur.</summary>
        static LevelSet LoadOrCreateLevels()
        {
            var set = AssetDatabase.LoadAssetAtPath<LevelSet>(LevelsPath);
            if (set != null) return set;
            Directory.CreateDirectory(Root + "/Data");
            set = ScriptableObject.CreateInstance<LevelSet>();
            set.FillDefaults();
            AssetDatabase.CreateAsset(set, LevelsPath);
            AssetDatabase.SaveAssets();
            return set;
        }

        [MenuItem("Hidden Peak/Sahneyi Kur (sahneyi baştan oluşturur)")]
        public static void BuildAll()
        {
            ConfigureProject();
            ConfigureModels();
            var m = CreateMaterials();
            BuildScene(m);
            Debug.Log("[HiddenPeak] Kurulum tamam: " + ScenePath);
        }

        // ------------------------------------------------------------------ PROJE
        static void ConfigureProject()
        {
            PlayerSettings.productName = "Hidden Peak";
            PlayerSettings.companyName = "CUCE Games";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.cucegames.hiddenpeak");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.cucegames.hiddenpeak");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.runInBackground = false;
            // Ekran yönü editörde de dikey denensin diye Game görünümü için öneri: 1080x1920.
        }

        // ------------------------------------------------------------------ MODELLER
        static void ConfigureModels()
        {
            foreach (var name in new[] { "Arena", "Ball", "StoneWall", "PaintSplat", "Peaks", "Pillar", "BonusRing", "TimeCrystal" })
            {
                string path = $"{ModelDir}/{name}.fbx";
                AssetDatabase.ImportAsset(path);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) { Debug.LogError("[HiddenPeak] Model bulunamadı: " + path); continue; }
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importBlendShapes = true;
                // Leke şekli oyun sırasında okunup zemine basılıyor (PaintSplash.GetStampTriangles).
                mi.isReadable = name == "PaintSplat";
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ MALZEMELER
        static Material Mat(string name, string shader, System.Action<Material> setup)
        {
            Directory.CreateDirectory(MatDir);
            string path = $"{MatDir}/{name}.mat";
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogError("[HiddenPeak] Shader yok: " + shader); sh = Shader.Find("Universal Render Pipeline/Unlit"); }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            setup(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MakeTransparent(Material m, bool zwrite)
        {
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", zwrite ? 1f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static Mats CreateMaterials()
        {
            const string S = "HiddenPeak/Stylized";
            const string P = "HiddenPeak/SoftParticle";
            var m = new Mats
            {
                stone = Mat("M_Stone", S, x => x.SetColor("_BaseColor", Color.white)),
                peaks = Mat("M_Peaks", S, x => x.SetColor("_BaseColor", Color.white)),
                crystal = Mat("M_Crystal", S, x => { x.SetColor("_BaseColor", Color.white); x.SetColor("_EmissionColor", new Color(0.3f, 0.9f, 1.4f)); }),
                ball = Mat("M_Ball", S, x =>
                {
                    x.SetColor("_BaseColor", new Color(1f, 0.72f, 0.15f));
                    x.SetColor("_EmissionColor", new Color(1.1f, 0.45f, 0.05f));
                    x.SetColor("_RimColor", new Color(1.5f, 1.0f, 0.4f));
                    x.SetFloat("_RimPower", 2.5f);
                }),
                wall = Mat("M_Wall", S, x =>
                {
                    x.SetColor("_BaseColor", Color.white);
                    x.SetFloat("_RimPower", 2f);
                    MakeTransparent(x, true);
                }),
                splat = Mat("M_Splat", S, x =>
                {
                    x.SetColor("_BaseColor", Color.white);
                    x.SetColor("_EmissionColor", new Color(0.08f, 0.08f, 0.08f));
                    x.SetFloat("_Cull", 0f);
                    MakeTransparent(x, false);
                    x.renderQueue = (int)RenderQueue.Transparent - 10;
                }),
                arena = Mat("M_Arena", "HiddenPeak/ArenaPaint", x => { }),
                particle = Mat("M_Particle", P, x => { x.SetFloat("_Circle", 1f); x.SetFloat("_Softness", 0.25f); }),
                shadow = Mat("M_BallShadow", P, x => { x.SetColor("_BaseColor", new Color(0.03f, 0.01f, 0.08f, 0.55f)); x.SetFloat("_Circle", 1f); x.SetFloat("_Softness", 0.8f); }),
                line = Mat("M_Line", P, x => { x.SetFloat("_Circle", 0f); x.SetFloat("_Softness", 0.6f); }),
                gold = Mat("M_Gold", S, x =>
                {
                    x.SetColor("_BaseColor", Color.white);
                    x.SetColor("_EmissionColor", new Color(0.7f, 0.4f, 0.05f));
                    x.SetColor("_RimColor", new Color(1.6f, 1.2f, 0.5f));
                    x.SetFloat("_RimPower", 2.2f);
                }),
                timeCrystal = Mat("M_TimeCrystal", S, x =>
                {
                    x.SetColor("_BaseColor", Color.white);
                    x.SetColor("_EmissionColor", new Color(0.25f, 1.1f, 0.6f));
                    x.SetFloat("_Cull", 0f);
                }),
            };
            AssetDatabase.SaveAssets();
            return m;
        }

        // ------------------------------------------------------------------ SAHNE
        static GameObject Spawn(string model, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/{model}.fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            return go;
        }

        static void SetMat(GameObject go, Material m)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
        }

        static void BuildScene(Mats m)
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(PrefabDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 38f;
            RenderSettings.fogEndDistance = 95f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.30f, 0.55f);
            RenderSettings.skybox = null;

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.92f, 0.85f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            new GameObject("Atmosfer").AddComponent<SceneAtmosphere>();

            // --- Arena (Blender) -------------------------------------------------
            var arena = Spawn("Arena", "Arena");
            Transform top = null;
            foreach (var r in arena.GetComponentsInChildren<Renderer>())
            {
                switch (r.gameObject.name)
                {
                    case "ArenaTop": r.sharedMaterial = m.arena; top = r.transform; break;
                    case "Crystals": r.sharedMaterial = m.crystal; break;
                    default: r.sharedMaterial = m.stone; break;
                }
            }
            if (top == null) { Debug.LogError("[HiddenPeak] ArenaTop bulunamadı"); return; }
            // Blender'dan gelen ölçeği doğrula: ArenaTop yarıçapı 5 m olmalı.
            var tb = top.GetComponent<Renderer>().bounds;
            float k = 5f / Mathf.Max(0.0001f, Mathf.Max(tb.extents.x, tb.extents.z));
            Debug.Log($"[HiddenPeak] ArenaTop bounds={tb.extents}  ölçek düzeltmesi k={k:0.###}");
            arena.transform.localScale *= k;
            var paint = top.gameObject.AddComponent<PaintableArena>();
            paint.radius = 5f;

            var peaks = Spawn("Peaks", "ArkaPlanZirveleri");
            peaks.transform.localScale *= k;
            SetMat(peaks, m.peaks);

            // --- Duvar -------------------------------------------------------------
            var wallGo = Spawn("StoneWall", "GorunmeyenDuvar");
            wallGo.transform.localScale *= k;
            wallGo.transform.position = new Vector3(0f, 8f, 0f);
            SetMat(wallGo, m.wall);
            var wall = wallGo.AddComponent<InvisibleWall>();
            wall.renderers = wallGo.GetComponentsInChildren<Renderer>();

            // --- Top ---------------------------------------------------------------
            var ball = new GameObject("Top");
            ball.transform.position = new Vector3(0f, 0.35f, -2.6f);
            var visual = new GameObject("Gorsel").transform;
            visual.SetParent(ball.transform, false);
            var ballModel = Spawn("Ball", "TopModel");
            ballModel.transform.SetParent(visual, false);
            ballModel.transform.localPosition = Vector3.zero;
            ballModel.transform.localScale *= k;
            SetMat(ballModel, m.ball);
            var trail = ball.AddComponent<TrailRenderer>();
            trail.sharedMaterial = m.line;
            trail.time = 0.35f;
            trail.minVertexDistance = 0.08f;
            trail.widthMultiplier = 0.6f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            var tg = new Gradient();
            tg.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.8f, 0.3f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                       new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = tg;
            trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;

            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "TopGolgesi";
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.GetComponent<Renderer>().sharedMaterial = m.shadow;

            // --- Yerleştirme yardımcıları -----------------------------------------
            var aim = NewLine("YonCizgisi", m.line, 2, 0.09f, new Color(1f, 1f, 1f, 0.75f), false);
            var ring = NewLine("YerlestirmeHalkasi", m.line, 40, 0.07f, new Color(1f, 0.85f, 0.3f, 0.95f), true);

            // --- Boya sıçrama prefab'ı (Blender shape key) -------------------------
            var splatGo = Spawn("PaintSplat", "PaintSplat");
            splatGo.transform.localScale *= k;
            // Unity blendshape'li mesh'i MeshRenderer ile getirebiliyor; shape key oynatmak için SkinnedMeshRenderer gerekir.
            foreach (var mf in splatGo.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                var host = mf.gameObject;
                Object.DestroyImmediate(host.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(mf);
                var skinned = host.AddComponent<SkinnedMeshRenderer>();
                skinned.sharedMesh = mesh;
            }
            SetMat(splatGo, m.splat);
            foreach (var smr in splatGo.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = ShadowCastingMode.Off;
                Debug.Log($"[HiddenPeak] PaintSplat blendshape sayısı: {smr.sharedMesh.blendShapeCount}");
            }
            var splatPrefab = PrefabUtility.SaveAsPrefabAsset(splatGo, PrefabDir + "/PaintSplat.prefab");
            Object.DestroyImmediate(splatGo);

            // --- Engel sütunu prefab'ı (Blender) -----------------------------------
            var pillarGo = Spawn("Pillar", "Sutun");
            pillarGo.transform.localScale *= k;
            foreach (var r in pillarGo.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = r.gameObject.name == "PillarCrystal" ? m.crystal : m.stone;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var pillarPrefab = PrefabUtility.SaveAsPrefabAsset(pillarGo, PrefabDir + "/Pillar.prefab");
            Object.DestroyImmediate(pillarGo);
            var obstacles = new GameObject("Engeller").AddComponent<ArenaObstacles>();
            obstacles.pillarPrefab = pillarPrefab;

            // --- Bonuslar (Blender) ------------------------------------------------
            var ringGo = Spawn("BonusRing", "AltinHalka");
            ringGo.transform.localScale *= k;
            foreach (var r in ringGo.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = r.gameObject.name == "RingGems" ? m.crystal : m.gold;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var ringPrefab = PrefabUtility.SaveAsPrefabAsset(ringGo, PrefabDir + "/BonusRing.prefab");
            Object.DestroyImmediate(ringGo);
            var crystalGo = Spawn("TimeCrystal", "ZamanKristali");
            crystalGo.transform.localScale *= k;
            SetMat(crystalGo, m.timeCrystal);
            foreach (var r in crystalGo.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            var crystalPrefab = PrefabUtility.SaveAsPrefabAsset(crystalGo, PrefabDir + "/TimeCrystal.prefab");
            Object.DestroyImmediate(crystalGo);
            var bonuses = new GameObject("Bonuslar").AddComponent<BonusTargets>();
            bonuses.ringPrefab = ringPrefab;
            bonuses.crystalPrefab = crystalPrefab;
            var marker = NewLine("BonusIsareti", m.line, 40, 0.08f, Color.white, true);
            marker.transform.SetParent(bonuses.transform, false);
            bonuses.floorMarker = marker;
            var beam = NewLine("BonusHuzmesi", m.line, 2, 0.28f, Color.white, false);
            beam.transform.SetParent(bonuses.transform, false);
            beam.alignment = LineAlignment.View;
            bonuses.beam = beam;

            // --- Kamera ---------------------------------------------------------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            var rig = camGo.AddComponent<CameraRig>();
            rig.cam = cam;
            rig.arenaCenter = top;

            BuildPostProcess();

            // --- Oyun -----------------------------------------------------------
            var gameGo = new GameObject("Game");
            var game = gameGo.AddComponent<HiddenPeakGame>();
            var sp = gameGo.AddComponent<PaintSplash>();
            sp.splatPrefab = splatPrefab;
            sp.particleMaterial = m.particle;
            var sfx = gameGo.AddComponent<ProceduralAudio>();
            var ui = gameGo.AddComponent<GameUI>();
            game.cameraRig = rig;
            game.arena = paint;
            game.wall = wall;
            game.ball = ball.transform;
            game.ballVisual = visual;
            game.ballShadow = shadow.transform;
            game.ballTrail = trail;
            game.splash = sp;
            game.sfx = sfx;
            game.ui = ui;
            game.aimLine = aim;
            game.placeRing = ring;
            game.obstacles = obstacles;
            game.bonuses = bonuses;
            game.levels = LoadOrCreateLevels();

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            if (File.Exists("Assets/Scenes/SampleScene.unity")) AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
            AssetDatabase.SaveAssets();
        }

        static LineRenderer NewLine(string name, Material mat, int count, float width, Color color, bool loop)
        {
            var go = new GameObject(name);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.positionCount = count;
            lr.loop = loop;
            lr.useWorldSpace = true;
            lr.widthMultiplier = width;
            lr.startColor = lr.endColor = color;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.numCapVertices = 4;
            lr.alignment = LineAlignment.TransformZ;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            return lr;
        }

        static void BuildPostProcess()
        {
            string path = Root + "/Art/PostProcess.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.9f);
            bloom.threshold.Override(0.85f);
            bloom.scatter.Override(0.65f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.28f);
            vignette.color.Override(new Color(0.05f, 0.0f, 0.12f));
            foreach (var c in profile.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            var vol = new GameObject("Post Process").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }
    }
}
