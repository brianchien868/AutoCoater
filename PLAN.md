# Implementation Plan: Crystal Oscillator Detection Window (震盪片檢測功能視窗)

## Requirements Restatement

Build a new WPF window `XtalDetection` that:
1. **Sequentially measures** the frequency of 6 crystal oscillators by switching between them
2. **Collects frequency data** over a user-specified time interval (Z seconds) for each crystal
3. **Calculates** standard deviation and coefficient of variation (CV%) for each crystal's frequency readings
4. **Flags abnormal crystals** where CV > 3%
5. **UI visualization**: A large circle containing 6 small numbered circles (1-6), with rotation animation during crystal switching
6. **User inputs**: Current crystal position (X), wait time after switch (Y sec), measurement duration (Z sec)

## Key Findings from Codebase Analysis

| Component | API / Pattern |
|-----------|---------------|
| Crystal switching | `PLC.CrystalSwitch()` (moves to next position) |
| Crystal position reading | `PLC.iCrystalNo` (int, 1-6) |
| Frequency reading | `Xtal.dCurrentFrequency` (double, polled at 250ms intervals) |
| Timer system | `TimerManager.AddUITimer()` for UI, `TimerManager.AddTimer()` for data |
| Window management | `MainWindow.WindowMap` dictionary pattern |
| Window base | `Window` class + `Language` interface |
| Device access | `Device.PLC` (MicrexSX), `Device.Xtal` (XTC3S) - or create local instances |
| Data polling interval | 250ms (DATA_TIMER_INTERVAL in existing XtalTest) |
| Localization | `FindResource("key")` pattern with StringResources.xaml |
| Project | WPF .NET Framework 4.8, x86 |

## Process Flow

```
START
  |
  v
[User inputs: X (current position), Y (wait sec), Z (measure sec)]
  |
  v
[Begin at position X] --> Collect frequency data for Z seconds
  |                        (every 250ms = ~4 readings/sec)
  |                        Store all readings for crystal X
  v
[Call PLC.CrystalSwitch()] --> Wait Y seconds for positioning
  |
  v
[Position X+1 reached] --> Collect frequency data for Z seconds
  |                         Store all readings for crystal X+1
  v
[Repeat switch + measure until all 6 crystals done]
  |
  v
[Calculate per crystal: Mean, StdDev, CV%]
  |
  v
[Display results, flag crystals with CV > 3%]
END
```

## Implementation Phases

### Phase 1: Create XAML UI (`XtalDetection.xaml`)

**File**: `Auto/XtalDetection.xaml`

UI Layout:
- **Top section**: Input controls
  - TextBox for current position X (1-6)
  - TextBox for wait time Y (seconds)
  - TextBox for measurement time Z (seconds)
  - Start button, Stop/Cancel button
- **Center section**: Canvas with circular visualization
  - Large circle (Ellipse, ~300x300)
  - 6 small circles (Ellipse, ~50x50) positioned evenly around the large circle
  - Each small circle has a TextBlock label (1-6)
  - Active crystal highlighted (e.g., Blue fill)
  - Abnormal crystals marked Red after detection completes
  - Normal crystals marked Green after detection completes
  - RotateTransform animation on the group during switching
- **Bottom section**: Results display
  - DataGrid or StackPanel showing per-crystal: Frequency Mean, StdDev, CV%
  - Overall status label
  - Progress indicator (e.g., "Measuring crystal 3/6...")

Small circle positions (60-degree spacing on circle of radius R):
```
Circle i (0-5) at angle = i * 60 degrees
  x = centerX + R * cos(angle - 90deg)   // -90 to start from top
  y = centerY + R * sin(angle - 90deg)
```

### Phase 2: Create Code-Behind (`XtalDetection.xaml.cs`)

**File**: `Auto/XtalDetection.xaml.cs`

Key components:

```csharp
public partial class XtalDetection : Window, Language
{
    // Device references (shared from Device static class or own instances)
    private MicrexSX PLC;
    private XTC3S Xtal;

    // Timer IDs
    private long lUITimerID;
    private long lDataTimerID;

    // User inputs
    private int iStartPosition;    // X: starting crystal position (1-6)
    private int iWaitTime;         // Y: seconds to wait after switch
    private int iMeasureTime;      // Z: seconds to measure frequency

    // Detection state
    private enum DetectionState { Idle, Measuring, Switching, WaitingPosition, Completed }
    private DetectionState currentState;
    private int iCurrentCrystal;   // Which crystal (1-6) is being measured
    private int iCrystalsCompleted;

    // Data storage - frequency readings per crystal
    private List<double>[] crystalFrequencies;  // [6] arrays of readings

    // Results
    private double[] means;      // [6]
    private double[] stdDevs;    // [6]
    private double[] cvPercent;  // [6] coefficient of variation %
    private bool[] isAbnormal;   // [6] CV > 3%

    // Timing
    private Stopwatch phaseStopwatch;
}
```

**State Machine Logic** (in DataTimerTask, 250ms interval):

```
State: Measuring
  - Read Xtal.dCurrentFrequency
  - Add to crystalFrequencies[currentCrystal]
  - If phaseStopwatch >= Z seconds:
    - If all 6 crystals measured -> State = Completed
    - Else -> Call PLC.CrystalSwitch(), State = Switching

State: Switching
  - Start wait timer
  - State = WaitingPosition

State: WaitingPosition
  - If phaseStopwatch >= Y seconds:
    - iCurrentCrystal = (iCurrentCrystal % 6) + 1
    - Reset phaseStopwatch
    - State = Measuring

State: Completed
  - Calculate statistics
  - Update UI with results
  - Stop timers
```

