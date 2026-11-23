namespace IllusionGame.Map
{
    public enum MapId : int
    {
        None = 0,
        EbbinghausStub = 1,
        JastrowStub = 2,
        MullerLyerStub = 3,
        GreyStrawberries = 10,
        CafeWall = 11,
        SteppingFeet = 12,
        Ebbinghaus = 13,
        VerticalHorizontal = 14,
        Hering = 15,
        Poggendorff = 16,
        ShepardTables = 17,
        // Deprecated/reserved: former Schroder Staircase stage. Keep value 18 unused for serialization safety.
        DeprecatedSchroderStaircase = 18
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

    public enum GamePhase : byte
    {
        Playing = 0,
        Results = 1
    }

    public enum AnswerType : byte
    {
        First = 0,
        Equal = 1,
        Second = 2
    }

    public enum StageInteractionType : byte
    {
        Choice = 0,
        Palette = 1,
        AngleAdjustment = 2,
        SizeAdjustment = 3
    }

    public enum StageResultType : byte
    {
        NoAnswer = 0,
        Correct = 1,
        Incorrect = 2,
        Perception = 3
    }
}
