using UnityEngine;
using DamKeeper.Data;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Smoothly shifts directional sunlight, sky background, ambient light, and 3D rain particles
    /// to match Calm, RainSurge, Drought, GreatFlood, and NightShift states.
    /// </summary>
    public class WeatherAtmosphereController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Light sunLight;
        [SerializeField] private ParticleSystem rainParticles;

        [Header("Sky & Light Palette")]
        [SerializeField] private Color calmSky = new Color(0.58f, 0.83f, 0.98f);
        [SerializeField] private Color stormSky = new Color(0.26f, 0.34f, 0.44f);
        [SerializeField] private Color droughtSky = new Color(0.95f, 0.78f, 0.52f);
        [SerializeField] private Color nightSky = new Color(0.10f, 0.14f, 0.28f);

        [SerializeField] private Color calmSun = new Color(1.0f, 0.96f, 0.86f);
        [SerializeField] private Color stormSun = new Color(0.65f, 0.75f, 0.88f);
        [SerializeField] private Color droughtSun = new Color(1.0f, 0.82f, 0.55f);
        [SerializeField] private Color nightSun = new Color(0.45f, 0.58f, 0.90f);

        [SerializeField] private float blendSpeed = 2.5f;

        public void Configure(GameManager gm, Camera cam, Light sun, ParticleSystem rain)
        {
            gameManager = gm;
            mainCamera = cam;
            sunLight = sun;
            rainParticles = rain;
        }

        private void Update()
        {
            if (gameManager == null) return;

            Color targetSky = calmSky;
            Color targetSun = calmSun;
            float targetIntensity = 1.40f;
            float rainRate = 0f;

            if (gameManager.CurrentState == GameState.Playing)
            {
                if (gameManager.IsNightShiftActive)
                {
                    targetSky = nightSky;
                    targetSun = nightSun;
                    targetIntensity = 0.72f;
                }
                else
                {
                    switch (gameManager.CurrentWeatherPhase)
                    {
                        case WeatherPhaseType.RainSurge:
                            targetSky = stormSky;
                            targetSun = stormSun;
                            targetIntensity = 0.88f;
                            rainRate = 110f;
                            break;
                        case WeatherPhaseType.GreatFlood:
                            targetSky = stormSky * 0.78f;
                            targetSun = stormSun * 0.82f;
                            targetIntensity = 0.72f;
                            rainRate = 210f;
                            break;
                        case WeatherPhaseType.Drought:
                            targetSky = droughtSky;
                            targetSun = droughtSun;
                            targetIntensity = 1.65f;
                            break;
                    }
                }
            }

            float t = Time.unscaledDeltaTime * blendSpeed;
            if (mainCamera != null)
            {
                mainCamera.backgroundColor = Color.Lerp(mainCamera.backgroundColor, targetSky, t);
            }

            Material skyboxMat = RenderSettings.skybox;
            if (skyboxMat != null)
            {
                if (skyboxMat.HasProperty("_HorizonColor"))
                {
                    Color horizonTarget = targetSky;
                    Color topTarget = targetSky * 0.62f;
                    Color lowerTarget = targetSky * 0.88f;
                    skyboxMat.SetColor("_HorizonColor", Color.Lerp(skyboxMat.GetColor("_HorizonColor"), horizonTarget, t));
                    if (skyboxMat.HasProperty("_TopColor"))
                        skyboxMat.SetColor("_TopColor", Color.Lerp(skyboxMat.GetColor("_TopColor"), topTarget, t));
                    if (skyboxMat.HasProperty("_LowerColor"))
                        skyboxMat.SetColor("_LowerColor", Color.Lerp(skyboxMat.GetColor("_LowerColor"), lowerTarget, t));
                }
                else if (skyboxMat.HasProperty("_SkyTint"))
                {
                    Color curTint = skyboxMat.GetColor("_SkyTint");
                    skyboxMat.SetColor("_SkyTint", Color.Lerp(curTint, targetSky * 0.85f, t));
                }

                if (skyboxMat.HasProperty("_Exposure"))
                {
                    float targetExp = gameManager != null && gameManager.IsNightShiftActive ? 0.55f : 1.15f;
                    skyboxMat.SetFloat("_Exposure", Mathf.Lerp(skyboxMat.GetFloat("_Exposure"), targetExp, t));
                }
            }

            if (sunLight != null)
            {
                sunLight.color = Color.Lerp(sunLight.color, targetSun, t);
                sunLight.intensity = Mathf.Lerp(sunLight.intensity, targetIntensity, t);
            }

            RenderSettings.fogColor = mainCamera != null ? mainCamera.backgroundColor : targetSky;

            if (rainParticles != null)
            {
                var emission = rainParticles.emission;
                emission.rateOverTime = rainRate;
                if (rainRate > 0f && !rainParticles.isPlaying) rainParticles.Play();
                else if (rainRate <= 0f && rainParticles.isPlaying) rainParticles.Stop();
            }
        }
    }
}
