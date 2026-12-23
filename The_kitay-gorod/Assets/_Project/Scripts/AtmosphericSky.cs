using UnityEngine;
using UnityEngine.Rendering;

public class AtmosphericSky : MonoBehaviour
{
    public Light sunLight;
    public bool enableCityFog = true;
    public float fogDensity = 0.0045f;

    private Material skyMat;

    private static readonly Color MorningTop = new Color(0.28f, 0.44f, 0.78f);
    private static readonly Color MorningHorizon = new Color(0.95f, 0.74f, 0.68f);

    private static readonly Color DayTop = new Color(0.24f, 0.42f, 0.85f);
    private static readonly Color DayHorizon = new Color(0.76f, 0.80f, 0.92f);

    private static readonly Color SunsetTop = new Color(0.18f, 0.14f, 0.32f);
    private static readonly Color SunsetHorizon = new Color(0.94f, 0.44f, 0.22f);

    private static readonly Color NightTop = new Color(0.03f, 0.04f, 0.09f);
    private static readonly Color NightHorizon = new Color(0.14f, 0.11f, 0.16f);

    void Start()
    {
        if (sunLight == null)
        {
            GameManager gm = FindFirstObjectByType<GameManager>();
            if (gm != null && gm.sunLight != null) sunLight = gm.sunLight;
        }

        BuildProceduralSkybox();
        UpdateSkyForHour(9f);
    }

    void BuildProceduralSkybox()
    {
        Shader sh = Shader.Find("Skybox/Procedural");
        if (sh != null)
        {
            skyMat = new Material(sh);
            skyMat.SetFloat("_SunSize", 0.045f);
            skyMat.SetFloat("_SunSizeConvergence", 6f);
            skyMat.SetFloat("_AtmosphereThickness", 1.15f);
            skyMat.SetFloat("_Exposure", 1.1f);
            RenderSettings.skybox = skyMat;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;

        if (enableCityFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Mathf.Max(fogDensity, .0076f);
        }
    }
    public void UpdateSkyForHour(float hour)
    {
        Color topCol;
        Color horCol;
        Color sunCol;
        float sunIntensity;
        float atmoThickness;
        float exposure;

        if (hour < 12f)
        {
            float t = Mathf.InverseLerp(9f, 12f, hour);
            topCol = Color.Lerp(MorningTop, DayTop, t);
            horCol = Color.Lerp(MorningHorizon, DayHorizon, t);
            sunCol = Color.Lerp(new Color(1f, 0.82f, 0.78f), new Color(1f, 0.95f, 0.95f), t);
            sunIntensity = Mathf.Lerp(1.05f, 1.25f, t);
            atmoThickness = Mathf.Lerp(0.65f, 0.62f, t);
            exposure = 1.15f;
        }
        else if (hour < 17.5f)
        {
            float t = Mathf.InverseLerp(12f, 17.5f, hour);
            topCol = Color.Lerp(DayTop, new Color(0.28f, 0.36f, 0.74f), t);
            horCol = Color.Lerp(DayHorizon, new Color(0.90f, 0.72f, 0.68f), t);
            sunCol = Color.Lerp(new Color(1f, 0.95f, 0.95f), new Color(1f, 0.78f, 0.66f), t);
            sunIntensity = Mathf.Lerp(1.25f, 1.0f, t);
            atmoThickness = Mathf.Lerp(0.62f, 0.75f, t);
            exposure = Mathf.Lerp(1.15f, 1.1f, t);
        }
        else if (hour < 20.5f)
        {
            float t = Mathf.InverseLerp(17.5f, 20.5f, hour);
            topCol = Color.Lerp(new Color(0.28f, 0.36f, 0.74f), SunsetTop, t);
            horCol = Color.Lerp(new Color(0.90f, 0.72f, 0.68f), SunsetHorizon, t);
            sunCol = Color.Lerp(new Color(1f, 0.76f, 0.48f), new Color(0.98f, 0.42f, 0.20f), t);
            sunIntensity = Mathf.Lerp(1.0f, 0.45f, t);
            atmoThickness = Mathf.Lerp(0.75f, 1.15f, t);
            exposure = Mathf.Lerp(1.1f, 0.85f, t);
        }
        else
        {
            float t = Mathf.InverseLerp(20.5f, 22.5f, hour);
            topCol = Color.Lerp(SunsetTop, NightTop, t);
            horCol = Color.Lerp(SunsetHorizon, NightHorizon, t);
            sunCol = Color.Lerp(new Color(0.98f, 0.42f, 0.20f), new Color(0.38f, 0.46f, 0.68f), t);
            sunIntensity = Mathf.Lerp(0.45f, 0.18f, t);
            atmoThickness = Mathf.Lerp(1.15f, 0.55f, t);
            exposure = Mathf.Lerp(0.85f, 0.42f, t);
        }

        if (skyMat != null)
        {
            skyMat.SetColor("_SkyTint", topCol);
            skyMat.SetColor("_GroundColor", Color.Lerp(horCol, new Color(0.08f, 0.07f, 0.09f), 0.55f));
            skyMat.SetFloat("_AtmosphereThickness", atmoThickness);
            skyMat.SetFloat("_Exposure", exposure);
        }

        RenderSettings.ambientSkyColor = Color.Lerp(topCol, Color.white, 0.15f) * Mathf.Clamp(exposure, 0.45f, 1f);
        RenderSettings.ambientEquatorColor = horCol * Mathf.Clamp(exposure * 0.85f, 0.38f, 0.9f);
        RenderSettings.ambientGroundColor = new Color(0.14f, 0.12f, 0.11f);

        if (enableCityFog)
        {
            RenderSettings.fogColor = Color.Lerp(horCol, topCol, 0.25f);
        }

        if (sunLight != null)
        {
            sunLight.color = sunCol;
            sunLight.intensity = sunIntensity;

            // Keep the shadows continuous when the sun gives way to moonlight.
            float sunPitch = hour <= 21f
                ? Mathf.Lerp(22f, 163f, Mathf.InverseLerp(9f, 21f, hour))
                : Mathf.SmoothStep(163f, 142f, Mathf.InverseLerp(21f, 23f, hour));
            sunLight.transform.rotation = Quaternion.Euler(sunPitch, -32f, 0f);
        }

        if (Camera.main != null)
        {
            Camera.main.clearFlags = skyMat != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = horCol;
        }
    }
}
