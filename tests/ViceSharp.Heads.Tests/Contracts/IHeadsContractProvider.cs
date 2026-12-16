using ViceSharp.Library.ViewModels;

namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Supplies one fixed provider for the existing Heads scenario assertions.</summary>
/// <remarks>2026-12-13: Parent-approved test separation, FR-ROMM-AVUI-001, FR-ROMM-COVER-001 and FR-ROMM-LAUNCH-001 AC-LAUNCH-05/06. No product API or acceptance change.</remarks>
internal interface IHeadsContractProvider
{
    /// <summary>Gets the existing observation log label: scripted or production.</summary>
    string Name { get; }
    /// <summary>Creates one layout observation lifetime.</summary>
    /// <returns>The isolated or actual layout fixture.</returns>
    ILayoutFixture CreateLayoutFixture();
    /// <summary>Creates an image-identity fixture without initializing a slot.</summary>
    /// <returns>The cover fixture; the scenario explicitly initializes its slot when needed.</returns>
    ICoverFixture CreateCoverFixture();
    /// <summary>Creates the controlled out-of-order detail scenario.</summary>
    /// <param name="first">The original first request completion task.</param>
    /// <param name="second">The original second request completion task.</param>
    /// <returns>The detail subject lifetime.</returns>
    IDetailFixture CreateDetailFixture(Task<RomDetail> first, Task<RomDetail> second);
    /// <summary>Returns the original named desktop observation dictionary.</summary>
    /// <param name="scenario">One original DesktopCases identity.</param>
    /// <returns>The independent script or actual UI observation.</returns>
    Task<Dictionary<string, string>> ObserveDesktopAsync(string scenario);
    /// <summary>Creates the existing attachment/recovery boundary scenario.</summary>
    /// <returns>The controlled or actual boundary lifetime.</returns>
    ILaunchBoundaryFixture CreateLaunchBoundaryFixture();
    /// <summary>Creates the existing disk/cartridge/payload scenario.</summary>
    /// <returns>The in-memory or actual filesystem lifetime.</returns>
    IXboxPayloadFixture CreateXboxPayloadFixture();
}
