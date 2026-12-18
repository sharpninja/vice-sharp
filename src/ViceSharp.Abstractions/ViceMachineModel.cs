namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Model selectors supported by the native snapshot factory.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-03. Give the model selectors their own source file and preserve every ordinal.</remarks>
public enum ViceMachineModel
{
    C64Pal, C64CPal, C64OldPal, C64Ntsc, C64CNtsc, C64OldNtsc, C64PalN,
    Sx64Pal, Sx64Ntsc, Pet64Pal, Pet64Ntsc, Ultimax, C64Gs, C64Jap,
    Vic20Pal, Vic20Ntsc, Vic21, Vic1001
}
