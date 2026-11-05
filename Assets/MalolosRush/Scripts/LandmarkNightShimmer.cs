using UnityEngine;

/// <summary>
/// 3 Nov (DON): gives the night look a little life. On the NightLights group: the LED outline breathes slowly, the
/// lit windows flicker like candles, and the up-lights drift a few percent. Runs only while the group is active (the
/// showcase), on unscaled time so it still moves during the slow motion and the reading pause. Colours go through a
/// MaterialPropertyBlock, so no material is changed or instanced.
/// </summary>
public class LandmarkNightShimmer : MonoBehaviour
{
    [SerializeField] private string ledName = "LED_Outline";
    [SerializeField] private string windowName = "Window_Glow";
    [SerializeField, Range(0f, 0.3f)] private float ledBreath = 0.12f;
    [SerializeField, Range(0f, 0.4f)] private float windowFlicker = 0.14f;
    [SerializeField, Range(0f, 0.2f)] private float lightDrift = 0.07f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private Renderer led, window;
    private Color ledColor, windowColor;
    private Light[] lights;
    private float[] baseIntensity;
    private MaterialPropertyBlock block;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        var l = transform.Find(ledName); if (l != null) led = l.GetComponent<Renderer>();
        var w = transform.Find(windowName); if (w != null) window = w.GetComponent<Renderer>();
        if (led != null) ledColor = led.sharedMaterial.GetColor(BaseColor);
        if (window != null) windowColor = window.sharedMaterial.GetColor(BaseColor);
        lights = GetComponentsInChildren<Light>(true);
        baseIntensity = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) baseIntensity[i] = lights[i].intensity;
    }

    private void OnDisable()
    {
        if (lights == null) return;
        for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = baseIntensity[i];
        if (led != null) led.SetPropertyBlock(null);
        if (window != null) window.SetPropertyBlock(null);
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        if (led != null)
        {
            float k = 1f - ledBreath * (0.5f + 0.5f * Mathf.Sin(t * 2.1f));
            block.SetColor(BaseColor, ledColor * k);
            led.SetPropertyBlock(block);
        }
        if (window != null)
        {
            float k = 1f - windowFlicker * Mathf.PerlinNoise(t * 1.6f, 0.37f);
            block.SetColor(BaseColor, windowColor * k);
            window.SetPropertyBlock(block);
        }
        for (int i = 0; i < lights.Length; i++)
            lights[i].intensity = baseIntensity[i] * (1f - lightDrift * Mathf.PerlinNoise(t * 0.9f + i * 3.1f, 0.71f));
    }
}
