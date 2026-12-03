using System.Collections.Generic;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Jelly
{
    /// <summary>
    /// 44.1 kHz Multi-Layered Organic Audio Synthesizer, Dynamic Groove Loop & Native Mobile Haptics Engine.
    /// Zero external audio asset dependencies; responds live to SoundEnabled, MusicEnabled, VibrationEnabled & FeverMode.
    /// </summary>
    public class JellyAudioAndHaptics : MonoBehaviour
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void AudioServicesPlaySystemSound(uint inSystemSoundID);
#endif

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private bool _musicPaused;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        // Pentatonic scale ratios (C5, D5, E5, G5, A5, C6, D6, E6) for addictive ascending Perfect Fit chimes
        private static readonly float[] PentatonicRatios =
        {
            1.000f, 1.122f, 1.260f, 1.498f, 1.682f, 2.000f, 2.245f, 2.520f
        };

        private void Awake()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
            _musicSource.loop = true;
            _musicSource.volume = 0.26f;

            BuildProceduralClips();
        }

        private void OnDestroy()
        {
            if (_sfxSource != null) _sfxSource.Stop();
            if (_musicSource != null) _musicSource.Stop();
            foreach (var clip in _clips.Values) if (clip != null) Destroy(clip);
            _clips.Clear();
        }

        private void BuildProceduralClips()
        {
            _clips["pickup"] = CreateBubblePopClip("sfx_pickup", 480f, 960f, 0.13f, 0.42f);
            _clips["shrink"] = CreateBubblePopClip("sfx_shrink", 740f, 390f, 0.13f, 0.36f);
            _clips["split"] = CreateBubblePopClip("sfx_split", 340f, 780f, 0.16f, 0.42f);
            _clips["squeeze"] = CreateBubblePopClip("sfx_squeeze", 310f, 840f, 0.17f, 0.44f);
            _clips["perfect"] = CreateMarimbaChimeClip("sfx_perfect", 523.25f, 0.24f, 0.52f);
            _clips["slingshot"] = CreateBubblePopClip("sfx_slingshot", 280f, 1120f, 0.19f, 0.40f);
            _clips["fever"] = CreateFeverIgniteClip("sfx_fever");
            _clips["smash"] = CreateCrystalShatterClip("sfx_smash", 0.28f, 0.50f);
            _clips["thud"] = CreateSoftJellyGrazeClip("sfx_thud", 0.20f, 0.46f);
            _clips["slice"] = CreateMarimbaChimeClip("sfx_slice", 659.25f, 0.11f, 0.42f);
            _clips["win"] = CreateFanfareClip("sfx_win");
            _clips["bgm"] = CreateTropicalMarimbaLoopClip("bgm_tropical_loop");

            _musicSource.clip = _clips["bgm"];
        }

        public void UpdateMusicLoop(bool musicEnabled, bool isPlaying, bool isFever)
        {
            if (_musicSource == null || _musicSource.clip == null) return;
            if (!musicEnabled || !isPlaying)
            {
                if (_musicSource.isPlaying) { _musicSource.Pause(); _musicPaused = true; }
                return;
            }

            if (!_musicSource.isPlaying)
            {
                if (_musicPaused) { _musicSource.UnPause(); _musicPaused = false; }
                else _musicSource.Play();
            }
            float targetPitch = isFever ? 1.12f : 1.00f;
            float targetVol = isFever ? 0.32f : 0.24f;
            _musicSource.pitch = Mathf.Lerp(_musicSource.pitch, targetPitch, Time.unscaledDeltaTime * 5f);
            _musicSource.volume = Mathf.Lerp(_musicSource.volume, targetVol, Time.unscaledDeltaTime * 5f);
        }

        public void PlayPickup(bool soundOn, bool hapticOn, int comboCount, bool isShrink = false)
        {
            if (soundOn && _sfxSource != null)
            {
                string key = isShrink ? "shrink" : "pickup";
                if (_clips.TryGetValue(key, out AudioClip clip))
                {
                    int idx = Mathf.Clamp(comboCount, 0, PentatonicRatios.Length - 1);
                    _sfxSource.pitch = isShrink ? 0.96f : PentatonicRatios[idx] * 0.95f;
                    _sfxSource.PlayOneShot(clip, 0.74f);
                }
            }
            TriggerLightHaptic(hapticOn);
        }

        public void PlaySplitMerge(bool soundOn, bool hapticOn)
        {
            if (soundOn && _sfxSource != null && _clips.TryGetValue("split", out AudioClip clip))
            {
                _sfxSource.pitch = Random.Range(0.96f, 1.06f);
                _sfxSource.PlayOneShot(clip, 0.78f);
            }
            TriggerLightHaptic(hapticOn);
        }

        public void PlayGateSqueeze(bool soundOn, bool hapticOn, int comboCount)
        {
            if (soundOn && _sfxSource != null && _clips.TryGetValue("squeeze", out AudioClip clip))
            {
                int idx = Mathf.Clamp(comboCount, 0, PentatonicRatios.Length - 1);
                _sfxSource.pitch = PentatonicRatios[idx];
                _sfxSource.PlayOneShot(clip, 0.78f);
            }
            TriggerLightHaptic(hapticOn);
        }

        public void PlayPerfectFitAndSlingshot(bool soundOn, bool hapticOn, int perfectStreak)
        {
            if (soundOn && _sfxSource != null)
            {
                int idx = Mathf.Clamp(perfectStreak - 1, 0, PentatonicRatios.Length - 1);
                if (_clips.TryGetValue("perfect", out AudioClip chime))
                {
                    _sfxSource.pitch = PentatonicRatios[idx];
                    _sfxSource.PlayOneShot(chime, 0.88f);
                }
                if (_clips.TryGetValue("slingshot", out AudioClip pop))
                {
                    _sfxSource.PlayOneShot(pop, 0.52f);
                }
            }
            TriggerMediumHaptic(hapticOn);
        }

        public void PlayFeverIgnite(bool soundOn, bool hapticOn)
        {
            if (soundOn && _sfxSource != null && _clips.TryGetValue("fever", out AudioClip clip))
            {
                _sfxSource.pitch = 1f;
                _sfxSource.PlayOneShot(clip, 0.92f);
            }
            TriggerHeavyHaptic(hapticOn);
        }

        public void PlayCrystalSmash(bool soundOn, bool hapticOn)
        {
            if (soundOn && _sfxSource != null && _clips.TryGetValue("smash", out AudioClip clip))
            {
                _sfxSource.pitch = Random.Range(0.96f, 1.10f);
                _sfxSource.PlayOneShot(clip, 0.92f);
            }
            TriggerHeavyHaptic(hapticOn);
        }

        public void PlayWallThud(bool soundOn, bool hapticOn)
        {
            if (soundOn && _sfxSource != null && _clips.TryGetValue("thud", out AudioClip clip))
            {
                _sfxSource.pitch = 1f;
                _sfxSource.PlayOneShot(clip, 0.85f);
            }
            TriggerHeavyHaptic(hapticOn);
        }

        public void PlayAsmrSliceStep(bool soundOn, bool hapticOn, int sliceIndex)
        {
            if (soundOn && _sfxSource != null && _clips.TryGetValue("slice", out AudioClip clip))
            {
                int idx = Mathf.Clamp(sliceIndex, 0, PentatonicRatios.Length - 1);
                _sfxSource.pitch = PentatonicRatios[idx];
                _sfxSource.PlayOneShot(clip, 0.82f);
            }
            TriggerLightHaptic(hapticOn);
        }

        public void PlayLevelWin(bool soundOn, bool hapticOn)
        {
            if (soundOn && _sfxSource != null && _clips.TryGetValue("win", out AudioClip clip))
            {
                _sfxSource.pitch = 1f;
                _sfxSource.PlayOneShot(clip, 0.88f);
            }
            TriggerMediumHaptic(hapticOn);
        }

        private static void TriggerLightHaptic(bool enabled)
        {
            if (!enabled) return;
            TriggerNativeOneShotHaptic(12, 52, 1519);
        }

        private static void TriggerMediumHaptic(bool enabled)
        {
            if (!enabled) return;
            TriggerNativeOneShotHaptic(22, 115, 1520);
        }

        private static void TriggerHeavyHaptic(bool enabled)
        {
            if (!enabled) return;
            TriggerNativeOneShotHaptic(38, 190, 1521);
        }

        private static void TriggerNativeOneShotHaptic(long milliseconds, int amplitude, uint iosSoundId)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdkInt = version.GetStatic<int>("SDK_INT");
                        if (sdkInt >= 26)
                        {
                            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, Mathf.Clamp(amplitude, 1, 255)))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                        else
                        {
                            vibrator.Call("vibrate", milliseconds);
                        }
                    }
                }
            }
            catch
            {
                // Ignore on unsupported devices
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                // 1519 = Peek (Light), 1520 = Pop (Medium), 1521 = Nope/Burst (Heavy) on Taptic Engine devices
                AudioServicesPlaySystemSound(iosSoundId);
            }
            catch
            {
                if (milliseconds >= 30) Handheld.Vibrate();
            }
