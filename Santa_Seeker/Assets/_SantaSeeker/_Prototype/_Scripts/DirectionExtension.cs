namespace SantaSeeker
{
    public static class DirectionExtension
    {
        /// <summary>
        /// Rotates every direction one position clockwise.
        /// </summary>
        public static Direction RotateClockwise(this Direction directions)
        {
            // Get the number of directions, excluding None.
            int directionCount = System.Enum.GetValues(typeof(Direction)).Length - 1;

            // Create a mask containing one bit for each direction.
            int directionMask = (1 << directionCount) - 1;

            // Shift all directions one position clockwise.
            int rotatedDirections = (int)directions << 1;

            // Wrap the last direction back to the first direction.
            int wrappedDirection = (int)directions >> (directionCount - 1);

            // Remove bits outside the valid direction range.
            rotatedDirections &= directionMask;

            // Combine the rotated and wrapped directions.
            return (Direction)(rotatedDirections | wrappedDirection);
        }
    }
}