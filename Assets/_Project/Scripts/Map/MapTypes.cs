namespace IllusionGame.Map
{
    public enum MapId : int
    {
        None = 0,
        EbbinghausStub = 1,
        JastrowStub = 2,
        MullerLyerStub = 3
    }

    public enum NetworkDoorState : byte
    {
        Closed = 0,
        Loading = 1,
        Open = 2
    }

    public enum StageState : byte
    {
        Entering = 0,
        Question = 1,
        Reveal = 2,
        Completed = 3
    }
}
