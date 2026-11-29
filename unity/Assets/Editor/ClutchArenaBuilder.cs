using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using C9ClutchOperator.Unity;

namespace C9ClutchOperator.Editor
{
    public static class ClutchArenaBuilder
    {
        [MenuItem("Cloud9/⚡ Build Complete Booth Arena")]
        public static void BuildArena()
        {
            AssetDatabase.Refresh();

            // 1. Remove obsolete or colliding hierarchy objects
            var oldCanvas = GameObject.Find("BoothHUD_Canvas");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

            // 2. Camera Rig & Dark Background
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
            cam.backgroundColor = new Color(0.015f, 0.032f, 0.065f, 1f); // Deep midnight cyber navy
            RenderSettings.skybox = null; // Eliminate default grey skybox

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true; // Ensure URP Post Processing is active

            var camController = camGo.GetComponent<FixedClutchCameraController>();
            if (camController == null) camController = camGo.AddComponent<FixedClutchCameraController>();

            var shooter = camGo.GetComponent<ClutchRaycastShooter>();
            if (shooter == null) shooter = camGo.AddComponent<ClutchRaycastShooter>();

            var audioSource = camGo.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = camGo.AddComponent<AudioSource>();

            // 3. Lighting & Environment (Desaturated Cool Mood + Dark Fog)
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.06f, 0.11f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.018f, 0.035f, 0.07f);
            RenderSettings.fogDensity = 0.016f;

            var dirLightGo = GameObject.Find("Directional Light");
            if (dirLightGo != null)
            {
                var light = dirLightGo.GetComponent<Light>();
                if (light != null)
                {
                    light.intensity = 0.32f; // Low-key esports lighting
                    light.color = new Color(0.68f, 0.82f, 1.0f); // Cool cyber tint
                    light.shadows = LightShadows.Soft;
                }
                dirLightGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            }

            // 4. Global Volume & URP Bloom / ACES Configuration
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

            // 5. Materials Setup with High-Dynamic Range (HDR) Emissives
            var floorMat = CreateOrLoadMaterial("Mat_GlossyFloor", new Color(0.04f, 0.06f, 0.09f), 0.25f, 0.85f);
            var wallMat = CreateOrLoadMaterial("Mat_DarkPanel", new Color(0.08f, 0.12f, 0.18f), 0.5f, 0.55f);
            // Calibrated HDR Emissives (2.2x - 2.5x) so shapes maintain depth gradients without blooming to flat white
            var cyanNeonMat = CreateOrLoadMaterial("Mat_NeonCyan_HDR", new Color(0f, 0.64f, 0.88f), 0.1f, 0.9f, new Color(0f, 0.95f, 1f) * 2.2f);
            var threatRedMat = CreateOrLoadMaterial("Mat_ThreatRed_HDR", new Color(1f, 0.15f, 0.25f), 0.1f, 0.9f, new Color(1f, 0.2f, 0.35f) * 2.5f);
            var goldMat = CreateOrLoadMaterial("Mat_Gold_HDR", new Color(1f, 0.72f, 0f), 0.2f, 0.9f, new Color(1f, 0.75f, 0f) * 2.2f);

            // 6. Geometry Arena Root with Edge Trims & Reflection Probe
            var arenaRoot = GameObject.Find("Arena_Geometry");
            if (arenaRoot != null) Object.DestroyImmediate(arenaRoot);
            arenaRoot = new GameObject("Arena_Geometry");

