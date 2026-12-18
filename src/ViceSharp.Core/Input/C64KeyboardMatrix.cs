using System;
using System.Collections.Generic;
using ViceSharp.Abstractions;

namespace ViceSharp.Core.Input;

/// <summary>
/// C64 8×8 Keyboard Matrix implementation.
/// </summary>
/// <remarks>
/// FIX-XKBDNMI-001: RESTORE is an <see cref="IInterruptSource"/> on the CPU NMI
/// line (open-drain with CIA2 TOD/NMI). Press asserts; release deasserts. The
/// SystemClock edge-latches NMI on the low-going edge.
/// </remarks>
public sealed class C64KeyboardMatrix : IInputSource, IKeyboardMatrix, IInterruptSource
{
    public DeviceId Id => new DeviceId(0x0008);
    public string Name => "C64 Keyboard Matrix";
    public bool IsConnected => true;

    /// <inheritdoc />
    public DeviceId SourceId => Id;

    /// <inheritdoc />
    public IReadOnlyList<IInterruptLine> ConnectedLines { get; private set; } = Array.Empty<IInterruptLine>();

    /// <inheritdoc />
    public void Poll()
    {
        // No external polling required
    }

    // 8 rows × 8 columns
    private readonly bool[,] _matrix = new bool[8, 8];
    private byte _columnMask;
    private byte _rowMask;
    
    // VICE-style: RESTORE key is special (NMI trigger)
    private bool _restoreKeyPressed;
    private bool _stopKeyPressed;
    private IInterruptLine? _nmiLine;

    public C64KeyboardMatrix()
    {
    }

    /// <summary>
    /// FIX-XKBDNMI-001: attach this matrix as a source on the machine NMI line so
    /// <see cref="SetRestore"/> can assert/release the edge-triggered CPU NMI.
    /// </summary>
    /// <param name="nmiLine">The C64 NMI open-drain line (shared with CIA2). Null is allowed for matrix-only unit tests.</param>
    public void ConnectNmiLine(IInterruptLine? nmiLine)
    {
        // Release any prior assertion before rewiring.
        if (_restoreKeyPressed && _nmiLine is not null)
            _nmiLine.Release(this);

        _nmiLine = nmiLine;
        ConnectedLines = nmiLine is null
            ? Array.Empty<IInterruptLine>()
            : new IInterruptLine[] { nmiLine };

        if (_restoreKeyPressed && _nmiLine is not null)
            _nmiLine.Assert(this);
    }

    /// <inheritdoc />
    public void Initialize()
    {
        Reset();
    }

    /// <inheritdoc />
    public void Reset()
    {
        ClearKeys();
        _columnMask = 0xFF;
        _rowMask = 0xFF;
    }

    public void ClearKeys()
    {
        Array.Clear(_matrix);
        // Drop RESTORE via the seam so the NMI line is released if we were asserting.
        SetRestore(false);
        _stopKeyPressed = false;
    }

    /// <summary>
    /// Copies the 8 row bytes. Bit column is set when that key is down.
    /// VICE snapshots keyarr the same way.
    /// </summary>
    internal byte[] CaptureRows(out bool restorePressed)
    {
        var rows = new byte[8];
        for (var row = 0; row < 8; row++)
        {
            byte value = 0;
            for (var col = 0; col < 8; col++)
            {
                if (_matrix[row, col])
                    value |= (byte)(1 << col);
            }

            rows[row] = value;
        }

        restorePressed = _restoreKeyPressed;
        return rows;
    }

    /// <summary>Writes a captured matrix back, including the RESTORE line.</summary>
    internal void RestoreRows(ReadOnlySpan<byte> rows, bool restorePressed)
    {
        Array.Clear(_matrix);
        var count = Math.Min(8, rows.Length);
        for (var row = 0; row < count; row++)
        {
            var value = rows[row];
            for (var col = 0; col < 8; col++)
                _matrix[row, col] = (value & (1 << col)) != 0;
        }

        _stopKeyPressed = _matrix[7, 7];
        SetRestore(restorePressed);
    }

    /// <summary>
    /// Set key press state for C64 keycode with VICE-style handling
    /// </summary>
    internal bool IsKeyDown(byte keyCode)
    {
        var row = keyCode >> 3;
        var col = keyCode & 0x07;
        return row < 8 && col < 8 && _matrix[row, col];
    }

    public void SetKey(byte keyCode, bool pressed)
    {
        int row = keyCode >> 3;
        int col = keyCode & 0x07;

        if (row < 8 && col < 8)
        {
            // VICE-style: RUN/STOP is row 7, col 7 (0x3F)
            if (keyCode == 0x3F) _stopKeyPressed = pressed;

            // NOTE: RESTORE is deliberately NOT handled here. On real C64 hardware
            // RESTORE is not part of the 8x8 matrix at all: it is wired straight to
            // the CPU NMI line through a monostable. Keycode 0x31 is the ordinary "*"
            // matrix key (row 6, col 1) and must not fire RESTORE. The dedicated
            // RESTORE/NMI trigger is driven exclusively via SetRestore(bool).
            _matrix[row, col] = pressed;
        }
    }

