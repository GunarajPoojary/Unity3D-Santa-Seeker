namespace SantaSeeker
{
    [System.Flags]
    public enum Direction // order starts from north then clockwise
    {
        None = 0,
        North = 100,
        East = 200,
        South = 300,
        West = 400
    }
}