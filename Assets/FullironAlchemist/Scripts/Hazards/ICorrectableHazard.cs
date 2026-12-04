namespace Fulliron.Alchemy
{
    public interface ICorrectableHazard
    {
        bool IsActive { get; }
        void Correct();
    }
}