    /// <summary>
    /// Set the dedicated RESTORE line state. RESTORE is not a key-matrix key on a C64:
    /// it is wired directly to the CPU NMI line, so this drives ONLY the RESTORE/NMI
    /// trigger and never a matrix cell (VICE handles RESTORE the same way, outside the
    /// matrix scan).
    /// </summary>
    /// <param name="pressed">True to assert RESTORE (press), false to release.</param>
    /// <remarks>
    /// FIX-XKBDNMI-001: when an NMI line is connected, press asserts this source on the
    /// open-drain NMI line and release deasserts it. SystemClock edge-latches NMI on the
    /// assert edge so a held RESTORE does not re-fire until release+press.
    /// </remarks>
    public void SetRestore(bool pressed)
    {
        if (pressed == _restoreKeyPressed)
            return;

        _restoreKeyPressed = pressed;
        if (_nmiLine is null)
            return;

        if (pressed)
            _nmiLine.Assert(this);
        else
            _nmiLine.Release(this);
    }

    /// <summary>
    /// Check if RESTORE key is pressed (triggers NMI in VICE)
    /// </summary>
    public bool IsRestorePressed => _restoreKeyPressed;
    
    /// <summary>
    /// Check if RUN/STOP key is pressed
    /// </summary>
    public bool IsStopPressed => _stopKeyPressed;
    
    /// <summary>
    /// VICE-style: Check for SHIFT + C= combo for PETSCII
    /// </summary>
    public bool IsShiftCbmPressed => _matrix[0x0F >> 3, 0x0F & 0x07] && _matrix[0x3D >> 3, 0x3D & 0x07];

    /// <summary>
    /// Select column mask for CIA port B
    /// </summary>
    public void SetColumnMask(byte mask)
    {
        _columnMask = mask;
    }

    /// <summary>
    /// Select row mask for CIA port A.
    /// </summary>
    public void SetRowMask(byte mask)
    {
        _rowMask = mask;
    }

    /// <summary>
    /// Read row state for CIA port A
    /// </summary>
    public byte ReadRowState() => ReadRowState(0xFF);

    /// <summary>
    /// 2026-11-27, FR-CIA-004 ac-cia1-joystick-grounds-opposite-matrix-port.
    /// Read rows with the joystick and CIA output sharing the column lines.
    /// </summary>
    internal byte ReadRowState(byte columnInputPins)
    {
        byte result = 0xFF;
        int columns = _columnMask & columnInputPins;

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if ((columns & (1 << col)) == 0 && _matrix[row, col])
                {
                    result &= (byte)~(1 << row);
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Read column state for CIA port B.
    /// </summary>
    public byte ReadColumnState() => ReadColumnState(0xFF);

    /// <summary>
    /// 2026-11-27, FR-CIA-004 ac-cia1-joystick-grounds-opposite-matrix-port.
    /// Read columns with the joystick and CIA output sharing the row lines.
    /// </summary>
    internal byte ReadColumnState(byte rowInputPins)
    {
        byte result = 0xFF;
        int rows = _rowMask & rowInputPins;

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if ((rows & (1 << row)) == 0 && _matrix[row, col])
                {
                    result &= (byte)~(1 << col);
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Standard C64 keycode mapping:
    /// 
    /// 0x00: DEL,  0x01: RETURN, 0x02: CURSOR RIGHT, 0x03: F7, 0x04: F1, 0x05: F3, 0x06: F5, 0x07: CURSOR DOWN
    /// 0x08: 3,    0x09: W,      0x0A: A,           0x0B: 4,  0x0C: Z,  0x0D: S,  0x0E: E,  0x0F: LEFT SHIFT
    /// 0x10: 5,    0x11: R,      0x12: D,           0x13: 6,  0x14: C,  0x15: F,  0x16: T,  0x17: X
    /// 0x18: 7,    0x19: Y,      0x1A: G,           0x1B: 8,  0x1C: B,  0x1D: H,  0x1E: U,  0x1F: V
    /// 0x20: 9,    0x21: I,      0x22: J,           0x23: 0,  0x24: M,  0x25: K,  0x26: O,  0x27: N
    /// 0x28: +,    0x29: P,      0x2A: L,           0x2B: -,  0x2C: .,  0x2D: :,  0x2E: @,  0x2F: ,
    /// 0x30: £,    0x31: *,      0x32: ;,           0x33: HOME,0x34: RIGHT SHIFT, 0x35: =, 0x36: ↑, 0x37: /
    /// 0x38: 1,    0x39: ←,      0x3A: CTRL,        0x3B: 2,  0x3C: SPACE, 0x3D: C=, 0x3E: Q,  0x3F: RUN/STOP
    /// </summary>
    public static readonly string[] KeyNames = new string[64]
    {
        "DEL", "RETURN", "CURSOR RIGHT", "F7", "F1", "F3", "F5", "CURSOR DOWN",
        "3", "W", "A", "4", "Z", "S", "E", "LEFT SHIFT",
        "5", "R", "D", "6", "C", "F", "T", "X",
        "7", "Y", "G", "8", "B", "H", "U", "V",
        "9", "I", "J", "0", "M", "K", "O", "N",
        "+", "P", "L", "-", ".", ":", "@", ",",
        "£", "*", ";", "HOME", "RIGHT SHIFT", "=", "↑", "/",
        "1", "←", "CTRL", "2", "SPACE", "C=", "Q", "RUN/STOP"
    };
}
