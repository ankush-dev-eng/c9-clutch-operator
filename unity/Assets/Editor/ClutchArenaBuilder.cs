using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using C9ClutchOperator.Unity;

namespace C9ClutchOperator.Editor
{
    /// <summary>
    /// Builds the authentic Cloud9 esports tournament arena using high-fidelity Kenney CC0 modular 3D assets,
    /// 2K PBR textures (normal maps, metallic-smoothness), dramatic stage lighting, and atmospheric volumetric depth.
    /// </summary>
    public static class ClutchArenaBuilder
    {
        [MenuItem("Cloud9/📸 Capture Game View Screenshot")]
        public static void CaptureGameScreenshot()
        {
            string capturesDir = System.IO.Path.Combine(Application.dataPath, "..", "Captures");
            if (!System.IO.Directory.Exists(capturesDir)) System.IO.Directory.CreateDirectory(capturesDir);
            string filename = $"Screenshot_Editor_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
            string fullPath = System.IO.Path.Combine(capturesDir, filename);
            ScreenCapture.CaptureScreenshot(fullPath);
            Debug.Log($"<color=#00F0FF><b>[SCREENSHOT]</b> Saved Editor Game View: {fullPath}</color>");
        }

        [MenuItem("Cloud9/⚡ Build Complete Booth Arena")]
        public static void BuildArena()
        {
            AssetDatabase.Refresh();

            // 1. Ensure texture importer settings for PBR normal maps and masks
            ConfigureTextureImporter("Assets/Textures/Tex_SciFi_Floor_Normal.png", true);
            ConfigureTextureImporter("Assets/Textures/Tex_SciFi_Wall_Normal.png", true);
            ConfigureTextureImporter("Assets/Textures/Tex_SciFi_Floor_Albedo.png", false);
            ConfigureTextureImporter("Assets/Textures/Tex_SciFi_Wall_Albedo.png", false);

            // 2. Remove obsolete hierarchy objects
            var oldCanvas = GameObject.Find("BoothHUD_Canvas");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

            // 3. Camera Rig & Esports Stage Depth
            var camGo = Camera.main != null ? Camera.main.gameObject : GameObject.Find("Main Camera");
            if (camGo == null)
            {
                camGo = new GameObject("Main Camera");
                camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }
            camGo.transform.position = new Vector3(0f, 1.6f, -7f);
            camGo.transform.rotation = Quaternion.identity;

            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.012f, 0.022f, 0.045f, 1f); // Deep cyber midnight navy
            cam.nearClipPlane = 0.03f; // Low near clip so first-person weapon viewmodel never slices off
            RenderSettings.skybox = null;

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var camController = camGo.GetComponent<FixedClutchCameraController>();
            if (camController == null) camController = camGo.AddComponent<FixedClutchCameraController>();

            var shooter = camGo.GetComponent<ClutchRaycastShooter>();
            if (shooter == null) shooter = camGo.AddComponent<ClutchRaycastShooter>();

            var viewmodel = camGo.GetComponent<ClutchWeaponViewmodel>();
            if (viewmodel == null) viewmodel = camGo.AddComponent<ClutchWeaponViewmodel>();

            var audioSource = camGo.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = camGo.AddComponent<AudioSource>();

            // 4. Cinematic Stage Lighting & Realistic Fog
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.025f, 0.045f, 0.08f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.012f, 0.022f, 0.045f);
            RenderSettings.fogDensity = 0.014f;

            var dirLightGo = GameObject.Find("Directional Light");
            if (dirLightGo != null)
            {
                var light = dirLightGo.GetComponent<Light>();
                if (light != null)
                {
                    light.intensity = 0.85f; // Crisp directional stage key light
                    light.color = new Color(0.85f, 0.92f, 1.0f); // Cool daylight stadium balance
                    light.shadows = LightShadows.Soft;
                    light.shadowNormalBias = 0.4f;
                    light.shadowBias = 0.05f;
                }
                dirLightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }

            // 5. Global Volume & Post Processing
            var volGo = GameObject.Find("Global Volume");
            if (volGo == null) volGo = new GameObject("Global Volume");
            var volume = volGo.GetComponent<Volume>();
            if (volume == null) volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.weight = 1.0f;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
            if (profile != null)
            {
                volume.sharedProfile = profile;
            }

