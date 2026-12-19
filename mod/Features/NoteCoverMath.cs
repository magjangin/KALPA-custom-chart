using System;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Pure math helpers for Sudden / Hidden / FadeIn / FadeOut alpha, NoteSway X offset,
    /// and NoteSpeedChaos multiplier (no Unity/IL2CPP dependency -> unit tested).
    /// </summary>
    public static class NoteCoverMath
    {
        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;

        /// <summary>
        /// Computes note alpha (0..1) from head position along the lane (0 = judgment line, fullRange = spawn edge).
        /// </summary>
        public static float ComputeAlpha(
            float head,
            float fullRange,
            float suddenPct,
            float hiddenPct,
            float softness,
            bool fadeIn,
            float fadeInStart,
            float fadeInLength,
            bool fadeOut,
            float fadeOutStart,
            float fadeOutLength)
        {
            if (!float.IsFinite(head) || !float.IsFinite(fullRange) || fullRange <= 1f)
                return 1f;

            float pct = Math.Clamp(head / fullRange * 100f, 0f, 100f);
            float alpha = 1f;
            float soft = float.IsFinite(softness) && softness > 0f ? softness / fullRange * 100f : 0f;

            if (suddenPct > 0f && float.IsFinite(suddenPct))
            {
                float cutoff = 100f - suddenPct;
                float s = soft > 0.01f
                    ? Clamp01((cutoff - pct) / soft + 0.5f)
                    : (pct <= cutoff ? 1f : 0f);
                if (s < alpha) alpha = s;
            }

            if (hiddenPct > 0f && float.IsFinite(hiddenPct))
            {
                float h = soft > 0.01f
                    ? Clamp01((pct - hiddenPct) / soft + 0.5f)
                    : (pct >= hiddenPct ? 1f : 0f);
                if (h < alpha) alpha = h;
            }

            if (fadeIn && float.IsFinite(fadeInStart) && float.IsFinite(fadeInLength) && fadeInLength > 0.001f)
            {
                float f = Clamp01((fadeInStart - pct) / fadeInLength);
                if (f < alpha) alpha = f;
            }

            if (fadeOut && float.IsFinite(fadeOutStart) && float.IsFinite(fadeOutLength) && fadeOutLength > 0.001f)
            {
                float f = Clamp01((pct - (fadeOutStart - fadeOutLength)) / fadeOutLength);
                if (f < alpha) alpha = f;
            }

            return alpha;
        }

        /// <summary>
        /// Distance (px) from the judgment line to a note head. The game stores note Y as an absolute position from the start of
        /// the song and scrolls the whole panel down instead, so neither value alone is the on-screen position.
        /// </summary>
        public static float DistanceToJudgmentLine(float noteY, float panelY) => noteY + panelY;

        /// <summary>
        /// NoteSpeedChaos: where a point that is really <paramref name="distance"/> px above the judgment line is drawn. Scaling the
        /// distance (not the absolute position) is what makes every note still reach the line at its own time. Past the line the
        /// game's own speed is kept, so missed notes leave the screen as usual.
        /// </summary>
        public static float ApplySpeed(float distance, float factor) => distance > 0f ? distance * factor : distance;

        /// <summary>Drawn length of a note whose head is at <paramref name="head"/>: both ends move at the same factor.</summary>
        public static float ScaledLength(float head, float length, float factor)
            => factor == 1f ? length : ApplySpeed(head + length, factor) - ApplySpeed(head, factor);

        /// <summary>
        /// The game shows a note this many ms before it reaches the line (negative). Slowed notes cover less distance in that time
        /// and would pop up in the middle of the lane, so they have to be shown earlier.
        /// </summary>
        public static int WidenSpawnOffset(int offsetMs, float minFactor)
            => minFactor > 0f && minFactor < 1f ? (int)(offsetMs / minFactor) : offsetMs;

        /// <summary>
        /// Alpha of a long note that is being held. Its head stays pinned to the judgment line until it ends, so effects that make
        /// notes appear (Sudden / FadeIn) follow the head, effects that make them vanish (Hidden / FadeOut) follow the tail that is
        /// still coming down, and the fainter of the two wins. Measuring only the head would hide the note for the whole hold.
        /// </summary>
        public static float ComputeHeldAlpha(
            float head,
            float tail,
            float fullRange,
            float suddenPct,
            float hiddenPct,
            float softness,
            bool fadeIn,
            float fadeInStart,
            float fadeInLength,
            bool fadeOut,
            float fadeOutStart,
            float fadeOutLength)
        {
            float entering = ComputeAlpha(head, fullRange, suddenPct, 0f, softness, fadeIn, fadeInStart, fadeInLength, false, 0f, 0f);
            float leaving = ComputeAlpha(tail, fullRange, 0f, hiddenPct, softness, false, 0f, 0f, fadeOut, fadeOutStart, fadeOutLength);
            return Math.Min(entering, leaving);
        }

        /// <summary>
        /// Computes horizontal sway offset (px) for NoteSway challenge.
        /// </summary>
        public static float ComputeSwayOffset(
            float timeSec,
            float timeToHitSec,
            int noteSeed,
            float amplitude,
            float speedHz,
            bool damping,
            float dampingTimeSec)
        {
            if (!float.IsFinite(timeSec) || !float.IsFinite(amplitude) || amplitude <= 0f)
                return 0f;

            float phase = (noteSeed & 0xFF) * 0.137f;
            float raw = MathF.Sin(timeSec * speedHz * MathF.PI * 2f + phase) * amplitude;
            if (!damping || !float.IsFinite(timeToHitSec) || dampingTimeSec <= 0.001f)
                return raw;

            float factor = Clamp01(timeToHitSec / dampingTimeSec);
            return raw * factor;
        }

        /// <summary>
        /// Deterministic chaos speed multiplier in [min, max] from a note or lane seed.
        /// </summary>
        public static float ComputeChaosMultiplier(int seed, float min, float max)
        {
            if (max <= min) return min;
            uint h = (uint)seed;
            h ^= h >> 16;
            h *= 0x7FEB352Du;
            h ^= h >> 15;
            h *= 0x846CA68Bu;
            h ^= h >> 16;
            float t = (h & 0x00FFFFFFu) / (float)0x01000000u;
            return min + (max - min) * t;
        }
    }
}
