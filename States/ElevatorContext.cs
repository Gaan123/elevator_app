namespace ElevatorSimulator.States
{
    /// <summary>
    /// Elevator context that manages state transitions
    /// Implements State Design Pattern and supports OCP
    /// </summary>
    public class ElevatorContext
    {
        private IElevatorState? _currentState;
        private readonly Dictionary<int, IElevatorState> _states;

        // Delegates for event notifications
        public delegate void ArrivalHandler(int floor, string message);
        public delegate void MovementHandler(int fromFloor, int toFloor);

        public event ArrivalHandler? OnArrival;
        public event MovementHandler? OnMovementStart;

        public IElevatorState? CurrentState => _currentState;
        public int CurrentFloor => _currentState?.FloorNumber ?? 0;

        public ElevatorContext()
        {
            _states = new Dictionary<int, IElevatorState>();
        }

        /// <summary>
        /// Register a floor state - supports OCP by allowing dynamic floor addition
        /// </summary>
        public void RegisterFloor(int floorNumber, string? customName = null)
        {
            if (!_states.ContainsKey(floorNumber))
            {
                _states[floorNumber] = new FloorState(floorNumber, customName);
            }
        }

        /// <summary>
        /// Initialize elevator to a specific floor
        /// </summary>
        public void Initialize(int startFloor)
        {
            if (_states.ContainsKey(startFloor))
            {
                _currentState = _states[startFloor];
                _currentState.Enter(this);
            }
            else
            {
                throw new InvalidOperationException($"Floor {startFloor} not registered");
            }
        }

        /// <summary>
        /// Request elevator to move to target floor
        /// </summary>
        public void RequestFloor(int targetFloor)
        {
            if (_currentState == null)
            {
                throw new InvalidOperationException("Elevator not initialized");
            }

            if (!_states.ContainsKey(targetFloor))
            {
                throw new ArgumentException($"Invalid floor number: {targetFloor}");
            }

            _currentState.HandleRequest(this, targetFloor);
        }

        /// <summary>
        /// Transition to a new floor state
        /// </summary>
        public void TransitionTo(int targetFloor)
        {
            if (!_states.ContainsKey(targetFloor))
            {
                throw new ArgumentException($"Invalid floor number: {targetFloor}");
            }

            if (_currentState != null)
            {
                int fromFloor = _currentState.FloorNumber;
                _currentState.Exit(this);

                OnMovementStart?.Invoke(fromFloor, targetFloor);

                _currentState = _states[targetFloor];
                _currentState.Enter(this);
            }
        }

        /// <summary>
        /// Get all registered floor numbers - useful for UI generation
        /// </summary>
        public IEnumerable<int> GetRegisteredFloors()
        {
            return _states.Keys.OrderBy(k => k);
        }

        /// <summary>
        /// Raise the OnArrival event - allows states to trigger arrival notifications
        /// </summary>
        public void RaiseOnArrival(int floor, string message)
        {
            OnArrival?.Invoke(floor, message);
        }
    }
}
