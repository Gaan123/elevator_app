namespace ElevatorSimulator.States
{
    /// <summary>
    /// Base class for floor states - supports Open-Closed Principle (OCP)
    /// New floors can be added by creating new FloorState instances without modifying existing code
    /// </summary>
    public class FloorState : IElevatorState
    {
        public string StateName { get; }
        public int FloorNumber { get; }

        public FloorState(int floorNumber, string? customName = null)
        {
            FloorNumber = floorNumber;
            StateName = customName ?? $"Floor {floorNumber}";
        }

        public virtual void HandleRequest(ElevatorContext context, int targetFloor)
        {
            if (targetFloor == FloorNumber)
            {
                // Already at target floor, just open doors
                context.RaiseOnArrival(FloorNumber, "Already at floor");
                return;
            }

            // Move to target floor
            context.TransitionTo(targetFloor);
        }

        public virtual void Enter(ElevatorContext context)
        {
            context.RaiseOnArrival(FloorNumber, $"Arrived at {StateName}");
        }

        public virtual void Exit(ElevatorContext context)
        {
            // Can add exit logic here if needed
        }
    }
}