            // 6. Realistic PBR Materials Setup
            var floorAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_SciFi_Floor_Albedo.png");
            var floorNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_SciFi_Floor_Normal.png");
            var floorMetSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_SciFi_Floor_MetallicSmoothness.png");

            var wallAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_SciFi_Wall_Albedo.png");
            var wallNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_SciFi_Wall_Normal.png");
            var wallMetSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_SciFi_Wall_MetallicSmoothness.png");

            var floorPbrMat = CreatePbrMaterial("Mat_SciFi_Floor", new Color(0.9f, 0.95f, 1.0f), 0.85f, 0.82f,
                floorAlbedo, floorNormal, floorMetSmooth, new Vector2(4f, 4f));

            var wallPbrMat = CreatePbrMaterial("Mat_SciFi_Wall", new Color(0.85f, 0.9f, 0.95f), 0.65f, 0.55f,
                wallAlbedo, wallNormal, wallMetSmooth, new Vector2(3f, 2f));

            var lightMetalMat = CreateOrLoadMaterial("Mat_SciFi_MetalLight", new Color(0.72f, 0.78f, 0.88f), 0.85f, 0.75f);
            var darkCoreMat = CreateOrLoadMaterial("Mat_SciFi_DarkCore", new Color(0.04f, 0.05f, 0.07f), 0.45f, 0.45f);

            // Calibrated HDR Emissives (Tuned to 1.8x - 2.0x so geometric bevels retain specular gradients instead of flat burnout)
            var cyanNeonMat = CreateOrLoadMaterial("Mat_NeonCyan_HDR", new Color(0f, 0.64f, 0.88f), 0.1f, 0.9f, new Color(0f, 0.95f, 1f) * 1.8f);
            var threatRedMat = CreateOrLoadMaterial("Mat_ThreatRed_HDR", new Color(1f, 0.15f, 0.25f), 0.1f, 0.9f, new Color(1f, 0.2f, 0.35f) * 2.0f);
            var goldMat = CreateOrLoadMaterial("Mat_Gold_HDR", new Color(1f, 0.72f, 0f), 0.2f, 0.9f, new Color(1f, 0.75f, 0f) * 1.8f);

            // 7. Arena Geometry Root
            var arenaRoot = GameObject.Find("Arena_Geometry");
            if (arenaRoot != null) Object.DestroyImmediate(arenaRoot);
            arenaRoot = new GameObject("Arena_Geometry");

            // A. PBR Metallic Tiled Floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.parent = arenaRoot.transform;
            floor.transform.position = new Vector3(0f, -0.5f, 6f);
            floor.transform.localScale = new Vector3(34f, 1f, 34f);
            floor.GetComponent<Renderer>().sharedMaterial = floorPbrMat;

