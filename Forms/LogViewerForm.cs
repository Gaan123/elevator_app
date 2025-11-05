using System.ComponentModel;
using System.Data;
using ElevatorSimulator.Data;

namespace ElevatorSimulator.Forms
{
    /// <summary>
    /// Form to display elevator operation logs
    /// Task 3: Displays historical information from database
    /// Task 5.2: Uses BackgroundWorker for database operations
    /// </summary>
    public partial class LogViewerForm : Form
    {
        private readonly DatabaseManager _databaseManager;
        private DataGridView _logGrid;
        private Button _refreshButton;
        private Button _clearButton;
        private Button _closeButton;
        private Label _statusLabel;
        private BackgroundWorker _backgroundWorker;

        public LogViewerForm(DatabaseManager databaseManager)
        {
            _databaseManager = databaseManager;
            InitializeComponent();
            InitializeBackgroundWorker();
            LoadLogs();
        }

        private void InitializeComponent()
        {
            this.Text = "Elevator Operation Log";
            this.Size = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            // DataGridView for logs
            _logGrid = new DataGridView
            {
                Location = new Point(20, 20),
                Size = new Size(840, 450),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White
            };

            // Status label
            _statusLabel = new Label
            {
                Location = new Point(20, 480),
                Size = new Size(840, 20),
                Text = "Ready"
            };

            // Refresh button
            _refreshButton = new Button
            {
                Location = new Point(20, 510),
                Size = new Size(100, 35),
                Text = "Refresh",
                BackColor = Color.LightBlue
            };
            _refreshButton.Click += RefreshButton_Click;

            // Clear button
            _clearButton = new Button
            {
                Location = new Point(130, 510),
                Size = new Size(100, 35),
                Text = "Clear Logs",
                BackColor = Color.LightCoral
            };
            _clearButton.Click += ClearButton_Click;

            // Close button
            _closeButton = new Button
            {
                Location = new Point(760, 510),
                Size = new Size(100, 35),
                Text = "Close"
            };
            _closeButton.Click += (s, e) => this.Close();

            this.Controls.Add(_logGrid);
            this.Controls.Add(_statusLabel);
            this.Controls.Add(_refreshButton);
            this.Controls.Add(_clearButton);
            this.Controls.Add(_closeButton);
        }

        /// <summary>
        /// Task 5.2: Initialize BackgroundWorker for async database operations
        /// </summary>
        private void InitializeBackgroundWorker()
        {
            _backgroundWorker = new BackgroundWorker
            {
                WorkerReportsProgress = true,
                WorkerSupportsCancellation = false
            };

            _backgroundWorker.DoWork += BackgroundWorker_DoWork;
            _backgroundWorker.ProgressChanged += BackgroundWorker_ProgressChanged;
            _backgroundWorker.RunWorkerCompleted += BackgroundWorker_RunWorkerCompleted;
        }

        private void BackgroundWorker_DoWork(object? sender, DoWorkEventArgs e)
        {
            try
            {
                var worker = sender as BackgroundWorker;
                worker?.ReportProgress(0, "Loading logs from database...");

                // Simulate database operation in background
                var logs = _databaseManager.GetAllLogs();

                e.Result = logs;
                worker?.ReportProgress(100, "Logs loaded successfully");
            }
            catch (Exception ex)
            {
                e.Result = ex;
            }
        }

        private void BackgroundWorker_ProgressChanged(object? sender, ProgressChangedEventArgs e)
        {
            if (e.UserState is string message)
            {
                _statusLabel.Text = message;
            }
        }

        private void BackgroundWorker_RunWorkerCompleted(object? sender, RunWorkerCompletedEventArgs e)
        {
            try
            {
                if (e.Result is Exception ex)
                {
                    MessageBox.Show($"Error loading logs: {ex.Message}", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    _statusLabel.Text = "Error loading logs";
                }
                else if (e.Result is DataTable dt)
                {
                    _logGrid.DataSource = dt;
                    _statusLabel.Text = $"Loaded {dt.Rows.Count} log entries";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error displaying logs: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                EnableControls(true);
            }
        }

        private void LoadLogs()
        {
            try
            {
                EnableControls(false);
                _statusLabel.Text = "Loading logs...";

                if (!_backgroundWorker.IsBusy)
                {
                    _backgroundWorker.RunWorkerAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error initiating log load: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                EnableControls(true);
            }
        }

        private void RefreshButton_Click(object? sender, EventArgs e)
        {
            LoadLogs();
        }

        private void ClearButton_Click(object? sender, EventArgs e)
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
                    LoadLogs();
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

        private void EnableControls(bool enabled)
        {
            _refreshButton.Enabled = enabled;
            _clearButton.Enabled = enabled;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _backgroundWorker?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
