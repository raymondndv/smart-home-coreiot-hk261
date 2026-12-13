using UnityEngine;
using SmartHome24.Core;

namespace SmartHome24.Scene3D
{
    /// <summary>
    /// Attached to every interactive 3D appliance in the 6-room apartment (18 devices total).
    /// Handles emissive glow, PointLights, spinning fan blades, AC cool-air ribbons,
    /// PWM stove glow (0..9), oven glow, fridge temperature alert, and tap highlight pulse.
    /// </summary>
    public class Device3DItem : MonoBehaviour
    {
        public DeviceDescriptor Descriptor;
        public Renderer[] GlowRenderers;
        public Light DeviceLight;
        public Transform FanSpinner;
        public Transform[] AcAirRibbons;
        public TextMesh FloatingBadge;

        public Color OnEmissionColor = new Color(1.0f, 0.96f, 0.85f);
        public Color OffBaseColor = new Color(0.22f, 0.25f, 0.30f);
        public Color OnBaseColor = new Color(0.95f, 0.98f, 1.0f);
        public float MaxLightIntensity = 2.6f;

        private bool _isOn;
        private int _levelValue;
        private float _fanSpeed;
        private float _pulseTimer;
        private Vector3 _baseScale;
        private bool _fridgeHot;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        public void TriggerTapPulse()
        {
            _pulseTimer = 0.25f;
        }

        public void ApplyState(SmartHomeState state)
        {
            if (Descriptor == null || state == null) return;

            if (Descriptor.Kind == DeviceKind.StoveLevel)
            {
                _levelValue = Mathf.Clamp(state.GetAttr("kitchen_stove_level", 0), 0, 9);
                _isOn = _levelValue > 0;
                float t = _levelValue / 9.0f;
                Color stoveCol = Color.Lerp(new Color(0.12f, 0.12f, 0.14f), new Color(1.0f, 0.24f, 0.05f), t);
                Color emitCol = new Color(1.0f, 0.28f, 0.05f) * (t * 2.4f);
                SetRenderers(stoveCol, emitCol, _isOn);
                if (DeviceLight != null)
                {
                    DeviceLight.enabled = _isOn;
                    DeviceLight.intensity = t * MaxLightIntensity;
                }
                if (FloatingBadge != null)
                {
                    FloatingBadge.text = _isOn ? $"BẾP MỨC {_levelValue}/9" : "BẾP TẮT";
                    FloatingBadge.color = _isOn ? new Color(1f, 0.5f, 0.25f) : new Color(0.75f, 0.8f, 0.88f);
                }
                return;
            }

            _isOn = state.GetAttr(Descriptor.AttrKey, 0) == 1;
            _fridgeHot = (Descriptor.AttrKey == "kitchen_fridge" && state.FridgeTemp > 8);

            Color baseCol = _isOn ? OnBaseColor : OffBaseColor;
            Color em = _isOn ? OnEmissionColor * 1.4f : Color.black;
            if (_fridgeHot)
            {
                baseCol = new Color(0.95f, 0.25f, 0.25f);
                em = new Color(1f, 0.15f, 0.15f) * 1.5f;
            }
            SetRenderers(baseCol, em, _isOn || _fridgeHot);

            if (DeviceLight != null)
            {
                DeviceLight.enabled = _isOn;
                DeviceLight.intensity = _isOn ? MaxLightIntensity : 0f;
            }

            if (AcAirRibbons != null)
            {
                foreach (var r in AcAirRibbons)
                {
                    if (r != null) r.gameObject.SetActive(_isOn);
                }
            }

            if (FloatingBadge != null)
            {
                if (Descriptor.Kind == DeviceKind.AcPower)
                {
                    int sp = state.GetAttr(Descriptor.SetpointAttr, 25);
                    FloatingBadge.text = _isOn ? $"AC ON • {sp}°C" : $"AC OFF ({sp}°C)";
                    FloatingBadge.color = _isOn ? new Color(0.45f, 0.88f, 1f) : new Color(0.72f, 0.78f, 0.86f);
                }
                else if (Descriptor.Kind == DeviceKind.OvenPower)
                {
                    int sp = state.GetAttr(Descriptor.SetpointAttr, 180);
                    FloatingBadge.text = _isOn ? $"LÒ ON • {sp}°C" : $"LÒ OFF ({sp}°C)";
                    FloatingBadge.color = _isOn ? new Color(1f, 0.68f, 0.25f) : new Color(0.72f, 0.78f, 0.86f);
                }
                else if (Descriptor.AttrKey == "kitchen_fridge")
                {
                    FloatingBadge.text = _fridgeHot ? $"TỦ LẠNH NÓNG {state.FridgeTemp}°C!" : $"TỦ LẠNH {state.FridgeTemp}°C";
                    FloatingBadge.color = _fridgeHot ? new Color(1f, 0.35f, 0.35f) : new Color(0.45f, 0.95f, 0.65f);
                }
            }
        }

        private void SetRenderers(Color baseCol, Color emissionCol, bool enableEmission)
        {
            if (GlowRenderers == null) return;
            foreach (var r in GlowRenderers)
            {
                if (r == null) continue;
                var mat = r.material;
                if (mat == null) continue;
                if (mat.HasProperty("_Color")) mat.color = baseCol;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
                if (mat.HasProperty("_EmissionColor"))
                {
                    if (enableEmission) mat.EnableKeyword("_EMISSION");
                    else mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emissionCol);
                }
            }
        }

        private void Update()
        {
            // Smooth ceiling fan rotation
            if (FanSpinner != null)
            {
                float targetSpeed = _isOn ? 460f : 0f;
                _fanSpeed = Mathf.MoveTowards(_fanSpeed, targetSpeed, 520f * Time.deltaTime);
                if (_fanSpeed > 0.5f)
                {
                    FanSpinner.Rotate(Vector3.up, _fanSpeed * Time.deltaTime, Space.Self);
                }
            }

            // Gentle AC cool-air ribbon wave
            if (AcAirRibbons != null && _isOn)
            {
                for (int i = 0; i < AcAirRibbons.Length; i++)
                {
                    var r = AcAirRibbons[i];
                    if (r == null) continue;
                    float wave = Mathf.Sin(Time.time * 4.5f + i * 1.1f) * 0.06f;
                    var lp = r.localPosition;
                    lp.y = -0.35f - ((Time.time * 0.45f + i * 0.25f) % 0.55f);
                    lp.z = 0.22f + wave;
                    r.localPosition = lp;
                }
            }

            // Fridge high-temperature pulse alert (Rule R3)
            if (_fridgeHot && GlowRenderers != null)
            {
                float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 7f);
                SetRenderers(new Color(0.95f, 0.2f, 0.2f), new Color(1f, 0.1f, 0.1f) * (2f * pulse), true);
            }

            // Tap feedback bounce
            if (_pulseTimer > 0f)
            {
                _pulseTimer -= Time.deltaTime;
                float s = 1f + Mathf.Sin(Mathf.Clamp01(_pulseTimer / 0.25f) * Mathf.PI) * 0.12f;
                transform.localScale = _baseScale * s;
                if (_pulseTimer <= 0f) transform.localScale = _baseScale;
            }

            // Billboard floating badge toward active camera
            if (FloatingBadge != null && Camera.main != null)
            {
                FloatingBadge.transform.rotation = Camera.main.transform.rotation;
            }
        }
    }
}
