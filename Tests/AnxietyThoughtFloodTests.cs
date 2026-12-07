using System;
using System.Collections.Generic;
using System.Linq;
using FinalProject.Gym.Core;

public static class AnxietyThoughtFloodTests
{
    private static int checks;
    private static readonly string[] Lines = Enumerable.Range(1, 40).Select(i => "自填內容 " + i).ToArray();
    public static int Main()
    {
        try
        {
            BoundariesAndDensity();
            ContinuousPopupsAndContent();
            SuspensionAndRecovery();
            SafeConfigurationAndPool();
            LayoutCoverage();
            Console.WriteLine($"PASS: {checks} assertions for anxiety thought thresholds, ongoing popups, authored content, suspension, pooling and screen coverage.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static void BoundariesAndDensity()
    {
        var settings = new AnxietyThoughtFloodSettings();
        var model = new AnxietyThoughtFloodModel(17);
        foreach (float value in new[] { 0f, 49f, 50f })
        { model.Tick(value, 0f, Lines, settings); Check(model.ActiveCount == 0, "At or below 50, the flood stays hidden"); }
        model.Tick(50.01f, 0f, Lines, settings);
        Check(model.ActiveCount == 1, "Crossing 50 immediately reveals the first authored thought");
        float previousInterval = model.SpawnInterval;
        int previousTarget = 0;
        for (int value = 51; value <= 90; value++)
        {
            model.Tick(value, 0f, Lines, settings);
            Check(model.TargetCount >= previousTarget, "Rising anxiety never lowers target density");
            Check(model.SpawnInterval <= previousInterval, "Rising anxiety never slows the popup rate");
            if (value < 90) Check(model.TargetCount < settings.maximumVisible, "Full density is reserved for 90");
            previousTarget = model.TargetCount; previousInterval = model.SpawnInterval;
        }
        Check(model.ActiveCount == 30, "90 fills all thirty screen cells without waiting for a spawn backlog");
        Check(model.Slots.Where(s => s.Visible).Select(s => s.Text).Distinct().Count() == 30,
            "Enough authored lines populate the first full screen with distinct text");
        model.Tick(100f, 0f, Lines, settings);
        Check(model.ActiveCount == 30, "Values above 90 retain the bounded full-screen count");
        model.Tick(70f, 0f, Lines, settings);
        Check(model.ActiveCount == 15 && model.TargetCount == 15, "Falling anxiety reduces visual density immediately");
        model.Tick(50f, 0f, Lines, settings);
        Check(model.ActiveCount == 0, "Dropping to 50 clears every flood thought");

        var gradual = new AnxietyThoughtFloodModel(5);
        gradual.Tick(70f, 0f, Lines, settings);
        Check(gradual.ActiveCount == 1 && gradual.TargetCount == 15, "Anxiety 70 gradually builds density instead of dumping fifteen words at once");
        for (int i = 0; i < 600; i++) gradual.Tick(70f, 1f / 60f, Lines, settings);
        Check(gradual.ActiveCount == 15, "The middle range reaches its requested density over time");
    }

    private static void ContinuousPopupsAndContent()
    {
        var settings = new AnxietyThoughtFloodSettings();
        var model = new AnxietyThoughtFloodModel(9);
        string[] content = { null, "", "  ", " 自填甲 ", "自填甲", "自填乙", "自填丙" };
        model.Tick(51f, 0f, content, settings);
        Check(model.UniqueLineCount == 3, "Nulls, whitespace and duplicate sentences do not consume choices");
        string previous = model.Slots.First(s => s.Visible).Text;
        int changes = 0;
        for (int i = 0; i < 1800; i++)
        {
            model.Tick(51f, 1f / 60f, content, settings);
            var active = model.Slots.Where(s => s.Visible).ToArray();
            Check(active.Length == 1, "Continuous low-intensity popups never accumulate beyond the target");
            Check(new[] { "自填甲", "自填乙", "自填丙" }.Contains(active[0].Text), "Only trimmed user-authored content appears");
            if (active[0].Text != previous) { changes++; previous = active[0].Text; }
        }
        Check(changes >= 20, "Different thoughts continue popping even while anxiety stays at 51");
        model.Tick(90f, 0f, content, settings);
        Check(model.ActiveCount == 30, "A short list cycles to fill the screen instead of requiring thirty authored lines");
        int revision = model.Slots.Sum(s => s.Revision);
        for (int i = 0; i < 120; i++) model.Tick(90f, 1f / 60f, content, settings);
        Check(model.ActiveCount == 30 && model.Slots.Sum(s => s.Revision) > revision, "A full screen keeps renewing its thoughts");
        content[3] = "新的自填內容";
        model.Tick(90f, 0f, content, settings);
        Check(model.Slots.Any(s => s.Text == "新的自填內容"), "Editing a string in the same Inspector array refreshes the content");
        model.Tick(90f, 0f, new[] { "", "   ", (string)null }, settings);
        Check(model.ActiveCount == 0 && model.UniqueLineCount == 0, "An empty list clears stale text and never invents fallback thoughts");
        model.Tick(90f, 0f, new[] { "唯一自填句" }, settings);
        Check(model.ActiveCount == 30 && model.Slots.All(s => s.Text == "唯一自填句"), "One authored sentence remains a valid, safe configuration");
    }

    private static void SuspensionAndRecovery()
    {
        var model = new AnxietyThoughtFloodModel(22);
        var settings = new AnxietyThoughtFloodSettings();
        model.Tick(90f, 0f, Lines, settings);
        model.Tick(90f, 60f, Lines, settings, suspended: true);
        Check(model.ActiveCount == 0, "A dialogue, reflection or pause clears the overlay");
        model.Tick(70f, 0f, Lines, settings);
        Check(model.ActiveCount == 1, "Resuming has no queued popup burst from the suspended time");
        settings.enabled = false;
        model.Tick(90f, 1f, Lines, settings);
        Check(model.ActiveCount == 0, "The Inspector enable switch clears the overlay");
        settings.enabled = true;
        model.Tick(90f, 0f, Lines, settings);
        model.Clear();
        Check(model.ActiveCount == 0 && model.Slots.All(s => !s.Visible), "Round reset releases all visible slots");
    }

    private static void SafeConfigurationAndPool()
    {
        var settings = new AnxietyThoughtFloodSettings();
        var model = new AnxietyThoughtFloodModel(7);
        model.Tick(90f, 0f, Lines, settings);
        var slotObjects = model.Slots.ToArray();
        for (int frame = 0; frame < 10000; frame++)
        {
            model.Tick(90f, 1f / 60f, Lines, settings);
            Check(model.ActiveCount == 30 && model.Slots.Count == 30, "Long sessions do not leak additional screen thoughts");
        }
        Check(model.Slots.SequenceEqual(slotObjects), "Popup renewal reuses the same slot objects");
        foreach (float value in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
        { model.Tick(value, 0f, Lines, settings); Check(model.ActiveCount == 0, "Non-finite anxiety cannot poison the renderer"); }
        settings.maximumVisible = int.MaxValue;
        settings.startAnxiety = float.NaN; settings.fullAnxiety = float.NegativeInfinity;
        settings.slowInterval = -1f; settings.fastInterval = float.NaN; settings.lifetime = 0f;
        model.Tick(90f, float.PositiveInfinity, Lines, settings);
        Check(model.ActiveCount == 60 && model.SpawnInterval >= 0.05f, "Invalid Inspector values normalize to finite bounded rendering");
        settings.maximumVisible = 1;
        model.Tick(90f, 10000f, Lines, settings);
        Check(model.ActiveCount == 1 && model.Slots.Count == 1, "Shrinking the configured capacity removes excess slots safely");
        settings.startAnxiety = 1000f; settings.fullAnxiety = -10f;
        model.Tick(99f, 0f, Lines, settings);
        Check(model.ActiveCount == 0, "Reversed thresholds remain strictly ordered");
        model.Tick(100f, 0f, Lines, settings);
        Check(model.ActiveCount == 1, "Clamped high thresholds still have a reachable full state");
    }

    private static void LayoutCoverage()
    {
        foreach (var size in new[] { (1280f, 720f), (1920f, 1080f), (2560f, 1080f), (720f, 1280f) })
        foreach (int count in new[] { 1, 5, 17, 30, 31, 60 })
        {
            float area = 0f;
            for (int i = 0; i < count; i++)
            {
                var cell = AnxietyThoughtFloodLayout.Cell(i, count, size.Item1, size.Item2);
                Check(cell.MinX >= 0f && cell.MinY >= 0f && cell.MaxX <= 1f && cell.MaxY <= 1f,
                    "Every thought stays inside the screen on landscape and portrait displays");
                area += (cell.MaxX - cell.MinX) * (cell.MaxY - cell.MinY);
                for (int j = i + 1; j < count; j++)
                {
                    var other = AnxietyThoughtFloodLayout.Cell(j, count, size.Item1, size.Item2);
                    bool overlaps = cell.MinX < other.MaxX - 0.0001f && cell.MaxX > other.MinX + 0.0001f
                        && cell.MinY < other.MaxY - 0.0001f && cell.MaxY > other.MinY + 0.0001f;
                    Check(!overlaps, "Screen thought cells never overlap each other");
                }
            }
            Check(Math.Abs(area - 1f) < 0.0001f, "The full state covers every screen region, including incomplete last rows");
        }
    }
    private static void Check(bool condition, string message)
    { checks++; if (!condition) throw new Exception(message); }
}