            // B. High-Resolution Realtime Reflection Probe
            var probeGo = new GameObject("Arena_ReflectionProbe");
            probeGo.transform.parent = arenaRoot.transform;
            probeGo.transform.position = new Vector3(0f, 2.0f, 5f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.size = new Vector3(36f, 16f, 36f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;

            // C. Hero Framing Sci-Fi Archway (gate_complex.fbx)
            var gateFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/KenneySpace/gate_complex.fbx");
            if (gateFbx != null)
            {
                var gate = Object.Instantiate(gateFbx, arenaRoot.transform);
                gate.name = "HeroGate_Complex";
                gate.transform.position = new Vector3(0f, 0f, 17.5f);
                gate.transform.rotation = Quaternion.identity;
                gate.transform.localScale = new Vector3(2.3f, 1.75f, 1.5f);

                RemapKenneyMaterials(gate, wallPbrMat, lightMetalMat, darkCoreMat, cyanNeonMat);
            }

            // D. Rear Industrial Bulkhead Wall behind Gate
            var backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backWall.name = "Backdrop_BulkheadWall";
            backWall.transform.parent = arenaRoot.transform;
            backWall.transform.position = new Vector3(0f, 6.5f, 21f);
            backWall.transform.localScale = new Vector3(34f, 13f, 1f);
            backWall.GetComponent<Renderer>().sharedMaterial = wallPbrMat;

            // D2. Esports Tournament Arena Jumbotron (Replacing flat blinding slab with authentic stadium LED screen)
            var jumbotronRoot = new GameObject("Backdrop_Jumbotron_Complex");
            jumbotronRoot.transform.parent = arenaRoot.transform;
            jumbotronRoot.transform.position = new Vector3(0f, 9.8f, 20.35f);

            // 1. Dark Industrial Bezel Frame
            var jumbotronBezel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            jumbotronBezel.name = "Jumbotron_Bezel";
            jumbotronBezel.transform.parent = jumbotronRoot.transform;
            jumbotronBezel.transform.localPosition = Vector3.zero;
            jumbotronBezel.transform.localScale = new Vector3(14.4f, 2.4f, 0.3f);
            jumbotronBezel.GetComponent<Renderer>().sharedMaterial = darkCoreMat;

            // 2. High-Tech Thin Border (4cm neon pinstripe frame)
            CreateNeonTrim("Trim_JumboTop", new Vector3(0f, 9.8f + 1.15f, 20.2f), new Vector3(14.2f, 0.04f, 0.04f), jumbotronRoot.transform, cyanNeonMat);
            CreateNeonTrim("Trim_JumboBottom", new Vector3(0f, 9.8f - 1.15f, 20.2f), new Vector3(14.2f, 0.04f, 0.04f), jumbotronRoot.transform, cyanNeonMat);

            // 3. Dark Tinted LED Display Screen
            var jumbotronScreen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            jumbotronScreen.name = "Jumbotron_Screen";
            jumbotronScreen.transform.parent = jumbotronRoot.transform;
            jumbotronScreen.transform.localPosition = new Vector3(0f, 0f, -0.1f);
            jumbotronScreen.transform.localScale = new Vector3(13.8f, 1.9f, 0.08f);
            jumbotronScreen.GetComponent<Renderer>().sharedMaterial = darkCoreMat;

            // 4. Stadium 3D Tournament Text Header
            var textGo = new GameObject("Jumbotron_Header3D");
            textGo.transform.parent = jumbotronRoot.transform;
            textGo.transform.localPosition = new Vector3(0f, 0.22f, -0.16f);
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = "CLOUD9 // CLUTCH PROTOCOL";
            tm.fontSize = 72;
            tm.characterSize = 0.08f;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0f, 0.95f, 1f, 0.95f);
            tm.fontStyle = FontStyle.Bold;

            var subTextGo = new GameObject("Jumbotron_SubHeader3D");
            subTextGo.transform.parent = jumbotronRoot.transform;
            subTextGo.transform.localPosition = new Vector3(0f, -0.32f, -0.16f);
            var tmSub = subTextGo.AddComponent<TextMesh>();
            tmSub.text = "• CLOUD9 GLOBAL ARENA — CHAMPIONSHIP 2026 // LIVE TELEMETRY •";
            tmSub.fontSize = 44;
            tmSub.characterSize = 0.05f;
            tmSub.alignment = TextAlignment.Center;
            tmSub.anchor = TextAnchor.MiddleCenter;
            tmSub.color = new Color(1f, 0.85f, 0.1f, 0.85f);
            tmSub.fontStyle = FontStyle.Bold;

            // E. Catwalk Runway Bridge with Kenney Platform Straight Sections
            var catwalkRoot = new GameObject("Catwalk_Complex");
            catwalkRoot.transform.parent = arenaRoot.transform;
            catwalkRoot.transform.position = new Vector3(0f, 4.2f, 15.5f);

            var platformFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/KenneySpace/platform_straight.fbx");
            if (platformFbx != null)
            {
                // Left Catwalk Section
                var platLeft = Object.Instantiate(platformFbx, catwalkRoot.transform);
                platLeft.name = "Plat_Left";
                platLeft.transform.localPosition = new Vector3(-5.5f, 0f, 0f);
                platLeft.transform.localScale = new Vector3(1.1f, 0.6f, 0.45f);
                RemapKenneyMaterials(platLeft, wallPbrMat, lightMetalMat, darkCoreMat, cyanNeonMat);

                // Right Catwalk Section
                var platRight = Object.Instantiate(platformFbx, catwalkRoot.transform);
                platRight.name = "Plat_Right";
                platRight.transform.localPosition = new Vector3(5.5f, 0f, 0f);
                platRight.transform.localScale = new Vector3(1.1f, 0.6f, 0.45f);
                RemapKenneyMaterials(platRight, wallPbrMat, lightMetalMat, darkCoreMat, cyanNeonMat);
            }

            // Catwalk Center Bridge & Guard Railing Trim
            var catwalkBridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            catwalkBridge.name = "Catwalk_Bridge";
            catwalkBridge.transform.parent = catwalkRoot.transform;
            catwalkBridge.transform.localPosition = Vector3.zero;
            catwalkBridge.transform.localScale = new Vector3(26f, 0.4f, 3.2f);
            catwalkBridge.GetComponent<Renderer>().sharedMaterial = wallPbrMat;

            CreateNeonTrim("Trim_CatwalkFront", new Vector3(0f, 4.45f, 13.88f), new Vector3(26f, 0.08f, 0.1f), arenaRoot.transform, cyanNeonMat);

            // F. Quantum Core Industrial Reactor (machine_generatorLarge.fbx + Glowing Core)
            var coreRoot = new GameObject("QuantumCore_Pedestal");
            coreRoot.transform.parent = arenaRoot.transform;
            coreRoot.transform.position = new Vector3(0f, 0f, 0.2f);

            var generatorFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/KenneySpace/machine_generatorLarge.fbx");
            if (generatorFbx != null)
            {
                var generator = Object.Instantiate(generatorFbx, coreRoot.transform);
                generator.name = "Reactor_Housing";
                generator.transform.localPosition = Vector3.zero;
                generator.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Face console toward player
                generator.transform.localScale = new Vector3(0.34f, 0.34f, 0.34f);
                RemapKenneyMaterials(generator, wallPbrMat, darkCoreMat, lightMetalMat, cyanNeonMat);
            }

            // Central Pulsating Quantum Core Sphere
            var coreOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coreOrb.name = "QuantumCore"; // Matches director cache lookup
            coreOrb.transform.parent = coreRoot.transform;
            coreOrb.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            coreOrb.transform.localScale = new Vector3(0.78f, 0.78f, 0.78f);
            coreOrb.GetComponent<Renderer>().sharedMaterial = cyanNeonMat;

            // Core Gyroscopic Rings (Visual tech framing)
            var gyroRing1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gyroRing1.name = "QuantumCore_GimbalOuter";
            gyroRing1.transform.parent = coreOrb.transform;
            gyroRing1.transform.localPosition = Vector3.zero;
            gyroRing1.transform.localRotation = Quaternion.Euler(45f, 30f, 0f);
            gyroRing1.transform.localScale = new Vector3(1.4f, 0.03f, 1.4f);
            gyroRing1.GetComponent<Renderer>().sharedMaterial = lightMetalMat;

            // Core Dynamic Point Light
            var coreLightGo = new GameObject("Light_QuantumCore");
            coreLightGo.transform.parent = coreRoot.transform;
            coreLightGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            var coreLight = coreLightGo.AddComponent<Light>();
            coreLight.type = LightType.Point;
            coreLight.range = 8.5f;
            coreLight.intensity = 2.6f;
            coreLight.color = new Color(0f, 0.95f, 1.0f);

            // G. Left & Right Flank Tactical Cover Stations with Kenney Barrels
            var barrelFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/KenneySpace/barrel.fbx");

            // Left Flank
            CreateCoverStation("CoverStation_Left", new Vector3(-6.5f, 1.4f, 4.2f), new Vector3(2.4f, 2.8f, 1.4f),
                arenaRoot.transform, wallPbrMat, cyanNeonMat, barrelFbx, lightMetalMat);

            // Right Flank
            CreateCoverStation("CoverStation_Right", new Vector3(6.5f, 1.4f, 5.2f), new Vector3(2.4f, 2.8f, 1.4f),
                arenaRoot.transform, wallPbrMat, cyanNeonMat, barrelFbx, lightMetalMat);

            // H. Dramatic Stage Spotlights
            // Spotlight 1: Overhead Stage Spotlight focused on Quantum Core
            var coreSpotGo = new GameObject("Spotlight_QuantumCore");
            coreSpotGo.transform.parent = arenaRoot.transform;
            coreSpotGo.transform.position = new Vector3(0f, 9.5f, 2.0f);
            coreSpotGo.transform.rotation = Quaternion.Euler(68f, 0f, 0f);
            var coreSpot = coreSpotGo.AddComponent<Light>();
            coreSpot.type = LightType.Spot;
            coreSpot.range = 18f;
            coreSpot.spotAngle = 44f;
            coreSpot.innerSpotAngle = 24f;
            coreSpot.color = new Color(0.75f, 0.95f, 1.0f);
            coreSpot.intensity = 3.6f;
            coreSpot.shadows = LightShadows.Soft;

            // Spotlight 2: Catwalk Accent Spotlight highlighting high threat ledge
            var catwalkSpotGo = new GameObject("Spotlight_CatwalkLedge");
            catwalkSpotGo.transform.parent = arenaRoot.transform;
            catwalkSpotGo.transform.position = new Vector3(0f, 11f, 12f);
            catwalkSpotGo.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
            var catwalkSpot = catwalkSpotGo.AddComponent<Light>();
            catwalkSpot.type = LightType.Spot;
            catwalkSpot.range = 20f;
            catwalkSpot.spotAngle = 54f;
            catwalkSpot.innerSpotAngle = 30f;
            catwalkSpot.color = new Color(0.6f, 0.85f, 1.0f);
            catwalkSpot.intensity = 2.4f;

            // 8. Spawn Points for Flying Threat Drones (Focal Cone & Arena Lanes)
            var spawnRoot = GameObject.Find("SpawnPoints");
            if (spawnRoot != null) Object.DestroyImmediate(spawnRoot);
            spawnRoot = new GameObject("SpawnPoints");

            // Focal cone spawn points (within 12-16 degrees of crosshair for calibration & instant readability)
            var spCenterLow = CreateSpawnPoint("SP_Center_Low", new Vector3(0.0f, 2.8f, 9.5f), spawnRoot.transform);
            var spCenterLeft = CreateSpawnPoint("SP_Center_Left", new Vector3(-1.8f, 3.4f, 10.5f), spawnRoot.transform);
            var spCenterRight = CreateSpawnPoint("SP_Center_Right", new Vector3(1.8f, 3.4f, 10.5f), spawnRoot.transform);
            var spCenterHigh = CreateSpawnPoint("SP_Center_High", new Vector3(0.0f, 4.4f, 12.0f), spawnRoot.transform);

            // Mid & Flank tactical lanes
            var spCatwalkL = CreateSpawnPoint("SP_MidCatwalk_Left", new Vector3(-3.5f, 5.8f, 15.5f), spawnRoot.transform);
            var spCatwalkR = CreateSpawnPoint("SP_MidCatwalk_Right", new Vector3(3.5f, 5.8f, 15.5f), spawnRoot.transform);
            var spLeftFlank = CreateSpawnPoint("SP_LeftFlank", new Vector3(-5.8f, 3.6f, 7.5f), spawnRoot.transform);
            var spRightFlank = CreateSpawnPoint("SP_RightFlank", new Vector3(5.8f, 3.6f, 7.5f), spawnRoot.transform);

            // 9. Drone Prototype with Kenney craft_speederA Mesh & VFX
            // Search and eradicate ALL stale, duplicate, or orphaned drone prototypes in the entire scene
            var allStaleDrones = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include)
                .Where(g => g != null && (g.name.Contains("TargetDrone", System.StringComparison.OrdinalIgnoreCase) ||
                                          g.name.Contains("PooledDrone", System.StringComparison.OrdinalIgnoreCase) ||
                                          g.name.Contains("Auto_TargetDrone", System.StringComparison.OrdinalIgnoreCase)))
                .ToList();
            foreach (var d in allStaleDrones)
            {
                Object.DestroyImmediate(d);
            }

