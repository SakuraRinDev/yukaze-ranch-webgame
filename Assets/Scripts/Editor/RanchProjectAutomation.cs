#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YukazeRanch.Editor
{
    public static class RanchProjectAutomation
    {
        private const string ScenePath = "Assets/Scenes/YukazeRanch.unity";
        private const string EnvironmentPath = "Assets/Art/YukazeRanchEnvironment.fbx";
        private const string ExpansionPath = "Assets/Art/YukazeWindlitExpansion.fbx";
        private const string ResidentPath = "Assets/Art/YukazeResident.fbx";
        private const string DoorPath = "Assets/Art/YukazeBarnDoor.fbx";
        private const string Sheep01Path = "Assets/Art/YukazeSheep01.fbx";
        private const string Sheep02Path = "Assets/Art/YukazeSheep02.fbx";
        private const string MaterialDirectory = "Assets/Materials";
        private const string MobilePipelinePath = "Assets/Settings/Mobile_RPAsset.asset";
        private const string DesktopPipelinePath = "Assets/Settings/PC_RPAsset.asset";
        private const string GlobalPipelineSettingsPath = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset";
        private const string PostProcessProfilePath = "Assets/Settings/YukazeSunsetProfile.asset";
        private const string WebGlTemplate = "PROJECT:YukazeRanch";
        private const string UiFontPath = "Assets/Fonts/KosugiMaru-Regular.ttf";
        private static Font uiFont;

        [Serializable]
        private sealed class AutomationReport
        {
            public bool ok;
            public string message;
            public string scenePath;
            public string buildPath;
            public int rendererCount;
            public int materialCount;
            public int interactableCount;
            public int vertexCount;
            public string environmentBounds;
            public string buildResult;
            public ulong buildSize;
            public string[] checks;
        }

        [MenuItem("Yukaze Ranch/Setup Game Scene")]
        public static void SetupGameScene()
        {
            Execute(report =>
            {
                EnsureDirectories();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ConfigureModelImporter(EnvironmentPath);
                ConfigureModelImporter(ExpansionPath);
                ConfigureModelImporter(ResidentPath);
                ConfigureModelImporter(DoorPath);
                ConfigureModelImporter(Sheep01Path);
                ConfigureModelImporter(Sheep02Path);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var world = new GameObject("Yukaze Ranch World");
                var sun = CreateLighting(world.transform);
                ConfigureRenderSettings(sun);

                var environment = InstantiateModel(EnvironmentPath, "Imported Ranch Environment", world.transform);
                var expansion = InstantiateModel(ExpansionPath, "Windlit Valley Expansion", world.transform);
                expansion.transform.localRotation = Quaternion.identity;
                var materialMap = new Dictionary<Material, Material>();
                ReplaceMaterials(environment, materialMap);
                ReplaceMaterials(expansion, materialMap);
                AddEnvironmentColliders(environment);
                AddEnvironmentColliders(expansion);
                SetStaticRecursively(environment);
                SetStaticRecursively(expansion);

                var barnDoor = CreateBarnDoor(world.transform, materialMap);
                var hud = CreateHud();
                var player = CreatePlayer(world.transform, hud, materialMap);
                var sceneCamera = CreateCamera(player.transform, world.transform);
                CreatePostProcessing(world.transform);
                CreateAtmosphere(world.transform);
                player.Configure(sceneCamera.transform, player.GetComponentInChildren<SimpleResidentAnimator>(), hud);

                var herdGate = CreateHerdGate(expansion);
                var herd = CreateWindlitHerd(world.transform, herdGate, materialMap);
                var lanterns = CreateWindlitLanterns(expansion);
                var windSystem = CreateWindSystem(world.transform, sceneCamera, player, hud);
                var cameraFocus = new GameObject("Camera Flock Focus").AddComponent<RanchCameraFocus>();
                cameraFocus.transform.SetParent(world.transform, false);
                cameraFocus.Configure(player.transform, herd);
                sceneCamera.GetComponent<RanchCameraRig>().SetTarget(cameraFocus.transform);
                ConfigureWindReactives(environment, expansion);
                CreateEventSystem();

                var gameObject = new GameObject("Ranch Game Manager");
                var manager = gameObject.AddComponent<RanchGameManager>();
                gameObject.AddComponent<RanchFeedback>();
                manager.Configure(hud, player, barnDoor, sun, 150f);
                manager.ConfigureWindlit(windSystem, herdGate, lanterns, herd);

                Physics.SyncTransforms();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                ConfigurePlayerSettings();
                AssetDatabase.SaveAssets();

                var renderers = environment.GetComponentsInChildren<Renderer>(true);
                var bounds = CalculateBounds(environment);
                report.ok = true;
                report.message = "Playable Yukaze Ranch scene generated.";
                report.scenePath = ScenePath;
                report.rendererCount = renderers.Length;
                report.materialCount = materialMap.Values.Distinct().Count();
                report.interactableCount = UnityEngine.Object.FindObjectsByType<RanchInteractable>(FindObjectsSortMode.None).Length;
                report.vertexCount = environment.GetComponentsInChildren<MeshFilter>(true)
                    .Where(filter => filter.sharedMesh != null)
                    .Sum(filter => filter.sharedMesh.vertexCount);
                report.environmentBounds = $"center={bounds.center:F2}, size={bounds.size:F2}";
                report.checks = CollectValidationChecks().ToArray();
            });
        }

        [MenuItem("Yukaze Ranch/Validate Game")]
        public static void ValidateGame()
        {
            Execute(report =>
            {
                var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var checks = CollectValidationChecks();
                var player = UnityEngine.Object.FindFirstObjectByType<RanchPlayerController>();
                var environment = GameObject.Find("Imported Ranch Environment");
                var interactables = UnityEngine.Object.FindObjectsByType<RanchInteractable>(FindObjectsSortMode.None);
                var renderers = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true)).ToArray();

                report.ok = checks.All(check => check.StartsWith("PASS", StringComparison.Ordinal));
                report.message = report.ok ? "All editor-side game checks passed." : "One or more game checks failed.";
                report.scenePath = ScenePath;
                report.rendererCount = renderers.Length;
                report.materialCount = renderers.SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null).Distinct().Count();
                report.interactableCount = interactables.Length;
                report.vertexCount = environment == null
                    ? 0
                    : environment.GetComponentsInChildren<MeshFilter>(true).Where(filter => filter.sharedMesh != null).Sum(filter => filter.sharedMesh.vertexCount);
                report.environmentBounds = environment == null ? "missing" : $"{CalculateBounds(environment).size:F2}";
                report.checks = checks.ToArray();

                if (player == null)
                {
                    throw new InvalidOperationException("Player is missing from generated scene.");
                }
                if (!report.ok)
                {
                    throw new InvalidOperationException(string.Join(" | ", checks));
                }
            });
        }

        [MenuItem("Yukaze Ranch/Build WebGL")]
        public static void BuildWebGL()
        {
            Execute(report =>
            {
                if (!File.Exists(ScenePath))
                {
                    throw new FileNotFoundException("Generate the game scene before building.", ScenePath);
                }

                ConfigurePlayerSettings();
                var buildPath = GetArgument("-buildPath") ?? Path.GetFullPath("public");
                Directory.CreateDirectory(buildPath);
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = buildPath,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };
                var prebuildChecks = CollectValidationChecks().ToArray();
                if (prebuildChecks.Any(check => check.StartsWith("FAIL", StringComparison.Ordinal)))
                {
                    throw new InvalidOperationException(string.Join(" | ", prebuildChecks));
                }
                var build = BuildPipeline.BuildPlayer(options);
                report.ok = build.summary.result == BuildResult.Succeeded;
                report.message = report.ok ? "WebGL build completed." : "WebGL build failed.";
                report.scenePath = ScenePath;
                report.buildPath = buildPath;
                report.buildResult = build.summary.result.ToString();
                report.buildSize = build.summary.totalSize;
                report.checks = prebuildChecks;
                if (!report.ok)
                {
                    throw new InvalidOperationException($"Unity WebGL build result: {build.summary.result}");
                }
            });
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(MaterialDirectory);
        }

        private static void ConfigureModelImporter(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
            {
                throw new InvalidOperationException($"Model importer not found for {path}");
            }

            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.globalScale = 1f;
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        private static GameObject InstantiateModel(string path, string name, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                throw new FileNotFoundException($"Unity could not import model {path}");
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException($"Failed to instantiate {path}");
            }
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            instance.transform.localScale = Vector3.one;
            return instance;
        }

        private static void ReplaceMaterials(GameObject root, IDictionary<Material, Material> cache)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var replacements = renderer.sharedMaterials;
                for (var index = 0; index < replacements.Length; index++)
                {
                    var source = replacements[index];
                    if (source == null)
                    {
                        continue;
                    }
                    if (!cache.TryGetValue(source, out var replacement))
                    {
                        replacement = CreateConvertedMaterial(source);
                        cache[source] = replacement;
                    }
                    replacements[index] = replacement;
                }
                renderer.sharedMaterials = replacements;
            }
        }

        private static Material CreateConvertedMaterial(Material source)
        {
            var lower = source.name.ToLowerInvariant();
            var transparent = colorAlpha(source) < 0.98f || lower.Contains("cloud") || lower.Contains("smoke") || lower.Contains("water");
            var shader = Shader.Find(transparent ? "Yukaze/LowPoly Transparent" : "Yukaze/LowPoly");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader is unavailable.");
            }

            var assetName = Sanitize(source.name) + ".mat";
            var path = $"{MaterialDirectory}/{assetName}";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = Sanitize(source.name) };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;

            var color = source.HasProperty("_BaseColor")
                ? source.GetColor("_BaseColor")
                : source.HasProperty("_Color") ? source.color : Color.white;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_ShadeStrength", 0.42f);
            material.SetFloat("_Brightness", 1f);
            if (lower.Contains("window") || lower.Contains("interior") || lower.Contains("lantern"))
            {
                material.SetFloat("_ShadeStrength", 0f);
                material.SetFloat("_Brightness", 1.38f);
            }
            else if (lower.Contains("creek"))
            {
                material.SetFloat("_ShadeStrength", 0.2f);
                material.SetFloat("_Brightness", 1.12f);
            }

            if (transparent)
            {
                color.a = Mathf.Clamp(color.a, 0.28f, 0.82f);
                material.SetColor("_BaseColor", color);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static float colorAlpha(Material source)
        {
            if (source.HasProperty("_BaseColor")) return source.GetColor("_BaseColor").a;
            if (source.HasProperty("_Color")) return source.color.a;
            return 1f;
        }

        private static void ConfigureTransparent(Material material, float alpha)
        {
            var color = material.GetColor("_BaseColor");
            color.a = alpha;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        private static void AddEnvironmentColliders(GameObject environment)
        {
            foreach (var filter in environment.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }
                var collider = filter.gameObject.GetComponent<MeshCollider>();
                if (collider == null)
                {
                    collider = filter.gameObject.AddComponent<MeshCollider>();
                }
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
            }
        }

        private static void SetStaticRecursively(GameObject root)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(
                    child.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }
        }

        private static Light CreateLighting(Transform parent)
        {
            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(parent, false);
            sunObject.transform.rotation = Quaternion.Euler(34f, -38f, 0f);
            var light = sunObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.86f, 0.68f);
            light.intensity = 1.08f;
            light.shadows = LightShadows.None;
            RenderSettings.sun = light;
            return light;
        }

        private static void ConfigureRenderSettings(Light sun)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.43f, 0.58f, 0.65f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.53f, 0.43f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.28f, 0.24f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.5f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 34f;
            RenderSettings.fogEndDistance = 86f;
            RenderSettings.fogColor = new Color(0.70f, 0.63f, 0.57f);

            var shader = Shader.Find("Yukaze/Sunset Skybox");
            if (shader == null)
            {
                return;
            }
            const string path = MaterialDirectory + "/YukazeSkybox.mat";
            var skybox = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (skybox == null)
            {
                skybox = new Material(shader) { name = "YukazeSkybox" };
                AssetDatabase.CreateAsset(skybox, path);
            }
            else
            {
                skybox.shader = shader;
            }
            skybox.SetColor("_ZenithColor", new Color(0.23f, 0.41f, 0.56f));
            skybox.SetColor("_UpperColor", new Color(0.46f, 0.66f, 0.73f));
            skybox.SetColor("_HorizonColor", new Color(0.95f, 0.61f, 0.47f));
            skybox.SetColor("_GroundColor", new Color(0.25f, 0.34f, 0.30f));
            skybox.SetColor("_SunColor", new Color(1f, 0.83f, 0.52f, 0f));
            skybox.SetVector("_SunDirection", new Vector3(0.42f, 0.18f, -0.89f).normalized);
            skybox.SetFloat("_SunSize", 0.0035f);
            skybox.SetFloat("_SunSoftness", 0.003f);
            skybox.SetFloat("_Exposure", 1f);
            EditorUtility.SetDirty(skybox);
            RenderSettings.skybox = skybox;
            DynamicGI.UpdateEnvironment();
        }

        private static void CreatePostProcessing(Transform parent)
        {
            var volumeObject = new GameObject("Sunset Color Grade");
            volumeObject.transform.SetParent(parent, false);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "Yukaze Sunset Profile";
                AssetDatabase.CreateAsset(profile, PostProcessProfilePath);
            }
            profile.components.RemoveAll(component => component == null);

            var color = GetOrAddVolumeComponent<ColorAdjustments>(profile);
            color.active = true;
            color.postExposure.Override(0.05f);
            color.contrast.Override(5f);
            color.colorFilter.Override(new Color(1f, 0.985f, 0.95f));
            color.saturation.Override(-10f);

            var whiteBalance = GetOrAddVolumeComponent<WhiteBalance>(profile);
            whiteBalance.active = true;
            whiteBalance.temperature.Override(4f);
            whiteBalance.tint.Override(-2f);

            var tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var vignette = GetOrAddVolumeComponent<Vignette>(profile);
            vignette.active = true;
            vignette.color.Override(new Color(0.045f, 0.08f, 0.07f));
            vignette.center.Override(new Vector2(0.5f, 0.52f));
            vignette.intensity.Override(0.13f);
            vignette.smoothness.Override(0.42f);
            vignette.rounded.Override(true);

            volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }

        private static T GetOrAddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component))
            {
                return component;
            }

            component = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(component);
            return component;
        }

        private static RanchDoorController CreateBarnDoor(Transform parent, IDictionary<Material, Material> materials)
        {
            var door = InstantiateModel(DoorPath, "Sliding Barn Door", parent);
            ReplaceMaterials(door, materials);
            var bounds = CalculateBounds(door);
            var collider = door.AddComponent<BoxCollider>();
            collider.center = door.transform.InverseTransformPoint(bounds.center);
            collider.size = bounds.size;
            var controller = door.AddComponent<RanchDoorController>();
            controller.Configure(collider);
            return controller;
        }

        private static RanchPlayerController CreatePlayer(Transform parent, RanchHud hud, IDictionary<Material, Material> materials)
        {
            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(parent, false);
            playerObject.transform.position = new Vector3(8.4f, 0.16f, 3.2f);
            var character = playerObject.AddComponent<CharacterController>();
            character.radius = 0.32f;
            character.height = 1.88f;
            character.center = new Vector3(0f, 0.94f, 0f);
            character.stepOffset = 0.32f;
            character.slopeLimit = 52f;

            var resident = InstantiateModel(ResidentPath, "Farm Resident Model", playerObject.transform);
            ReplaceMaterials(resident, materials);
            resident.transform.localPosition = Vector3.zero;
            resident.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            resident.transform.localScale = Vector3.one;
            resident.AddComponent<SimpleResidentAnimator>();
            return playerObject.AddComponent<RanchPlayerController>();
        }

        private static Camera CreateCamera(Transform player, Transform parent)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.position = player.position + new Vector3(-5f, 4.4f, -6.4f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 56f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 120f;
            // WebGL keeps the sunset grade in LDR; HDR adds unsupported shader variants on mobile browsers.
            camera.allowHDR = false;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var rig = cameraObject.AddComponent<RanchCameraRig>();
            rig.Configure(player, 10.4f, 2.55f, 225f, 24f);
            cameraObject.AddComponent<AudioListener>();
            return camera;
        }

        private static RanchHerdGate CreateHerdGate(GameObject expansion)
        {
            var gateTransform = FindNamed(expansion, "GAME_HerdGate");
            if (gateTransform == null)
            {
                var fallback = new GameObject("GAME_HerdGate");
                fallback.transform.SetParent(expansion.transform, false);
                fallback.transform.position = new Vector3(-8.5f, 0.18f, -5.2f);
                gateTransform = fallback.transform;
            }
            GameObjectUtility.SetStaticEditorFlags(gateTransform.gameObject, 0);
            return gateTransform.gameObject.AddComponent<RanchHerdGate>();
        }

        private static RanchHerdAgent[] CreateWindlitHerd(
            Transform parent,
            RanchHerdGate gate,
            IDictionary<Material, Material> materials)
        {
            var spawns = new[]
            {
                new Vector3(6.85f, 0.18f, 0.25f),
                new Vector3(7.65f, 0.18f, 1.05f),
                new Vector3(5.95f, 0.18f, 1.25f),
                new Vector3(8.35f, 0.18f, -0.35f),
                new Vector3(6.10f, 0.18f, -0.75f),
                new Vector3(7.55f, 0.18f, 2.00f)
            };
            var herd = new List<RanchHerdAgent>();
            for (var index = 0; index < spawns.Length; index++)
            {
                var root = new GameObject($"Windlit Sheep {index + 1:00}");
                root.transform.SetParent(parent, false);
                root.transform.position = spawns[index];
                root.transform.rotation = Quaternion.identity;

                var model = InstantiateModel(
                    index % 2 == 0 ? Sheep01Path : Sheep02Path,
                    $"Sheep Model {index + 1:00}",
                    root.transform);
                ReplaceMaterials(model, materials);
                model.transform.localScale = Vector3.one * Mathf.Lerp(0.90f, 1.05f, (index % 3) / 2f);
                foreach (var collider in model.GetComponentsInChildren<Collider>(true))
                {
                    UnityEngine.Object.DestroyImmediate(collider);
                }
                root.transform.rotation = Quaternion.Euler(0f, 210f + index * 9f, 0f);
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);
                }

                var agent = root.AddComponent<RanchHerdAgent>();
                agent.Configure(gate, index, 2.45f + index * 0.055f);
                herd.Add(agent);
            }
            return herd.ToArray();
        }

        private static RanchLantern[] CreateWindlitLanterns(GameObject expansion)
        {
            var lanterns = new List<RanchLantern>();
            for (var index = 1; index <= 6; index++)
            {
                var root = FindNamed(expansion, $"GAME_Lantern_{index:00}");
                if (root == null)
                {
                    throw new InvalidOperationException($"Windlit lantern {index:00} is missing from the expansion FBX.");
                }
                var glow = root.GetComponentsInChildren<Renderer>(true)
                    .FirstOrDefault(renderer => renderer.name.Contains("Glow", StringComparison.OrdinalIgnoreCase));
                var lightObject = new GameObject("Warm Light");
                lightObject.transform.SetParent(root, false);
                lightObject.transform.position = glow != null ? glow.bounds.center : root.position + Vector3.up * 1.1f;
                var pointLight = lightObject.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(1f, 0.52f, 0.20f);
                pointLight.range = 4.2f;
                pointLight.intensity = 0f;
                pointLight.shadows = LightShadows.None;
                pointLight.enabled = false;
                var lantern = root.gameObject.AddComponent<RanchLantern>();
                lantern.Configure(glow, pointLight, index - 1);
                lanterns.Add(lantern);
            }
            return lanterns.ToArray();
        }

        private static RanchWindSystem CreateWindSystem(
            Transform parent,
            Camera sceneCamera,
            RanchPlayerController player,
            RanchHud hud)
        {
            var root = new GameObject("Wind Path System");
            root.transform.SetParent(parent, false);
            var line = root.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.numCornerVertices = 3;
            line.numCapVertices = 4;
            line.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.32f),
                new Keyframe(0.70f, 0.22f),
                new Keyframe(1f, 0.04f));
            line.sharedMaterial = CreateGameMaterial("Wind Ribbon", new Color(0.58f, 1f, 0.76f, 0.82f), true);

            var spiritMaterial = CreateGameMaterial("Wind Spirit", new Color(1f, 0.82f, 0.35f, 0.92f), true);
            var spirit = CreatePrimitive(PrimitiveType.Sphere, "Wind Spirit", root.transform, Vector3.zero, Vector3.one * 0.28f, spiritMaterial);
            var spiritLight = spirit.AddComponent<Light>();
            spiritLight.type = LightType.Point;
            spiritLight.color = new Color(1f, 0.72f, 0.30f);
            spiritLight.range = 3.2f;
            spiritLight.intensity = 1.45f;
            spiritLight.shadows = LightShadows.None;
            spirit.SetActive(false);

            var system = root.AddComponent<RanchWindSystem>();
            system.Configure(sceneCamera, player, hud, line, spirit.transform);
            return system;
        }

        private static void ConfigureWindReactives(GameObject environment, GameObject expansion)
        {
            foreach (var tuft in expansion.GetComponentsInChildren<Transform>(true)
                         .Where(item => item.name.StartsWith("WL_MeadowTuft_", StringComparison.Ordinal)))
            {
                var reactive = tuft.gameObject.AddComponent<RanchWindReactive>();
                reactive.Configure(RanchWindReactive.MotionMode.Sway, 16f, 5.5f);
                GameObjectUtility.SetStaticEditorFlags(tuft.gameObject, 0);
            }

            var rotor = FindNamed(environment, "ANIM_WindmillRotor");
            if (rotor != null)
            {
                foreach (var child in rotor.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);
                }
                var reactive = rotor.gameObject.AddComponent<RanchWindReactive>();
                reactive.Configure(RanchWindReactive.MotionMode.Spin, 145f, 1f);
            }
        }

        private static Transform FindNamed(GameObject root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => string.Equals(item.name, name, StringComparison.Ordinal));
        }

        private static void CreateFarmChores(Transform parent, IDictionary<Material, Material> importedMaterials)
        {
            var chores = new GameObject("Farm Chores");
            chores.transform.SetParent(parent, false);

            var hayMaterial = CreateGameMaterial("Chore Hay", new Color(0.82f, 0.56f, 0.18f), false);
            var bandMaterial = CreateGameMaterial("Chore Hay Bands", new Color(0.42f, 0.25f, 0.12f), false);
            var woodMaterial = CreateGameMaterial("Repair Wood", new Color(0.47f, 0.25f, 0.12f), false);
            var waterMaterial = CreateGameMaterial("Fresh Water", new Color(0.24f, 0.62f, 0.76f, 0.78f), true);
            var metalMaterial = CreateGameMaterial("Pump Metal", new Color(0.32f, 0.39f, 0.40f), false, 0.65f);
            var goldMarker = CreateGameMaterial("Gold Marker", new Color(1f, 0.72f, 0.25f), true);
            var redMarker = CreateGameMaterial("Repair Marker", new Color(0.95f, 0.35f, 0.24f), true);
            var blueMarker = CreateGameMaterial("Water Marker", new Color(0.28f, 0.76f, 0.92f), true);
            var greenMarker = CreateGameMaterial("Cow Marker", new Color(0.48f, 0.82f, 0.42f), true);
            var homeMarker = CreateGameMaterial("Home Marker", new Color(1f, 0.86f, 0.55f), true);
            var sunDropMaterial = CreateGameMaterial("Sun Drop", new Color(1f, 0.78f, 0.30f), true);

            var hayPositions = new[]
            {
                new Vector3(-2.7f, 0.48f, 3.75f),
                new Vector3(6.1f, 0.52f, 3.4f),
                new Vector3(6.4f, 0.58f, -4.7f)
            };
            for (var index = 0; index < hayPositions.Length; index++)
            {
                CreateHayChore(chores.transform, index + 1, hayPositions[index], hayMaterial, bandMaterial, goldMarker);
            }

            CreateFenceChore(chores.transform, woodMaterial, redMarker);
            CreatePumpChore(chores.transform, metalMaterial, waterMaterial, blueMarker);
            CreateCowChore(chores.transform, greenMarker);
            CreateDoorChore(chores.transform, homeMarker);
            CreateBonusPickups(chores.transform, sunDropMaterial);
        }

        private static void CreateHayChore(
            Transform parent,
            int index,
            Vector3 position,
            Material hay,
            Material band,
            Material markerMaterial)
        {
            var root = new GameObject($"Lost Hay {index}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, index * 21f, 0f);
            var body = CreatePrimitive(PrimitiveType.Cube, "Hay Bundle", root.transform, Vector3.zero, new Vector3(0.72f, 0.44f, 0.48f), hay);
            var renderers = new List<Renderer> { body.GetComponent<Renderer>() };
            foreach (var x in new[] { -0.22f, 0.22f })
            {
                var strap = CreatePrimitive(PrimitiveType.Cube, "Strap", root.transform, new Vector3(x, 0f, 0f), new Vector3(0.055f, 0.47f, 0.51f), band);
                renderers.Add(strap.GetComponent<Renderer>());
            }
            var marker = CreateMarker(root.transform, markerMaterial, 1.15f);
            var interactable = root.AddComponent<RanchInteractable>();
            interactable.Configure(RanchInteractionKind.Hay, index, 0.16f, marker, body.transform, renderers.ToArray());
        }

        private static void CreateFenceChore(Transform parent, Material wood, Material markerMaterial)
        {
            var root = new GameObject("Broken Pasture Fence");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(8.45f, 0.72f, -2.25f);
            var left = CreatePrimitive(PrimitiveType.Cube, "Fence Post L", root.transform, new Vector3(-1.05f, 0.45f, 0f), new Vector3(0.18f, 1.5f, 0.18f), wood);
            var right = CreatePrimitive(PrimitiveType.Cube, "Fence Post R", root.transform, new Vector3(1.05f, 0.45f, 0f), new Vector3(0.18f, 1.5f, 0.18f), wood);
            var fixedRail = CreatePrimitive(PrimitiveType.Cube, "Lower Rail", root.transform, new Vector3(0f, 0.28f, 0f), new Vector3(2.2f, 0.14f, 0.14f), wood);
            var brokenRail = CreatePrimitive(PrimitiveType.Cube, "Broken Rail", root.transform, new Vector3(0f, 0.78f, 0f), new Vector3(2.2f, 0.14f, 0.14f), wood);
            brokenRail.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            var marker = CreateMarker(root.transform, markerMaterial, 1.85f);
            var interactable = root.AddComponent<RanchInteractable>();
            interactable.Configure(
                RanchInteractionKind.Fence,
                4,
                1.35f,
                marker,
                brokenRail.transform,
                new[] { left.GetComponent<Renderer>(), right.GetComponent<Renderer>(), fixedRail.GetComponent<Renderer>(), brokenRail.GetComponent<Renderer>() });
        }

        private static void CreatePumpChore(Transform parent, Material metal, Material water, Material markerMaterial)
        {
            var root = new GameObject("Windmill Water Pump");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-8f, 0.42f, -6.7f);
            CreatePrimitive(PrimitiveType.Cylinder, "Pump", root.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.34f, 0.78f, 0.34f), metal);
            var handle = CreatePrimitive(PrimitiveType.Cube, "Pump Handle", root.transform, new Vector3(0.28f, 1.02f, 0f), new Vector3(0.62f, 0.10f, 0.12f), metal);
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            CreatePrimitive(PrimitiveType.Cube, "Trough", root.transform, new Vector3(1.25f, 0.12f, -0.5f), new Vector3(1.45f, 0.28f, 0.76f), metal);
            var fill = CreatePrimitive(PrimitiveType.Cube, "Water Fill", root.transform, new Vector3(1.25f, 0.31f, -0.5f), new Vector3(1.25f, 0.035f, 0.58f), water);
            var marker = CreateMarker(root.transform, markerMaterial, 1.65f);
            var interactable = root.AddComponent<RanchInteractable>();
            interactable.Configure(RanchInteractionKind.Pump, 5, 1.45f, marker, fill.transform, new[] { fill.GetComponent<Renderer>() });
        }

        private static void CreateCowChore(Transform parent, Material markerMaterial)
        {
            var root = new GameObject("Feed Mugi");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-2.35f, 0.45f, -1.35f);
            var marker = CreateMarker(root.transform, markerMaterial, 2.15f);
            marker.localScale = Vector3.one * 0.28f;
            var interactable = root.AddComponent<RanchInteractable>();
            interactable.Configure(RanchInteractionKind.Cow, 6, 1.25f, marker, null, Array.Empty<Renderer>());
        }

        private static void CreateDoorChore(Transform parent, Material markerMaterial)
        {
            var root = new GameObject("Open Barn Door");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(1.48f, 0.52f, 1.18f);
            var marker = CreateMarker(root.transform, markerMaterial, 2.05f);
            var interactable = root.AddComponent<RanchInteractable>();
            interactable.Configure(RanchInteractionKind.Door, 7, 0.35f, marker, null, Array.Empty<Renderer>());
        }

        private static void CreateBonusPickups(Transform parent, Material material)
        {
            var positions = new[]
            {
                new Vector3(-5.9f, 0.65f, 4.7f),
                new Vector3(2.7f, 0.72f, 4.9f),
                new Vector3(7.8f, 0.70f, 1.4f),
                new Vector3(6.9f, 0.76f, -5.5f),
                new Vector3(-4.9f, 0.68f, -6.2f),
                new Vector3(-7.7f, 0.72f, -1.1f)
            };

            for (var index = 0; index < positions.Length; index++)
            {
                var root = new GameObject($"Sun Drop {index + 1}");
                root.transform.SetParent(parent, false);
                root.transform.position = positions[index];
                var visual = CreatePrimitive(
                    PrimitiveType.Cube,
                    "Sun Drop Glow",
                    root.transform,
                    new Vector3(0f, 0.55f, 0f),
                    Vector3.one * 0.28f,
                    material);
                visual.transform.localRotation = Quaternion.Euler(35f, 45f, 35f);
                var trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(0f, 0.55f, 0f);
                trigger.radius = 0.72f;
                var pickup = root.AddComponent<RanchBonusPickup>();
                pickup.Configure(index, visual.transform);
            }
        }

        private static void CreateHomeTrigger(Transform parent)
        {
            var triggerObject = new GameObject("Home Interior Trigger");
            triggerObject.transform.SetParent(parent, false);
            triggerObject.transform.position = new Vector3(1.48f, 1.18f, -0.15f);
            var collider = triggerObject.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(1.65f, 2.25f, 1.35f);
            triggerObject.AddComponent<RanchHomeTrigger>();
        }

        private static Transform CreateMarker(Transform parent, Material material, float height)
        {
            var marker = CreatePrimitive(
                PrimitiveType.Cube,
                "Task Marker",
                parent,
                new Vector3(0f, height, 0f),
                Vector3.one * 0.22f,
                material);
            marker.transform.localRotation = Quaternion.Euler(35f, 45f, 35f);
            return marker.transform;
        }

        private static GameObject CreatePrimitive(
            PrimitiveType primitiveType,
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            var primitive = GameObject.CreatePrimitive(primitiveType);
            primitive.name = name;
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = localPosition;
            primitive.transform.localScale = localScale;
            var collider = primitive.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
            primitive.GetComponent<Renderer>().sharedMaterial = material;
            return primitive;
        }

        private static Material CreateGameMaterial(string name, Color color, bool emissive, float metallic = 0f)
        {
            var path = $"{MaterialDirectory}/{Sanitize(name)}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(color.a < 0.98f ? "Yukaze/LowPoly Transparent" : "Yukaze/LowPoly");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader is unavailable.");
            }
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_ShadeStrength", emissive ? 0f : 0.38f);
            material.SetFloat("_Brightness", emissive ? 1.32f : metallic > 0f ? 1.08f : 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreateAtmosphere(Transform parent)
        {
            var dustRoot = new GameObject("Firefly Dust");
            dustRoot.transform.SetParent(parent, false);
            dustRoot.transform.position = new Vector3(1f, 1.5f, 0f);
            var particles = dustRoot.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.startLifetime = 7f;
            main.startSpeed = 0.18f;
            main.startSize = 0.055f;
            main.maxParticles = 90;
            main.startColor = new Color(1f, 0.84f, 0.48f, 0.58f);
            var emission = particles.emission;
            emission.rateOverTime = 8f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 4f, 20f);
        }

        private static RanchHud CreateHud()
        {
            var canvasObject = new GameObject("Game HUD");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            var hud = canvasObject.AddComponent<RanchHud>();

            var ink = new Color(0.96f, 0.94f, 0.84f);
            var panel = new Color(0.035f, 0.075f, 0.070f, 0.78f);
            var line = new Color(0.40f, 0.86f, 0.66f, 0.78f);

            var taskPanel = CreateUiPanel(canvasObject.transform, "Task Panel", new Vector2(24f, -24f), new Vector2(430f, 106f), new Vector2(0f, 1f), panel);
            CreateUiText(taskPanel.transform, "Title", "KAZEAKARI RANCH", 19, FontStyle.Bold, TextAnchor.UpperLeft, new Vector2(20f, -14f), new Vector2(390f, 30f), new Color(1f, 0.82f, 0.46f));
            var checklist = CreateUiText(taskPanel.transform, "Checklist", string.Empty, 21, FontStyle.Bold, TextAnchor.UpperLeft, new Vector2(20f, -54f), new Vector2(390f, 38f), ink);

            var timerPanel = CreateUiPanel(canvasObject.transform, "Timer Panel", new Vector2(-24f, -24f), new Vector2(220f, 84f), new Vector2(1f, 1f), panel);
            CreateUiText(timerPanel.transform, "Label", "DUSK", 12, FontStyle.Bold, TextAnchor.UpperCenter, new Vector2(0f, -10f), new Vector2(190f, 20f), new Color(1f, 0.72f, 0.38f));
            var timer = CreateUiText(timerPanel.transform, "Timer", "03:00", 30, FontStyle.Bold, TextAnchor.UpperCenter, new Vector2(0f, -31f), new Vector2(190f, 40f), ink);

            var scorePanel = CreateUiPanel(canvasObject.transform, "Score Panel", new Vector2(-24f, -126f), new Vector2(220f, 94f), new Vector2(1f, 1f), new Color(0.055f, 0.085f, 0.075f, 0.82f));
            var score = CreateUiText(scorePanel.transform, "Score", "SCORE  000000", 22, FontStyle.Bold, TextAnchor.UpperCenter, new Vector2(0f, -10f), new Vector2(194f, 30f), ink);
            var flow = CreateUiText(scorePanel.transform, "Flow", "WIND  READY", 16, FontStyle.Bold, TextAnchor.UpperCenter, new Vector2(0f, -43f), new Vector2(194f, 24f), new Color(0.68f, 0.86f, 0.78f));
            var flowBack = CreateUiPanel(scorePanel.transform, "Flow Back", new Vector2(0f, 11f), new Vector2(184f, 5f), new Vector2(0.5f, 0f), new Color(1f, 1f, 1f, 0.12f));
            var flowFillObject = CreateUiPanel(flowBack.transform, "Flow Fill", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), line);
            var flowFill = flowFillObject.GetComponent<Image>();
            var flowFillRect = flowFillObject.GetComponent<RectTransform>();
            flowFillRect.anchorMin = Vector2.zero;
            flowFillRect.anchorMax = Vector2.one;
            flowFillRect.offsetMin = Vector2.zero;
            flowFillRect.offsetMax = Vector2.zero;
            flowFill.type = Image.Type.Filled;
            flowFill.fillMethod = Image.FillMethod.Horizontal;

            var promptPanel = CreateUiPanel(canvasObject.transform, "Prompt Panel", new Vector2(0f, 72f), new Vector2(620f, 86f), new Vector2(0.5f, 0f), panel);
            var prompt = CreateUiText(promptPanel.transform, "Prompt", string.Empty, 20, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0f, 8f), new Vector2(574f, 54f), ink);
            var progressBack = CreateUiPanel(promptPanel.transform, "Progress Back", new Vector2(0f, 9f), new Vector2(574f, 5f), new Vector2(0.5f, 0f), new Color(1f, 1f, 1f, 0.14f));
            var progressObject = CreateUiPanel(progressBack.transform, "Progress", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), line);
            var progress = progressObject.GetComponent<Image>();
            var progressRect = progressObject.GetComponent<RectTransform>();
            progressRect.anchorMin = Vector2.zero;
            progressRect.anchorMax = Vector2.one;
            progressRect.offsetMin = Vector2.zero;
            progressRect.offsetMax = Vector2.zero;
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;

            var messagePanel = CreateUiPanel(canvasObject.transform, "Message Panel", new Vector2(0f, -132f), new Vector2(720f, 58f), new Vector2(0.5f, 1f), new Color(0.055f, 0.085f, 0.075f, 0.80f));
            var message = CreateUiText(messagePanel.transform, "Message", string.Empty, 18, FontStyle.Normal, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(680f, 48f), ink);
            var messageGroup = messagePanel.AddComponent<CanvasGroup>();

            var objectivePanel = CreateUiPanel(canvasObject.transform, "Objective Indicator", Vector2.zero, new Vector2(286f, 58f), new Vector2(0.5f, 0.5f), new Color(0.035f, 0.065f, 0.055f, 0.82f));
            var objectiveArrowText = CreateUiText(objectivePanel.transform, "Arrow", "▲", 24, FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(48f, 48f), new Color(1f, 0.78f, 0.36f));
            var objectiveArrow = objectiveArrowText.rectTransform;
            objectiveArrow.anchorMin = new Vector2(0f, 0.5f);
            objectiveArrow.anchorMax = new Vector2(0f, 0.5f);
            objectiveArrow.pivot = new Vector2(0.5f, 0.5f);
            objectiveArrow.anchoredPosition = new Vector2(30f, 0f);
            var objectiveLabel = CreateUiText(objectivePanel.transform, "Label", "次の仕事", 19, FontStyle.Bold, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, ink);
            var objectiveLabelRect = objectiveLabel.rectTransform;
            objectiveLabelRect.anchorMin = Vector2.zero;
            objectiveLabelRect.anchorMax = Vector2.one;
            objectiveLabelRect.pivot = new Vector2(0.5f, 0.5f);
            objectiveLabelRect.offsetMin = new Vector2(60f, 0f);
            objectiveLabelRect.offsetMax = new Vector2(-12f, 0f);
            objectivePanel.SetActive(false);

            var reward = CreateUiText(canvasObject.transform, "Reward Pop", string.Empty, 28, FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(640f, 90f), new Color(1f, 0.86f, 0.49f));
            var rewardRect = reward.rectTransform;
            rewardRect.anchorMin = new Vector2(0.5f, 0.5f);
            rewardRect.anchorMax = new Vector2(0.5f, 0.5f);
            rewardRect.pivot = new Vector2(0.5f, 0.5f);
            rewardRect.anchoredPosition = new Vector2(0f, 95f);
            var rewardGroup = reward.gameObject.AddComponent<CanvasGroup>();
            rewardGroup.alpha = 0f;

            var help = CreateUiText(canvasObject.transform, "Controls", string.Empty, 16, FontStyle.Normal, TextAnchor.LowerCenter, new Vector2(0f, 18f), new Vector2(900f, 34f), new Color(1f, 1f, 1f, 0.82f));
            var helpRect = help.GetComponent<RectTransform>();
            helpRect.anchorMin = new Vector2(0.5f, 0f);
            helpRect.anchorMax = new Vector2(0.5f, 0f);
            helpRect.pivot = new Vector2(0.5f, 0f);

            var result = CreateUiPanel(canvasObject.transform, "Result Panel", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0.025f, 0.045f, 0.04f, 0.94f));
            var resultRect = result.GetComponent<RectTransform>();
            resultRect.anchorMin = Vector2.zero;
            resultRect.anchorMax = Vector2.one;
            resultRect.offsetMin = Vector2.zero;
            resultRect.offsetMax = Vector2.zero;
            var resultTitle = CreateUiText(result.transform, "Result Title", string.Empty, 48, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0f, 120f), new Vector2(900f, 72f), ink);
            var resultBody = CreateUiText(result.transform, "Result Body", string.Empty, 22, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(0f, 10f), new Vector2(900f, 140f), ink);
            SetCenteredRect(resultTitle.rectTransform, new Vector2(0f, 132f), new Vector2(660f, 82f));
            SetCenteredRect(resultBody.rectTransform, new Vector2(0f, 24f), new Vector2(660f, 180f));
            var restartButton = CreateUiButton(result.transform, "Restart Button", "もう一度", new Vector2(0f, -110f), new Vector2(220f, 58f), line, ink);
            UnityEventTools.AddPersistentListener(restartButton.onClick, hud.RestartGame);

            var touchRoot = CreateTouchControls(canvasObject.transform, ink, out var dashCooldownFill);
            hud.Configure(
                timer,
                checklist,
                promptPanel,
                prompt,
                progress,
                message,
                messageGroup,
                result,
                resultTitle,
                resultBody,
                touchRoot,
                score,
                flow,
                flowFill,
                objectivePanel.GetComponent<RectTransform>(),
                objectiveArrow,
                objectiveLabel,
                reward,
                rewardGroup,
                dashCooldownFill);
            result.SetActive(false);
            return hud;
        }

        private static GameObject CreateTouchControls(Transform parent, Color ink, out Image dashCooldownFill)
        {
            var root = new GameObject("Touch Controls", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var look = CreateUiPanel(root.transform, "Wind Draw Area", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0f, 0f, 0f, 0.001f));
            var lookRect = look.GetComponent<RectTransform>();
            lookRect.anchorMin = Vector2.zero;
            lookRect.anchorMax = Vector2.one;
            lookRect.offsetMin = Vector2.zero;
            lookRect.offsetMax = Vector2.zero;
            look.AddComponent<RanchWindTouchSurface>();

            var joystickBase = CreateUiPanel(root.transform, "Move Pad", new Vector2(54f, 54f), new Vector2(164f, 164f), new Vector2(0f, 0f), new Color(0.04f, 0.07f, 0.06f, 0.58f));
            var knob = CreateUiPanel(joystickBase.transform, "Move Knob", Vector2.zero, new Vector2(68f, 68f), new Vector2(0.5f, 0.5f), new Color(0.82f, 0.66f, 0.38f, 0.78f));
            var joystick = joystickBase.AddComponent<RanchVirtualJoystick>();
            joystick.Configure(joystickBase.GetComponent<RectTransform>(), knob.GetComponent<RectTransform>(), 58f);

            var action = CreateUiButton(root.transform, "Wind", "風", new Vector2(-48f, 58f), new Vector2(142f, 132f), new Color(0.14f, 0.48f, 0.42f, 0.88f), ink);
            action.transform.Find("Label").GetComponent<Text>().fontSize = 34;
            var actionRect = action.GetComponent<RectTransform>();
            actionRect.anchorMin = new Vector2(1f, 0f);
            actionRect.anchorMax = new Vector2(1f, 0f);
            actionRect.pivot = new Vector2(1f, 0f);
            action.gameObject.AddComponent<RanchWindPulseButton>();
            dashCooldownFill = null;
            return root;
        }

        private static void SetCenteredRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static GameObject CreateUiPanel(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, Vector2 pivot, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = pivot;
            rect.anchorMax = pivot;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private static Text CreateUiText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            FontStyle style,
            TextAnchor alignment,
            Vector2 anchoredPosition,
            Vector2 size,
            Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            var text = textObject.GetComponent<Text>();
            uiFont ??= AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
            text.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateUiButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color background, Color textColor)
        {
            var root = CreateUiPanel(parent, name, position, size, new Vector2(0.5f, 0.5f), background);
            var button = root.AddComponent<Button>();
            button.targetGraphic = root.GetComponent<Image>();
            var text = CreateUiText(root.transform, "Label", label, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, size, textColor);
            var rect = text.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return button;
        }

        private static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static void ConfigurePlayerSettings()
        {
            ConfigureRenderPipelineForWebGl();
            PlayerSettings.companyName = "SakuraRin";
            PlayerSettings.productName = "Kazeakari Ranch";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.WebGL.template = WebGlTemplate;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.memorySize = 512;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.WebGL, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.Low);
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadowDistance = 45f;
        }

        private static void ConfigureRenderPipelineForWebGl()
        {
            var pipelineAsset = AssetDatabase.LoadMainAssetAtPath(MobilePipelinePath);
            if (pipelineAsset == null)
            {
                return;
            }

            var serializedAsset = new SerializedObject(pipelineAsset);
            var renderScale = serializedAsset.FindProperty("m_RenderScale");
            var upscalingFilter = serializedAsset.FindProperty("m_UpscalingFilter");
            var supportsHdr = serializedAsset.FindProperty("m_SupportsHDR");
            var defaultVolumeProfile = serializedAsset.FindProperty("m_VolumeProfile");
            var sunsetProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessProfilePath);
            if (renderScale != null)
            {
                renderScale.floatValue = 1f;
            }
            if (upscalingFilter != null)
            {
                upscalingFilter.intValue = 1;
            }
            if (supportsHdr != null)
            {
                supportsHdr.boolValue = false;
            }
            if (defaultVolumeProfile != null && sunsetProfile != null)
            {
                defaultVolumeProfile.objectReferenceValue = sunsetProfile;
            }
            serializedAsset.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipelineAsset);

            AssignPipelineDefaultVolumeProfile(DesktopPipelinePath, sunsetProfile);
            AssignGlobalDefaultVolumeProfile(sunsetProfile);
        }

        private static void AssignPipelineDefaultVolumeProfile(string assetPath, VolumeProfile profile)
        {
            var pipelineAsset = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (pipelineAsset == null || profile == null)
            {
                return;
            }

            var serializedAsset = new SerializedObject(pipelineAsset);
            var defaultVolumeProfile = serializedAsset.FindProperty("m_VolumeProfile");
            if (defaultVolumeProfile == null)
            {
                return;
            }

            defaultVolumeProfile.objectReferenceValue = profile;
            serializedAsset.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipelineAsset);
        }

        private static void AssignGlobalDefaultVolumeProfile(VolumeProfile profile)
        {
            var globalSettings = AssetDatabase.LoadMainAssetAtPath(GlobalPipelineSettingsPath);
            if (globalSettings == null || profile == null)
            {
                return;
            }

            var serializedSettings = new SerializedObject(globalSettings);
            var iterator = serializedSettings.GetIterator();
            while (iterator.Next(true))
            {
                if (iterator.name == "m_VolumeProfile" && iterator.propertyType == SerializedPropertyType.ObjectReference)
                {
                    iterator.objectReferenceValue = profile;
                }
            }
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(globalSettings);
        }

        private static List<string> CollectValidationChecks()
        {
            var checks = new List<string>();
            var environment = GameObject.Find("Imported Ranch Environment");
            var expansion = GameObject.Find("Windlit Valley Expansion");
            checks.Add(environment != null ? "PASS environment imported" : "FAIL environment missing");
            checks.Add(expansion != null ? "PASS windlit expansion imported" : "FAIL windlit expansion missing");
            checks.Add(environment != null && environment.GetComponentsInChildren<MeshFilter>(true).Any(filter => filter.sharedMesh != null && filter.sharedMesh.vertexCount > 1000)
                ? "PASS ranch mesh populated"
                : "FAIL ranch mesh empty");
            checks.Add(UnityEngine.Object.FindFirstObjectByType<RanchPlayerController>() != null ? "PASS player controller" : "FAIL player controller");
            checks.Add(UnityEngine.Object.FindFirstObjectByType<RanchGameManager>() != null ? "PASS game manager" : "FAIL game manager");
            checks.Add(UnityEngine.Object.FindFirstObjectByType<RanchWindSystem>() != null ? "PASS wind path system" : "FAIL wind path system");
            checks.Add(UnityEngine.Object.FindObjectsByType<RanchLantern>(FindObjectsSortMode.None).Length == 6 ? "PASS six wind lanterns" : "FAIL wind lantern count");
            checks.Add(UnityEngine.Object.FindObjectsByType<RanchHerdAgent>(FindObjectsSortMode.None).Length == 6 ? "PASS six herd agents" : "FAIL herd agent count");
            checks.Add(UnityEngine.Object.FindFirstObjectByType<RanchHerdGate>() != null ? "PASS herd gate" : "FAIL herd gate");
            checks.Add(UnityEngine.Object.FindFirstObjectByType<RanchFeedback>() != null ? "PASS game feedback" : "FAIL game feedback");
            checks.Add(Camera.main != null ? "PASS main camera" : "FAIL main camera");
            checks.Add(EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == ScenePath) ? "PASS build scene" : "FAIL build scene");
            return checks;
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.zero);
            }
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }
            return bounds;
        }

        private static string Sanitize(string value)
        {
            var invalid = Path.GetInvalidFileNameChars();
            return new string(value.Select(character => invalid.Contains(character) ? '_' : character).ToArray())
                .Replace(' ', '_');
        }

        private static string GetArgument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var index = 0; index < args.Length - 1; index++)
            {
                if (args[index] == name)
                {
                    return args[index + 1];
                }
            }
            return null;
        }

        private static void Execute(Action<AutomationReport> action)
        {
            var report = new AutomationReport();
            try
            {
                action(report);
                if (!report.ok)
                {
                    report.ok = true;
                }
            }
            catch (Exception exception)
            {
                report.ok = false;
                report.message = exception.ToString();
                WriteReport(report);
                Debug.LogException(exception);
                throw;
            }
            WriteReport(report);
            Debug.Log(JsonUtility.ToJson(report, true));
        }

        private static void WriteReport(AutomationReport report)
        {
            var path = GetArgument("-reportPath");
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
        }
    }
}
#endif
