using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using C9ClutchOperator.Core.Engines;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.Unity
{
    public interface ITargetable
    {
        double SpawnTimeMs { get; }
        string TargetId { get; }
        Vector3 InitialScreenPos { get; }
        void OnHit(double reactionTimeMs, Vector3 hitPoint, Vector3 hitNormal);
    }

    /// <summary>
    /// High-impact raycast weapon controller with procedural audio, laser tracers, and sub-millisecond reflex telemetry.
    /// Game-feel upgrades: chromatic aberration spike on hit/miss (URP Volume), trauma-based camera shake.
    /// Resilient input handling: listens to both New Input System and Legacy Mouse for 100% booth reliability.
    /// </summary>
    public class ClutchRaycastShooter : MonoBehaviour
    {
        [Header("Weapon Config")]
        [SerializeField] private float fireRate = 0.15f;
        [SerializeField] private float maxRange = 100f;
        [SerializeField] private LayerMask shootableMask = ~0;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        private AudioClip _proceduralFireSfx;
        private AudioClip _proceduralHitSfx;
        private AudioClip _proceduralMissSfx;

        // URP Post-FX (chromatic aberration punch on hit/miss)
        private ChromaticAberration _chromaAb;
        private Coroutine _chromaRoutine;

        private Camera _cam;
        private float _lastFireTime = -1f;
        private double _activeStimulusTimeMs = -1.0;
        private readonly ReflexAnalyticsEngine _reflexAnalytics = new();
        private LineRenderer _tracer;
        private Vector2 _virtualAimPos = new Vector2(960f, 540f);

        public event Action<bool, double> OnShotFired; // isHit, reactionTimeMs
        public event Action<FlickBenchmarkResult> OnFlickEvaluated;
        public event Action<FlickBenchmarkResult, IReadOnlyList<MousePointerSample>> OnFlickWithTrajectory;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;

            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;

            // Ensure first-person weapon viewmodel is active on the camera rig
            var viewmodel = GetComponent<ClutchWeaponViewmodel>();
            if (viewmodel == null) gameObject.AddComponent<ClutchWeaponViewmodel>();

            // Generate multi-layered procedural audio clips so sounds have full body, punch, and clarity without external files
            _proceduralFireSfx = CreateLayeredGunshot();
            _proceduralHitSfx = CreateLayeredHitChime();
            _proceduralMissSfx = CreateLayeredMissThud();

            SetupTracer();

            // Grab the ChromaticAberration override from the Global Volume (URP post-FX spike)
            var vol = FindAnyObjectByType<Volume>();
            if (vol != null && vol.profile != null)
                vol.profile.TryGet(out _chromaAb);
        }

        private void Update()
        {
            // Record continuous pointer trajectory (tracks delta in locked cursor mode so flicks produce real curves)
            if (Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _virtualAimPos.x = Mathf.Clamp(_virtualAimPos.x + delta.x * 2.5f, 100f, 1820f);
                _virtualAimPos.y = Mathf.Clamp(_virtualAimPos.y - delta.y * 2.5f, 100f, 980f);
                _reflexAnalytics.PushSample(_virtualAimPos.x, _virtualAimPos.y, Time.realtimeSinceStartupAsDouble * 1000.0);
            }

            // Dual input check: New Input System OR Legacy Input
            bool firePressed = false;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                firePressed = true;
            }
            #if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetMouseButtonDown(0))
            {
                firePressed = true;
            }
            #endif

            if (firePressed)
            {
                TryFire();
            }
        }

        public void NotifyTargetSpawned(Vector3 worldPos, float radiusPx = 28f)
        {
            if (_cam == null) return;
            Vector3 screenPos = _cam.WorldToScreenPoint(worldPos);
            _activeStimulusTimeMs = Time.realtimeSinceStartupAsDouble * 1000.0;
            _reflexAnalytics.StartStimulus(_activeStimulusTimeMs, screenPos.x, screenPos.y, radiusPx);
            _reflexAnalytics.PushSample(_virtualAimPos.x, _virtualAimPos.y, _activeStimulusTimeMs);
        }

        private void TryFire()
        {
            if (Time.time - _lastFireTime < fireRate) return;
            _lastFireTime = Time.time;

            double clickTimeMs = Time.realtimeSinceStartupAsDouble * 1000.0;
            double reactionMs = _activeStimulusTimeMs > 0 ? clickTimeMs - _activeStimulusTimeMs : 0;

            // Weapon Viewmodel procedural recoil punch & muzzle flash
            ClutchWeaponViewmodel.Instance?.PlayFireRecoil();

            // Fire SFX + small trauma nudge on fire
            audioSource.PlayOneShot(_proceduralFireSfx, 0.8f);
            FixedClutchCameraController.Instance?.TriggerTrauma(0.15f);

            // Raycast through center of screen
            Ray ray = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Vector3 targetPoint = ray.origin + ray.direction * maxRange;

            bool hitSomething = Physics.Raycast(ray, out RaycastHit hit, maxRange, shootableMask);
            if (hitSomething)
            {
                Debug.Log($"Ray hit: {hit.collider.name} layer {hit.collider.gameObject.layer}");
                targetPoint = hit.point;
                var target = hit.collider.GetComponentInParent<ITargetable>();
                if (target != null)
                {
                    double targetSpawnMs = target.SpawnTimeMs > 0 ? target.SpawnTimeMs : _activeStimulusTimeMs;
                    reactionMs = targetSpawnMs > 0 ? Math.Max(clickTimeMs - targetSpawnMs, 1.0) : 0;

                    target.OnHit(reactionMs, hit.point, hit.normal);
                    audioSource.PlayOneShot(_proceduralHitSfx, 1.0f);
                    ClutchWeaponViewmodel.Instance?.TriggerHitmarker();
                    PunchChroma(0.42f, 0.10f); // cyan spike = "you nailed it"

                    Debug.Log($"<color=#00FF66><b>[TARGET HIT TELEMETRY]</b> Target: {target.TargetId} | Spawn: {targetSpawnMs:F1}ms | Click: {clickTimeMs:F1}ms | Elapsed Reaction Time: {reactionMs:F1}ms</color>");

                    if (targetSpawnMs > 0)
                    {
                        Vector3 screenPos = target.InitialScreenPos != Vector3.zero ? target.InitialScreenPos : _cam.WorldToScreenPoint(hit.point);
                        var benchmark = _reflexAnalytics.EvaluateFlickForTarget(
                            targetSpawnMs,
                            clickTimeMs,
                            screenPos.x,
                            screenPos.y,
                            28.0,
                            out var matchedSamples);

                        OnFlickEvaluated?.Invoke(benchmark);
                        OnFlickWithTrajectory?.Invoke(benchmark, matchedSamples);
                    }

                    Debug.Log($"<color=#00FF66><b>[HIT!]</b> Neutralized target in {reactionMs:F0}ms!</color>");
                    OnShotFired?.Invoke(true, reactionMs);
                    StartCoroutine(FireTracerRoutine(targetPoint));
                    return;
                }
                else
                {
                    // Wall / environment impact spark VFX
                    ClutchWeaponViewmodel.Instance?.SpawnImpact(hit.point, hit.normal);
                }
            }
            else
            {
                Debug.Log("Ray hit: NOTHING (miss into void)");
            }

            // Miss: red chroma spike + small miss trauma
            audioSource.PlayOneShot(_proceduralMissSfx, 0.4f);
            FixedClutchCameraController.Instance?.TriggerTrauma(0.08f);
            PunchChroma(0.65f, 0.14f); // stronger miss chroma = "felt that"
            Debug.Log("<color=#FF6666><b>[MISS]</b> Shot fired into open space.</color>");
            OnShotFired?.Invoke(false, 0);
            StartCoroutine(FireTracerRoutine(targetPoint));
        }

        /// <summary>
        /// Spike chromatic aberration intensity to peakIntensity then decay to 0 over duration seconds.
        /// Uses the Global Volume's ChromaticAberration override (URP post-processing).
        /// Per game-feel skill: post-process nudges for big moments, kept brief.
        /// </summary>
        private void PunchChroma(float peakIntensity, float duration)
        {
            if (_chromaAb == null) return;
            if (_chromaRoutine != null) StopCoroutine(_chromaRoutine);
            _chromaRoutine = StartCoroutine(ChromaDecayRoutine(peakIntensity, duration));
        }

        private IEnumerator ChromaDecayRoutine(float peak, float duration)
        {
            _chromaAb.intensity.overrideState = true;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime; // unscaled: runs during hit-stop
                float t = elapsed / duration;
                // Ease-out decay: fast punch, slow fade
                _chromaAb.intensity.value = Mathf.Lerp(peak, 0f, t * t);
                yield return null;
            }
            _chromaAb.intensity.value = 0f;
            _chromaAb.intensity.overrideState = false;
        }

        private void SetupTracer()
        {
            var tracerGo = new GameObject("Weapon_Tracer");
            tracerGo.transform.SetParent(transform);
            _tracer = tracerGo.AddComponent<LineRenderer>();
            _tracer.startWidth = 0.04f;
            _tracer.endWidth = 0.02f;
            _tracer.material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
            _tracer.material.color = new Color(0f, 0.94f, 1f, 0.9f); // Neon Cyan
            _tracer.enabled = false;
        }

        private IEnumerator FireTracerRoutine(Vector3 hitPoint)
        {
            if (_tracer == null) yield break;

            Vector3 muzzlePos = transform.position + transform.right * 0.25f - transform.up * 0.2f + transform.forward * 0.4f;
            _tracer.SetPosition(0, muzzlePos);
            _tracer.SetPosition(1, hitPoint);
            _tracer.enabled = true;

            yield return new WaitForSeconds(0.04f);

            _tracer.enabled = false;
        }

        private static AudioClip CreateLayeredGunshot()
        {
            int sampleRate = 44100;
            float duration = 0.14f;
            int sampleCount = (int)(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / sampleCount;

                // Layer 1: Sub Bass Body (68Hz down to 42Hz pitch drop)
                float subFreq = Mathf.Lerp(68f, 42f, progress);
                float subWave = Mathf.Sin(2f * Mathf.PI * subFreq * t);
                float subDecay = Mathf.Exp(-progress * 12f);
                float subLayer = subWave * subDecay * 0.65f;

                // Layer 2: Mechanical Crack Transient (first 25ms)
                float crackNoise = (UnityEngine.Random.value * 2f - 1f);
                float crackFreq = Mathf.Lerp(1800f, 600f, Mathf.Clamp01(t / 0.035f));
                float crackTone = Mathf.Sin(2f * Mathf.PI * crackFreq * t);
                float crackDecay = Mathf.Exp(-progress * 28f);
                float crackLayer = (crackNoise * 0.6f + crackTone * 0.4f) * crackDecay * 0.75f;

                // Layer 3: Cyber Laser Punch (harmonic overtone)
                float laserFreq = Mathf.Lerp(880f, 220f, progress);
                float laserTone = Mathf.Sin(2f * Mathf.PI * laserFreq * t);
                float laserDecay = Mathf.Exp(-progress * 18f);
                float laserLayer = laserTone * laserDecay * 0.4f;

                samples[i] = Mathf.Clamp(subLayer + crackLayer + laserLayer, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("Gunshot_Layered", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateLayeredHitChime()
        {
            int sampleRate = 44100;
            float duration = 0.20f;
            int sampleCount = (int)(sampleRate * duration);
            float[] samples = new float[sampleCount];
            float f0 = 987.77f; // B5
            float f1 = 1975.53f; // B6 (Octave)
            float f2 = 2637.02f; // E7 (Fifth overtone)

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / sampleCount;
                float decay = Mathf.Exp(-progress * 10f);

                float tone = Mathf.Sin(2f * Mathf.PI * f0 * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.35f
                           + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.15f;

                samples[i] = Mathf.Clamp(tone * decay, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("HitChime_Layered", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateLayeredMissThud()
        {
            int sampleRate = 44100;
            float duration = 0.12f;
            int sampleCount = (int)(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / sampleCount;
                float decay = Mathf.Exp(-progress * 16f);
                float sub = Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.7f;
                float noise = (UnityEngine.Random.value * 2f - 1f) * 0.3f;
                samples[i] = (sub + noise) * decay;
            }

            AudioClip clip = AudioClip.Create("MissThud_Layered", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
