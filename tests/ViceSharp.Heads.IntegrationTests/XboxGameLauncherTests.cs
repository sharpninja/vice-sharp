using FluentAssertions;
using ViceSharp.Heads.Tests.Contracts;
using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;
using ViceSharp.Xbox.RomM;
using Xunit;

namespace ViceSharp.Heads.Tests;
/// <summary>
/// FR-ROMM-LAUNCH-001 (AC-LAUNCH-05). Use case: the Xbox launcher reads the cached bytes, payload-attaches
/// them, and boots (Drive 8 autostart for a disk, cold reset for a cartridge).
/// </summary>
/// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
[Trait("Category", "Heads")]
[Trait("Category", "Integration")]
public sealed class XboxGameLauncherTests
{
    /// <summary>Preserves the existing FakeSession production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class FakeSession : IXboxLaunchSession, IXboxLaunchProbe
    {
        /// <summary>Preserves the existing Attached production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public (MediaSlot Slot, string Name, byte[] Payload)? Attached { get; private set; }
        /// <summary>Preserves the existing AutostartCalls production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int AutostartCalls { get; private set; }
        /// <summary>Preserves the existing ColdResetCalls production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int ColdResetCalls { get; private set; }
        /// <summary>Preserves the existing AttachResult production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public bool AttachResult { get; init; } = true;

        /// <summary>Preserves the existing AttachMediaAsync production binding and observations.</summary>
        /// <param name = "slot">The unchanged slot contract input.</param>
        /// <param name = "filePath">The unchanged filePath contract input.</param>
        /// <param name = "isReadOnly">The unchanged isReadOnly contract input.</param>
        /// <param name = "payload">The unchanged payload contract input.</param>
        /// <param name = "displayName">The unchanged displayName contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public ValueTask<bool> AttachMediaAsync(MediaSlot slot, string filePath, bool isReadOnly, byte[] payload, string displayName, CancellationToken cancellationToken = default)
        {
            Attached = (slot, displayName, payload);
            return ValueTask.FromResult(AttachResult);
        }

        /// <summary>Preserves the existing AutostartDrive8Async production binding and observations.</summary>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public ValueTask AutostartDrive8Async(CancellationToken cancellationToken = default)
        {
            AutostartCalls++;
            return ValueTask.CompletedTask;
        }

        /// <summary>Preserves the existing ColdResetAsync production binding and observations.</summary>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public ValueTask ColdResetAsync(CancellationToken cancellationToken = default)
        {
            ColdResetCalls++;
            return ValueTask.CompletedTask;
        }

        /// <summary>Reads the actual launcher binding for this existing controlled Xbox session.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
        public IGameLauncher Launcher { get; set; } = null!;
    }

    /// <summary>AC-LAUNCH-05: reads bytes, payload-attaches, and boots per media type.</summary>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    [Fact]
    [Trait("AC", "AC-LAUNCH-05")]
    public async Task PayloadAttachAndBoot()
    {
        await HeadsContractScenarios.XboxPayloadAttachAndBootAsync(RommDesktopContractTests.Provider, TestContext.Current.CancellationToken).ConfigureAwait(true);
    }

    /// <summary>Creates the original actual cached-file payload fixture.</summary>
    /// <returns>The real media/launcher binding with retained cleanup.</returns>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve disk, cartridge and failed-attach ordering in the shared scenario.</remarks>
    internal static IXboxPayloadFixture CreateFixture() => new ProductionPayloadFixture();
    /// <summary>Owns actual temporary media and the unchanged production Xbox launcher.</summary>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Writes and recursive cleanup stay physically in integration.</remarks>
    private sealed class ProductionPayloadFixture : IXboxPayloadFixture
    {
        /// <summary>Preserves the existing _directory production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("vs-romm-xlaunch");
        /// <summary>Writes the exact contract bytes before the corresponding launcher is created.</summary>
        /// <param name = "fileName">The original relative media name.</param>
        /// <param name = "payload">The unchanged five-byte contract payload.</param>
        /// <param name = "kind">The original media kind.</param>
        /// <param name = "cancellationToken">The original test cancellation token.</param>
        /// <returns>The actual cached-file descriptor passed to production.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
        public async Task<AcquiredGame> CreateMediaAsync(string fileName, byte[] payload, MediaKind kind, CancellationToken cancellationToken)
        {
            string path = Path.Combine(_directory.FullName, fileName);
            await File.WriteAllBytesAsync(path, payload, cancellationToken).ConfigureAwait(true);
            return new AcquiredGame(path, fileName, kind);
        }

        /// <summary>Binds the original FakeSession to the actual production Xbox launcher.</summary>
        /// <param name = "attachResult">The same controlled attach outcome.</param>
        /// <returns>The session observations and real launcher.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
        public IXboxLaunchProbe CreateLauncher(bool attachResult = true)
        {
            var session = new FakeSession
            {
                AttachResult = attachResult
            };
            session.Launcher = new XboxGameLauncher(session);
            return session;
        }

        /// <summary>Preserves the existing Dispose production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-5. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Dispose() => _directory.Delete(recursive: true);
    }
}
