using System;
using System.Collections.Generic;

namespace First180.Practice
{
    /// <summary>
    /// Conservative floor projection for a visitor with shoulder clearance. Occupancy is
    /// separate from pathfinding so every actor can reuse it. Moving people are handled
    /// locally, never baked into the permanent room.
    /// </summary>
    public sealed class WalkSurface
    {
        public const float West = -9.625f, South = -25.625f;
        const float Cell = .125f;
        const int Columns = 155, Rows = 269;
        public const float East = West + (Columns - 1) * Cell;
        public const float North = South + (Rows - 1) * Cell;
        const float Margin = .25f;
        readonly bool[] fixedBlocks = new bool[Columns * Rows];
        readonly WalkingMap map;
        public int Surveyed => map.CellsSurveyed;

        public WalkSurface()
        {
            // The search uses quarter-metre nodes. Each straight segment and diagonal is
            // checked against the finer 125 mm raster with a clearance margin on each side.
            map = new WalkingMap(West, South, (Columns + 1) / 2, (Rows + 1) / 2, Cell * 2, Clear, Line);
        }

        static int Column(float x) => (int)Math.Floor((x - West) / Cell + .5f);
        static int Row(float z) => (int)Math.Floor((z - South) / Cell + .5f);
        static bool Contains(GroundPoint point) => point.x >= West && point.x <= East && point.z >= South && point.z <= North;
        public bool Clear(GroundPoint point) => Contains(point) && !fixedBlocks[Row(point.z) * Columns + Column(point.x)];

        // rightX/rightZ is the normalized direction of local X projected onto the floor.
        public void AddObstacle(float x, float z, float halfWidth, float halfDepth, float rightX = 1f, float rightZ = 0f)
        {
            if (halfWidth <= 0f || halfDepth <= 0f) return;
            float pad = Margin + Cell * .71f;
            float dx = Math.Abs(rightX) * halfWidth + Math.Abs(rightZ) * halfDepth + pad;
            float dz = Math.Abs(rightZ) * halfWidth + Math.Abs(rightX) * halfDepth + pad;
            int left = Math.Max(0, Column(x - dx)), right = Math.Min(Columns - 1, Column(x + dx));
            int start = Math.Max(0, Row(z - dz)), end = Math.Min(Rows - 1, Row(z + dz));
            for (int r = start; r <= end; ++r)
                for (int c = left; c <= right; ++c)
                {
                    float px = West + c * Cell - x, pz = South + r * Cell - z;
                    float ax = Math.Max(0, Math.Abs(px * rightX + pz * rightZ) - halfWidth);
                    float az = Math.Max(0, Math.Abs(pz * rightX - px * rightZ) - halfDepth);
                    if (ax * ax + az * az <= pad * pad) fixedBlocks[r * Columns + c] = true;
                }
            if (map.CellsSurveyed > 0) map.Invalidate();
        }

        public bool Line(GroundPoint a, GroundPoint b)
        {
            if (!Clear(a) || !Clear(b)) return false;
            float x = b.x - a.x, z = b.z - a.z;
            int steps = (int)Math.Ceiling(Math.Max(Math.Abs(x), Math.Abs(z)) / (Cell * .5f));
            for (int i = 1; i < steps; ++i)
            {
                float f = (float)i / steps;
                if (fixedBlocks[Row(a.z + z * f) * Columns + Column(a.x + x * f)]) return false;
            }
            return true;
        }

        public bool Route(GroundPoint start, GroundPoint end, List<GroundPoint> result) =>
            map.Route(start, end, result);
    }
}
