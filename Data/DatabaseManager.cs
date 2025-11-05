using System.Data;
using System.Data.SQLite;

namespace ElevatorSimulator.Data
{
    /// <summary>
    /// Database manager for elevator operation logging using disconnected model
    /// </summary>
    public class DatabaseManager : IDisposable
    {
        private readonly string _connectionString;
        private SQLiteConnection? _connection;
        private SQLiteDataAdapter? _dataAdapter;
        private DataTable? _logDataTable;
        private bool _disposed = false;

        public DatabaseManager(string databasePath)
        {
            // Use relative path for portability
            _connectionString = $"Data Source={databasePath};Version=3;";
        }

        /// <summary>
        /// Initialize database and create table if not exists
        /// Sets up disconnected model with DataAdapter
        /// </summary>
        public void Initialize()
        {
            try
            {
                _connection = new SQLiteConnection(_connectionString);
                _connection.Open();

                // Create table if not exists
                string createTableQuery = @"
                    CREATE TABLE IF NOT EXISTS ElevatorLog (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Timestamp DATETIME NOT NULL,
                        FloorNumber INTEGER NOT NULL,
                        Operation VARCHAR(100) NOT NULL,
                        Message TEXT
                    )";

                using (var command = new SQLiteCommand(createTableQuery, _connection))
                {
                    command.ExecuteNonQuery();
                }

                // Initialize DataAdapter with commands for disconnected model
                InitializeDataAdapter();

                // Load initial data into DataTable
                _logDataTable = new DataTable();
                _dataAdapter!.Fill(_logDataTable);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to initialize database: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Initialize DataAdapter with Insert, Update, Delete commands
        /// </summary>
        private void InitializeDataAdapter()
        {
            // Select command for loading data
            string selectQuery = @"
                SELECT
                    Id,
                    Timestamp,
                    FloorNumber,
                    Operation,
                    Message
                FROM ElevatorLog
                ORDER BY Id";

            var selectCommand = new SQLiteCommand(selectQuery, _connection);
            _dataAdapter = new SQLiteDataAdapter(selectCommand);

            // Insert command for DataAdapter.Update()
            string insertQuery = @"
                INSERT INTO ElevatorLog (Timestamp, FloorNumber, Operation, Message)
                VALUES (@Timestamp, @FloorNumber, @Operation, @Message)";

            var insertCommand = new SQLiteCommand(insertQuery, _connection);
            insertCommand.Parameters.Add("@Timestamp", DbType.DateTime, 0, "Timestamp");
            insertCommand.Parameters.Add("@FloorNumber", DbType.Int32, 0, "FloorNumber");
            insertCommand.Parameters.Add("@Operation", DbType.String, 100, "Operation");
            insertCommand.Parameters.Add("@Message", DbType.String, 0, "Message");
            _dataAdapter.InsertCommand = insertCommand;

            // Update command (optional, but good practice)
            string updateQuery = @"
                UPDATE ElevatorLog
                SET Timestamp = @Timestamp,
                    FloorNumber = @FloorNumber,
                    Operation = @Operation,
                    Message = @Message
                WHERE Id = @Id";

            var updateCommand = new SQLiteCommand(updateQuery, _connection);
            updateCommand.Parameters.Add("@Timestamp", DbType.DateTime, 0, "Timestamp");
            updateCommand.Parameters.Add("@FloorNumber", DbType.Int32, 0, "FloorNumber");
            updateCommand.Parameters.Add("@Operation", DbType.String, 100, "Operation");
            updateCommand.Parameters.Add("@Message", DbType.String, 0, "Message");
            updateCommand.Parameters.Add("@Id", DbType.Int32, 0, "Id");
            _dataAdapter.UpdateCommand = updateCommand;

            // Delete command (optional, but good practice)
            string deleteQuery = "DELETE FROM ElevatorLog WHERE Id = @Id";
            var deleteCommand = new SQLiteCommand(deleteQuery, _connection);
            deleteCommand.Parameters.Add("@Id", DbType.Int32, 0, "Id");
            _dataAdapter.DeleteCommand = deleteCommand;
        }

        /// <summary>
        /// Log an elevator operation using disconnected model with DataAdapter.Update()
        /// </summary>
        public void LogOperation(int floorNumber, string operation, string? message = null)
        {
            try
            {
                if (_logDataTable == null || _dataAdapter == null)
                {
                    throw new InvalidOperationException("Database not initialized");
                }

                // Add new row to DataTable (disconnected - in memory)
                DataRow newRow = _logDataTable.NewRow();
                newRow["Timestamp"] = DateTime.Now;
                newRow["FloorNumber"] = floorNumber;
                newRow["Operation"] = operation;
                newRow["Message"] = message ?? string.Empty;
                _logDataTable.Rows.Add(newRow);

                // Persist changes to database using DataAdapter.Update() (DISCONNECTED MODEL)
                _dataAdapter.Update(_logDataTable);

                // Accept changes to mark rows as unchanged
                _logDataTable.AcceptChanges();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to log operation: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Retrieve all log entries using DISCONNECTED MODEL
        /// Returns a copy of the DataTable for display purposes
        /// </summary>
        public DataTable GetAllLogs()
        {
            try
            {
                if (_logDataTable == null || _dataAdapter == null)
                {
                    throw new InvalidOperationException("Database not initialized");
                }

                // Refresh from database to get latest data (disconnected model)
                _logDataTable.Clear();
                _dataAdapter.Fill(_logDataTable);

                // Create a sorted view for display (newest first)
                DataView sortedView = _logDataTable.DefaultView;
                sortedView.Sort = "Timestamp DESC";

                // Return a copy of the sorted data
                return sortedView.ToTable();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to retrieve logs: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Get logs within a date range
        /// </summary>
        public DataTable GetLogsByDateRange(DateTime startDate, DateTime endDate)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                {
                    throw new InvalidOperationException("Database not initialized");
                }

                string selectQuery = @"
                    SELECT
                        Id,
                        Timestamp,
                        FloorNumber,
                        Operation,
                        Message
                    FROM ElevatorLog
                    WHERE Timestamp BETWEEN @StartDate AND @EndDate
                    ORDER BY Timestamp DESC";

                using (var command = new SQLiteCommand(selectQuery, _connection))
                {
                    command.Parameters.AddWithValue("@StartDate", startDate);
                    command.Parameters.AddWithValue("@EndDate", endDate);

                    using (var adapter = new SQLiteDataAdapter(command))
                    {
                        var dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        return dataTable;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to retrieve logs: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Clear all logs using disconnected model
        /// </summary>
        public void ClearLogs()
        {
            try
            {
                if (_logDataTable == null || _dataAdapter == null)
                {
                    throw new InvalidOperationException("Database not initialized");
                }

                // Mark all rows for deletion (disconnected model)
                foreach (DataRow row in _logDataTable.Rows)
                {
                    row.Delete();
                }

                // Persist deletions to database using DataAdapter.Update()
                _dataAdapter.Update(_logDataTable);

                // Accept changes to clear the deleted rows from memory
                _logDataTable.AcceptChanges();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to clear logs: {ex.Message}", ex);
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // Dispose DataAdapter and DataTable
                    _dataAdapter?.Dispose();
                    _logDataTable?.Dispose();

                    // Dispose connection
                    _connection?.Close();
                    _connection?.Dispose();
                }
                _disposed = true;
            }
        }
    }
}
