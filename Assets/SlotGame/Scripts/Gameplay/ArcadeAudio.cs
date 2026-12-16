using UnityEngine;

namespace PocketArcade
{
    /// <summary>Small synthesized cues: no audio downloads, streaming, or per-spin allocations.</summary>
    public sealed class ArcadeAudio : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip spin;
        private AudioClip stop;
        private AudioClip win;
        public bool Enabled { get; set; }

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = 0.22f;
            spin = Tone("Spin", 330f, 0.08f);
            stop = Tone("Reel stop", 660f, 0.06f);
            win = Tone("Win", 880f, 0.3f);
        }

        public void PlaySpin() { if (Enabled) source.PlayOneShot(spin); }
        public void PlayStop() { if (Enabled) source.PlayOneShot(stop); }
        public void PlayWin() { if (Enabled) source.PlayOneShot(win); }

        private static AudioClip Tone(string name, float frequency, float seconds)
        {
            const int sampleRate = 22050;
            var samples = new float[Mathf.CeilToInt(seconds * sampleRate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Min(1f, t * 150f) * Mathf.Pow(1f - i / (float)samples.Length, 2f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.4f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (spin != null) Destroy(spin);
            if (stop != null) Destroy(stop);
            if (win != null) Destroy(win);
        }
    }
}
