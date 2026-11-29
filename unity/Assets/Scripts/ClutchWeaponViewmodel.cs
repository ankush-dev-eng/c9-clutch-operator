using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace C9ClutchOperator.Unity
{
    /// <summary>
    /// First-person weapon viewmodel controller with procedural recoil, weapon sway,
    /// dynamic muzzle flash, impact spark VFX, and on-screen hitmarkers.
    /// Provides the tactile weapon feel and impact feedback essential for a commercial-grade FPS booth experience.
    /// </summary>
    [ExecuteAlways]
    public class ClutchWeaponViewmodel : MonoBehaviour
    {
        [Header("Viewmodel Transform & Rest Pose")]
        [SerializeField] private Vector3 restLocalPosition = new Vector3(0.30f, -0.24f, 0.40f);
        [SerializeField] private Vector3 restLocalEuler = new Vector3(1.2f, -2.5f, -1.2f);

        [Header("Recoil Impulse Parameters")]
        [SerializeField] private float kickZ = 0.045f;
        [SerializeField] private float kickY = 0.010f;
        [SerializeField] private float kickPitch = 4.0f;
        [SerializeField] private float kickYaw = 0.8f;
        [SerializeField] private float returnSpeed = 16f;

        [Header("Weapon Sway & Breathing")]
        [SerializeField] private float swayAmount = 0.015f;
        [SerializeField] private float maxSway = 0.04f;
        [SerializeField] private float swaySmoothing = 8f;
        [SerializeField] private float bobAmplitude = 0.003f;
        [SerializeField] private float bobFrequency = 2.4f;

        // Viewmodel Visual Hierarchy
        private GameObject _weaponRoot;
        private Light _muzzleFlashLight;
        private GameObject _muzzleFlashMesh;
        private ParticleSystem _impactParticleSystem;

        // Procedural Animation State
        private Vector3 _currentRecoilPos;
        private Quaternion _currentRecoilRot = Quaternion.identity;
        private Vector3 _swayOffset;

        // Hitmarker State
        private float _hitmarkerTimer = 0f;
        private const float HitmarkerDuration = 0.12f;

        public static ClutchWeaponViewmodel Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            EnsureCameraNearClip();
            BuildProceduralViewmodel();
            BuildImpactParticleSystem();
        }

        private void OnEnable()
        {
            Instance = this;
            EnsureCameraNearClip();
            if (_weaponRoot == null)
            {
                BuildProceduralViewmodel();
            }
        }

        private void EnsureCameraNearClip()
        {
            var cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            if (cam != null && cam.nearClipPlane > 0.03f)
            {
                cam.nearClipPlane = 0.03f;
            }
        }

        private void Update()
        {
            // Update Hitmarker timer
            if (_hitmarkerTimer > 0f)
            {
                _hitmarkerTimer -= Time.deltaTime;
            }

            // Weapon Sway (lags slightly behind mouse delta)
            Vector2 mouseDelta = Vector2.zero;
            if (Mouse.current != null)
            {
                mouseDelta = Mouse.current.delta.ReadValue() * (swayAmount * 0.1f);
            }
            Vector3 targetSway = new Vector3(
                Mathf.Clamp(-mouseDelta.x, -maxSway, maxSway),
                Mathf.Clamp(-mouseDelta.y, -maxSway, maxSway),
                0f
            );
            _swayOffset = Vector3.Lerp(_swayOffset, targetSway, Time.deltaTime * swaySmoothing);

            // Breathing Bob
            float bobY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            float bobX = Mathf.Cos(Time.time * bobFrequency * 0.5f) * (bobAmplitude * 0.6f);

            // Recoil Recovery (damped spring return to rest pose)
            _currentRecoilPos = Vector3.Lerp(_currentRecoilPos, Vector3.zero, Time.deltaTime * returnSpeed);
            _currentRecoilRot = Quaternion.Slerp(_currentRecoilRot, Quaternion.identity, Time.deltaTime * returnSpeed);

            // Apply composite transform to weapon root
            if (_weaponRoot != null)
            {
                _weaponRoot.transform.localPosition = restLocalPosition + _currentRecoilPos + _swayOffset + new Vector3(bobX, bobY, 0f);
                _weaponRoot.transform.localRotation = Quaternion.Euler(restLocalEuler) * _currentRecoilRot;
            }
        }

        public void PlayFireRecoil()
        {
            // Snappy backward linear punch
            _currentRecoilPos += new Vector3(Random.Range(-0.003f, 0.003f), kickY, -kickZ);

            // Snappy angular climb
            float randomRoll = Random.Range(-1.5f, 1.5f);
            _currentRecoilRot *= Quaternion.Euler(-kickPitch, kickYaw, randomRoll);

            // Flash Muzzle Light & Mesh
            StartCoroutine(MuzzleFlashRoutine(0.045f));
        }

        public void TriggerHitmarker()
        {
            _hitmarkerTimer = HitmarkerDuration;
        }

        public void SpawnImpact(Vector3 hitPoint, Vector3 hitNormal)
        {
            if (_impactParticleSystem != null)
            {
                _impactParticleSystem.transform.position = hitPoint + hitNormal * 0.02f;
                _impactParticleSystem.transform.rotation = Quaternion.LookRotation(hitNormal);
                _impactParticleSystem.Play();
            }

            // Spawn temporary glowing bullet impact decal on walls
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(SpawnImpactDecalRoutine(hitPoint, hitNormal));
            }
        }

        private IEnumerator SpawnImpactDecalRoutine(Vector3 hitPoint, Vector3 hitNormal)
        {
            var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
            decal.name = "Bullet_Impact_Decal";
            decal.layer = 2; // Layer 2 = Ignore Raycast (100% guarantee it never intercepts player rays)
            var col = decal.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);

            // Parent under weapon root or camera to keep scene root clean
            if (_weaponRoot != null) decal.transform.parent = _weaponRoot.transform;

            decal.transform.position = hitPoint + hitNormal * 0.012f;
            decal.transform.rotation = Quaternion.LookRotation(-hitNormal);
            decal.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);

            var ren = decal.GetComponent<Renderer>();
            var decalMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            decalMat.color = new Color(0.04f, 0.06f, 0.09f, 0.95f);
            decalMat.EnableKeyword("_EMISSION");
            decalMat.SetColor("_EmissionColor", new Color(0f, 0.95f, 1f) * 1.5f);
            ren.sharedMaterial = decalMat;

            float elapsed = 0f;
            float duration = 2.2f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Clamp01(1f - (elapsed / duration));
                decalMat.SetColor("_EmissionColor", new Color(0f, 0.95f, 1f) * (1.5f * alpha));
                yield return null;
            }
            Destroy(decal);
        }

        private IEnumerator MuzzleFlashRoutine(float duration)
        {
            if (_muzzleFlashLight != null)
            {
                _muzzleFlashLight.intensity = 7.5f;
                _muzzleFlashLight.enabled = true;
            }
            if (_muzzleFlashMesh != null)
            {
                _muzzleFlashMesh.transform.localRotation = Quaternion.Euler(45f, 45f, Random.Range(0f, 90f));
                _muzzleFlashMesh.SetActive(true);
            }

            yield return new WaitForSeconds(duration);

            if (_muzzleFlashLight != null) _muzzleFlashLight.enabled = false;
            if (_muzzleFlashMesh != null) _muzzleFlashMesh.SetActive(false);
        }

        private void BuildProceduralViewmodel()
        {
            var existing = transform.Find("C9_PulseBlaster_Viewmodel");
            if (existing != null)
            {
                DestroyImmediate(existing.gameObject);
            }

            _weaponRoot = new GameObject("C9_PulseBlaster_Viewmodel");
            _weaponRoot.transform.parent = transform; // Child of camera
            _weaponRoot.transform.localPosition = restLocalPosition;
            _weaponRoot.transform.localRotation = Quaternion.Euler(restLocalEuler);

            // PBR Materials (Calibrated to 1.35x emission so edge lines maintain gradients without burnout)
            var bodyMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"))
            {
                color = new Color(0.06f, 0.08f, 0.12f)
            };
            if (bodyMat.HasProperty("_Metallic")) bodyMat.SetFloat("_Metallic", 0.85f);
            if (bodyMat.HasProperty("_Smoothness")) bodyMat.SetFloat("_Smoothness", 0.65f);

            var barrelMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"))
            {
                color = new Color(0.72f, 0.80f, 0.90f)
            };
            if (barrelMat.HasProperty("_Metallic")) barrelMat.SetFloat("_Metallic", 0.95f);
            if (barrelMat.HasProperty("_Smoothness")) barrelMat.SetFloat("_Smoothness", 0.85f);

            var cyanGlowMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            cyanGlowMat.color = new Color(0f, 0.72f, 0.92f);
            cyanGlowMat.EnableKeyword("_EMISSION");
            cyanGlowMat.SetColor("_EmissionColor", new Color(0f, 0.95f, 1f) * 1.35f);

            // 1. Receiver Body Chassis (Compact 30% reduction, sleek angled carbon housing)
            var chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.name = "Receiver_Chassis";
            chassis.transform.parent = _weaponRoot.transform;
            chassis.transform.localPosition = new Vector3(0f, 0f, 0f);
            chassis.transform.localRotation = Quaternion.identity;
            chassis.transform.localScale = new Vector3(0.062f, 0.082f, 0.28f);
            chassis.GetComponent<Renderer>().sharedMaterial = bodyMat;
            DestroyImmediate(chassis.GetComponent<Collider>());

            // 2. Dual Accelerator Barrels (Titanium Rails)
            var barrel1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel1.name = "Barrel_Upper";
            barrel1.transform.parent = _weaponRoot.transform;
            barrel1.transform.localPosition = new Vector3(0f, 0.022f, 0.19f);
            barrel1.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            barrel1.transform.localScale = new Vector3(0.020f, 0.12f, 0.020f);
            barrel1.GetComponent<Renderer>().sharedMaterial = barrelMat;
            DestroyImmediate(barrel1.GetComponent<Collider>());

            var barrel2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel2.name = "Barrel_Lower";
            barrel2.transform.parent = _weaponRoot.transform;
            barrel2.transform.localPosition = new Vector3(0f, -0.018f, 0.19f);
            barrel2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            barrel2.transform.localScale = new Vector3(0.017f, 0.12f, 0.017f);
            barrel2.GetComponent<Renderer>().sharedMaterial = barrelMat;
            DestroyImmediate(barrel2.GetComponent<Collider>());

            // Thin 2mm Barrel Energy Conduit Rings
            var ring1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring1.name = "EnergyRing_Front";
            ring1.transform.parent = _weaponRoot.transform;
            ring1.transform.localPosition = new Vector3(0f, 0.002f, 0.25f);
            ring1.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring1.transform.localScale = new Vector3(0.032f, 0.008f, 0.032f);
            ring1.GetComponent<Renderer>().sharedMaterial = cyanGlowMat;
            DestroyImmediate(ring1.GetComponent<Collider>());

            // 3. Top Optical Sight Rail & Micro Holographic Reticle
            var sightBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sightBase.name = "Sight_Base";
            sightBase.transform.parent = _weaponRoot.transform;
            sightBase.transform.localPosition = new Vector3(0f, 0.052f, -0.01f);
            sightBase.transform.localScale = new Vector3(0.032f, 0.024f, 0.10f);
            sightBase.GetComponent<Renderer>().sharedMaterial = bodyMat;
            DestroyImmediate(sightBase.GetComponent<Collider>());

            var sightGlass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sightGlass.name = "Sight_HoloDot";
            sightGlass.transform.parent = _weaponRoot.transform;
            sightGlass.transform.localPosition = new Vector3(0f, 0.072f, -0.01f);
            sightGlass.transform.localScale = new Vector3(0.008f, 0.008f, 0.004f);
            sightGlass.GetComponent<Renderer>().sharedMaterial = cyanGlowMat;
            DestroyImmediate(sightGlass.GetComponent<Collider>());

            // 4. Tactical Side Energy Magazine with Thin Edge Indicator Pinstripe (NO solid glowing slab)
            var magCasing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            magCasing.name = "EnergyCell_DarkCasing";
            magCasing.transform.parent = _weaponRoot.transform;
            magCasing.transform.localPosition = new Vector3(-0.038f, -0.018f, 0.04f);
            magCasing.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);
            magCasing.transform.localScale = new Vector3(0.016f, 0.055f, 0.11f);
            magCasing.GetComponent<Renderer>().sharedMaterial = bodyMat;
            DestroyImmediate(magCasing.GetComponent<Collider>());

            // Razor-thin 2mm neon pinstripe running along the magazine edge
            var magStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            magStrip.name = "EnergyCell_Pinstripe";
            magStrip.transform.parent = magCasing.transform;
            magStrip.transform.localPosition = new Vector3(-0.52f, 0f, 0f);
            magStrip.transform.localRotation = Quaternion.identity;
            magStrip.transform.localScale = new Vector3(0.12f, 0.12f, 0.85f);
            magStrip.GetComponent<Renderer>().sharedMaterial = cyanGlowMat;
            DestroyImmediate(magStrip.GetComponent<Collider>());

            // 5. Muzzle Flash Point Light & Diamond Burst
            var muzzlePos = new Vector3(0f, 0.022f, 0.33f);

            var lightGo = new GameObject("Muzzle_Flash_Light");
            lightGo.transform.parent = _weaponRoot.transform;
            lightGo.transform.localPosition = muzzlePos;
            _muzzleFlashLight = lightGo.AddComponent<Light>();
            _muzzleFlashLight.type = LightType.Point;
            _muzzleFlashLight.range = 2.0f;
            _muzzleFlashLight.color = new Color(0.2f, 0.95f, 1.0f);
            _muzzleFlashLight.intensity = 2.8f;
            _muzzleFlashLight.enabled = false;

            _muzzleFlashMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _muzzleFlashMesh.name = "Muzzle_Flash_Sprite";
            _muzzleFlashMesh.transform.parent = _weaponRoot.transform;
            _muzzleFlashMesh.transform.localPosition = muzzlePos;
            _muzzleFlashMesh.transform.localScale = new Vector3(0.018f, 0.018f, 0.018f); // Sharp muzzle spark (4x reduction from 0.07)
            _muzzleFlashMesh.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            _muzzleFlashMesh.GetComponent<Renderer>().sharedMaterial = cyanGlowMat;
            DestroyImmediate(_muzzleFlashMesh.GetComponent<Collider>());
            _muzzleFlashMesh.SetActive(false);

            // Ensure entire viewmodel hierarchy is on Layer 2 (Ignore Raycast)
            SetLayerRecursively(_weaponRoot, 2);
        }

        private static void SetLayerRecursively(GameObject obj, int newLayer)
        {
            if (obj == null) return;
            obj.layer = newLayer;
            foreach (Transform child in obj.transform)
            {
                if (child != null)
                {
                    SetLayerRecursively(child.gameObject, newLayer);
                }
            }
        }

        private void BuildImpactParticleSystem()
        {
            var impactGo = new GameObject("Weapon_Impact_Spark_VFX");
            impactGo.transform.parent = transform.root;
            _impactParticleSystem = impactGo.AddComponent<ParticleSystem>();

            var main = _impactParticleSystem.main;
            main.startLifetime = 0.25f;
            main.startSpeed = 8f;
            main.startSize = 0.08f;
            main.startColor = new Color(0f, 0.95f, 1.0f); // Cloud9 Cyan sparks
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _impactParticleSystem.emission;
            emission.rateOverTime = 0;
            emission.burstCount = 1;
            emission.SetBurst(0, new ParticleSystem.Burst(0f, 14));

            var shape = _impactParticleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.04f;

            var ren = impactGo.GetComponent<ParticleSystemRenderer>();
            var sparkMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            sparkMat.color = new Color(0f, 0.95f, 1f);
            sparkMat.EnableKeyword("_EMISSION");
            sparkMat.SetColor("_EmissionColor", new Color(0f, 0.95f, 1f) * 3f);
            ren.sharedMaterial = sparkMat;
        }

        private void OnGUI()
        {
            // On-screen high-impact hitmarker indicator (4 diagonal cyan ticks around crosshair)
            if (_hitmarkerTimer > 0f)
            {
                float nativeWidth = 1920f;
                float nativeHeight = 1080f;
                Vector3 scale = new Vector3(Screen.width / nativeWidth, Screen.height / nativeHeight, 1f);
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, scale);

                float cx = 960f;
                float cy = 540f;
                float dist = 10f;
                float len = 8f;
                float thick = 2f;

                GUI.color = new Color(0.1f, 1f, 0.5f, Mathf.Clamp01(_hitmarkerTimer / HitmarkerDuration)); // Punchy neon hit

                // Top-Left Tick
                GUI.DrawTexture(new Rect(cx - dist - len, cy - dist - len, len, thick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - dist - len, cy - dist - len, thick, len), Texture2D.whiteTexture);

                // Top-Right Tick
                GUI.DrawTexture(new Rect(cx + dist, cy - dist - len, len, thick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + dist + len - thick, cy - dist - len, thick, len), Texture2D.whiteTexture);

                // Bottom-Left Tick
                GUI.DrawTexture(new Rect(cx - dist - len, cy + dist + len - thick, len, thick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - dist - len, cy + dist, thick, len), Texture2D.whiteTexture);

                // Bottom-Right Tick
                GUI.DrawTexture(new Rect(cx + dist, cy + dist + len - thick, len, thick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + dist + len - thick, cy + dist, thick, len), Texture2D.whiteTexture);
            }
        }
    }
}
