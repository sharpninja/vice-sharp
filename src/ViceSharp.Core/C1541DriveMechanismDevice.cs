using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Core.Snapshots;

namespace ViceSharp.Core;

/// <summary>
/// 1541 drive mechanism electronics connected to VIA2.
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation.
/// Supports the saved no-media rotation phase on the native continuation path.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-DRV-005 fr-drv-005-ac-1. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed partial class C1541DriveMechanismDevice : IClockedDevice
{
    private const int ByteReadyIntervalCycles = 32;
    private const byte ProcessorOverflowFlag = 0x40;
    private const byte SpeedZoneMask = 0x60;

    // 1541 VIA2 ($1C00) port B bit 3 drives the green activity LED. The drive
    // DOS ROM lights it during seeks/reads/writes (and holds it for errors);
    // VICE surfaces the same bit as the per-drive led_status. It is independent
    // of IEC bus traffic.
    private const byte LedBit = 0x08;

    private readonly DriveHeadState _head = new();
    private readonly Mos6502? _driveCpu;
    private D64DiskImageDevice? _disk;
    private Via6522? _via2;
    private byte _lastPortBOutput = 0xFF;
    private int _byteReadyCountdown = ByteReadyIntervalCycles;
    private int _speedZone;
    private bool _byteReadyLevel;
    private bool _byteReadyEdge;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install. GCR latch installed for an empty drive.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-a. Also carries the mounted drive's changing read latch.
    /// </summary>
    private byte? _nativeGcrReadLatch;

    private static ReadOnlySpan<int> ByteReadyIntervalsBySpeedZone => [32, 30, 28, 26];

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. Media identity and current electronics state.
    /// 2026-11-27, ac-c64-native-c1541-mechanism-install. Keep the paused empty-drive latch on rollback.
    /// 2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Keep the rotational phase and pin gates.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-a. Keep the same read latch for mounted and empty native drives.
    /// </summary>
    internal sealed record Checkpoint(D64DiskImageDevice? Disk, D64DiskImageDevice.Checkpoint? Media,
        DriveHeadState.Checkpoint Head, byte LastPortBOutput, int ByteReadyCountdown, int SpeedZone,
        bool ByteReadyLevel, bool ByteReadyEdge, byte? NativeGcrReadLatch, NativeRotationCheckpoint? NativeRotation);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. Preserve media and byte-ready phase without ticking.
    /// 2026-11-27, ac-c64-native-c1541-mechanism-install. Preserve the empty-drive latch too.
    /// </summary>
    internal Checkpoint CaptureCheckpoint() => new(_disk, _disk?.CaptureCheckpoint(), _head.CaptureCheckpoint(),
        _lastPortBOutput, _byteReadyCountdown, _speedZone, _byteReadyLevel, _byteReadyEdge, _nativeGcrReadLatch,
        _nativeRotation);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. Restore the old mounted surface and head state.
    /// 2026-11-27, ac-c64-native-c1541-mechanism-install. Reinstate the prior empty-drive latch.
    /// </summary>
    internal void RestoreCheckpoint(Checkpoint state)
    {
        _disk = state.Disk;
        if (state.Media is not null)
            _disk!.RestoreCheckpoint(state.Media);
        _head.RestoreCheckpoint(state.Head);
        _lastPortBOutput = state.LastPortBOutput;
        _byteReadyCountdown = state.ByteReadyCountdown;
        _speedZone = state.SpeedZone;
        _byteReadyLevel = state.ByteReadyLevel;
        _byteReadyEdge = state.ByteReadyEdge;
        _nativeGcrReadLatch = state.NativeGcrReadLatch;
        _nativeRotation = state.NativeRotation;
    }

    public C1541DriveMechanismDevice(D64DiskImageDevice? disk = null, Mos6502? driveCpu = null)
    {
        _disk = disk;
        _driveCpu = driveCpu;
    }

    public DeviceId Id => new(0x1401);
    public string Name => "1541 Drive Mechanism";
    public uint ClockDivisor => 1;
    public ClockPhase Phase => ClockPhase.Phi2;

    /// <summary>
    /// True when the drive activity LED is lit, reflecting the latest VIA2
    /// ($1C00) port B bit 3 output written by the 1541 DOS ROM. This is the
    /// VICE led_status signal and the source for the per-drive UI LED; it is
    /// a function of the drive firmware, not of IEC bus traffic.
    /// </summary>
    public bool LedOn => (_lastPortBOutput & LedBit) != 0;

    /// <summary>
    /// Mount or remove the disk surface.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install. Invalidate a prior saved empty-drive input.
    /// </summary>
    /// <param name="disk">The new surface, or null to remove it.</param>
    public void Mount(D64DiskImageDevice? disk)
    {
        _disk = disk;
        _nativeGcrReadLatch = null;
        _nativeRotation = null;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install.
    /// Install the physical state without emitting a port write or moving time.
    /// 2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Seed live rotation before the next guest access.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-b. Retain the imported track bytes and saved bit address.
    /// </summary>
    /// <param name="state">The validated paused mechanism and any raw track image.</param>
    /// <param name="portB">The corresponding effective VIA2 output.</param>
    internal void RestoreNativeMechanism(C64Native1541MechanismContinuation state, byte portB)
    {
        _disk?.Eject();
        _head.AdoptNativePosition(state.HalfTrack, (state.ByteReadyMask & DriveHeadState.MotorBit) != 0);
        _lastPortBOutput = portB;
        _speedZone = (portB >> 5) & 0x03;
        _byteReadyCountdown = CurrentByteReadyIntervalCycles();
        _byteReadyLevel = state.ByteReadyLevel;
        _byteReadyEdge = state.ByteReadyEdge;
        _nativeGcrReadLatch = state.GcrRead;
        _nativeRotation = new NativeRotationCheckpoint(state.Rotation, state.ReadMode, state.ByteReadyMask,
            state.GcrTracks, state.HalfTrack, state.HeadOffset, state.ReadOnly);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install.
    /// Route the restored empty-drive input through the ordinary VIA2 direction masks.
    /// 2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Observe the clocked write at this same hardware boundary.
    /// 2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Rotate at the mapped read before acknowledging its level.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-b. Use mounted GCR SYNC and write-protect input states.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-a. Rotate or service the media transition before reading the native GCR latch.
    /// 2026-11-27, ac-c64-native-c1541-gcr-write. Apply the pulled-up pins to the native write latch after rotation.
    /// 2026-11-27, ac-c64-native-c1541-gcr-seek. Route an installed raw surface through the native coil and motor sequence.
    /// </summary>
    /// <param name="via2">The drive VIA that controls the mechanism.</param>
    public void ConnectVia2(Via6522 via2)
    {
        ArgumentNullException.ThrowIfNull(via2);

        _via2 = via2;
        var prevPbIn = via2.PortBInput;
        var prevPbOut = via2.PortBOutputChanged;
        var prevPaIn = via2.PortAInput;
        var prevPaOut = via2.PortAOutputChanged;
        var prevPcrWrite = via2.PeripheralControlWriting;

        via2.PeripheralControlWriting = value =>
        {
            prevPcrWrite?.Invoke(value);
            ApplyNativeControlWrite(value, via2.Peek((ushort)(via2.BaseAddress + 0x0b)));
        };

        via2.PortBInput = () => ReadVia2PortB(prevPbIn);

        via2.PortBOutputChanged = value =>
        {
            var previous = _lastPortBOutput;
            prevPbOut?.Invoke(value);
            bool mounted = ApplyNativeMountedPortBWrite(previous, value);
            ClearByteReadyLevel();
            if (!mounted)
                _head.UpdatePortBOutput(previous, value);
            UpdateSpeedZone(previous, value);
            _lastPortBOutput = value;
        };

        via2.PortAInput = () => ReadVia2PortA(prevPaIn);

        via2.PortAOutputChanged = value =>
        {
            prevPaOut?.Invoke(value);
            byte direction = via2.Peek((ushort)(via2.BaseAddress + 3));
            ApplyNativePortAWrite((byte)(value | ~direction));
            ClearByteReadyLevel();
        };
    }
    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: preserve the original VIA input callback order without a new per-access closure.</summary>
    private byte ReadVia2PortB(Func<byte>? prevPbIn)
    {
        AdvanceNativePortBRead();
        if (_nativeRotation is { GcrTracks.IsDefaultOrEmpty: false } mounted && SourceClock is { } clock)
        {
            byte input = ReadNativeMountedPortB(mounted, clock.CpuBusSourceClock);
            ClearByteReadyLevel();
            return input;
        }
        byte composed = (byte)((prevPbIn?.Invoke() ?? 0) | 0x6F);
        if (_disk is not null && !_disk.IsEjected)
        {
            composed |= DriveHeadState.WriteProtectBit;
            if (_head.IsSync(_disk.Image))
                composed &= 0x7F;
            else
                composed |= 0x80;
        }
        else
        {
            composed |= 0x80;
            // Pinned drive-writeprotect.c returns the high sensor level for the stable empty drive.
            if (_nativeGcrReadLatch.HasValue)
                composed |= DriveHeadState.WriteProtectBit;
        }
        ClearByteReadyLevel();
        return composed;
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: preserve the original VIA input callback order without a new per-access closure.</summary>
    private byte ReadVia2PortA(Func<byte>? prevPaIn)
    {
        byte composed = prevPaIn?.Invoke() ?? 0xFF;
        if (_nativeGcrReadLatch is { } savedByte)
        {
            byte nativeValue = ReadNativePortA(savedByte);
            ClearByteReadyLevel();
            return nativeValue;
        }
        if (_disk is null || _disk.IsEjected || !_head.MotorOn)
            return composed;
        var value = _driveCpu is null
            ? _head.ReadNextByte(_disk.Image)
            : _head.ReadCurrentByte(_disk.Image);
        ClearByteReadyLevel();
        return value;
    }


    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-branch-so.
    /// Clock the normal byte scheduler. Restored native rotation is driven by its explicit I/O and CPU samples.
    /// </summary>
    public void Tick()
    {
        if (_nativeRotation is not null)
            return;

        if (!_head.MotorOn || !IsByteReadyEnabled())
        {
            FlushPendingByteReadyEdge();
            _byteReadyCountdown = CurrentByteReadyIntervalCycles();
            return;
        }

        if (--_byteReadyCountdown > 0)
            return;

        _byteReadyCountdown = CurrentByteReadyIntervalCycles();
        var byteReady = false;
        if (_disk is not null && !_disk.IsEjected)
        {
            _head.AdvanceByte(_disk.Image);
            byteReady = !_head.IsSync(_disk.Image);
        }

        if (byteReady)
            RaiseByteReady();
    }

    private bool IsByteReadyEnabled()
    {
        return _via2 is not null && (_via2.Peek((ushort)(_via2.BaseAddress + 0x0C)) & 0x02) != 0;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install. Reset also clears the imported latch.
    /// </summary>
    public void Reset()
    {
        _head.Reset();
        _lastPortBOutput = 0xFF;
        _byteReadyCountdown = ByteReadyIntervalCycles;
        _speedZone = 0;
        _byteReadyLevel = false;
        _byteReadyEdge = false;
        _nativeGcrReadLatch = null;
        _nativeRotation = null;
    }

    private void UpdateSpeedZone(byte previous, byte value)
    {
        if (((previous ^ value) & SpeedZoneMask) == 0)
            return;

        _speedZone = (value >> 5) & 0x03;
        var interval = CurrentByteReadyIntervalCycles();
        if (_byteReadyCountdown > interval)
            _byteReadyCountdown = interval;
    }

    private int CurrentByteReadyIntervalCycles() => ByteReadyIntervalsBySpeedZone[_speedZone];

    private void RaiseByteReady()
    {
        if (!_byteReadyLevel)
            _byteReadyLevel = true;
        _byteReadyEdge = true;
        if (_driveCpu is not null)
        {
            _driveCpu.P |= ProcessorOverflowFlag;
            _byteReadyEdge = false;
        }
    }

    private void FlushPendingByteReadyEdge()
    {
        if (!_byteReadyEdge || _driveCpu is null)
            return;

        _driveCpu.P |= ProcessorOverflowFlag;
        _byteReadyEdge = false;
    }

    private void ClearByteReadyLevel()
    {
        if (!_byteReadyLevel)
            return;

        _byteReadyLevel = false;
    }

    /// <summary>
    /// Tracks one 1541 head position, motor state, and sector byte cursor.
    /// </summary>
    public sealed class DriveHeadState
    {
        public const byte WriteProtectBit = 0x10;
        public const byte MotorBit = 0x04;
        public const byte StepPhaseMask = 0x03;

        private const int MaxGcrTrackSize = 7928;
        private const int HeaderGapSize = 9;
        private const int SyncSize = 5;
        private const int SectorGcrSizeWithHeader = 335;

        public int Track => _currentHalfTrack / 2;
        public int HalfTrack => _currentHalfTrack;
        public bool MotorOn { get; private set; }

        private const int MinHalfTrack = 2;
        private const int MaxHalfTrack = 35 * 2;
        private const int InitialHalfTrack = 18 * 2;

        private int _currentHalfTrack = InitialHalfTrack;
        private int _gcrByteIndex;
        private int _pendingGcrByteIndex = -1;
        private int _currentByteIndex = -1;
        private int _gcrHalfTrackNumber;
        private int _gcrTrackLength;
        private byte _currentByte = 0xFF;
        private D64Image? _gcrImage;
        private readonly byte[] _gcrTrack = new byte[MaxGcrTrackSize];
        private readonly byte[] _gcrScratch = new byte[MaxGcrTrackSize];

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. The current GCR image and rotational cursors.</summary>
        internal sealed record Checkpoint(bool MotorOn, int HalfTrack, int GcrByteIndex, int PendingGcrByteIndex,
            int CurrentByteIndex, int GcrHalfTrackNumber, int GcrTrackLength, byte CurrentByte,
            D64Image? GcrImage, ImmutableArray<byte> GcrTrack);

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. Copy the track the head will read next.</summary>
        internal Checkpoint CaptureCheckpoint() => new(MotorOn, _currentHalfTrack, _gcrByteIndex, _pendingGcrByteIndex,
            _currentByteIndex, _gcrHalfTrackNumber, _gcrTrackLength, _currentByte,
            _gcrImage, ImmutableArray.CreateRange(_gcrTrack));

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. Reinstate cached flux bytes and read position without rebuilding.</summary>
        internal void RestoreCheckpoint(Checkpoint state)
        {
            MotorOn = state.MotorOn;
            _currentHalfTrack = state.HalfTrack;
            _gcrByteIndex = state.GcrByteIndex;
            _pendingGcrByteIndex = state.PendingGcrByteIndex;
            _currentByteIndex = state.CurrentByteIndex;
            _gcrHalfTrackNumber = state.GcrHalfTrackNumber;
            _gcrTrackLength = state.GcrTrackLength;
            _currentByte = state.CurrentByte;
            _gcrImage = state.GcrImage;
            state.GcrTrack.AsSpan().CopyTo(_gcrTrack);
        }

        /// <summary>
        /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install.
        /// Install the paused head and motor with no mounted track and no synthetic step.
        /// 2026-11-27, ac-c64-native-c1541-gcr-port-b. The native raw tracks remain in the rotation checkpoint.
        /// </summary>
        internal void AdoptNativePosition(int halfTrack, bool motorOn)
        {
            Reset();
            _currentHalfTrack = halfTrack;
            MotorOn = motorOn;
        }

        public void Reset()
        {
            MotorOn = false;
            _currentHalfTrack = InitialHalfTrack;
            _gcrByteIndex = 0;
            _pendingGcrByteIndex = -1;
            _currentByteIndex = -1;
            _gcrHalfTrackNumber = 0;
            _gcrTrackLength = 0;
            _currentByte = 0xFF;
            _gcrImage = null;
        }

        public void UpdateMotor(bool motorOn)
        {
            if (MotorOn == motorOn) return;
            MotorOn = motorOn;
            if (motorOn && _gcrTrackLength == 0)
                _currentByte = 0xFF;
        }

        public void UpdatePortBOutput(byte previous, byte value)
        {
            var trackNumber = _currentHalfTrack - 2;
            var oldStepperPosition = trackNumber & StepPhaseMask;
            var newStepperPosition = value & StepPhaseMask;
            var stepCount = (newStepperPosition - oldStepperPosition) & StepPhaseMask;
            if (stepCount == 3)
                stepCount = -1;

            if ((value & MotorBit) != 0 && IsSingleStep(stepCount))
                MoveHead(stepCount);

            var motorChanged = ((previous ^ value) & MotorBit) != 0;
            UpdateMotor((value & MotorBit) != 0);
            if (motorChanged && MotorOn && newStepperPosition != oldStepperPosition)
                MoveHead(stepCount);
        }

        public void UpdateHeadStep(int phase)
        {
            var value = (byte)((MotorOn ? MotorBit : 0) | (phase & StepPhaseMask));
            UpdatePortBOutput(value, value);
        }

        public byte ReadNextByte(D64Image image)
        {
            AdvanceByte(image);
            return _currentByte;
        }

        public byte ReadCurrentByte(D64Image image)
        {
            EnsureGcrTrack(image);
            return _currentByte;
        }

        public bool IsSync(D64Image image)
        {
            if (!MotorOn)
                return false;

            EnsureGcrTrack(image);
            return IsCurrentByteInSyncRun();
        }

        private void EnsureGcrTrack(D64Image image)
        {
            var halfTrack = _currentHalfTrack;
            var track = Track;
            if (ReferenceEquals(_gcrImage, image) && _gcrHalfTrackNumber == halfTrack && _gcrTrackLength != 0)
                return;

            _gcrImage = image;
            _gcrHalfTrackNumber = halfTrack;
            _gcrTrackLength = RawTrackSize(track);
            if (_pendingGcrByteIndex >= 0)
            {
                _gcrByteIndex = _pendingGcrByteIndex % _gcrTrackLength;
                _pendingGcrByteIndex = -1;
            }
            else
            {
                _gcrByteIndex = 0;
            }

            if ((halfTrack & 1) != 0)
            {
                Array.Clear(_gcrTrack, 0, _gcrTrackLength);
                return;
            }

            Array.Fill(_gcrScratch, (byte)0x55, 0, _gcrTrackLength);

            var id1 = image.ReadSectorByte(18, 0, 0xA2);
            var id2 = image.ReadSectorByte(18, 0, 0xA3);
            var gap = GapSize(track);
            var sectorCount = SectorCount(track);
            var offset = 0;
            Span<byte> sectorBuffer = stackalloc byte[256];

            for (var sector = 0; sector < sectorCount; sector++)
            {
                image.GetSector(track, sector).CopyTo(sectorBuffer);
                ConvertSectorToGcr(sectorBuffer, _gcrScratch.AsSpan(offset), track, sector, id1, id2);
                offset += SectorGcrSizeWithHeader + HeaderGapSize + gap + SyncSize * 2;
                if (offset >= _gcrTrackLength)
                    break;
            }

            CopyTrackWithViceSkew(track);
        }

        private static void ConvertSectorToGcr(
            ReadOnlySpan<byte> sectorData,
            Span<byte> destination,
            int track,
            int sector,
            byte id1,
            byte id2)
        {
            destination[..SyncSize].Fill(0xFF);
            var offset = SyncSize;

            Span<byte> block = stackalloc byte[4];
            block[0] = 0x08;
            block[1] = (byte)(sector ^ track ^ id2 ^ id1);
            block[2] = (byte)sector;
            block[3] = (byte)track;
            GcrCodec.EncodeBlock(block, destination.Slice(offset, 5));
            offset += 5;

            block[0] = id2;
            block[1] = id1;
            block[2] = 0x0F;
            block[3] = 0x0F;
            GcrCodec.EncodeBlock(block, destination.Slice(offset, 5));
            offset += 5 + HeaderGapSize;

            destination.Slice(offset, SyncSize).Fill(0xFF);
            offset += SyncSize;

            byte checksum = 0;
            block[0] = 0x07;
            block[1] = sectorData[0];
            block[2] = sectorData[1];
            block[3] = sectorData[2];
            checksum = (byte)(checksum ^ sectorData[0] ^ sectorData[1] ^ sectorData[2]);
            GcrCodec.EncodeBlock(block, destination.Slice(offset, 5));
            offset += 5;

            var dataOffset = 3;
            for (var i = 0; i < 63; i++)
            {
                block[0] = sectorData[dataOffset + 0];
                block[1] = sectorData[dataOffset + 1];
                block[2] = sectorData[dataOffset + 2];
                block[3] = sectorData[dataOffset + 3];
                checksum = (byte)(checksum ^ block[0] ^ block[1] ^ block[2] ^ block[3]);
                GcrCodec.EncodeBlock(block, destination.Slice(offset, 5));
                dataOffset += 4;
                offset += 5;
            }

            block[0] = sectorData[dataOffset];
            block[1] = (byte)(checksum ^ sectorData[dataOffset]);
            block[2] = 0;
            block[3] = 0;
            GcrCodec.EncodeBlock(block, destination.Slice(offset, 5));
        }

        private void CopyTrackWithViceSkew(int track)
        {
            var skew = TrackOffset(track);
            if (skew == 0)
            {
                _gcrScratch.AsSpan(0, _gcrTrackLength).CopyTo(_gcrTrack);
                return;
            }

            var tail = _gcrTrackLength - skew;
            _gcrScratch.AsSpan(0, tail).CopyTo(_gcrTrack.AsSpan(skew, tail));
            _gcrScratch.AsSpan(tail, skew).CopyTo(_gcrTrack.AsSpan(0, skew));
        }

        private static int TrackOffset(int track)
        {
            var trackOffset = 0;
            for (var current = 1; current <= track; current++)
            {
                var trackSize = RawTrackSize(current);
                var gap = GapSize(current);
                var sectorCount = SectorCount(current);
                var bytesWritten = sectorCount * (SectorGcrSizeWithHeader + HeaderGapSize + gap + SyncSize * 2);
                trackOffset += bytesWritten - gap;
                trackOffset += (trackSize * 100) / 270;
                trackOffset %= trackSize;
            }

            return trackOffset;
        }

        private void MoveHead(int stepCount)
        {
            var next = _currentHalfTrack + stepCount;
            if (next < MinHalfTrack)
                next = MinHalfTrack;
            else if (next > MaxHalfTrack)
                next = MaxHalfTrack;

            if (next == _currentHalfTrack)
                return;

            var previousTrackLength = _gcrTrackLength;
            var previousByteIndex = _pendingGcrByteIndex >= 0 ? _pendingGcrByteIndex : _gcrByteIndex;
            _currentHalfTrack = next;
            var nextTrackLength = RawTrackSize(Track);
            _pendingGcrByteIndex = previousTrackLength != 0
                ? (previousByteIndex * nextTrackLength) / previousTrackLength
                : 0;
            _gcrHalfTrackNumber = 0;
            _gcrTrackLength = nextTrackLength;
        }

        private static bool IsSingleStep(int stepCount)
        {
            return stepCount is 1 or -1;
        }

        public void AdvanceByte(D64Image image)
        {
            EnsureGcrTrack(image);

            _currentByte = _gcrTrack[_gcrByteIndex++];
            _currentByteIndex = _gcrByteIndex - 1;
            if (_gcrByteIndex >= _gcrTrackLength)
                _gcrByteIndex = 0;
        }

        private bool IsCurrentByteInSyncRun()
        {
            if (_currentByte != 0xFF)
                return false;
            if (_currentByteIndex < 0 || _gcrTrackLength == 0)
                return true;

            var previousIndex = _currentByteIndex == 0 ? _gcrTrackLength - 1 : _currentByteIndex - 1;
            var nextIndex = _currentByteIndex + 1;
            if (nextIndex >= _gcrTrackLength)
                nextIndex = 0;

            return _gcrTrack[previousIndex] == 0xFF || _gcrTrack[nextIndex] == 0xFF;
        }

        public static int SectorCount(int track) => track switch
        {
            >= 1 and <= 17 => 21,
            >= 18 and <= 24 => 19,
            >= 25 and <= 30 => 18,
            >= 31 and <= 35 => 17,
            _ => 0,
        };

        private static int RawTrackSize(int track) => track switch
        {
            >= 1 and <= 17 => 7692,
            >= 18 and <= 24 => 7142,
            >= 25 and <= 30 => 6666,
            >= 31 and <= 35 => 6250,
            _ => MaxGcrTrackSize,
        };

        private static int GapSize(int track) => track switch
        {
            >= 1 and <= 17 => 8,
            >= 18 and <= 24 => 17,
            >= 25 and <= 30 => 12,
            >= 31 and <= 35 => 9,
            _ => 8,
        };
    }
}
