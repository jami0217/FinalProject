using System;

namespace FinalProject.Gym.Core
{
    public readonly struct NpcVoiceBlip
    {
        public readonly float[] Samples;
        public readonly int Channels, Frequency;
        public readonly float SourceStartSeconds, Rms, Peak;
        public readonly bool GeneratedFallback;
        public NpcVoiceBlip(float[] samples, int channels, int frequency, float sourceStart, bool fallback)
        {
            Samples = samples; Channels = channels; Frequency = frequency;
            SourceStartSeconds = sourceStart; GeneratedFallback = fallback;
            double energy = 0; float peak = 0;
            foreach (float sample in samples) { energy += sample * sample; peak = Math.Max(peak, Math.Abs(sample)); }
            Rms = (float)Math.Sqrt(energy / Math.Max(1, samples.Length)); Peak = peak;
        }
    }

    // Read audio CONTENT, not just PlayOneShot calls: extract an audible PCM window,
    // rather than repeatedly cutting the possibly silent head of a compressed clip.
    public static class NpcVoiceBlipBuilder
    {
        public static NpcVoiceBlip Build(float[] source, int channels, int frequency, float seconds)
        {
            seconds = float.IsNaN(seconds) || float.IsInfinity(seconds) ? 0.08f : Math.Max(0.06f, Math.Min(0.2f, seconds));
            if (source == null || channels < 1 || channels > 8 || frequency < 8000 || frequency > 192000)
                return Fallback(seconds);
            int frames = source.Length / channels;
            int window = Math.Min(frames, Math.Max(1, (int)(frequency * seconds)));
            if (window < frequency * 0.03f) return Fallback(seconds);
            double energy = 0, bestEnergy = -1;
            int bestStart = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                for (int ch = 0; ch < channels; ch++)
                {
                    float next = Clean(source[frame * channels + ch]); energy += next * next;
                    if (frame >= window)
                    { float previous = Clean(source[(frame - window) * channels + ch]); energy -= previous * previous; }
                }
                if (frame >= window - 1 && energy > bestEnergy)
                { bestEnergy = energy; bestStart = frame - window + 1; }
            }
            if (bestEnergy / (window * channels) < 0.000001) return Fallback(seconds);
            float peak = 0;
            for (int i = bestStart * channels; i < (bestStart + window) * channels; i++)
                peak = Math.Max(peak, Math.Abs(Clean(source[i])));
            float[] output = new float[window * channels];
            float gain = 0.85f / Math.Max(0.0001f, peak);
            int fadeFrames = Math.Max(1, Math.Min(window / 3, (int)(frequency * 0.004f)));
            for (int frame = 0; frame < window; frame++)
            {
                float envelope = Math.Min(1f, Math.Min((float)frame / fadeFrames, (float)(window - 1 - frame) / fadeFrames));
                for (int ch = 0; ch < channels; ch++)
                    output[frame * channels + ch] = Clean(source[(bestStart + frame) * channels + ch]) * gain * envelope;
            }
            return new NpcVoiceBlip(output, channels, frequency, (float)bestStart / frequency, false);
        }
        private static float Clean(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : Math.Max(-1f, Math.Min(1f, value));
        private static NpcVoiceBlip Fallback(float seconds)
        {
            const int frequency = 24000;
            int frames = Math.Max(1, (int)(frequency * seconds));
            float[] output = new float[frames];
            for (int frame = 0; frame < frames; frame++)
            {
                double time = (double)frame / frequency;
                double envelope = Math.Sin(Math.PI * frame / Math.Max(1, frames - 1));
                output[frame] = (float)((0.5 * Math.Sin(2 * Math.PI * 420 * time) + 0.3 * Math.Sin(2 * Math.PI * 630 * time)) * envelope);
            }
            return new NpcVoiceBlip(output, 1, frequency, -1f, true);
        }
    }
}
