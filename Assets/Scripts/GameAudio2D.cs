using System.Collections.Generic;
using UnityEngine;

internal enum GameSfx2D
{
    PunchSwing,
    PunchHit,
    KameCharge,
    KameFire,
    RockFall,
    RockImpact,
    MobMeleeSwing,
    MobRangedShot,
    MobDeath,
    BossBeamCharge,
    BossBeamFire,
    Shockwave,
    Stun,
    PlayerDeath
}

internal static class GameAudio2D
{
    private const int SampleRate = 22050;
    private static readonly Dictionary<GameSfx2D, AudioClip> clips = new Dictionary<GameSfx2D, AudioClip>();
    private static AudioSource source;

    public static void Play(GameSfx2D sound, float volume = 1f)
    {
        AudioClip clip;
        if (!clips.TryGetValue(sound, out clip) || clip == null)
        {
            clip = CreateClip(sound);
            clips[sound] = clip;
        }

        AudioSource audioSource = GetSource();
        if (audioSource != null)
            audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private static AudioSource GetSource()
    {
        if (source != null)
            return source;

        GameObject audioObject = new GameObject("GameAudio2D");
        Object.DontDestroyOnLoad(audioObject);
        source = audioObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.priority = 64;
        return source;
    }

    private static AudioClip CreateClip(GameSfx2D sound)
    {
        float duration;
        float startFrequency;
        float endFrequency;
        float toneMix;
        float noiseMix;
        float noiseSmoothing;
        float gain;
        bool swell;

        switch (sound)
        {
            case GameSfx2D.PunchSwing:
                SetProfile(0.18f, 520f, 130f, 0.3f, 0.75f, 0.58f, 0.55f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.PunchHit:
                SetProfile(0.24f, 190f, 48f, 0.55f, 0.85f, 0.18f, 0.75f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.KameCharge:
                SetProfile(0.62f, 120f, 720f, 0.7f, 0.16f, 0.16f, 0.48f, true,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.KameFire:
                SetProfile(0.48f, 960f, 185f, 0.7f, 0.45f, 0.3f, 0.58f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.RockFall:
                SetProfile(0.72f, 280f, 58f, 0.35f, 0.8f, 0.15f, 0.62f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.RockImpact:
                SetProfile(0.5f, 95f, 38f, 0.58f, 0.9f, 0.08f, 0.8f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.MobMeleeSwing:
                SetProfile(0.16f, 680f, 175f, 0.18f, 0.9f, 0.68f, 0.52f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.MobRangedShot:
                SetProfile(0.28f, 360f, 1700f, 0.66f, 0.32f, 0.42f, 0.5f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.MobDeath:
                SetProfile(0.38f, 230f, 62f, 0.38f, 0.78f, 0.12f, 0.65f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.BossBeamCharge:
                SetProfile(0.95f, 150f, 880f, 0.68f, 0.14f, 0.18f, 0.48f, true,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.BossBeamFire:
                SetProfile(0.5f, 1200f, 170f, 0.64f, 0.42f, 0.28f, 0.57f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.Shockwave:
                SetProfile(0.5f, 125f, 35f, 0.58f, 0.88f, 0.08f, 0.78f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.Stun:
                SetProfile(0.34f, 940f, 510f, 0.72f, 0.08f, 0.28f, 0.42f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            case GameSfx2D.PlayerDeath:
                SetProfile(0.9f, 390f, 72f, 0.82f, 0.12f, 0.12f, 0.64f, false,
                    out duration, out startFrequency, out endFrequency, out toneMix, out noiseMix, out noiseSmoothing, out gain, out swell);
                break;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(sound), sound, "No sound profile is defined.");
        }

        int sampleCount = Mathf.CeilToInt(duration * SampleRate);
        float[] samples = new float[sampleCount];
        uint randomState = (uint)sound + 1u;
        randomState *= 0x9E3779B9u;
        float phase = 0f;
        float filteredNoise = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float progress = i / (float)(sampleCount - 1);
            float frequency = Mathf.Lerp(startFrequency, endFrequency, progress);
            phase += 2f * Mathf.PI * frequency / SampleRate;

            randomState ^= randomState << 13;
            randomState ^= randomState >> 17;
            randomState ^= randomState << 5;
            float whiteNoise = (randomState & 0x00FFFFFFu) / 8388607.5f - 1f;
            filteredNoise = Mathf.Lerp(filteredNoise, whiteNoise, noiseSmoothing);

            float tone = Mathf.Sin(phase) + 0.22f * Mathf.Sin(phase * 2f);
            float envelope = swell
                ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(progress * Mathf.PI)), 0.7f)
                : Mathf.Clamp01(progress * 45f) * Mathf.Pow(1f - progress, 1.4f);
            float modulation = 1f + 0.07f * Mathf.Sin(progress * Mathf.PI * 8f);
            samples[i] = Mathf.Clamp((tone * toneMix + filteredNoise * noiseMix) * envelope * gain * modulation, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create($"SFX_{sound}", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static void SetProfile(float durationValue, float startFrequencyValue, float endFrequencyValue,
        float toneMixValue, float noiseMixValue, float noiseSmoothingValue, float gainValue, bool swellValue,
        out float duration, out float startFrequency, out float endFrequency, out float toneMix,
        out float noiseMix, out float noiseSmoothing, out float gain, out bool swell)
    {
        duration = durationValue;
        startFrequency = startFrequencyValue;
        endFrequency = endFrequencyValue;
        toneMix = toneMixValue;
        noiseMix = noiseMixValue;
        noiseSmoothing = noiseSmoothingValue;
        gain = gainValue;
        swell = swellValue;
    }
}
