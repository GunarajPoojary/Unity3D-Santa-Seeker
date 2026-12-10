namespace SantaSeeker
{
    [System.Flags]
    public enum Direction // order starts from north direction then goes clockwise
    {
        None = 0,
        North = 1 << 0, // 1
        East = 1 << 1, // 2
        South = 1 << 2, // 4
        West = 1 << 3 // 8
    }
}