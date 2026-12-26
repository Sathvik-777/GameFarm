using UnityEngine;

namespace ProjectGF.PrismRicochet
{
    /// <summary>
    /// Zero-cost procedural PCM pentatonic synthesizer matching the HTML5 prototype's ASMR combo scale.
    /// Pre-bakes short AudioClips once during Awake() so runtime playback allocates 0 bytes.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class ProceduralAudioController : MonoBehaviour
    {
        private static readonly float[] PentatonicFreqs =
        {
            261.63f, 311.13f, 349.23f, 392.00f, 466.16f, 523.25f,
            622.25f, 698.46f, 783.99f, 932.33f, 1046.50f, 1244.51f
        };

        private AudioSource _source;
        private AudioClip[] _hitClips;
        private AudioClip[] _shatterClips;
        private AudioClip _launchClip;
        private AudioClip _pickupClip;
        private AudioClip _splitClip;
        private AudioClip _lightningClip;
        private AudioClip _novaClip;
        private AudioClip _fanfareClip;

        public bool SoundEnabled { get; private set; } = true;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            BakeAllClips();
        }

        public bool ToggleMute()
        {
            SoundEnabled = !SoundEnabled;
            return SoundEnabled;
        }

        public void ConsumeSignals(in SimulationFrameSignals sig)
        {
            if (!SoundEnabled || _source == null) return;

            int note = sig.LastCombo % PentatonicFreqs.Length;
            if (note < 0) note = 0;

            if (sig.Novas > 0 && _novaClip != null) _source.PlayOneShot(_novaClip, 0.55f);
            else if (sig.Shatters > 0 && _shatterClips != null) _source.PlayOneShot(_shatterClips[note], 0.45f);
            else if (sig.Hits > 0 && _hitClips != null) _source.PlayOneShot(_hitClips[note], 0.30f);

            if (sig.Pickups > 0 && _pickupClip != null) _source.PlayOneShot(_pickupClip, 0.42f);
            if (sig.Splits > 0 && _splitClip != null) _source.PlayOneShot(_splitClip, 0.32f);
            if (sig.Lightnings > 0 && _lightningClip != null) _source.PlayOneShot(_lightningClip, 0.28f);
            if (sig.Launches > 0 && _launchClip != null) _source.PlayOneShot(_launchClip, 0.22f);
            if (sig.DraftOpened && _fanfareClip != null) _source.PlayOneShot(_fanfareClip, 0.45f);
        }

        private void BakeAllClips()
        {
            _hitClips = new AudioClip[PentatonicFreqs.Length];
            _shatterClips = new AudioClip[PentatonicFreqs.Length];

            for (int i = 0; i < PentatonicFreqs.Length; i++)
            {
                float f = PentatonicFreqs[i];
                _hitClips[i] = SynthesizeSweep($"Hit_{i}", f, f * 1.04f, 0.085f, false);
                _shatterClips[i] = SynthesizeSweep($"Shatter_{i}", f, f * 1.48f, 0.15f, true);
            }

            _launchClip = SynthesizeSweep("Launch", 240f, 420f, 0.06f, false);
            _pickupClip = SynthesizeSweep("Pickup", 523.25f, 783.99f, 0.10f, false);
            _splitClip = SynthesizeSweep("Split", 783.99f, 1174.66f, 0.11f, false);
            _lightningClip = SynthesizeSweep("Lightning", 980f, 320f, 0.08f, true);
            _novaClip = SynthesizeSweep("Nova", 150f, 42f, 0.30f, true);
            _fanfareClip = SynthesizeArpeggio("Fanfare", new[] { 523.25f, 622.25f, 783.99f, 1046.5f }, 0.075f);
        }

        private static AudioClip SynthesizeSweep(string clipName, float startHz, float endHz, float durationSec, bool richHarmonic)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * durationSec));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;

                float env = t < 0.08f ? (t / 0.08f) : Mathf.Pow(1f - t, 1.85f);
                float wave = Mathf.Sin(phase);
                if (richHarmonic)
                {
                    wave = 0.65f * wave + 0.35f * Mathf.Sin(phase * 0.5f + 0.4f);
                }
                data[i] = wave * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeArpeggio(string clipName, float[] notes, float stepSec)
        {
            const int sampleRate = 22050;
            int stepSamples = Mathf.RoundToInt(sampleRate * stepSec);
            int totalSamples = stepSamples * notes.Length;
            float[] data = new float[totalSamples];
            float phase = 0f;

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < stepSamples; i++)
                {
                    float t = (float)i / stepSamples;
                    phase += (2f * Mathf.PI * freq) / sampleRate;
                    float env = t < 0.1f ? (t / 0.1f) : (1f - t * 0.85f);
                    data[n * stepSamples + i] = Mathf.Sin(phase) * env * 0.45f;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
