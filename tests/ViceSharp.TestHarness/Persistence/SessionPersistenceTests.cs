namespace ViceSharp.TestHarness.Persistence;

using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using ViceSharp.Avalonia.Persistence;
using Xunit;

/// <summary>
/// FR/TEST: FR-SETTINGS-TXN-001 / TEST-SETTINGS-TXN-001.
/// Use case: the two "save on exit" toggles persist UI settings and transient
/// session state (attached disks + keyboard map) to vice-sharp.ini and restore
/// them on the next launch. The toggles gate BOTH save and load: a disabled
/// toggle yields a null section on load even if stale keys remain in the file.
/// </summary>
/// <remarks>2026-12-13: Retains the remaining unit cases after environmental case separation; original assertion and requirement context remain unchanged.</remarks>
public sealed class SessionPersistenceTests
{
    [Fact]
    public void PersistedSettings_DefaultsMasterVolumeTo100_AndUnmuted()
    {
        var defaults = new PersistedSettings(
            LimiterRatePercent: 100,
            LimiterEnabled: true,
            MachineProfileId: "c64",
            Renderer: "Host direct",
            DisplayScale: "2x",
            CropMode: "Visible area",
            AspectMode: "VICE pixel aspect",
            Palette: "VICE default",
            AudioMode: "Enabled",
            InputMode: "Keyboard + joystick",
            PrimaryJoystickPort: "Joystick 2",
            SwapJoystickPorts: false,
            ResourceMode: "Auto detect",
            DockSide: 0);

        defaults.MasterVolumePercent.Should().Be(100);
        defaults.Muted.Should().BeFalse();
    }
}
