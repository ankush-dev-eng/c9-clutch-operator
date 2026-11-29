using UnityEngine;
using UnityEngine.InputSystem;

namespace C9ClutchOperator.Unity
{
    /// <summary>
    /// Fixed-turret camera controller for Cloud9 Clutch Operator booth kiosk.
    /// Eliminates WASD navigation entirely; clamps mouse-look to a focused 110-degree arc.
    ///
    /// Game-feel upgrade (game-feel skill):
    ///   - Trauma-based shake using summed sines (not per-frame random, which buzzes).
    ///   - Shake = trauma^2 so small events barely nudge, large ones punch hard.
    ///   - Decays with Time.unscaledDeltaTime so it keeps decaying during hit-stop.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FixedClutchCameraController : MonoBehaviour
    {
        [Header("Aim Sensitivity & Clamping")]
        [SerializeField] private float mouseSensitivity = 1.8f;
        [SerializeField] private float maxHorizontalAngle = 55f;
        [SerializeField] private float minVerticalAngle = -25f;
        [SerializeField] private float maxVerticalAngle = 35f;

        [Header("Trauma-Based Shake (game-feel skill)")]
        [SerializeField] private float traumaDecay = 1.3f;   // trauma lost per real second
        [SerializeField] private float maxShakeOffset = 0.14f;
        [SerializeField] private float maxShakeRoll = 0.04f;  // radians

        private float _yaw = 0f;
        private float _pitch = 0f;
        private Vector3 _initialLocalPos;

        // Trauma state
        private float _trauma = 0f;
        private float _shakeTime = 0f;

        public static FixedClutchCameraController Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            _initialLocalPos = transform.localPosition;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            // Booth Kiosk: In editor, Escape toggles cursor. In builds, cursor stays locked during gameplay.
#if UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = Cursor.lockState == CursorLockMode.Locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
            }
#endif

            // Auto-relock on click if lost during gameplay
            if (ClutchGameDirector.Instance != null && ClutchGameDirector.Instance.CurrentPhase != GamePhase.Results)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue() * (mouseSensitivity * 0.1f);
                _yaw += delta.x;
                _pitch -= delta.y;

                _yaw = Mathf.Clamp(_yaw, -maxHorizontalAngle, maxHorizontalAngle);
                _pitch = Mathf.Clamp(_pitch, minVerticalAngle, maxVerticalAngle);

                transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }

            // --- Trauma-based shake (game-feel skill: summed sines, unscaled time) ---
            // Decay with unscaled time so it keeps running during hit-stop
            float realDt = Time.unscaledDeltaTime;
            if (_trauma > 0f)
            {
                _trauma = Mathf.Max(0f, _trauma - traumaDecay * realDt);
                _shakeTime += realDt * 30f;

                float shake = _trauma * _trauma; // shake = trauma^2: small events barely move, large ones punch
                // Summed sines at incommensurate rates: smooth organic motion, not a buzz
                float xOffset = maxShakeOffset * shake * (0.6f * Mathf.Sin(_shakeTime * 1.7f) + 0.4f * Mathf.Sin(_shakeTime * 2.9f));
                float yOffset = maxShakeOffset * shake * (0.6f * Mathf.Sin(_shakeTime * 2.3f) + 0.4f * Mathf.Sin(_shakeTime * 1.3f));
                float roll    = maxShakeRoll    * shake * Mathf.Sin(_shakeTime * 1.1f);

                transform.localPosition = _initialLocalPos + new Vector3(xOffset, yOffset, 0f);
                transform.localRotation = Quaternion.Euler(_pitch, _yaw, roll * Mathf.Rad2Deg);

                if (_trauma <= 0f)
                {
                    transform.localPosition = _initialLocalPos;
                    transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
                }
            }
        }

        /// <summary>Add trauma (0-1). Hits ADD; they don't reset. Clamps at 1.</summary>
        public void TriggerTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        /// <summary>Legacy shim for any callers still using the old API.</summary>
        public void TriggerScreenShake(float intensity = 0.15f)
        {
            // Map old "intensity" (0.04-0.18 range) to trauma (0.15-0.70 range)
            TriggerTrauma(intensity * 4f);
        }
    }
}
