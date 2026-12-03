using System;
using FinalProject.Gym.Core;
using FinalProject.Gym.NPC;

public static class AnxietyUpdateTests
{
    private static int checks;
    public static int Main()
    {
        try
        {
            AnxietyShakeProfile p = new AnxietyShakeProfile().NormalizedCopy();
            Near(p.Evaluate(0f), 0f, "No shake at zero");
            Near(p.Evaluate(24f), 0f, "No shake below onset");
            Near(p.Evaluate(25f), 4f, "Tense stage begins at 25");
            Near(p.Evaluate(40f), 7.6f, "Visible tense stage");
            Near(p.Evaluate(50f), 10f, "Anxious stage begins at 50");
            Near(p.Evaluate(70f), 16.4f, "Stronger anxious stage");
            Near(p.Evaluate(75f), 18f, "High stage begins at 75");
            Near(p.Evaluate(100f), 26f, "Extreme stage has a visible bounded difference");
            Near(p.Evaluate(1000f), 26f, "External over-range values stay bounded");
            Near(p.Evaluate(float.NaN), 0f, "NaN must not poison rendering");
            float previous = 0f;
            for (int i = 0; i <= 1000; i++)
            {
                float next = p.Evaluate(i * 0.1f);
                Check(next >= previous && next <= p.pixelLimit, "Shake stages must be monotonic and bounded");
                previous = next;
            }
            float one = p.Smooth(0f, p.Evaluate(100f), 1f);
            float many = 0f;
            for (int i = 0; i < 100; i++) many = p.Smooth(many, p.Evaluate(100f), 0.01f);
            Near(one, many, "Smoothing must be frame-rate independent");
            Check(one > p.Evaluate(70f), "High and extreme levels remain distinct after smoothing");
            Check(p.Smooth(26f, 0f, 1f) < 0.11f, "Zero anxiety settles below a visible pixel");
            Near(p.Smooth(5f, 20f, 0f), 5f, "Zero delta time cannot jump");
            AnxietyShakeProfile custom = new AnxietyShakeProfile { tensePixels = 1f, highPixels = 3f, extremePixels = 6f, maximumPixels = 9f, pixelLimit = 10f }.NormalizedCopy();
            Near(custom.Evaluate(100f), 9f, "Inspector profile controls the extreme stage");
            AnxietyShakeProfile bad = new AnxietyShakeProfile { startThreshold = 1000f, highThreshold = -50f,
                extremeThreshold = float.NaN, tensePixels = float.PositiveInfinity, pixelLimit = 5f,
                responseSeconds = 0f }.NormalizedCopy();
            for (int i = 0; i <= 100; i++) Check(!float.IsNaN(bad.Evaluate(i)) && bad.Evaluate(i) <= 5f, "Invalid settings normalize safely");
            Check(bad.responseSeconds > 0f, "Invalid response must not divide by zero");

            for (int total = 0; total <= 30; total++)
            {
                int[] counts = NPCSpawnDistribution.Counts(total);
                Check(counts[0] + counts[1] + counts[2] == total, "Region allocation preserves the requested NPC count");
                Check(Math.Abs(counts[0] - counts[2]) <= 1 && Math.Abs(counts[1] - counts[2]) <= 1, "Auto allocation must not favor the right");
                if (total >= 3) Check(counts[0] > 0 && counts[1] > 0 && counts[2] > 0, "All three regions receive NPCs");
            }
            int[] five = NPCSpawnDistribution.Counts(5);
            Check(five[0] == 2 && five[1] == 2 && five[2] == 1, "Default five NPCs cover left/center/right");
            int[] manual = NPCSpawnDistribution.Counts(5, 1, 3, 2);
            Check(manual[0] == 1 && manual[1] == 3 && manual[2] == 2, "Explicit regional counts override the auto count");
            int[] capped = NPCSpawnDistribution.Counts(100, 30, 30, 30);
            Check(capped[0] + capped[1] + capped[2] == 30, "Regional overrides cannot bypass the 30-NPC cap");
            Check(NPCSpawnDistribution.Counts(-5)[0] == 0, "Negative NPC counts are safe");
            Check(NPCSpawnDistribution.Region(-5f, -6f, 12f) == 0, "Left region");
            Check(NPCSpawnDistribution.Region(0f, -6f, 12f) == 1, "Center region");
            Check(NPCSpawnDistribution.Region(5f, -6f, 12f) == 2, "Right region");
            Check(NPCSpawnDistribution.Region(100f, -6f, 12f) == 2, "Fixed out-of-bounds NPCs do not index past the quota array");
            Console.WriteLine($"PASS: {checks} assertions for shake stages, smoothing and NPC regional allocation.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Near(float actual, float expected, string message) { Check(Math.Abs(actual - expected) < 0.001f, message + $": {actual} != {expected}"); }
}
