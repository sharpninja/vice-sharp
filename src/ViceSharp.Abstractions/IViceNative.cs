namespace ViceSharp.Abstractions;

/// <summary>
/// Native VICE emulator binding interface
/// </summary>
public interface IViceNative : IDisposable
{
    /// <summary>
    /// Reset emulator to initial power on state
    /// </summary>
    void Reset();

    /// <summary>
    /// Advance emulator by one single master cycle
    /// </summary>
    void Step();

    /// <summary>
    /// Attach a raw cartridge image to the native emulator instance.
    /// </summary>
    void AttachCartridge(ReadOnlyMemory<byte> image, CartridgeMappingMode mappingMode);

    /// <summary>
    /// Attach a disk image path to the native emulator drive.
    /// </summary>
    void AttachDisk(uint unit, uint drive, string path);

    /// <summary>
    /// Detach the disk image from the native emulator drive.
    /// </summary>
    void DetachDisk(uint unit, uint drive);

    /// <summary>
    /// Apply a host keyboard matrix key state to the native emulator.
    /// </summary>
    void SetKeyboardMatrixKey(int row, int column, bool pressed);

    /// <summary>
    /// Queue PETSCII into VICE's kernal keyboard buffer (kbdbuf_feed). Return 0 on success.
    /// </summary>
    int FeedKeyboardBuffer(ReadOnlySpan<byte> petscii);

    /// <summary>Flush queued kbdbuf characters into the kernal buffer (vsync equivalent).</summary>
    void FlushKeyboardBuffer();

    /// <summary>VICE autostart_autodetect(path, RUN). Returns 0 on success.</summary>
    int Autostart(string path);

    /// <summary>True while VICE autostart is still loading or typing.</summary>
    bool AutostartInProgress();

    /// <summary>Run the native CPU for <paramref name="cycles"/> master cycles without per-cycle host waits.</summary>
    void StepCycles(uint cycles);

    /// <summary>
    /// Read a byte from native physical C64 RAM without bus side effects.
    /// </summary>
    byte PeekRam(ushort address);

    /// <summary>
    /// Side-effect-free peek of the full native address space (RAM/ROM/I/O).
    /// Used for Vic20 lockstep samples of VIA ($9110/$9120) and VIC-I ($9000).
    /// C64 implementations may fall back to <see cref="PeekRam"/>.
    /// </summary>
    byte PeekBus(ushort address);

    /// <summary>
    /// Side-effecting store into the native address space (mem_store).
    /// Used for lockstep fixtures that poke VIC-I regs on both machines.
    /// </summary>
    void WriteBus(ushort address, byte value);

    /// <summary>
    /// Load a VICE snapshot (.vsf) into the native machine, resuming it from the
    /// staged state. The cycle counter is re-baselined so <see cref="GetState"/>
    /// reports cycles elapsed since the load point. Returns 0 on success.
    /// </summary>
    int ReadSnapshot(string path);

    /// <summary>
    /// Write the current native machine state to a VICE snapshot (.vsf).
    /// Returns 0 on success.
    /// </summary>
    int WriteSnapshot(string path);

    /// <summary>
    /// Get current full machine state
    /// </summary>
    MachineState GetState();

    /// <summary>
    /// Get current native VIC-II timing state for lockstep diagnostics.
    /// </summary>
    NativeVicState GetVicState();

    /// <summary>
    /// VIC-I video pipeline snapshot for every-cycle lockstep (xvic only).
    /// C64 native implementations throw <see cref="NotSupportedException"/>.
    /// </summary>
    Vic20VideoLockstepState GetVic20VideoState();

    /// <summary>
    /// Capture the visible framebuffer as BGRA (presentation surface).
    /// VIC-20 (xvic): normal-border canvas (PAL 448x284). C64 may support full
    /// 384x272. Returns false when the shim has no canvas or the buffer is too small.
    /// </summary>
    bool TryCaptureVisibleFrame(byte[] bgraBuffer, out int width, out int height);

    /// <summary>
    /// Capture the visible framebuffer as palette indices (one byte per pixel).
    /// Primary Exact path for VIC-20 pixel lockstep (FR-VIC20-001 / AC-PX-02).
    /// Returns false when unsupported or buffer too small.
    /// </summary>
    bool TryCaptureFrameIndices(byte[] indexBuffer, out int width, out int height);

    /// <summary>
    /// VIC-20 VIC-I audio: render mono int16 PCM samples for a CPU cycle budget
    /// (FR-VIC20-SOUND-001 / AC-SD-01). Returns samples written, or 0 if unsupported.
    /// </summary>
    int RenderVic20Samples(short[] buffer, int sampleRate, int cyclesPerSec, int deltaTCycles);

    /// <summary>
    /// Get the main-CPU resume/pipeline state (TR-LOCKSTEP-VSF-001): the
    /// .vsf-restored in-flight context beyond the plain register file (last
    /// opcode info, pending BA-low stall flags, the 6510 processor port that
    /// selects ROM/IO banking, and the interrupt-status clocks). Valid right
    /// after <see cref="ReadSnapshot"/> and at any paused cycle boundary; used
    /// to stage a managed machine so snapshot-resumed lockstep aligns from
    /// cycle 0.
    /// </summary>
    NativeCpuPipelineState GetCpuPipelineState();

    /// <summary>
    /// Get a CIA's resume state (TR-LOCKSTEP-VSF-001): ports/DDRs, live timer
    /// counters plus reload latches, control registers, latched interrupt
    /// flags and the ICR enable mask, as restored from the .vsf CIA modules.
    /// Index 0 = CIA1 ($DC00), 1 = CIA2 ($DD00).
    /// </summary>
    NativeCiaState GetCiaState(int ciaIndex);
}