#endif
        }

        private static AudioClip CreateBubblePopClip(string name, float startHz, float endHz, float dur, float amp)
        {
            const int sr = 44100;
            int len = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            var data = new float[len];
            float p1 = 0f, p2 = 0f, pSub = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float bend = 1f - Mathf.Pow(1f - t, 2.6f);
                float freq = Mathf.Lerp(startHz, endHz, bend);
                // Subtle wet vibrato wobble
                freq *= 1f + Mathf.Sin(t * Mathf.PI * 10f) * 0.025f * (1f - t);

                p1 += (2f * Mathf.PI * freq) / sr;
                p2 += (2f * Mathf.PI * freq * 2.42f) / sr;
                pSub += (2f * Mathf.PI * freq * 0.5f) / sr;

                float attack = Mathf.Clamp01(t * 24f);
                float decay = Mathf.Pow(1f - t, 1.65f);
                float env = attack * decay;

                float body = Mathf.Sin(p1) * 0.72f + Mathf.Sin(p2) * 0.20f * (1f - t) + Mathf.Sin(pSub) * 0.18f;
                data[i] = body * env * amp;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateMarimbaChimeClip(string name, float baseHz, float dur, float amp)
        {
            const int sr = 44100;
            int len = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            var data = new float[len];
            float p1 = 0f, p4 = 0f, pOct = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                p1 += (2f * Mathf.PI * baseHz) / sr;
                p4 += (2f * Mathf.PI * baseHz * 3.98f) / sr; // Warm marimba 4th harmonic
                pOct += (2f * Mathf.PI * baseHz * 2.0f) / sr;

                float attack = Mathf.Clamp01(t * 45f);
                float envMain = attack * Mathf.Exp(-t * 7.5f);
                float envWood = attack * Mathf.Exp(-t * 24f);

                float sample = Mathf.Sin(p1) * envMain * 0.72f +
                               Mathf.Sin(p4) * envWood * 0.28f +
                               Mathf.Sin(pOct) * envMain * 0.18f;
                data[i] = sample * amp;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCrystalShatterClip(string name, float dur, float amp)
        {
            const int sr = 44100;
            int len = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            var data = new float[len];
            float pSub = 0f, pChimeA = 0f, pChimeB = 0f, pChimeC = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float subFreq = Mathf.Lerp(175f, 48f, Mathf.Pow(t, 0.55f));
                pSub += (2f * Mathf.PI * subFreq) / sr;
                pChimeA += (2f * Mathf.PI * 1760f) / sr;
                pChimeB += (2f * Mathf.PI * 2637f) / sr;
                pChimeC += (2f * Mathf.PI * 3520f) / sr;

                float burstEnv = Mathf.Exp(-t * 11f);
                float sparkleGate = 0.55f + 0.45f * Mathf.Sin(t * 95f);
                float noise = (Mathf.PerlinNoise(i * 0.42f, 0.3f) * 2f - 1f) * Mathf.Exp(-t * 16f) * 0.38f;
                float sub = Mathf.Sin(pSub) * Mathf.Exp(-t * 8.5f) * 0.52f;
                float chimes = (Mathf.Sin(pChimeA) + Mathf.Sin(pChimeB) * 0.8f + Mathf.Sin(pChimeC) * 0.6f) * 0.22f * burstEnv * sparkleGate;

                data[i] = Mathf.Clamp((sub + noise + chimes) * amp, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSoftJellyGrazeClip(string name, float dur, float amp)
        {
            const int sr = 44100;
            int len = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            var data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(195f, 74f, Mathf.Pow(t, 0.65f)) + Mathf.Sin(t * 42f) * 18f * (1f - t);
                phase += (2f * Mathf.PI * freq) / sr;
                float env = Mathf.Clamp01(t * 32f) * Mathf.Exp(-t * 8.2f);
                data[i] = Mathf.Sin(phase) * env * amp;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFeverIgniteClip(string name)
        {
            const int sr = 44100;
            const float dur = 0.48f;
            int len = Mathf.RoundToInt(sr * dur);
            var data = new float[len];
            float[] chord = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                int idx = Mathf.Clamp(Mathf.FloorToInt(t * chord.Length), 0, chord.Length - 1);
                float localT = (t * chord.Length) - idx;
                float env = Mathf.Sin(localT * Mathf.PI) * 0.85f + 0.15f * (1f - t);
                phase += (2f * Mathf.PI * chord[idx]) / sr;
                float shimmer = Mathf.Sin(phase * 2f) * 0.25f;
                data[i] = (Mathf.Sin(phase) * 0.75f + shimmer) * env * 0.45f;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFanfareClip(string name)
        {
            const int sr = 44100;
            const float dur = 0.62f;
            int len = Mathf.RoundToInt(sr * dur);
            var data = new float[len];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                int noteIdx = Mathf.Clamp(Mathf.FloorToInt(t * notes.Length), 0, notes.Length - 1);
                float localT = (t * notes.Length) - noteIdx;
                float env = Mathf.Clamp01(localT * 12f) * Mathf.Exp(-localT * 2.4f);
                p1 += (2f * Mathf.PI * notes[noteIdx]) / sr;
                p2 += (2f * Mathf.PI * notes[noteIdx] * 2f) / sr;
                data[i] = (Mathf.Sin(p1) * 0.78f + Mathf.Sin(p2) * 0.22f) * env * 0.44f;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTropicalMarimbaLoopClip(string name)
        {
            // Seamless 16-step (3.20s @ 150 eighth-notes/min) warm sunny tropical marimba + soft bass loop
            const int sr = 44100;
            const int steps = 16;
            const float stepDur = 0.20f;
            const float totalDur = steps * stepDur;
            int len = Mathf.RoundToInt(sr * totalDur);
            var data = new float[len];

            float[] melodyHz =
            {
                523.25f, 0f, 659.25f, 783.99f, 659.25f, 0f, 880.00f, 783.99f,
                587.33f, 0f, 659.25f, 783.99f, 1046.50f, 880.00f, 783.99f, 659.25f
            };
            float[] bassHz =
            {
                130.81f, 0f, 0f, 130.81f, 174.61f, 0f, 174.61f, 0f,
                196.00f, 0f, 0f, 196.00f, 164.81f, 0f, 196.00f, 0f
            };

            float pMel = 0f, pHarm = 0f, pBass = 0f;
            for (int i = 0; i < len; i++)
            {
                float timeSec = i / (float)sr;
                int step = Mathf.Clamp(Mathf.FloorToInt(timeSec / stepDur), 0, steps - 1);
                float localT = (timeSec - step * stepDur) / stepDur;

                float sample = 0f;
                float mHz = melodyHz[step];
                if (mHz > 1f)
                {
                    pMel += (2f * Mathf.PI * mHz) / sr;
                    pHarm += (2f * Mathf.PI * mHz * 3.99f) / sr;
                    float env = Mathf.Clamp01(localT * 28f) * Mathf.Exp(-localT * 4.8f);
                    sample += (Mathf.Sin(pMel) * 0.76f + Mathf.Sin(pHarm) * 0.20f * Mathf.Exp(-localT * 10f)) * env * 0.34f;
                }

                float bHz = bassHz[step];
                if (bHz > 1f)
                {
                    pBass += (2f * Mathf.PI * bHz) / sr;
                    float bEnv = Mathf.Clamp01(localT * 20f) * Mathf.Exp(-localT * 3.2f);
                    sample += Mathf.Sin(pBass) * bEnv * 0.30f;
                }

                // Soft off-beat shaker pulse
                if (step % 2 == 1)
                {
                    float shEnv = Mathf.Exp(-localT * 16f);
                    float noise = (Mathf.PerlinNoise(i * 0.65f, 0.5f) * 2f - 1f);
                    sample += noise * shEnv * 0.05f;
                }

                data[i] = Mathf.Clamp(sample, -0.8f, 0.8f);
            }

            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
