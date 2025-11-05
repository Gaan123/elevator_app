using System.ComponentModel;
using ElevatorSimulator.Data;
using ElevatorSimulator.States;
using ElevatorSimulator.Helpers;

namespace ElevatorSimulator.Forms
{
    /// <summary>
    /// Main elevator simulation form
    /// </summary>
    public partial class MainForm : Form
    {
        // Elevator components
        private readonly ElevatorContext _elevatorContext;
        private readonly DatabaseManager _databaseManager;
        private readonly System.Windows.Forms.Timer _animationTimer;
        private BackgroundWorker _databaseWorker;

        // Animation properties
        private int _currentPosition;
        private int _targetPosition;
        private const int ANIMATION_SPEED = 5;
        private const int FLOOR_HEIGHT = 300; // Increased to make floor 1 lower
        private const int ELEVATOR_HEIGHT = 150;
        private const int ELEVATOR_WIDTH = 300;

        // Request queue system
        private Queue<int> _requestQueue = new Queue<int>();
        private bool _isMoving = false;

        // UI Components
        private Panel _elevatorShaft;
        private Panel _elevatorCar;
        private Label _elevatorDisplay;

        // Request buttons (one per floor)
        private Dictionary<int, Button> _requestButtons;

        // Control panel
        private Panel _controlPanel;
        private Dictionary<int, Button> _controlButtons;
        private Label _controlPanelDisplay;
        private Button _logButton;
        private Button _openDoorButton;
        private Button _closeDoorButton;

        // Floor displays
        private Dictionary<int, Label> _floorDisplays;
        private Dictionary<int, Label> _floorLabels;

        // Door panels (on elevator car)
        private Panel _leftDoor;
        private Panel _rightDoor;

        // Floor door panels (stationary at each floor)
        private Dictionary<int, Panel> _floorLeftDoors;
        private Dictionary<int, Panel> _floorRightDoors;

        private System.Windows.Forms.Timer _doorTimer;
        private bool _doorsOpen = false;
        private int _doorPosition = 0;
        private int _currentFloorForDoors = 0;

        // Auto-close door timer (8 seconds for manual open, 2 seconds for arrival)
        private System.Windows.Forms.Timer _doorAutoCloseTimer;
        private const int DOOR_OPEN_DURATION_MANUAL = 8000; // 8 seconds for manual open
        private const int DOOR_OPEN_DURATION_AUTO = 2000; // 2 seconds for arrival

        // Log display panel (always visible on right)
        private Panel _logPanel;
        private DataGridView _logGrid;
        private Button _clearLogButton;
        private System.Windows.Forms.Timer _logRefreshTimer;