            GameObject dronePrefabGo = null;
            var kenneyDroneMesh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/KenneySpace/craft_speederA.fbx");
            if (kenneyDroneMesh != null)
            {
                dronePrefabGo = Object.Instantiate(kenneyDroneMesh, arenaRoot.transform);
                dronePrefabGo.name = "TargetDrone_Prototype";
                // Kenney speeder scaled to 0.20 gives bold 2.5m combat drone silhouette (2.2x larger for instant reflex readability)
                dronePrefabGo.transform.localScale = new Vector3(0.20f, 0.20f, 0.20f);
                RemapKenneyMaterials(dronePrefabGo, wallPbrMat, threatRedMat, darkCoreMat, threatRedMat);

                var col = dronePrefabGo.GetComponent<Collider>();
                if (col == null)
                {
                    var sc = dronePrefabGo.AddComponent<SphereCollider>();
                    sc.radius = 9.5f; // 9.5 * 0.20 = 1.9m world hit sphere radius
                }
            }
            else
            {
                dronePrefabGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dronePrefabGo.name = "TargetDrone_Prototype";
                dronePrefabGo.transform.parent = arenaRoot.transform;
                dronePrefabGo.transform.localScale = new Vector3(2.5f, 2.5f, 2.5f);
                dronePrefabGo.GetComponent<Renderer>().sharedMaterial = threatRedMat;
            }

