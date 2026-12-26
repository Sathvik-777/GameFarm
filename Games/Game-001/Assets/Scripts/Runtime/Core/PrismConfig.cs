using System;
using UnityEngine;

namespace ProjectGF.PrismRicochet
{
    public enum GamePhase
    {
        Start = 0,
        Aim = 1,
        Firing = 2,
        PerkDraft = 3,
        RewardedAd = 4,
        GameOver = 5
    }

    public enum BlockKind
    {
        None = 0,
        Normal = 1,
        Nova = 2,
        Splitter = 3,
        Pickup = 4
    }

    public enum PerkId
    {
        ChainLightning = 0,
        NovaResonance = 1,
        PlasmaCore = 2,
        PrismVolley = 3,
        CryoShatter = 4,
        RicochetSplit = 5
    }

    /// <summary>
    /// Authoritative gameplay & balance constants aligned 1:1 with Game-001 GDD.md.
    /// Arena coordinates run in a normalized portrait world space:
    /// X in [-3.5, +3.5] (7 columns of width 1.0), Y in [0.0 (launch line) .. +9.0 (top wall)].
    /// Row 0 = top buffer (Y ~ 8.5), Row 1 = newly spawned wave (Y ~ 7.5), Row 8 = danger row (Y ~ 0.5).
    /// Reaching Row >= 9 breaches the launch line and triggers Revive / Game Over.
    /// </summary>
    public static class PrismConfig
    {
        public const int Cols = 7;
        public const int Rows = 9;
        public const int DraftInterval = 4;

        public const float CellWidth = 1.0f;
        public const float CellHeight = 1.0f;
        public const float CellInset = 0.06f;

        public const float ArenaLeft = -3.5f;
        public const float ArenaRight = 3.5f;
        public const float ArenaBottom = 0.0f; // Launch line Y
        public const float ArenaTop = 9.2f;    // Top bounce wall Y

        public const float OrbRadius = 0.145f;
        public const float OrbSpeed = 14.5f;
        public const float LaunchIntervalSec = 0.055f;
        public const float MinLaunchElevationDeg = 10.0f;
        public const float AutoAccelAfterSec = 7.0f;
        public const float FastSpeedMultiplier = 2.2f;
        public const float HardRecallSec = 14.0f;

        public const int MaxBlocks = 80;
        public const int MaxOrbs = 80;
        public const int MaxFx = 48;
        public const int PhysicsSubsteps = 4;

        /// <summary>
        /// Smooth wave HP formula from GDD.md:
        /// baseHP = round(wave * (1.0 + 0.08 * floor(wave / 4)))
        /// </summary>
        public static int CalculateBaseBlockHp(int wave)
        {
            if (wave <= 1) return 1;
            int tier = wave / 4;
            float scaled = wave * (1.0f + 0.08f * tier);
            return Mathf.Max(1, Mathf.RoundToInt(scaled));
        }

        /// <summary>
        /// Clamps any launch angle strictly to the upward hemisphere [10 deg .. 170 deg]
        /// to prevent infinite horizontal wall-bounce stalls.
        /// </summary>
        public static float ClampAimAngleRadians(float rawAngleRad)
        {
            float minRad = MinLaunchElevationDeg * Mathf.Deg2Rad;
            float maxRad = Mathf.PI - minRad;

            if (rawAngleRad < 0f)
            {
                // Below horizon: snap to nearest valid left or right low elevation
                return rawAngleRad > -Mathf.PI * 0.5f ? minRad : maxRad;
            }

            return Mathf.Clamp(rawAngleRad, minRad, maxRad);
        }

        public static Vector2 GridToWorldCenter(int col, float rowFromTop)
        {
            float x = ArenaLeft + (col + 0.5f) * CellWidth;
            // row 0 -> Y=8.5, row 1 -> Y=7.5, ..., row 8 -> Y=0.5
            float y = (Rows - 0.5f - rowFromTop) * CellHeight;
            return new Vector2(x, y);
        }

        public static Rect GridToWorldRect(int col, float rowFromTop)
        {
            Vector2 center = GridToWorldCenter(col, rowFromTop);
            float w = CellWidth - CellInset * 2f;
            float h = CellHeight - CellInset * 2f;
            return new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h);
        }
    }
}
