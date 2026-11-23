namespace IllusionGame.Map
{
    public interface IDiscreteAdjustmentExperiment
    {
        int MinimumValue { get; }
        int MaximumValue { get; }
        int LocalValue { get; }
        void SetLocalValue(int value);
    }
}
