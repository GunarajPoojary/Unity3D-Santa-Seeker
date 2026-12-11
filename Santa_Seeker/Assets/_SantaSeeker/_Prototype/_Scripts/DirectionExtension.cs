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
            if (directions.HasFlag(Direction.East))  rotated |= Direction.South;
            if (directions.HasFlag(Direction.South)) rotated |= Direction.West;
            if (directions.HasFlag(Direction.West))  rotated |= Direction.North;
            return rotated;
        }
    }
}