        public MainForm()
        {
            // Initialize elevator context with State Pattern
            _elevatorContext = new ElevatorContext();

            // Register floors dynamically - Internal: 0=Floor 1, 1=Floor 2
            _elevatorContext.RegisterFloor(0, "Floor 1");
            _elevatorContext.RegisterFloor(1, "Floor 2");

            _elevatorContext.Initialize(0);

            // Initialize database with relative path
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ElevatorLog.db");
            _databaseManager = new DatabaseManager(dbPath);

            try
            {
                _databaseManager.Initialize();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize database: {ex.Message}", "Database Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            // Initialize animation timers
            _animationTimer = new System.Windows.Forms.Timer { Interval = 20 };
            _animationTimer.Tick += AnimationTimer_Tick;

            _doorTimer = new System.Windows.Forms.Timer { Interval = 15 };
            _doorTimer.Tick += DoorTimer_Tick;

            // Initialize auto-close door timer
            _doorAutoCloseTimer = new System.Windows.Forms.Timer { Interval = DOOR_OPEN_DURATION_AUTO };
            _doorAutoCloseTimer.Tick += DoorAutoCloseTimer_Tick;

            // Initialize log refresh timer
            _logRefreshTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _logRefreshTimer.Tick += LogRefreshTimer_Tick;

            // Initialize BackgroundWorker for async database operations
            InitializeBackgroundWorker();

            // Initialize UI components
            _requestButtons = new Dictionary<int, Button>();
            _controlButtons = new Dictionary<int, Button>();
            _floorDisplays = new Dictionary<int, Label>();
            _floorLabels = new Dictionary<int, Label>();
            _floorLeftDoors = new Dictionary<int, Panel>();
            _floorRightDoors = new Dictionary<int, Panel>();

            InitializeComponent();

            // Subscribe to elevator events
            _elevatorContext.OnArrival += ElevatorContext_OnArrival;
            _elevatorContext.OnMovementStart += ElevatorContext_OnMovementStart;

            // Set initial position
            _currentPosition = GetFloorYPosition(0);
            _targetPosition = _currentPosition;
            _elevatorCar.Top = _currentPosition;

            // Initialize all doors as closed
            const int DOOR_X_OFFSET = 50;
            foreach (var floor in _elevatorContext.GetRegisteredFloors())
            {
                if (_floorLeftDoors.ContainsKey(floor) && _floorRightDoors.ContainsKey(floor))
                {
                    _floorLeftDoors[floor].Left = DOOR_X_OFFSET;
                    _floorRightDoors[floor].Left = DOOR_X_OFFSET + ELEVATOR_WIDTH / 2;
                }
            }

            UpdateDisplays(_elevatorContext.CurrentFloor);
        }

        private void InitializeComponent()
        {
            this.Text = "Elevator Simulator - Two Floor Building";
            this.Size = new Size(1900, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimumSize = new Size(1900, 800);
            this.BackColor = Color.LightGray;

            // Try to load and set background image
            try
            {
                string bgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "new_white-tiles-background.jpg");
                if (File.Exists(bgPath))
                {
                    this.BackgroundImage = Image.FromFile(bgPath);
                    this.BackgroundImageLayout = ImageLayout.Tile;
                }
            }
            catch { }

            // LEFT SECTION: Elevator shaft (visual representation)
            _elevatorShaft = new Panel
            {
                Location = new Point(450, 80),
                Size = new Size(400, 650),
                BackColor = Color.Transparent,
                BorderStyle = BorderStyle.None
            };

            // Elevator car with elevator box image (no doors on car itself)
            _elevatorCar = new Panel
            {
                Location = new Point(50, 0),
                Size = new Size(ELEVATOR_WIDTH, ELEVATOR_HEIGHT),
                BackColor = Color.Transparent,
                BorderStyle = BorderStyle.None
            };

            // Load and apply elevator box image
            try
            {
                string elevatorBoxPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "elevator_box.jpg");
                if (File.Exists(elevatorBoxPath))
                {
                    _elevatorCar.BackgroundImage = Image.FromFile(elevatorBoxPath);
                    _elevatorCar.BackgroundImageLayout = ImageLayout.Stretch;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load elevator box image: {ex.Message}");
            }

            // Initialize dummy doors (not used but needed to avoid null references)
            _leftDoor = new Panel { Visible = false };
            _rightDoor = new Panel { Visible = false };

            // Elevator display (inside car) - removed for cleaner look
            _elevatorDisplay = new Label
            {
                Location = new Point(10, 30),
                Size = new Size(80, 30),
                Text = "0",
                Font = new Font("Arial", 20, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Yellow,
                BackColor = Color.Transparent,
                BorderStyle = BorderStyle.None
            };


            _elevatorShaft.Controls.Add(_elevatorCar);

            // Create floor door panels at each floor level
            int[] floorsForDoors = _elevatorContext.GetRegisteredFloors().ToArray();
            const int DOOR_X_OFFSET = 50; // Same as elevator car X position

            for (int i = floorsForDoors.Length - 1; i >= 0; i--)
            {
                int floor = floorsForDoors[i];
                int floorYPos = GetFloorYPosition(floor);

                // Left door for this floor
                var leftFloorDoor = new Panel
                {
                    Location = new Point(DOOR_X_OFFSET, floorYPos),
                    Size = new Size(ELEVATOR_WIDTH / 2, ELEVATOR_HEIGHT),
                    BackColor = Color.Transparent
                };

                // Right door for this floor
                var rightFloorDoor = new Panel
                {
                    Location = new Point(DOOR_X_OFFSET + ELEVATOR_WIDTH / 2, floorYPos),
                    Size = new Size(ELEVATOR_WIDTH / 2, ELEVATOR_HEIGHT),
                    BackColor = Color.Transparent
                };

                // Load gate images
                try
                {
                    string gatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "elevator_gate.png");
                    if (File.Exists(gatePath))
                    {
                        leftFloorDoor.BackgroundImage = Image.FromFile(gatePath);
                        leftFloorDoor.BackgroundImageLayout = ImageLayout.Stretch;
                        rightFloorDoor.BackgroundImage = Image.FromFile(gatePath);
                        rightFloorDoor.BackgroundImageLayout = ImageLayout.Stretch;
                    }
                    else
                    {
                        leftFloorDoor.BackgroundImage = ImageHelper.CreateDoorTexture(ELEVATOR_WIDTH / 2, ELEVATOR_HEIGHT, true);
                        leftFloorDoor.BackgroundImageLayout = ImageLayout.Stretch;
                        rightFloorDoor.BackgroundImage = ImageHelper.CreateDoorTexture(ELEVATOR_WIDTH / 2, ELEVATOR_HEIGHT, false);
                        rightFloorDoor.BackgroundImageLayout = ImageLayout.Stretch;
                    }
                }
                catch
                {
                    leftFloorDoor.BackgroundImage = ImageHelper.CreateDoorTexture(ELEVATOR_WIDTH / 2, ELEVATOR_HEIGHT, true);
                    leftFloorDoor.BackgroundImageLayout = ImageLayout.Stretch;
                    rightFloorDoor.BackgroundImage = ImageHelper.CreateDoorTexture(ELEVATOR_WIDTH / 2, ELEVATOR_HEIGHT, false);
                    rightFloorDoor.BackgroundImageLayout = ImageLayout.Stretch;
                }

                _elevatorShaft.Controls.Add(leftFloorDoor);
                _elevatorShaft.Controls.Add(rightFloorDoor);
                leftFloorDoor.BringToFront();
                rightFloorDoor.BringToFront();

                _floorLeftDoors[floor] = leftFloorDoor;
                _floorRightDoors[floor] = rightFloorDoor;
            }

            this.Controls.Add(_elevatorShaft);

            // Create floor indicators and request buttons (LEFT SIDE)
            int[] floors = _elevatorContext.GetRegisteredFloors().ToArray();
            for (int i = floors.Length - 1; i >= 0; i--)
            {
                int floor = floors[i];
                int yPosition = 80 + (floors.Length - 1 - i) * 300; // Adjusted spacing to match FLOOR_HEIGHT

                // Floor label (display user-friendly floor number: 1 or 2)
                var floorLabel = new Label
                {
                    Location = new Point(220, yPosition + 100),
                    Size = new Size(80, 30),
                    Text = $"Floor {floor + 1}",
                    Font = new Font("Arial", 11, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter
                };
                _floorLabels[floor] = floorLabel;
                this.Controls.Add(floorLabel);

                // Request button (outside elevator) with up/down images
                var requestButton = new Button
                {
                    Location = new Point(220, yPosition + 140),
                    Size = new Size(60, 60),
                    Text = "",
                    BackColor = Color.Transparent,
                    FlatStyle = FlatStyle.Flat,
                    Tag = floor
                };
                requestButton.FlatAppearance.BorderSize = 0;

                // Try to load up/down button images
                try
                {
                    string btnImagePath = "";
                    if (floor == 0) // Ground floor - use UP button
                    {
                        btnImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "elevator_btn_up.png");
                    }
                    else // Upper floor - use DOWN button
                    {
                        btnImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "elevator_btn_down.png");
                    }

                    if (File.Exists(btnImagePath))
                    {
                        requestButton.BackgroundImage = Image.FromFile(btnImagePath);
                        requestButton.BackgroundImageLayout = ImageLayout.Stretch;
                    }
                    else
                    {
                        requestButton.Text = $"Call\nFloor {floor + 1}";
                        requestButton.BackColor = Color.LightGreen;
                        requestButton.Font = new Font("Arial", 9, FontStyle.Bold);
                    }
                }
                catch
                {
                    requestButton.Text = $"Call\nFloor {floor + 1}";
                    requestButton.BackColor = Color.LightGreen;
                    requestButton.Font = new Font("Arial", 9, FontStyle.Bold);
                }

                requestButton.Click += RequestButton_Click;
                _requestButtons[floor] = requestButton;
                this.Controls.Add(requestButton);

                // Floor indicator (shows current floor)
                var floorDisplay = new Label
                {
                    Location = new Point(220, yPosition + 200),
                    Size = new Size(80, 50),
                    Text = floor == 0 ? "●" : "○",
                    Font = new Font("Arial", 28, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Black,
                    ForeColor = Color.LimeGreen,
                    BorderStyle = BorderStyle.FixedSingle
                };
                _floorDisplays[floor] = floorDisplay;
                this.Controls.Add(floorDisplay);
            }

            // Add floor tiles/background decorations - full background tile behind elevator area
            try
            {
                string floorTilesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "floor_tiles.png");
                if (File.Exists(floorTilesPath))
                {
                    // Create a large background tile panel behind the elevator shaft
                    var backgroundTile = new PictureBox
                    {
                        Location = new Point(180, 80),
                        Size = new Size(700, 650),
                        BackgroundImage = Image.FromFile(floorTilesPath),
                        BackgroundImageLayout = ImageLayout.Tile,
                        BackColor = Color.Transparent
                    };
                    this.Controls.Add(backgroundTile);
                    backgroundTile.SendToBack(); // Send to very back as floor background
                }
            }
            catch { }

            // MIDDLE SECTION: Control Panel
            _controlPanel = new Panel
            {
                Location = new Point(900, 80),
                Size = new Size(300, 650),
                BackColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.FixedSingle
            };

            var controlPanelLabel = new Label
            {
                Location = new Point(50, 10),
                Size = new Size(200, 30),
                Text = "Control Panel",
                Font = new Font("Arial", 14, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _controlPanel.Controls.Add(controlPanelLabel);

            // Door control label
            var doorControlLabel = new Label
            {
                Location = new Point(80, 310),
                Size = new Size(140, 25),
                Text = "Door Control",
                Font = new Font("Arial", 11, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.DarkSlateGray
            };
            _controlPanel.Controls.Add(doorControlLabel);

            // Control panel display
            _controlPanelDisplay = new Label
            {
                Location = new Point(90, 50),
                Size = new Size(120, 60),
                Text = "0",
                Font = new Font("Arial", 32, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Black,
                ForeColor = Color.Lime,
                BorderStyle = BorderStyle.FixedSingle
            };
            _controlPanel.Controls.Add(_controlPanelDisplay);

            // Control panel buttons with images - in reverse order (Floor 1 on top, Floor 0 on bottom)
            int[] floorsArray = _elevatorContext.GetRegisteredFloors().ToArray();
            int buttonY = 130;

            // Reverse order: higher floors first
            for (int i = floorsArray.Length - 1; i >= 0; i--)
            {
                int floor = floorsArray[i];
                var button = new Button
                {
                    Location = new Point(100, buttonY),
                    Size = new Size(80, 80),
                    Text = "",
                    BackColor = Color.Transparent,
                    FlatStyle = FlatStyle.Flat,
                    Tag = floor
                };
                button.FlatAppearance.BorderSize = 0;

                // Try to load floor button image (1.png for floor 1, 2.png for floor 2)
                try
                {
                    string floorBtnPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", $"{floor + 1}.png");
                    if (File.Exists(floorBtnPath))
                    {
                        button.BackgroundImage = Image.FromFile(floorBtnPath);
                        button.BackgroundImageLayout = ImageLayout.Stretch;
                    }
                    else
                    {
                        button.Text = (floor + 1).ToString();
                        button.Font = new Font("Arial", 18, FontStyle.Bold);
                        button.BackColor = Color.LightBlue;
                    }
                }
                catch
                {
                    button.Text = (floor + 1).ToString();
                    button.Font = new Font("Arial", 18, FontStyle.Bold);
                    button.BackColor = Color.LightBlue;
                }

                button.Click += ControlButton_Click;
                _controlButtons[floor] = button;
                _controlPanel.Controls.Add(button);
                buttonY += 90;
            }

            // Door control buttons with actual images
            _openDoorButton = new Button
            {
                Location = new Point(30, 340),
                Size = new Size(110, 60),
                Text = "",
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.Flat
            };
            _openDoorButton.FlatAppearance.BorderSize = 0;

            try
            {
                string openBtnPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "open_btn.png");
                if (File.Exists(openBtnPath))
                {
                    _openDoorButton.BackgroundImage = Image.FromFile(openBtnPath);
                    _openDoorButton.BackgroundImageLayout = ImageLayout.Stretch;
                }
                else
                {
                    _openDoorButton.Text = "OPEN";
                    _openDoorButton.BackColor = Color.LightGreen;
                }
            }
            catch
            {
                _openDoorButton.Text = "OPEN";
                _openDoorButton.BackColor = Color.LightGreen;
            }
            _openDoorButton.Click += OpenDoorButton_Click;
            _controlPanel.Controls.Add(_openDoorButton);

            _closeDoorButton = new Button
            {
                Location = new Point(160, 340),
                Size = new Size(110, 60),
                Text = "",
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.Flat
            };
            _closeDoorButton.FlatAppearance.BorderSize = 0;

            try
            {
                string closeBtnPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "close_btn.png");
                if (File.Exists(closeBtnPath))
                {
                    _closeDoorButton.BackgroundImage = Image.FromFile(closeBtnPath);
                    _closeDoorButton.BackgroundImageLayout = ImageLayout.Stretch;
                }
                else
                {
                    _closeDoorButton.Text = "CLOSE";
                    _closeDoorButton.BackColor = Color.LightCoral;
                }
            }
            catch
            {
                _closeDoorButton.Text = "CLOSE";
                _closeDoorButton.BackColor = Color.LightCoral;
            }
            _closeDoorButton.Click += CloseDoorButton_Click;
            _controlPanel.Controls.Add(_closeDoorButton);

            // Initialize log button
            _logButton = new Button { Visible = false };

            this.Controls.Add(_controlPanel);

            // Bring control panel to front to ensure it's always visible
            _controlPanel.BringToFront();

            // RIGHT SECTION: Operation Log Panel (Always Visible)
            _logPanel = new Panel
            {
                Location = new Point(1220, 80),
                Size = new Size(650, 650),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            var logLabel = new Label
            {
                Location = new Point(10, 10),
                Size = new Size(300, 30),
                Text = "Operation Log",
                Font = new Font("Arial", 14, FontStyle.Bold),
                ForeColor = Color.DarkBlue
            };
            _logPanel.Controls.Add(logLabel);

            // Clear Log button
            _clearLogButton = new Button
            {
                Location = new Point(530, 10),
                Size = new Size(100, 30),
                Text = "Clear Log",
                Font = new Font("Arial", 9, FontStyle.Bold),
                BackColor = Color.LightCoral
            };
            _clearLogButton.Click += ClearLogButton_Click;
            _logPanel.Controls.Add(_clearLogButton);

            // Log DataGridView
            _logGrid = new DataGridView
            {
                Location = new Point(10, 50),
                Size = new Size(630, 590),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.Fixed3D
            };
            _logPanel.Controls.Add(_logGrid);

            this.Controls.Add(_logPanel);

            // Bring log panel to front as well
            _logPanel.BringToFront();

            // Load initial logs (delay slightly to ensure everything is initialized)
            this.Load += (s, e) => {
                try
                {
                    LoadLogData();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Initial log load error: {ex.Message}");
                }
            };

            // Start auto-refresh timer
            _logRefreshTimer.Start();

            // Add elevator shaft decorative elements
            try
            {
                string leftSidePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "elevator_left.png");
                string rightSidePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "elevator_right.png");
                string topPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "elevator_top.png");

                // Left side of elevator shaft
                if (File.Exists(leftSidePath))
                {
                    var leftSide = new PictureBox
                    {
                        Location = new Point(370, 150),
                        Size = new Size(80, 550),
                        BackgroundImage = Image.FromFile(leftSidePath),
                        BackgroundImageLayout = ImageLayout.Stretch,
                        BackColor = Color.Transparent
                    };
                    this.Controls.Add(leftSide);
                }

                // Right side of elevator shaft
                if (File.Exists(rightSidePath))
                {
                    var rightSide = new PictureBox
                    {
                        Location = new Point(750, 150),
                        Size = new Size(80, 550),
                        BackgroundImage = Image.FromFile(rightSidePath),
                        BackgroundImageLayout = ImageLayout.Stretch,
                        BackColor = Color.Transparent
                    };
                    this.Controls.Add(rightSide);
                }

                // Top of elevator shaft
                if (File.Exists(topPath))
                {
                    var top = new PictureBox
                    {
                        Location = new Point(450, 80),
                        Size = new Size(400, 70),
                        BackgroundImage = Image.FromFile(topPath),
                        BackgroundImageLayout = ImageLayout.Stretch,
                        BackColor = Color.Transparent
                    };
                    this.Controls.Add(top);
                }
            }
            catch { }

            // Add title
            var titleLabel = new Label
            {
                Location = new Point(20, 10),
                Size = new Size(1860, 40),
                Text = "Elevator Simulation System - Two Floor Building",
                Font = new Font("Arial", 18, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.DarkBlue,
                BackColor = Color.Transparent
            };
            this.Controls.Add(titleLabel);
            titleLabel.BringToFront();

            // Final z-order adjustments - ensure UI panels are on top
            _controlPanel.BringToFront();
            _logPanel.BringToFront();
        }

        /// <summary>
        /// Initialize BackgroundWorker for database operations
        /// </summary>
        private void InitializeBackgroundWorker()
        {
            _databaseWorker = new BackgroundWorker();
            _databaseWorker.DoWork += DatabaseWorker_DoWork;
            _databaseWorker.RunWorkerCompleted += DatabaseWorker_RunWorkerCompleted;
        }

        private void DatabaseWorker_DoWork(object? sender, DoWorkEventArgs e)
        {
            try
            {
                if (e.Argument is LogEntry logEntry)
                {
                    _databaseManager.LogOperation(
                        logEntry.FloorNumber,
                        logEntry.Operation,
                        logEntry.Message);
                }
            }
            catch (Exception ex)
            {
                e.Result = ex;
            }
        }

        private void DatabaseWorker_RunWorkerCompleted(object? sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Result is Exception ex)
            {
                // Log error silently to not disrupt user experience
                Console.WriteLine($"Database logging error: {ex.Message}");
            }
        }

