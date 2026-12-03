using System;

namespace FinalProject.Gym.Core
{
    // Pixel amplitudes at a 720-pixel reference height, independent of camera zoom.
    [Serializable]
    public sealed class AnxietyShakeProfile
    {
        public float startThreshold = 25f;
        public float highThreshold = 50f;
        public float extremeThreshold = 75f;
        public float tensePixels = 4f;
        public float highPixels = 10f;
        public float extremePixels = 18f;
        public float maximumPixels = 26f;
        public float pixelLimit = 32f;
        public float responseSeconds = 0.18f;

        public AnxietyShakeProfile NormalizedCopy()
        {
            AnxietyShakeProfile p = (AnxietyShakeProfile)MemberwiseClone();
            bool legacy = startThreshold == 30f && highThreshold == 60f && extremeThreshold == 80f;
            p.startThreshold = Clamp(legacy ? 25f : startThreshold, 1f, 97f, 25f);
            p.highThreshold = Clamp(legacy ? 50f : highThreshold, p.startThreshold + 1f, 98f, 50f);
            p.extremeThreshold = Clamp(legacy ? 75f : extremeThreshold, p.highThreshold + 1f, 99f, 75f);
            p.pixelLimit = Clamp(p.pixelLimit, 0f, 60f, 32f);
            p.tensePixels = Clamp(p.tensePixels, 0f, p.pixelLimit, 4f);
            p.highPixels = Clamp(p.highPixels, p.tensePixels, p.pixelLimit, 10f);
            p.extremePixels = Clamp(p.extremePixels, p.highPixels, p.pixelLimit, 18f);
            p.maximumPixels = Clamp(p.maximumPixels, p.extremePixels, p.pixelLimit, 26f);
            p.responseSeconds = Clamp(p.responseSeconds, 0.01f, 2f, 0.18f);
            return p;
        }

        public float Evaluate(float anxiety)
        {
            if (float.IsNaN(anxiety) || anxiety < startThreshold) return 0f;
            if (anxiety < highThreshold) return Lerp(tensePixels, highPixels, (anxiety - startThreshold) / (highThreshold - startThreshold));
            if (anxiety < extremeThreshold) return Lerp(highPixels, extremePixels, (anxiety - highThreshold) / (extremeThreshold - highThreshold));
            return Lerp(extremePixels, maximumPixels, (Math.Min(100f, anxiety) - extremeThreshold) / (100f - extremeThreshold));
        }

        public float Smooth(float previous, float target, float seconds)
        {
            if (float.IsNaN(seconds) || seconds <= 0f) return previous;
            return Lerp(previous, target, (float)(1d - Math.Exp(-seconds / responseSeconds)));
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));
        private static float Clamp(float value, float min, float max, float fallback)
            => Math.Max(min, Math.Min(max, float.IsNaN(value) || float.IsInfinity(value) ? fallback : value));
    }
}
