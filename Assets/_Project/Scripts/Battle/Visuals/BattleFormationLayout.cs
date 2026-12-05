using System.Collections.Generic;
using RpgProject.Battle.Data;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Dynamically computes arena standing positions for any party size (1–4+) and any enemy count
    /// (1 Boss, 2 enemies, or 6+ swarms) while respecting per-enemy overrides in BattleEncounterSO.
    /// </summary>
    public static class BattleFormationLayout
    {
        private static readonly Vector2[] Hero1 =
        {
            new(3.0f, -0.95f)
        };

        private static readonly Vector2[] Hero2 =
        {
            new(2.15f, -0.65f),
            new(3.75f, -1.30f)
        };

        private static readonly Vector2[] Hero3 =
        {
            new(1.55f, -0.70f),
            new(3.25f, -1.42f),
            new(4.65f, -0.58f)
        };

        private static readonly Vector2[] Hero4 =
        {
            new(1.45f, -0.52f),
            new(2.65f, -1.42f),
            new(3.95f, -0.42f),
            new(4.95f, -1.25f)
        };

        private static readonly Vector2[] Enemy1Boss =
        {
            new(-3.25f, -1.05f)
        };

        private static readonly Vector2[] Enemy2Mockup =
        {
            new(-3.0f, -0.75f),
            new(-4.85f, -1.35f)
        };

        private static readonly Vector2[] Enemy3Triangle =
        {
            new(-2.45f, -0.55f),
            new(-3.55f, -1.38f),
            new(-5.05f, -0.75f)
        };

        public static Vector3 GetHeroPosition(int index, int totalHeroes)
        {
            if (totalHeroes <= 1)
            {
                return Hero1[0];
            }

            if (totalHeroes == 2 && index < Hero2.Length)
            {
                return Hero2[index];
            }

            if (totalHeroes == 3 && index < Hero3.Length)
            {
                return Hero3[index];
            }

            if (totalHeroes == 4 && index < Hero4.Length)
            {
                return Hero4[index];
            }

            // General 2-column staggered fallback for 5+ heroes
            int col = index % 2;
            int row = index / 2;
            int totalRows = Mathf.CeilToInt(totalHeroes / 2f);
            float t = totalRows > 1 ? (float)row / (totalRows - 1) : 0.5f;
            float x = Mathf.Lerp(1.6f, 4.9f, col == 0 ? 0.25f : 0.85f) + (row % 2 == 0 ? 0f : 0.35f);
            float y = Mathf.Lerp(-0.35f, -1.45f, t);
            return new Vector3(x, y, 0f);
        }

        public static Vector3 GetEnemyPosition(int index, IReadOnlyList<BattleEncounterSO.EnemySpawnEntry> entries)
        {
            if (entries != null && index >= 0 && index < entries.Count && entries[index].UseCustomPosition)
            {
                Vector2 custom = entries[index].CustomPosition;
                return new Vector3(custom.x, custom.y, 0f);
            }

            int total = entries?.Count ?? 1;
            if (total <= 1)
            {
                return Enemy1Boss[0];
            }

            if (total == 2 && index < Enemy2Mockup.Length)
            {
                return Enemy2Mockup[index];
            }

            if (total == 3 && index < Enemy3Triangle.Length)
            {
                return Enemy3Triangle[index];
            }

            // Dynamic 2-column staggered swarm layout for 4 to 8+ enemies (e.g. 6 Yellow Bats)
            int backRowCount = Mathf.CeilToInt(total / 2f);
            bool isBackRow = index < backRowCount;
            int rowIndex = isBackRow ? index : index - backRowCount;
            int countInRow = isBackRow ? backRowCount : total - backRowCount;

            float horizontalT = countInRow > 1 ? (float)rowIndex / (countInRow - 1) : 0.5f;
            float xMin = isBackRow ? -5.35f : -4.75f;
            float xMax = isBackRow ? -2.05f : -1.55f;
            float yBase = isBackRow ? -0.45f : -1.35f;
            float yWave = (rowIndex % 2 == 0) ? 0.08f : -0.08f;

            return new Vector3(Mathf.Lerp(xMin, xMax, horizontalT), yBase + yWave, 0f);
        }
    }
}
