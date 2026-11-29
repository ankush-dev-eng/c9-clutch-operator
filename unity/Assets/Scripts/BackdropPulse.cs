using UnityEngine;

namespace C9ClutchOperator.Unity
{
    /// <summary>
    /// Animates the arena backdrop sign and neon trims in sync with the player's streak multiplier.
    /// Delivers high-impact spectator feedback readable across the tournament booth.
    /// </summary>
    public class BackdropPulse : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color baseColor = new Color(0f, 0.64f, 0.88f); // Cloud9 Blue
        [SerializeField] private Color clutchGodColor = new Color(0f, 0.95f, 1f); // Neon Cyan

        private Material _instancedMat;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            if (targetRenderer != null)
            {
                _instancedMat = targetRenderer.material;
            }
        }

        private void Update()
        {
            if (_instancedMat == null) return;

            double multiplier = ClutchGameDirector.Instance != null 
                ? ClutchGameDirector.Instance.CurrentMultiplier 
                : 1.0;

            float pulseSpeed = (float)(1.8 + multiplier * 1.5); // Smooth pulse at higher streak
            float sine = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f; // 0.0 to 1.0

            // Calibrated HDR range (1.2x - 2.4x) so bloom maintains gradient falloff and doesn't clip to flat solid color
            float intensity = (float)(1.2f + (multiplier - 1.0) * 0.45f + sine * 0.4f);
            Color activeColor = multiplier >= 2.5 ? Color.Lerp(baseColor, clutchGodColor, sine) : baseColor;

            _instancedMat.SetColor(EmissionColorId, activeColor * intensity);
        }

        private void OnDestroy()
        {
            if (_instancedMat != null)
            {
                Destroy(_instancedMat);
            }
        }
    }
}