**Statistics Calculation**:
```csharp
// For each crystal i (0-5):
mean[i] = frequencies.Average()
stdDev[i] = Math.Sqrt(frequencies.Select(f => (f - mean[i])^2).Average())
cv[i] = (stdDev[i] / mean[i]) * 100.0   // percentage
isAbnormal[i] = cv[i] > 3.0
```

### Phase 3: UI Animation

**Rotation Animation** during crystal switching:
- Use `RotateTransform` on the circle group
- Animate from current angle to next crystal angle (60-degree increments)
- Duration matches wait time Y

**Crystal State Colors**:
- Gray: Not yet measured
- Blue with pulse animation: Currently measuring
- Green: Normal (CV <= 3%)
- Red with blink animation: Abnormal (CV > 3%)

**Animation approach** (consistent with existing MainWindow blinking pattern):
```csharp
// Measuring pulse animation
DoubleAnimation pulseAnimation = new DoubleAnimation
{
    From = 1.0, To = 0.5,
    Duration = TimeSpan.FromSeconds(0.5),
    AutoReverse = true,
    RepeatBehavior = RepeatBehavior.Forever
};

// Abnormal blink animation (reuse existing pattern)
DoubleAnimation blinkAnimation = new DoubleAnimation
{
    From = 1.0, To = 0.3,
    Duration = TimeSpan.FromSeconds(0.8),
    AutoReverse = true,
    RepeatBehavior = RepeatBehavior.Forever
};
```

### Phase 4: Integration with MainWindow

1. **Add menu item** in MainWindow.xaml (under Test menu alongside XtalTest, PLCTest)
2. **Add click handler** in MainWindow.xaml.cs following existing WindowMap pattern:
   ```csharp
   private void TestXtalDetectionMenu_Click(object sender, RoutedEventArgs e)
   {
       if (WindowMap.ContainsKey("xtal_detection"))
       {
           WindowMap["xtal_detection"].Focus();
           return;
       }
       // Optional: Password dialog
       XtalDetection detection = new XtalDetection();
       WindowMap.Add("xtal_detection", detection);
       detection.ShowDialog();
   }
   ```
3. **Add to .csproj**: Register XtalDetection.xaml and XtalDetection.xaml.cs
4. **Add localization strings** to StringResources.xaml (default, en_US, zh_TW)

### Phase 5: Localization Strings

Add to `resources/values/default/StringResources.xaml` (and zh_TW, en_US):
```xml
<!-- XtalDetection -->
<system:String x:Key="title_xtal_detection">震盪片檢測</system:String>
<system:String x:Key="label_start_position">起始位置</system:String>
<system:String x:Key="label_wait_time">等待定位時間(秒)</system:String>
<system:String x:Key="label_measure_time">檢測時間(秒)</system:String>
<system:String x:Key="button_start_detection">開始檢測</system:String>
<system:String x:Key="button_stop_detection">停止</system:String>
<system:String x:Key="label_crystal">震盪片</system:String>
<system:String x:Key="label_mean_freq">平均頻率</system:String>
<system:String x:Key="label_std_dev">標準差</system:String>
<system:String x:Key="label_cv_percent">變異量(%)</system:String>
<system:String x:Key="label_status_normal">正常</system:String>
<system:String x:Key="label_status_abnormal">異常</system:String>
<system:String x:Key="label_measuring">量測中...</system:String>
<system:String x:Key="label_switching">切換中...</system:String>
<system:String x:Key="label_detection_complete">檢測完成</system:String>
<system:String x:Key="label_progress">進度</system:String>
```

## Files to Create/Modify

| Action | File | Description |
|--------|------|-------------|
| CREATE | `Auto/XtalDetection.xaml` | New XAML UI with circle visualization |
| CREATE | `Auto/XtalDetection.xaml.cs` | Code-behind with detection logic |
| MODIFY | `Auto/MainWindow.xaml` | Add menu item for XtalDetection |
| MODIFY | `Auto/MainWindow.xaml.cs` | Add click handler with WindowMap pattern |
| MODIFY | `Auto/Auto.csproj` | Register new XAML + CS files |
| MODIFY | `Auto/resources/values/default/StringResources.xaml` | Add zh_TW strings |
| MODIFY | `Auto/resources/values/en_US/StringResources.xaml` | Add English strings |
| MODIFY | `Auto/resources/values/zh_TW/StringResources.xaml` | Add zh_TW strings |

## Risks and Considerations

| Risk | Level | Mitigation |
|------|-------|------------|
| PLC.CrystalSwitch() is incremental (always +1) - cannot jump to arbitrary position | MEDIUM | Start from user-specified X, cycle through all 6 sequentially |
| Frequency reading accuracy at 250ms polling | LOW | Collect many samples over Z seconds, statistical methods handle noise |
| Thread safety accessing Device.PLC/Xtal | MEDIUM | Follow existing pattern: create own instances or use locks |
| Animation performance on industrial PC | LOW | Simple WPF animations, consistent with existing codebase |
| Crystal position wrapping (6 -> 1) | LOW | PLC.CrystalSwitch() likely handles internally; verify with iCrystalNo |
| First crystal already at position X (no switch needed) | LOW | Collect data at X directly first, then start switching |

## Estimated Complexity: MEDIUM

- XAML UI with Canvas: ~150 lines
- Code-behind with state machine: ~300 lines
- MainWindow integration: ~20 lines
- Localization: ~20 strings x 3 languages
- Total: ~500 lines of new code
