using UnityEngine;

namespace SantaSeeker
{
    public static class DirectionExtension
    {
        /// <summary>
        /// Rotates every direction one position clockwise.
        /// </summary>
        public static Direction RotateClockwise(this Direction directions)
        {
            Direction rotated = Direction.None;
            if (directions.HasFlag(Direction.North)) rotated |= Direction.East;
            if (directions.HasFlag(Direction.East)) rotated |= Direction.South;
            if (directions.HasFlag(Direction.South)) rotated |= Direction.West;
            if (directions.HasFlag(Direction.West)) rotated |= Direction.North;
            return rotated;
        }

        public static Direction Opposite(this Direction direction)
        {
            return direction switch
            {
                Direction.North => Direction.South,
                Direction.East => Direction.West,
                Direction.South => Direction.North,
                Direction.West => Direction.East,
                _ => Direction.None,
            };
        }

        /// <summary>
        /// Grid step as (column, row). 
        /// North is +row, East is +column.
        /// </summary>
        /// <param name="direction"></param>
        /// <returns></returns>
        public static Vector2Int ToOffset(this Direction direction)
        {
            return direction switch
            {
                Direction.North => new Vector2Int(0, 1),
                Direction.East => new Vector2Int(1, 0),
                Direction.South => new Vector2Int(0, -1),
                Direction.West => new Vector2Int(-1, 0),
                _ => Vector2Int.zero,
            };
        }
    }
}