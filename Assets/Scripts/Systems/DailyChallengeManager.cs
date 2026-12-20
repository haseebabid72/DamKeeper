using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace DamKeeper.Systems
{
    [Serializable]
    public class DailyChallengeInfo
    {
        public string dateKey;
        public string title;
        public string weatherSummary;
        public float flowBonusMultiplier = 1.15f;
        public double rewardCoins = 250.0;
        public bool isFromLiveApi;
        public string statusMessage;
    }

    [Serializable]
    internal class OpenMeteoResponse
    {
        public OpenMeteoCurrentWeather current_weather;
    }

    [Serializable]
    internal class OpenMeteoCurrentWeather
    {
        public float temperature;
        public float windspeed;
        public int weathercode;
    }

    /// <summary>
    /// Section 5.3 Online Feature: fetches live Islamabad weather via UnityWebRequest REST API (Open-Meteo, no key needed)
    /// to generate today's Daily River Challenge modifier, with automatic offline deterministic fallback.
    /// </summary>
    public class DailyChallengeManager : MonoBehaviour
    {
        private const string RestEndpoint =
            "https://api.open-meteo.com/v1/forecast?latitude=33.6844&longitude=73.0479&current_weather=true";

        [SerializeField] private float requestTimeoutSeconds = 4f;

        public DailyChallengeInfo CurrentChallenge { get; private set; }
        public bool IsFetching { get; private set; }

        public event Action<DailyChallengeInfo> OnChallengeUpdated;

        private void Awake()
        {
            BuildOfflineFallback("Ready — tap Refresh for live forecast");
        }

        public bool IsClaimedToday()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            return SaveSystem.Data.lastDailyChallengeClaimedUtc == today;
        }

        public void FetchDailyChallenge()
        {
            if (IsFetching) return;
            StartCoroutine(FetchRoutine());
        }

        public double ClaimDailyBonus(GameManager gm)
        {
            if (gm == null || CurrentChallenge == null || IsClaimedToday()) return 0.0;

            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            SaveSystem.Data.lastDailyChallengeClaimedUtc = today;
            gm.AddMetaCoinsOnly(CurrentChallenge.rewardCoins);
            AudioManager.Instance?.PlayAdReward();
            OnChallengeUpdated?.Invoke(CurrentChallenge);
            return CurrentChallenge.rewardCoins;
        }

        private IEnumerator FetchRoutine()
        {
            IsFetching = true;
            if (CurrentChallenge != null)
            {
                CurrentChallenge.statusMessage = "Connecting to river weather station...";
                OnChallengeUpdated?.Invoke(CurrentChallenge);
            }

            using (UnityWebRequest req = UnityWebRequest.Get(RestEndpoint))
            {
                req.timeout = Mathf.CeilToInt(requestTimeoutSeconds);
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        OpenMeteoResponse parsed = JsonUtility.FromJson<OpenMeteoResponse>(req.downloadHandler.text);
                        if (parsed != null && parsed.current_weather != null)
                        {
                            BuildFromLiveWeather(parsed.current_weather);
                            IsFetching = false;
                            OnChallengeUpdated?.Invoke(CurrentChallenge);
                            yield break;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[DailyChallengeManager] Parse fallback: " + ex.Message);
                    }
                }
            }

            // Friendly offline fallback when internet is disabled or unreachable
            BuildOfflineFallback("Offline mode: using today's local river seed (game works offline!).");
            IsFetching = false;
            OnChallengeUpdated?.Invoke(CurrentChallenge);
        }

        private void BuildFromLiveWeather(OpenMeteoCurrentWeather cw)
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            bool rainy = cw.weathercode >= 51;
            float mult = rainy ? 1.30f : 1.15f;
            double reward = rainy ? 400.0 : 250.0;

            CurrentChallenge = new DailyChallengeInfo
            {
                dateKey = today,
                title = rainy ? "Monsoon Rush Challenge" : "Clear Valley Challenge",
                weatherSummary = $"Live Islamabad Weather: {cw.temperature:F1}C, Wind {cw.windspeed:F1} km/h -> River Flow x{mult:F2}",
                flowBonusMultiplier = mult,
                rewardCoins = reward,
                isFromLiveApi = true,
                statusMessage = "Online REST sync active (Open-Meteo API)"
            };
        }

        public void BuildOfflineFallback(string statusMsg)
        {
            DateTime utcNow = DateTime.UtcNow;
            int seed = utcNow.Year * 1000 + utcNow.DayOfYear;
            float mult = 1.10f + (seed % 4) * 0.05f;
            double reward = 200.0 + (seed % 4) * 50.0;

            CurrentChallenge = new DailyChallengeInfo
            {
                dateKey = utcNow.ToString("yyyy-MM-dd"),
                title = "Daily Valley Dispatch",
                weatherSummary = $"Local Date Seed ({utcNow:MMM dd}): River Flow x{mult:F2}",
                flowBonusMultiplier = mult,
                rewardCoins = reward,
                isFromLiveApi = false,
                statusMessage = statusMsg
            };
        }
    }
}
