using System;
using System.Collections.Generic;

namespace FinalProject.Gym.Core
{
    public readonly struct NPCDialogueRect
    {
        public readonly float X, Y, Width, Height;
        public float Right => X + Width;
        public float Top => Y + Height;
        public NPCDialogueRect(float x, float y, float width, float height)
        { X = x; Y = y; Width = width; Height = height; }
        public bool Contains(float x, float y) => x >= X && x <= Right && y >= Y && y <= Top;
        public bool Overlaps(NPCDialogueRect other, float gap = 0f) => X < other.Right + gap && Right > other.X - gap
            && Y < other.Top + gap && Top > other.Y - gap;
    }

    // Canvas-local coordinates, independent of Unity rendering, so edge/HUD placement can be tested.
    public static class NPCDialoguePlacement
    {
        public static bool TryPlace(float headX, float headY, float width, float height, NPCDialogueRect viewport,
            IReadOnlyList<NPCDialogueRect> obstacles, float padding, float headGap, out NPCDialogueRect result)
        {
            result = default;
            if (!Finite(headX) || !Finite(headY) || !Finite(width) || !Finite(height) || width <= 0f || height <= 0f) return false;
            padding = Math.Max(0f, padding); headGap = Math.Max(0f, headGap);
            NPCDialogueRect safe = new NPCDialogueRect(viewport.X + padding, viewport.Y + padding,
                viewport.Width - padding * 2f, viewport.Height - padding * 2f);
            if (width > safe.Width || height > safe.Height) return false;

            // Choose the closest clear position to the preferred head-top anchor, rather than
            // jumping to a distant corner as soon as one protected HUD region blocks it.
            NPCDialogueRect best = default;
            float bestScore = float.PositiveInfinity;
            Consider(headX - width * 0.5f, headY + headGap);
            Consider(headX - width * 0.5f, headY - headGap - height);
            Consider(headX - headGap - width, headY - height * 0.5f);
            Consider(headX + headGap, headY - height * 0.5f);
            if (obstacles != null)
                foreach (NPCDialogueRect obstacle in obstacles)
                {
                    Consider(headX - width * 0.5f, obstacle.Top + 8f);
                    Consider(headX - width * 0.5f, obstacle.Y - height - 8f);
                    Consider(obstacle.X - width - 8f, headY + headGap);
                    Consider(obstacle.Right + 8f, headY + headGap);
                }
            Consider(safe.X, safe.Top - height);
            Consider(safe.Right - width, safe.Top - height);
            Consider(safe.X, safe.Y);
            Consider(safe.Right - width, safe.Y);
            result = best;
            return !float.IsPositiveInfinity(bestScore);

            void Consider(float x, float y)
            {
                if (!Candidate(x, y, out NPCDialogueRect candidate)) return;
                float dx = candidate.X + width * 0.5f - headX;
                float dy = candidate.Y - headY - headGap;
                float score = dx * dx + dy * dy;
                if (score < bestScore) { bestScore = score; best = candidate; }
            }

            bool Candidate(float x, float y, out NPCDialogueRect candidate)
            {
                candidate = new NPCDialogueRect(Math.Max(safe.X, Math.Min(safe.Right - width, x)),
                    Math.Max(safe.Y, Math.Min(safe.Top - height, y)), width, height);
                if (obstacles != null)
                    foreach (NPCDialogueRect obstacle in obstacles) if (candidate.Overlaps(obstacle, 6f)) return false;
                return true;
            }
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
