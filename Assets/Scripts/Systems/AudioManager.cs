using UnityEngine;
using UnityEngine.Audio;
using DamKeeper.Systems;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Manages background music, procedural sound effects, and AudioMixer volume control.
    /// All volumes persist through SaveSystem and apply cleanly in dB to Master/Music/SFX mixer groups.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicMixerGroup;
        [SerializeField] private AudioMixerGroup sfxMixerGroup;

        [Header("Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        private AudioClip _bgmLoop;
        private AudioClip _coinClip;
        private AudioClip _buildClip;
        private AudioClip _upgradeClip;
        private AudioClip _gateClip;
        private AudioClip _alarmClip;
        private AudioClip _reservoirClip;
        private AudioClip _clickClip;
        private AudioClip _winClip;
        private AudioClip _failClip;
        private AudioClip _adRewardClip;

        private float _gateTickCooldown;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureAudioSources();
            GenerateAllClips();
            ApplySavedVolumes();
            StartMusic();
        }

        public void Configure(AudioMixer mixer, AudioMixerGroup musicGroup, AudioMixerGroup sfxGroup, AudioSource musicSrc, AudioSource sfxSrc)
        {
            audioMixer = mixer;
            musicMixerGroup = musicGroup;
            sfxMixerGroup = sfxGroup;
            musicSource = musicSrc;
            sfxSource = sfxSrc;
            EnsureAudioSources();
            ApplySavedVolumes();
        }

        private void EnsureAudioSources()
        {
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
            }
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            if (musicMixerGroup != null) musicSource.outputAudioMixerGroup = musicMixerGroup;

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            if (sfxMixerGroup != null) sfxSource.outputAudioMixerGroup = sfxMixerGroup;
        }

        public void StartMusic()
        {
            if (musicSource == null || _bgmLoop == null) return;
            if (musicSource.clip != _bgmLoop) musicSource.clip = _bgmLoop;
            if (!musicSource.isPlaying) musicSource.Play();
        }

        public void ApplySavedVolumes()
        {
            var data = SaveSystem.Data;
            SetMasterVolume(data.masterVolume, save: false);
            SetMusicVolume(data.musicVolume, save: false);
            SetSFXVolume(data.sfxVolume, save: false);
        }

        public void SetMasterVolume(float linear01, bool save = true)
        {
            float clamped = Mathf.Clamp(linear01, 0.0001f, 1f);
            SaveSystem.Data.masterVolume = clamped;
            SetMixerParam("MasterVol", clamped);
            if (save) SaveSystem.Save();
        }

        public void SetMusicVolume(float linear01, bool save = true)
        {
            float clamped = Mathf.Clamp(linear01, 0.0001f, 1f);
            SaveSystem.Data.musicVolume = clamped;
            if (audioMixer != null) SetMixerParam("MusicVol", clamped);
            if (musicSource != null) musicSource.volume = clamped * 0.45f;
            if (save) SaveSystem.Save();
        }

        public void SetSFXVolume(float linear01, bool save = true)
        {
            float clamped = Mathf.Clamp(linear01, 0.0001f, 1f);
            SaveSystem.Data.sfxVolume = clamped;
            if (audioMixer != null) SetMixerParam("SFXVol", clamped);
            if (sfxSource != null) sfxSource.volume = clamped;
            if (save) SaveSystem.Save();
        }

        private void SetMixerParam(string paramName, float linear01)
        {
            if (audioMixer == null) return;
            float dB = Mathf.Log10(Mathf.Clamp(linear01, 0.0001f, 1f)) * 20f;
            audioMixer.SetFloat(paramName, dB);
        }

        private void Update()
        {
            if (_gateTickCooldown > 0f) _gateTickCooldown -= Time.unscaledDeltaTime;
        }

        public void PlayCoin() => PlayOneShot(_coinClip, 0.55f);
        public void PlayBuild() => PlayOneShot(_buildClip, 0.7f);
        public void PlayUpgrade() => PlayOneShot(_upgradeClip, 0.75f);
        public void PlayAlarm() => PlayOneShot(_alarmClip, 0.85f);
        public void PlayReservoir() => PlayOneShot(_reservoirClip, 0.6f);
        public void PlayButtonClick() => PlayOneShot(_clickClip, 0.45f);
        public void PlayWin() => PlayOneShot(_winClip, 0.8f);
        public void PlayFail() => PlayOneShot(_failClip, 0.8f);
        public void PlayAdReward() => PlayOneShot(_adRewardClip, 0.85f);

        public void PlayGateTick()
        {
            if (_gateTickCooldown > 0f) return;
            _gateTickCooldown = 0.08f;
            PlayOneShot(_gateClip, 0.28f);
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, volume);
        }

        private void GenerateAllClips()
        {
            _bgmLoop = CreateCalmRiverMusicLoop();
            _coinClip = CreateToneClip("SFX_Coin", 880f, 1320f, 0.14f);
            _buildClip = CreateToneClip("SFX_Build", 210f, 430f, 0.18f);
            _upgradeClip = CreateArpeggioClip("SFX_Upgrade", new[] { 523.25f, 659.25f, 783.99f }, 0.24f);
            _gateClip = CreateToneClip("SFX_Gate", 360f, 410f, 0.05f);
            _alarmClip = CreateToneClip("SFX_Alarm", 440f, 175f, 0.35f);
            _reservoirClip = CreateToneClip("SFX_Reservoir", 300f, 520f, 0.16f);
            _clickClip = CreateToneClip("SFX_Click", 620f, 740f, 0.06f);
            _winClip = CreateArpeggioClip("SFX_Win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.55f);
            _failClip = CreateArpeggioClip("SFX_Fail", new[] { 349.23f, 293.66f, 220f }, 0.45f);
            _adRewardClip = CreateArpeggioClip("SFX_AdReward", new[] { 587.33f, 739.99f, 880f, 1174.66f }, 0.45f);
        }

        private static AudioClip CreateCalmRiverMusicLoop()
        {
            const int sampleRate = 22050;
            const float duration = 8.0f;
            int totalSamples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[totalSamples];

            // Gentle pentatonic river valley chords (Cmaj7 -> Am7 -> Fmaj7 -> G6)
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                new[] { 220.00f, 261.63f, 329.63f, 392.00f },
                new[] { 174.61f, 220.00f, 261.63f, 329.63f },
                new[] { 196.00f, 246.94f, 293.66f, 329.63f }
            };

            float[] melody = { 523.25f, 659.25f, 587.33f, 783.99f, 659.25f, 523.25f, 440f, 587.33f };
            int chordSamples = totalSamples / chords.Length;
            int noteSamples = totalSamples / melody.Length;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                int cIdx = Mathf.Min(chords.Length - 1, i / chordSamples);
                float cLocal = (float)(i % chordSamples) / chordSamples;
                float padEnv = Mathf.Sin(cLocal * Mathf.PI);

                float padSum = 0f;
                for (int n = 0; n < chords[cIdx].Length; n++)
                {
                    padSum += Mathf.Sin(2f * Mathf.PI * chords[cIdx][n] * t);
                }
                padSum = (padSum / 4f) * padEnv * 0.14f;

                int mIdx = Mathf.Min(melody.Length - 1, i / noteSamples);
                float mLocal = (float)(i % noteSamples) / noteSamples;
                float mEnv = Mathf.Clamp01(mLocal * 15f) * Mathf.Exp(-mLocal * 3.5f);
                float pluck = Mathf.Sin(2f * Mathf.PI * melody[mIdx] * t) * mEnv * 0.12f;

                data[i] = Mathf.Clamp(padSum + pluck, -0.5f, 0.5f);
            }

            AudioClip clip = AudioClip.Create("BGM_RiverValley", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateToneClip(string name, float startFreq, float endFreq, float duration)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = (1f - t) * Mathf.Clamp01(t * 25f);
                data[i] = Mathf.Sin(phase) * env * 0.35f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] freqs, float totalDuration)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * totalDuration));
            float[] data = new float[samples];
            int stepSamples = Mathf.Max(1, samples / freqs.Length);
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                int noteIdx = Mathf.Min(freqs.Length - 1, i / stepSamples);
                float localT = (float)(i % stepSamples) / stepSamples;
                phase += 2f * Mathf.PI * freqs[noteIdx] / sampleRate;
                float env = (1f - localT * 0.7f) * Mathf.Clamp01(localT * 30f);
                data[i] = Mathf.Sin(phase) * env * 0.35f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