        /// <summary>
        /// Request queue system: Add a floor request to the queue
        /// If elevator is not moving, process immediately
        /// </summary>
        private void RequestFloor(int floor)
        {
            // If already at this floor and not moving, just open doors
            if (_elevatorContext.CurrentFloor == floor && !_isMoving)
            {
                if (!_doorsOpen)
                {
                    OpenDoors(DOOR_OPEN_DURATION_AUTO);
                }
                return;
            }

            // If already in queue, don't add duplicate
            if (_requestQueue.Contains(floor))
            {
                return;
            }

            // Add to queue
            _requestQueue.Enqueue(floor);

            // If not currently moving, process immediately
            if (!_isMoving)
            {
                ProcessNextRequest();
            }
        }

        /// <summary>
        /// Process the next request in the queue
        /// </summary>
        private void ProcessNextRequest()
        {
            // If already moving or no requests, do nothing
            if (_isMoving || _requestQueue.Count == 0)
            {
                return;
            }

            // Get next request
            int targetFloor = _requestQueue.Dequeue();

            // If already at this floor, just open doors and process next
            if (_elevatorContext.CurrentFloor == targetFloor)
            {
                if (!_doorsOpen)
                {
                    OpenDoors(DOOR_OPEN_DURATION_AUTO);
                }
                // Process next request after short delay
                Task.Delay(500).ContinueWith(t =>
                {
                    this.Invoke(() => ProcessNextRequest());
                });
                return;
            }

            // Close doors if open
            if (_doorsOpen)
            {
                CloseDoors();
            }

            // Mark as moving
            _isMoving = true;

            // Request elevator to move
            _elevatorContext.RequestFloor(targetFloor);
        }