            dronePrefabGo.SetActive(false); // Kept safely disabled under arenaRoot
            var droneComponent = dronePrefabGo.GetComponent<TargetDrone>();
            if (droneComponent == null) droneComponent = dronePrefabGo.AddComponent<TargetDrone>();

            // Particle Burst System for Drone Neutralization
            var vfxGo = new GameObject("DroneExplosion_VFX");
            vfxGo.transform.parent = arenaRoot.transform;
            var ps = vfxGo.AddComponent<ParticleSystem>();
            var psRen = vfxGo.GetComponent<ParticleSystemRenderer>();
            psRen.sharedMaterial = threatRedMat;

            var main = ps.main;
            main.startLifetime = 0.45f;
            main.startSpeed = 14f;
            main.startSize = 0.16f;
            main.startColor = new Color(1f, 0.2f, 0.35f);
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.burstCount = 1;
            emission.SetBurst(0, new ParticleSystem.Burst(0f, 32));

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;

            var serializedDrone = new SerializedObject(droneComponent);
            serializedDrone.FindProperty("explosionVfx").objectReferenceValue = ps;
            serializedDrone.ApplyModifiedProperties();

            // Save prototype as a permanent Prefab Asset in Assets/Prefabs/ and DESTROY from scene
            // This guarantees ZERO prototype clones sit in the scene hierarchy!
            string prefabDir = "Assets/Prefabs";
            if (!AssetDatabase.IsValidFolder(prefabDir))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }
            string prefabPath = "Assets/Prefabs/TargetDrone_Prefab.prefab";
            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(dronePrefabGo, prefabPath);
            Object.DestroyImmediate(dronePrefabGo); // Completely removed from scene!
            var prefabTargetDrone = savedPrefab.GetComponent<TargetDrone>();

            // 10. Director Setup & Wiring
            var directorGo = GameObject.Find("ClutchGameDirector");
            if (directorGo == null) directorGo = new GameObject("ClutchGameDirector");
            var director = directorGo.GetComponent<ClutchGameDirector>();
            if (director == null) director = directorGo.AddComponent<ClutchGameDirector>();

            var serializedDirector = new SerializedObject(director);
            var spawnArrayProp = serializedDirector.FindProperty("droneSpawnPoints");
            spawnArrayProp.arraySize = 8;
            spawnArrayProp.GetArrayElementAtIndex(0).objectReferenceValue = spCenterLow;
            spawnArrayProp.GetArrayElementAtIndex(1).objectReferenceValue = spCenterLeft;
            spawnArrayProp.GetArrayElementAtIndex(2).objectReferenceValue = spCenterRight;
            spawnArrayProp.GetArrayElementAtIndex(3).objectReferenceValue = spCenterHigh;
            spawnArrayProp.GetArrayElementAtIndex(4).objectReferenceValue = spCatwalkL;
            spawnArrayProp.GetArrayElementAtIndex(5).objectReferenceValue = spCatwalkR;
            spawnArrayProp.GetArrayElementAtIndex(6).objectReferenceValue = spLeftFlank;
            spawnArrayProp.GetArrayElementAtIndex(7).objectReferenceValue = spRightFlank;

            serializedDirector.FindProperty("dronePrefab").objectReferenceValue = prefabTargetDrone;
            serializedDirector.FindProperty("shooter").objectReferenceValue = shooter;
            serializedDirector.ApplyModifiedProperties();

            // 11. Save Scene to Disk
            var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(activeScene);

            Debug.Log("<color=#00F0FF><b>[Cloud9 Arena]</b> Realistic PBR textures, Kenney Hero Gate, Industrial Reactor, and Stage Spotlights successfully built!</color>");
        }

        private static void CreateCoverStation(string name, Vector3 pos, Vector3 size, Transform parent,
            Material wallMat, Material neonMat, GameObject barrelFbx, Material barrelMat)
        {
            var stationRoot = new GameObject(name);
            stationRoot.transform.parent = parent;
            stationRoot.transform.position = pos;

            // Main Barricade Wall
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Barricade_Wall";
            wall.transform.parent = stationRoot.transform;
            wall.transform.localPosition = Vector3.zero;
            wall.transform.localScale = size;
            wall.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Top Architectural Cap (PBR Wall Material)
            var topCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topCap.name = "Barricade_TopCap";
            topCap.transform.parent = stationRoot.transform;
            topCap.transform.localPosition = new Vector3(0f, size.y * 0.5f + 0.02f, 0f);
            topCap.transform.localScale = new Vector3(size.x + 0.04f, 0.04f, size.z + 0.04f);
            topCap.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Sleek Perimeter Edge Accent Neon Trims (Thin 4cm lines along edges instead of solid slab)
            CreateNeonTrim("Trim_Front", new Vector3(pos.x, pos.y + size.y * 0.5f + 0.045f, pos.z - size.z * 0.5f),
                new Vector3(size.x + 0.05f, 0.03f, 0.04f), stationRoot.transform, neonMat);
            CreateNeonTrim("Trim_Back", new Vector3(pos.x, pos.y + size.y * 0.5f + 0.045f, pos.z + size.z * 0.5f),
                new Vector3(size.x + 0.05f, 0.03f, 0.04f), stationRoot.transform, neonMat);

            // Flanking Energy Cell Barrels
            if (barrelFbx != null)
            {
                var b1 = Object.Instantiate(barrelFbx, stationRoot.transform);
                b1.name = "EnergyCell_1";
                b1.transform.localPosition = new Vector3(-size.x * 0.5f - 0.4f, -size.y * 0.5f + 0.5f, 0f);
                b1.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
                RemapKenneyMaterials(b1, wallMat, barrelMat, barrelMat, neonMat);

                var b2 = Object.Instantiate(barrelFbx, stationRoot.transform);
                b2.name = "EnergyCell_2";
                b2.transform.localPosition = new Vector3(-size.x * 0.5f - 0.4f, -size.y * 0.5f + 0.5f, 0.7f);
                b2.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
                RemapKenneyMaterials(b2, wallMat, barrelMat, barrelMat, neonMat);
            }
        }

        private static void RemapKenneyMaterials(GameObject go, Material metalDark, Material metal, Material dark, Material metalRed)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mName = mats[i] != null ? mats[i].name : "";
                    if (mName.Contains("metalDark")) mats[i] = metalDark;
                    else if (mName.Contains("metalRed")) mats[i] = metalRed;
                    else if (mName.Contains("dark")) mats[i] = dark;
                    else if (mName.Contains("metal")) mats[i] = metal;
                    else mats[i] = metalDark;
                }
                r.sharedMaterials = mats;
            }
        }

        private static GameObject CreateNeonTrim(string name, Vector3 pos, Vector3 size, Transform parent, Material neonMat)
        {
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = name;
            trim.transform.parent = parent;
            trim.transform.position = pos;
            trim.transform.localScale = size;
            trim.GetComponent<Renderer>().sharedMaterial = neonMat;
            return trim;
        }

        private static Transform CreateSpawnPoint(string name, Vector3 pos, Transform parent)
        {
            var sp = new GameObject(name);
            sp.transform.parent = parent;
            sp.transform.position = pos;
            return sp.transform;
        }

        private static void ConfigureTextureImporter(string path, bool isNormalMap)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (isNormalMap && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.sRGBTexture = false;
                    changed = true;
                }
                else if (!isNormalMap && importer.textureType != TextureImporterType.Default)
                {
                    importer.textureType = TextureImporterType.Default;
                    changed = true;
                }
                if (importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    changed = true;
                }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static Material CreatePbrMaterial(string name, Color albedo, float metallic, float smoothness,
            Texture2D baseMap, Texture2D bumpMap, Texture2D metallicGlossMap, Vector2 tiling)
        {
            string path = $"Assets/Materials/{name}.mat";
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = albedo;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (baseMap != null)
            {
                mat.SetTexture("_BaseMap", baseMap);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (bumpMap != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", bumpMap);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", 1.0f);
            }
            if (metallicGlossMap != null)
            {
                mat.SetTexture("_MetallicGlossMap", metallicGlossMap);
                mat.SetTextureScale("_MetallicGlossMap", tiling);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadMaterial(string name, Color albedo, float metallic, float smoothness, Color? emission = null)
        {
            string path = $"Assets/Materials/{name}.mat";
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = albedo;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
