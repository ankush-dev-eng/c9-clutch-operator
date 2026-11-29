using System;
using System.Collections;
using UnityEngine;

namespace C9ClutchOperator.Unity
{
    /// <summary>
    /// Target drone entity for Phase 1 (Reflex Flicks) and Phase 3 (Clutch Peek Duels).
    /// Game-feel polish: EaseOutBack spawn pop, sinusoidal hover bob, white emissive flash on hit,
    /// and hit-stop (WaitForSecondsRealtime so it survives any time scale).
    /// </summary>
    public class TargetDrone : MonoBehaviour, ITargetable
    {
#pragma warning disable CS0649
        [Header("Visual Components")]
        [SerializeField] private MeshRenderer droneMesh;
        [SerializeField] private ParticleSystem explosionVfx;
#pragma warning restore CS0649

        [Header("Motion & Lifetime")]
        [SerializeField] private Vector3 targetScale = new Vector3(2.2f, 2.2f, 2.2f);
        [SerializeField] private float defaultLifetime = 3.2f;

        [Header("Hover Bob")]
        [SerializeField] private float bobAmplitude = 0.18f;
        [SerializeField] private float bobSpeed = 2.6f;

        [Header("Peeker Threat Lock-On (Phase 3)")]
        [SerializeField] private float peekerLockOnDuration = 0.95f; // Telegraph window before firing

        private Vector3 _baseScale;
        private float _remainingLifetime;
        private bool _isAlive;
        private float _spawnTime;
        private Vector3 _spawnPosition;
        private bool _popping;
        private bool _isPeeker;
        private bool _hasPeekerFired;

        // Emissive flash
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private Material _instanceMat;
        private Color _baseEmission;

        public double SpawnTimeMs { get; private set; }
        public string TargetId => gameObject.name;
        public Vector3 InitialScreenPos { get; private set; }

        public bool IsAlive => _isAlive;
        public bool IsPeeker => _isPeeker && _isAlive;
        public float PeekerLockOnProgress => _isPeeker ? Mathf.Clamp01((Time.time - _spawnTime) / peekerLockOnDuration) : 0f;

        public event Action<TargetDrone, double> OnEliminated;
        public event Action<TargetDrone> OnExpired;
        public event Action<TargetDrone> OnPeekerFired;

        // EaseOutBack: peaks ~10% past 1, then settles. Gives a lively overshoot on spawn.
        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float m = k - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }

        private void Awake()
        {
            _baseScale = transform.localScale != Vector3.zero ? transform.localScale : targetScale;

            if (droneMesh == null) droneMesh = GetComponentInChildren<MeshRenderer>();
            if (droneMesh != null)
            {
                _instanceMat = droneMesh.material; // instance per drone so we don't share
                _baseEmission = _instanceMat.GetColor(EmissionColor);
            }
        }

        public void Spawn(Vector3 position, Quaternion rotation, float lifetime = 2.0f, bool asPeeker = false, float lockOnDuration = 0.95f)
        {
            transform.position = position;
            _spawnPosition = position;
            transform.rotation = rotation;
            if (_baseScale == Vector3.zero) _baseScale = targetScale;
            transform.localScale = _baseScale;

            // Set SphereCollider radius so world radius is strictly 1.5m (independent of scale)
            var sc = GetComponent<SphereCollider>();
            if (sc != null)
            {
                float scaleX = Mathf.Abs(transform.lossyScale.x);
                if (scaleX > 0.001f)
                {
                    sc.radius = 1.5f / scaleX;
                }
                Debug.Log($"[TargetDrone] Spawned {name} | World Radius: {sc.radius * scaleX:F2}m (sc.radius: {sc.radius:F3}, lossyScale.x: {scaleX:F3})");
            }

            _remainingLifetime = lifetime > 0 ? lifetime : defaultLifetime;
            _spawnTime = Time.time;
            SpawnTimeMs = Time.realtimeSinceStartupAsDouble * 1000.0;
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                InitialScreenPos = mainCam.WorldToScreenPoint(position);
            }
            _isAlive = true;
            _popping = true;
            _isPeeker = asPeeker;
            _hasPeekerFired = false;
            peekerLockOnDuration = Mathf.Max(0.5f, lockOnDuration);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_isAlive) return;

            // --- Spawn pop (0.22s Bright Peripheral Spawn Flare without scaling collider) ---
            float popDur = 0.22f;
            float elapsed = Time.time - _spawnTime;
            if (_popping)
            {
                float t = Mathf.Clamp01(elapsed / popDur);
                if (_instanceMat != null)
                {
                    _instanceMat.SetColor(EmissionColor, Color.Lerp(_baseEmission * 2.6f, _baseEmission, t));
                }
                if (t >= 1f)
                {
                    if (_instanceMat != null) _instanceMat.SetColor(EmissionColor, _baseEmission);
                    _popping = false;
                }
            }

            // --- Sinusoidal hover bob (summed sines for organic feel) ---
            if (!_popping)
            {
                float bob = bobAmplitude * (0.6f * Mathf.Sin(Time.time * bobSpeed)
                                          + 0.4f * Mathf.Sin(Time.time * bobSpeed * 1.7f));
                transform.position = _spawnPosition + Vector3.up * bob;
            }

            // --- Peeker Threat Lock-On Telegraph & Fire ---
            if (_isPeeker && !_hasPeekerFired)
            {
                if (Camera.main != null)
                {
                    Vector3 lookDir = Camera.main.transform.position - transform.position;
                    if (lookDir.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 12f);
                    }
                }

                float lockProgress = PeekerLockOnProgress;
                // As lock-on approaches 1.0, pulse emissive from red to blinding threat yellow/white
                if (_instanceMat != null)
                {
                    Color warningColor = Color.Lerp(_baseEmission, new Color(1f, 0.9f, 0.1f) * 5.0f, lockProgress * lockProgress);
                    _instanceMat.SetColor(EmissionColor, warningColor);
                }

                if (lockProgress >= 1.0f)
                {
                    _hasPeekerFired = true;
                    OnPeekerFired?.Invoke(this);
                    _isAlive = false;
                    gameObject.SetActive(false);
                    return;
                }
            }

            // --- Lifetime countdown ---
            _remainingLifetime -= Time.deltaTime;
            if (_remainingLifetime <= 0f)
            {
                _isAlive = false;
                OnExpired?.Invoke(this);
                gameObject.SetActive(false);
            }
        }

        public void OnHit(double reactionTimeMs, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (!_isAlive) return;
            _isAlive = false;

            if (explosionVfx != null)
            {
                explosionVfx.transform.position = hitPoint;
                explosionVfx.Play();
            }

            // Per game-feel skill: trauma-based shake is handled by camera controller.
            FixedClutchCameraController.Instance?.TriggerTrauma(0.55f);

            // Flash the drone white for 1 frame before deactivating (barely visible but punchy)
            if (_instanceMat != null)
                _instanceMat.SetColor(EmissionColor, Color.white * 8f);

            OnEliminated?.Invoke(this, reactionTimeMs);

            // Hit-stop: 0.055s freeze (WaitForSecondsRealtime so it works even if timeScale changes)
            StartCoroutine(HitStopRoutine(0.055f));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            Time.timeScale = 0.04f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            // Always restore time scale in case the drone is recycled during hit-stop
            if (Time.timeScale < 0.5f) Time.timeScale = 1f;
            // Reset emissive
            if (_instanceMat != null) _instanceMat.SetColor(EmissionColor, _baseEmission);
        }

        private void OnDestroy()
        {
            if (_instanceMat != null) Destroy(_instanceMat);
        }
    }
}