        /// <summary>
        /// Handle request button clicks (call buttons at each floor)
        /// </summary>
        private void RequestButton_Click(object? sender, EventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is int floor)
                {
                    // Highlight button temporarily
                    var originalColor = button.BackColor;
                    button.BackColor = Color.Yellow;

                    // Add request to queue (will be processed when elevator is available)
                    RequestFloor(floor);

                    // Reset button color after short delay
                    Task.Delay(500).ContinueWith(t =>
                    {
                        this.Invoke(() => button.BackColor = originalColor);
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing request: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Handle control panel button clicks (inside elevator)
        /// </summary>
        private void ControlButton_Click(object? sender, EventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is int floor)
                {
                    // Highlight button temporarily
                    var originalColor = button.BackColor;
                    button.BackColor = Color.Yellow;

                    // Add request to queue (will be processed when elevator is available)
                    RequestFloor(floor);

                    // Reset button color after short delay
                    Task.Delay(500).ContinueWith(t =>
                    {
                        this.Invoke(() => button.BackColor = originalColor);
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing request: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Handle elevator movement start event
        /// </summary>
        private void ElevatorContext_OnMovementStart(int fromFloor, int toFloor)
        {
            try
            {
                this.Invoke(() =>
                {
                    // Close doors before moving
                    const int DOOR_X_OFFSET = 50;
                    if (_doorsOpen)
                    {
                        _currentFloorForDoors = fromFloor;
                        _doorsOpen = false;
                        _doorTimer.Stop();

                        // Immediately close doors at departure floor
                        if (_floorLeftDoors.ContainsKey(fromFloor) && _floorRightDoors.ContainsKey(fromFloor))
                        {
                            _floorLeftDoors[fromFloor].Left = DOOR_X_OFFSET;
                            _floorRightDoors[fromFloor].Left = DOOR_X_OFFSET + ELEVATOR_WIDTH / 2;
                        }
                    }

                    // Calculate target position
                    _targetPosition = GetFloorYPosition(toFloor);

                    // Start animation
                    _animationTimer.Start();

                    // Log to database asynchronously
                    if (!_databaseWorker.IsBusy)
                    {
                        _databaseWorker.RunWorkerAsync(new LogEntry
                        {
                            FloorNumber = fromFloor + 1,
                            Operation = "Departing",
                            Message = $"Moving from floor {fromFloor + 1} to floor {toFloor + 1}"
                        });
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling movement start: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle elevator arrival event
        /// </summary>
        private void ElevatorContext_OnArrival(int floor, string message)
        {
            try
            {
                this.Invoke(() =>
                {
                    UpdateDisplays(floor);

                    // Log to database asynchronously
                    if (!_databaseWorker.IsBusy)
                    {
                        _databaseWorker.RunWorkerAsync(new LogEntry
                        {
                            FloorNumber = floor + 1,
                            Operation = "Arrived",
                            Message = message
                        });
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling arrival: {ex.Message}");
            }
        }

        /// <summary>
        /// Animation timer for smooth elevator movement
        /// </summary>
        private void AnimationTimer_Tick(object? sender, EventArgs e)
        {
            bool reachedTarget = false;

            if (_currentPosition < _targetPosition)
            {
                _currentPosition += ANIMATION_SPEED;
                if (_currentPosition >= _targetPosition)
                {
                    _currentPosition = _targetPosition;
                    _animationTimer.Stop();
                    reachedTarget = true;
                }
            }
            else if (_currentPosition > _targetPosition)
            {
                _currentPosition -= ANIMATION_SPEED;
                if (_currentPosition <= _targetPosition)
                {
                    _currentPosition = _targetPosition;
                    _animationTimer.Stop();
                    reachedTarget = true;
                }
            }

            _elevatorCar.Top = _currentPosition;

            // Open doors ONLY when animation completes (elevator fully stopped)
            if (reachedTarget)
            {
                // Mark as no longer moving
                _isMoving = false;

                OpenDoors();

                // Process next request in queue after doors open and auto-close
                // Wait for door auto-close duration + small buffer
                int delayTime = DOOR_OPEN_DURATION_AUTO + 500;
                Task.Delay(delayTime).ContinueWith(t =>
                {
                    this.Invoke(() => ProcessNextRequest());
                });
            }
        }

        /// <summary>
        /// Door animation timer
        /// </summary>
        private void DoorTimer_Tick(object? sender, EventArgs e)
        {
            const int MAX_DOOR_POSITION = ELEVATOR_WIDTH / 2;
            const int DOOR_X_OFFSET = 50;

            // Get doors for current floor
            if (!_floorLeftDoors.ContainsKey(_currentFloorForDoors) || !_floorRightDoors.ContainsKey(_currentFloorForDoors))
            {
                _doorTimer.Stop();
                return;
            }

            var leftDoor = _floorLeftDoors[_currentFloorForDoors];
            var rightDoor = _floorRightDoors[_currentFloorForDoors];

            if (_doorsOpen)
            {
                // Opening doors - move them apart
                if (_doorPosition < MAX_DOOR_POSITION)
                {
                    _doorPosition += 3;
                    leftDoor.Left = DOOR_X_OFFSET - _doorPosition;
                    rightDoor.Left = DOOR_X_OFFSET + ELEVATOR_WIDTH / 2 + _doorPosition;
                }
                else
                {
                    _doorTimer.Stop();
                }
            }
            else
            {
                // Closing doors - bring them back together
                if (_doorPosition > 0)
                {
                    _doorPosition -= 3;
                    leftDoor.Left = DOOR_X_OFFSET - _doorPosition;
                    rightDoor.Left = DOOR_X_OFFSET + ELEVATOR_WIDTH / 2 + _doorPosition;
                }
                else
                {
                    _doorTimer.Stop();
                }
            }
        }

        private void OpenDoors()
        {
            OpenDoors(DOOR_OPEN_DURATION_AUTO);
        }

        private void OpenDoors(int autoCloseDuration)
        {
            _currentFloorForDoors = _elevatorContext.CurrentFloor;
            _doorPosition = 0; // Reset door position
            _doorsOpen = true;
            _doorTimer.Start();

            // Start auto-close timer with specified duration
            _doorAutoCloseTimer.Stop(); // Stop any existing timer
            _doorAutoCloseTimer.Interval = autoCloseDuration;
            _doorAutoCloseTimer.Start(); // Start countdown
        }

        private void CloseDoors()
        {
            _currentFloorForDoors = _elevatorContext.CurrentFloor;
            _doorsOpen = false;
            _doorTimer.Start();

            // Stop auto-close timer when manually closing
            _doorAutoCloseTimer.Stop();
        }

        /// <summary>
        /// Auto-close timer tick - closes doors after specified duration
        /// </summary>
        private void DoorAutoCloseTimer_Tick(object? sender, EventArgs e)
        {
            _doorAutoCloseTimer.Stop();

            // Only auto-close if doors are still open
            if (_doorsOpen)
            {
                CloseDoors();

                // Log the auto-close
                if (!_databaseWorker.IsBusy)
                {
                    _databaseWorker.RunWorkerAsync(new LogEntry
                    {
                        FloorNumber = _elevatorContext.CurrentFloor + 1,
                        Operation = "Auto Door Close",
                        Message = $"Doors automatically closed after {_doorAutoCloseTimer.Interval / 1000} seconds"
                    });
                }
            }
        }

        /// <summary>
        /// Update all displays to show current floor
        /// Displays user-friendly floor numbers (1, 2) instead of internal (0, 1)
        /// </summary>
        private void UpdateDisplays(int floor)
        {
            // Update elevator display (show user-friendly floor: 1 or 2)
            _elevatorDisplay.Text = (floor + 1).ToString();

            // Update control panel display (show user-friendly floor: 1 or 2)
            _controlPanelDisplay.Text = (floor + 1).ToString();

            // Update floor displays
            foreach (var kvp in _floorDisplays)
            {
                kvp.Value.Text = kvp.Key == floor ? "●" : "○";
                kvp.Value.ForeColor = kvp.Key == floor ? Color.Green : Color.Black;
            }
        }

        /// <summary>
        /// Calculate Y position for a floor
        /// </summary>
        private int GetFloorYPosition(int floor)
        {
            int totalFloors = _elevatorContext.GetRegisteredFloors().Count();
            int maxFloor = _elevatorContext.GetRegisteredFloors().Max();

            // Calculate position from top (floor 1 is at top, floor 0 at bottom)
            return (maxFloor - floor) * FLOOR_HEIGHT;
        }

        /// <summary>
        /// Manual door open button click handler
        /// </summary>
        private void OpenDoorButton_Click(object? sender, EventArgs e)
        {
            try
            {
                // Check if elevator is moving
                if (_animationTimer.Enabled)
                {
                    MessageBox.Show("Cannot open doors while elevator is moving!", "Safety Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Open doors with 8 second duration for manual open
                if (!_doorsOpen)
                {
                    OpenDoors(DOOR_OPEN_DURATION_MANUAL); // 8 seconds for manual open

                    // Log the manual door operation
                    if (!_databaseWorker.IsBusy)
                    {
                        _databaseWorker.RunWorkerAsync(new LogEntry
                        {
                            FloorNumber = _elevatorContext.CurrentFloor + 1,
                            Operation = "Manual Door Control",
                            Message = $"Doors manually opened at floor {_elevatorContext.CurrentFloor + 1} (will auto-close in 8 seconds)"
                        });
                    }

                    // Visual feedback
                    try
                    {
                        var originalColor = _openDoorButton.BackColor;
                        _openDoorButton.BackColor = Color.Green;
                        Task.Delay(200).ContinueWith(t =>
                        {
                            if (!this.IsDisposed)
                                this.Invoke(() => _openDoorButton.BackColor = originalColor);
                        });
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening doors: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Manual door close button click handler
        /// </summary>
        private void CloseDoorButton_Click(object? sender, EventArgs e)
        {
            try
            {
                // Close doors
                if (_doorsOpen)
                {
                    CloseDoors();

                    // Log the manual door operation
                    if (!_databaseWorker.IsBusy)
                    {
                        _databaseWorker.RunWorkerAsync(new LogEntry
                        {
                            FloorNumber = _elevatorContext.CurrentFloor + 1,
                            Operation = "Manual Door Control",
                            Message = $"Doors manually closed at floor {_elevatorContext.CurrentFloor + 1}"
                        });
                    }

                    // Visual feedback
                    try
                    {
                        var originalColor = _closeDoorButton.BackColor;
                        _closeDoorButton.BackColor = Color.Red;
                        Task.Delay(200).ContinueWith(t =>
                        {
                            if (!this.IsDisposed)
                                this.Invoke(() => _closeDoorButton.BackColor = originalColor);
                        });
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error closing doors: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Load log data from database into DataGridView
        /// </summary>
        private void LoadLogData()
        {
            try
            {
                // Check if grid is initialized
                if (_logGrid == null)
                {
                    Console.WriteLine("LogGrid is not initialized yet");
                    return;
                }

                var logs = _databaseManager.GetAllLogs();

                if (logs == null)
                {
                    Console.WriteLine("No logs returned from database");
                    return;
                }

                _logGrid.DataSource = logs;

                // Customize column headers if needed
                if (_logGrid.Columns.Count > 0)
                {
                    // Use index-based access to avoid null reference
                    try
                    {
                        foreach (DataGridViewColumn col in _logGrid.Columns)
                        {
                            if (col.Name == "Id")
                                col.Width = 50;
                            else if (col.Name == "Timestamp")
                                col.DefaultCellStyle.Format = "HH:mm:ss";
                            else if (col.Name == "FloorNumber")
                                col.HeaderText = "Floor";
                        }
                    }
                    catch (Exception colEx)
                    {
                        Console.WriteLine($"Error customizing columns: {colEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading log data: {ex.Message}");
                // Don't show MessageBox here as it might interrupt the UI
            }
        }

        /// <summary>
        /// Timer tick event for auto-refreshing log
        /// </summary>
        private void LogRefreshTimer_Tick(object? sender, EventArgs e)
        {
            LoadLogData();
        }

        /// <summary>
        /// Clear log button click handler
        /// </summary>
        private void ClearLogButton_Click(object? sender, EventArgs e)
        {
            try
            {
                var result = MessageBox.Show(
                    "Are you sure you want to clear all logs? This action cannot be undone.",
                    "Confirm Clear Logs",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.Yes)
                {
                    _databaseManager.ClearLogs();
                    LoadLogData();
                    MessageBox.Show("Logs cleared successfully.", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error clearing logs: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Show log viewer in separate window
        /// </summary>
        private void LogButton_Click(object? sender, EventArgs e)
        {
            try
            {
                using (var logForm = new LogViewerForm(_databaseManager))
                {
                    logForm.ShowDialog(this);
                }
                // Refresh the inline log after closing the window
                LoadLogData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening log viewer: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animationTimer?.Dispose();
                _doorTimer?.Dispose();
                _doorAutoCloseTimer?.Dispose();
                _logRefreshTimer?.Dispose();
                _databaseWorker?.Dispose();
                _databaseManager?.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// Helper class for async database logging
        /// </summary>
        private class LogEntry
        {
            public int FloorNumber { get; set; }
            public string Operation { get; set; } = string.Empty;
            public string? Message { get; set; }
        }
    }
}
