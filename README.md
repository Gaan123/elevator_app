# Elevator Simulator - Two Floor Building

A comprehensive Windows Forms application simulating a two-floor elevator system, developed in C# with .NET 8.0. This project demonstrates advanced programming concepts including State Design Pattern, database integration, asynchronous operations, and GUI animation.

## Features

### Core Functionality
- **Two-Floor Elevator System** - Ground floor (0) and First floor (1)
- **Request Buttons** - Call elevator from each floor
- **Control Panel** - Internal elevator controls with buttons and digital display
- **Real-time Floor Displays** - Visual indicators at each floor showing elevator position
- **Smooth Animation** - Elevator movement and door operations
- **Operation Logging** - SQLite database storing all elevator operations
- **Log Viewer** - View historical operation data with filtering options

### Advanced Features
- **State Design Pattern** - Extensible architecture following OCP (Open-Closed Principle)
- **Delegation & Events** - Event-driven architecture for elevator operations
- **Asynchronous Operations** - BackgroundWorker for non-blocking database operations
- **Exception Handling** - Robust error handling throughout the application
- **Portable Database** - Relative path configuration for easy deployment

## Requirements

### System Requirements
- **Operating System:** Windows 10 or later
- **.NET SDK:** 8.0 or higher
- **RAM:** 2 GB minimum
- **Disk Space:** 50 MB

### Development Requirements (for building from source)
- Visual Studio 2022 or later (with .NET desktop development workload)
- OR Visual Studio Code with C# Dev Kit
- OR JetBrains Rider
- OR .NET CLI

## Installation

### Option 1: Run Pre-built Application
1. Download the release package
2. Extract to any folder
3. Double-click `ElevatorSimulator.exe`
4. The database file `ElevatorLog.db` will be created automatically on first run

### Option 2: Build from Source

#### Using .NET CLI (Cross-platform)
```bash
# Clone or download the project
cd /path/to/ElevatorSimulator

# Restore dependencies
dotnet restore

# Build the project
dotnet build

# Run the application
dotnet run
```

#### Using Visual Studio
1. Open `ElevatorSimulator.csproj`
2. Press F5 or click "Start Debugging"
3. Application will build and run automatically

#### Using Visual Studio Code
1. Open the project folder in VS Code
2. Open terminal (Ctrl+`)
3. Run: `dotnet build`
4. Run: `dotnet run`

## Usage Guide

### Basic Operation

1. **Starting the Elevator**
   - Application starts with elevator at Ground Floor (0)
   - Doors are initially open

2. **Calling the Elevator**
   - Click any **Request Button** on the left side (green buttons)
   - Or click a floor button on the **Control Panel** (blue buttons)
   - Elevator will:
     - Close doors (if open)
     - Animate to the requested floor
     - Open doors upon arrival
     - Update all displays

3. **Monitoring Status**
   - **Elevator Display (inside car):** Shows current floor number
   - **Control Panel Display:** Shows current floor number
   - **Floor Indicators:** Show ● (filled circle) for current floor, ○ (empty) for other floors

4. **Viewing Operation Log**
   - Click **"View Operation Log"** button on the Control Panel
   - A new window displays all elevator operations with:
     - Timestamp
     - Floor Number
     - Operation Type (Departing/Arrived)
     - Message details
   - Use **Refresh** to update the log
   - Use **Clear Logs** to delete all log entries (with confirmation)

### Visual Feedback
- **Button Highlighting:** Buttons briefly turn yellow when pressed
- **Smooth Animation:** Elevator car animates between floors
- **Door Animation:** Doors slide open/closed
- **Floor Indicators:** Update in real-time to show elevator position