            // Glossy Floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.parent = arenaRoot.transform;
            floor.transform.position = new Vector3(0f, -0.5f, 6f);
            floor.transform.localScale = new Vector3(32f, 1f, 32f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Arena Reflection Probe for Glossy Floor Reflections
            var probeGo = new GameObject("Arena_ReflectionProbe");
            probeGo.transform.parent = arenaRoot.transform;
            probeGo.transform.position = new Vector3(0f, 2.5f, 6f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.size = new Vector3(34f, 12f, 34f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;

            // Back Wall
            var backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backWall.name = "BackWall";
            backWall.transform.parent = arenaRoot.transform;
            backWall.transform.position = new Vector3(0f, 6f, 20f);
            backWall.transform.localScale = new Vector3(32f, 12f, 1f);
            backWall.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Pulsing Cloud9 Arena Backdrop Sign
            var backdropSign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backdropSign.name = "Backdrop_C9Pulse";
            backdropSign.transform.parent = arenaRoot.transform;
            backdropSign.transform.position = new Vector3(0f, 9.5f, 19.4f);
            backdropSign.transform.localScale = new Vector3(14f, 2.2f, 0.2f);
            backdropSign.GetComponent<Renderer>().sharedMaterial = cyanNeonMat;
            backdropSign.AddComponent<BackdropPulse>();

            // Catwalk with Neon Edge Trim
            var catwalk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            catwalk.name = "Catwalk_HighLedge";
            catwalk.transform.parent = arenaRoot.transform;
            catwalk.transform.position = new Vector3(0f, 4.5f, 16f);
            catwalk.transform.localScale = new Vector3(26f, 0.8f, 4f);
            catwalk.GetComponent<Renderer>().sharedMaterial = wallMat;

            CreateNeonTrim("Trim_Catwalk", new Vector3(0f, 4.95f, 14.05f), new Vector3(26f, 0.08f, 0.1f), arenaRoot.transform, cyanNeonMat);

            // 3 Cover Pillars / Barricades with Neon Edge Trims
            CreateCoverWithTrims("Cover_Left", new Vector3(-6f, 1.5f, 4f), new Vector3(2.5f, 3f, 1.5f), arenaRoot.transform, wallMat, cyanNeonMat);
            CreateCoverWithTrims("Cover_CenterLow", new Vector3(0f, 0.8f, 2f), new Vector3(3.5f, 1.6f, 1.2f), arenaRoot.transform, wallMat, cyanNeonMat);
            CreateCoverWithTrims("Cover_Right", new Vector3(6f, 1.5f, 5f), new Vector3(2.5f, 3f, 1.5f), arenaRoot.transform, wallMat, cyanNeonMat);

            // Quantum Core Pedestal & Emissive Orb
            var corePedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            corePedestal.name = "QuantumCore_Pedestal";
            corePedestal.transform.parent = arenaRoot.transform;
            corePedestal.transform.position = new Vector3(0f, 0.4f, 0f);
            corePedestal.transform.localScale = new Vector3(1.8f, 0.4f, 1.8f);
            corePedestal.GetComponent<Renderer>().sharedMaterial = wallMat;

            CreateNeonTrim("Trim_PedestalBase", new Vector3(0f, 0.82f, 0f), new Vector3(1.82f, 0.08f, 1.82f), corePedestal.transform, cyanNeonMat);

            var coreOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coreOrb.name = "QuantumCore_Orb";
            coreOrb.transform.parent = corePedestal.transform;
            coreOrb.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            coreOrb.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            coreOrb.GetComponent<Renderer>().sharedMaterial = cyanNeonMat;

            // 7. Spawn Points for Flying Threat Drones
            var spawnRoot = GameObject.Find("SpawnPoints");
            if (spawnRoot != null) Object.DestroyImmediate(spawnRoot);
            spawnRoot = new GameObject("SpawnPoints");

            var sp1 = CreateSpawnPoint("SP_LeftFlank", new Vector3(-6.2f, 3.6f, 4.5f), spawnRoot.transform);
            var sp2 = CreateSpawnPoint("SP_MidCatwalk_Left", new Vector3(-4f, 6.2f, 16f), spawnRoot.transform);
            var sp3 = CreateSpawnPoint("SP_MidCatwalk_Right", new Vector3(4f, 6.2f, 16f), spawnRoot.transform);
            var sp4 = CreateSpawnPoint("SP_RightFlank", new Vector3(6.2f, 3.6f, 5.5f), spawnRoot.transform);

            // 8. Drone Prototype with Kenney 3D Speeder Mesh & Particle Burst VFX
            var dronePrefabGo = GameObject.Find("TargetDrone_Prototype");
            if (dronePrefabGo != null) Object.DestroyImmediate(dronePrefabGo);

            var kenneyDroneMesh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/KenneySpace/craft_speederA.fbx");
            if (kenneyDroneMesh != null)
            {
                dronePrefabGo = Object.Instantiate(kenneyDroneMesh);
                dronePrefabGo.name = "TargetDrone_Prototype";
                dronePrefabGo.transform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
                foreach (var r in dronePrefabGo.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = threatRedMat;
                }
                var col = dronePrefabGo.GetComponent<Collider>();
                if (col == null)
                {
                    var sc = dronePrefabGo.AddComponent<SphereCollider>();
                    sc.radius = 0.9f;
                }
            }
            else
            {
                dronePrefabGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dronePrefabGo.name = "TargetDrone_Prototype";
                dronePrefabGo.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
                dronePrefabGo.GetComponent<Renderer>().sharedMaterial = threatRedMat;
            }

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

            dronePrefabGo.SetActive(false);

            // 9. Director Setup & Wiring
            var directorGo = GameObject.Find("ClutchGameDirector");
            if (directorGo == null) directorGo = new GameObject("ClutchGameDirector");
            var director = directorGo.GetComponent<ClutchGameDirector>();
            if (director == null) director = directorGo.AddComponent<ClutchGameDirector>();

            var serializedDirector = new SerializedObject(director);
            var spawnArrayProp = serializedDirector.FindProperty("droneSpawnPoints");
            spawnArrayProp.arraySize = 4;
            spawnArrayProp.GetArrayElementAtIndex(0).objectReferenceValue = sp1;
            spawnArrayProp.GetArrayElementAtIndex(1).objectReferenceValue = sp2;
            spawnArrayProp.GetArrayElementAtIndex(2).objectReferenceValue = sp3;
            spawnArrayProp.GetArrayElementAtIndex(3).objectReferenceValue = sp4;

            serializedDirector.FindProperty("dronePrefab").objectReferenceValue = droneComponent;
            serializedDirector.FindProperty("shooter").objectReferenceValue = shooter;
            serializedDirector.ApplyModifiedProperties();

            // 10. Automatically mark and save scene to disk
            var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(activeScene);

            Debug.Log("<color=#00F0FF><b>[Cloud9 Arena]</b> Commercial-grade lighting, dark cyber palette, Kenney 3D drone mesh, neon trims, reflection probe, and particle VFX built and saved!</color>");
        }

        private static GameObject CreateCoverWithTrims(string name, Vector3 pos, Vector3 size, Transform parent, Material wallMat, Material neonMat)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = name;
            pillar.transform.parent = parent;
            pillar.transform.position = pos;
            pillar.transform.localScale = size;
            pillar.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Top edge glow trim
            CreateNeonTrim($"{name}_TopTrim", new Vector3(pos.x, pos.y + size.y * 0.5f + 0.03f, pos.z), new Vector3(size.x + 0.05f, 0.06f, size.z + 0.05f), parent, neonMat);
            return pillar;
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
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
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
