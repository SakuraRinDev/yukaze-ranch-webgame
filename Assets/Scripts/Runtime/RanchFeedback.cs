using System.Runtime.InteropServices;
using UnityEngine;

namespace YukazeRanch
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class RanchFeedback : MonoBehaviour
    {
        private static RanchFeedback instance;

        private AudioSource audioSource;
        private AudioClip pickupClip;
        private AudioClip taskClip;
        private AudioClip dashClip;
        private AudioClip winClip;

        private void Awake()
        {
            instance = this;
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 0.28f;
            pickupClip = CreateTone("Sun Drop", 740f, 0.12f, 0.24f);
            taskClip = CreateTone("Task Complete", 520f, 0.18f, 0.30f);
            dashClip = CreateTone("Dash", 180f, 0.09f, 0.14f);
            winClip = CreateTone("Day Complete", 660f, 0.42f, 0.32f);
        }

        public static void PlayPickup()
        {
            instance?.Play(instance.pickupClip, 1.12f, 16);
        }

        public static void PlayTask(int flow)
        {
            instance?.Play(instance.taskClip, 1f + Mathf.Min(6, flow - 1) * 0.055f, 24);
        }

        public static void PlayDash()
        {
            instance?.Play(instance.dashClip, 1f, 10);
        }

        public static void PlayWin()
        {
            instance?.Play(instance.winClip, 1f, 40);
        }

        private void Play(AudioClip clip, float pitch, int vibrationMs)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.pitch = pitch;
                audioSource.PlayOneShot(clip);
            }
            Vibrate(vibrationMs);
        }

        private static AudioClip CreateTone(string name, float frequency, float duration, float volume)
        {
            const int sampleRate = 22050;
            var sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            for (var index = 0; index < sampleCount; index++)
            {
                var time = index / (float)sampleRate;
                var envelope = Mathf.Sin(Mathf.PI * index / Mathf.Max(1, sampleCount - 1));
                var fundamental = Mathf.Sin(time * frequency * Mathf.PI * 2f);
                var overtone = Mathf.Sin(time * frequency * 2f * Mathf.PI * 2f) * 0.22f;
                samples[index] = (fundamental + overtone) * envelope * volume;
            }
            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void Vibrate(int durationMs)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RanchVibrate(durationMs);
#elif UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void RanchVibrate(int durationMs);
#endif
    }
}
