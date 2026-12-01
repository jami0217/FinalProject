using System;
using System.Collections.Generic;
using FinalProject.Gym.Core;

public static class NPCDialoguePlacementTests
{
    private static int checks;
    public static int Main()
    {
        try
        {
            TwoSpeakersAndMovement();
            HudAvoidanceAndEdges();
            ResolutionGrid();
            NoSpaceAndInvalidInput();
            NoticeAndWaitingPreview();
            Console.WriteLine($"PASS: {checks} assertions across 5 NPC bubble placement scenarios.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    private static void TwoSpeakersAndMovement()
    {
        NPCDialogueRect screen = new NPCDialogueRect(-640f, -360f, 1280f, 720f);
        Check(Place(-350f, -150f, screen, null, out NPCDialogueRect a), "NPC A has a bubble position");
        Check(Place(350f, 100f, screen, null, out NPCDialogueRect b), "NPC B has a bubble position");
        Check(a.X != b.X && a.Y != b.Y, "Separate speakers must project to separate positions");
        Check(Place(-300f, -120f, screen, null, out NPCDialogueRect moved), "Moving speaker has a valid position");
        Near(moved.X - a.X, 50f, "Bubble follows horizontal speaker movement");
        Near(moved.Y - a.Y, 30f, "Bubble follows vertical speaker movement");
        Check(Place(-380f, -150f, screen, null, out NPCDialogueRect cameraMoved), "Camera motion projection is accepted");
        Near(cameraMoved.X - a.X, -30f, "Camera projection changes are followed without accumulating offsets");
        for (int i = 0; i < 100; i++)
        {
            Place(-350f, -150f, screen, null, out NPCDialogueRect same);
            Near(same.X, a.X, "Repeated frames cannot drift");
            Near(same.Y, a.Y, "Repeated frames cannot drift vertically");
        }
    }
    private static void HudAvoidanceAndEdges()
    {
        NPCDialogueRect screen = new NPCDialogueRect(0f, 0f, 1280f, 720f);
        List<NPCDialogueRect> obstacles = Hud(1280f, 720f);
        Check(Place(1150f, 650f, screen, obstacles, out NPCDialogueRect result), "NPC under anxiety HUD finds an alternative");
        Safe(result, screen, obstacles);
        Check(result.Top < 650f, "Bubble can move below the speaker to avoid the top HUD");
        foreach (float x in new[] { 0f, 1f, 1279f, 1280f })
        {
            Check(Place(x, 300f, screen, obstacles, out result), "Edge NPC can be clamped");
            Safe(result, screen, obstacles);
        }
        Check(!screen.Contains(-1f, 300f) && !screen.Contains(1281f, 300f), "Off-screen anchors can be rejected before presenting UI");
    }
    private static void ResolutionGrid()
    {
        foreach (float[] resolution in new[] { new[] { 1280f, 720f }, new[] { 1920f, 1080f },
            new[] { 1280f, 800f }, new[] { 1920f, 1200f }, new[] { 800f, 600f } })
        {
            float width = resolution[0], height = resolution[1];
            NPCDialogueRect screen = new NPCDialogueRect(0f, 0f, width, height);
            List<NPCDialogueRect> obstacles = Hud(width, height);
            for (int y = 0; y <= 10; y++)
                for (int x = 0; x <= 16; x++)
                {
                    Check(Place(width * x / 16f, height * y / 10f, screen, obstacles, out NPCDialogueRect result), "Visible NPC must have readable space");
                    Safe(result, screen, obstacles);
                }
        }
    }
    private static void NoSpaceAndInvalidInput()
    {
        NPCDialogueRect screen = new NPCDialogueRect(0f, 0f, 320f, 180f);
        Check(!NPCDialoguePlacement.TryPlace(100f, 50f, 380f, 120f, screen, null, 12f, 8f, out _), "Oversized bubble must not overflow");
        Check(!NPCDialoguePlacement.TryPlace(100f, 50f, 100f, 60f, screen,
            new[] { screen }, 12f, 8f, out _), "Completely blocked viewport hides the bubble instead of covering controls");
        Check(!Place(float.NaN, 50f, screen, null, out _), "Invalid speaker coordinates cannot poison UI geometry");
        Check(!NPCDialoguePlacement.TryPlace(100f, 50f, 0f, 20f, screen, null, 12f, 8f, out _), "Empty geometry is rejected");
    }
    private static void NoticeAndWaitingPreview()
    {
        NPCDialogueRect screen = new NPCDialogueRect(0f, 0f, 1280f, 720f);
        foreach (float x in new[] { 80f, 400f, 640f, 950f, 1200f })
        {
            List<NPCDialogueRect> obstacles = Hud(1280f, 720f);
            obstacles.Add(new NPCDialogueRect(15f, 460f, 305f, 248f)); // Progress HUD.
            obstacles.Add(new NPCDialogueRect(920f, 274f, 341f, 201f)); // E/Q choices.
            obstacles.Add(new NPCDialogueRect(333f, 108f, 563f, 122f)); // Inner thoughts.
            obstacles.Add(new NPCDialogueRect(x - 12f, 303f, 24f, 32f)); // Notice above the head.
            Check(Place(x, 300f, screen, obstacles, out NPCDialogueRect preview), "Waiting preview can coexist with notice, thoughts and choices");
            Safe(preview, screen, obstacles);
        }
    }
    private static List<NPCDialogueRect> Hud(float width, float height) => new List<NPCDialogueRect>
    {
        new NPCDialogueRect(width * 0.70f, height * 0.925f, width * 0.285f, height * 0.065f),
        new NPCDialogueRect(width * 0.70f, height * 0.88f, width * 0.285f, height * 0.037f),
        new NPCDialogueRect(width * 0.32f, height * 0.025f, width * 0.36f, height * 0.105f)
    };
    private static bool Place(float x, float y, NPCDialogueRect screen, IReadOnlyList<NPCDialogueRect> obstacles, out NPCDialogueRect rect)
        => NPCDialoguePlacement.TryPlace(x, y, 380f, 120f, screen, obstacles, 12f, 8f, out rect);
    private static void Safe(NPCDialogueRect result, NPCDialogueRect viewport, IReadOnlyList<NPCDialogueRect> obstacles)
    {
        Check(result.X >= viewport.X + 11.99f && result.Y >= viewport.Y + 11.99f, "Bubble stays inside lower screen padding");
        Check(result.Right <= viewport.Right - 11.99f && result.Top <= viewport.Top - 11.99f, "Bubble stays inside upper screen padding");
        foreach (NPCDialogueRect obstacle in obstacles) Check(!result.Overlaps(obstacle, 5.99f), "Bubble cannot overlap protected HUD or controls");
    }
    private static void Near(float a, float b, string message) => Check(Math.Abs(a - b) < 0.001f, message);
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
}
