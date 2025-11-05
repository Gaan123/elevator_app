namespace ElevatorSimulator.States
{
    /// <summary>
    /// State interface for elevator - implements State Design Pattern
    /// </summary>
    public interface IElevatorState
    {
        string StateName { get; }
        int FloorNumber { get; }
        void HandleRequest(ElevatorContext context, int targetFloor);
        void Enter(ElevatorContext context);
        void Exit(ElevatorContext context);
    }
}
