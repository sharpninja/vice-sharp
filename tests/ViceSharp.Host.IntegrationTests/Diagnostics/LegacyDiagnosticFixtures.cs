namespace ViceSharp.TestHarness;

/// <summary>Explicit fixture and local-output configuration for quarantined native diagnostics.</summary>
/// <remarks>2026-12-13, FR-NATIVERESIDUE-001/ac-01 and ac-02; TR-LOCKSTEP-VSF-001/ac-01. Preserve real snapshot inputs and native assertions while removing workstation fallbacks and prohibiting remote/F-drive scratch. No product behavior or acceptance change.</remarks>
internal static class LegacyDiagnosticFixtures
{
    /// <summary>Preserves preferred snapshot order, followed only by the explicitly configured real snapshot.</summary>
    /// <param name="preferredCandidates">Existing output-relative candidates, in their original order.</param>
    /// <returns>The original preferred candidates followed by the configured path, when supplied.</returns>
    internal static string[] GetSnapshotCandidates(params string[] preferredCandidates)
    {
        var configured = Environment.GetEnvironmentVariable("VICESHARP_LEGACY_DIAGNOSTIC_VSF");
        return string.IsNullOrWhiteSpace(configured) ? preferredCandidates : [.. preferredCandidates, configured];
    }

    /// <summary>Returns only an explicitly configured, permitted local diagnostic output directory.</summary>
    /// <returns>The normalized local directory, without creating it.</returns>
    /// <exception cref="InvalidOperationException">Configuration is absent, relative, remote or on a prohibited volume.</exception>
    internal static string GetOutputDirectory()
    {
        var configured = Environment.GetEnvironmentVariable("VICESHARP_LEGACY_DIAGNOSTIC_OUTPUT");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("Set VICESHARP_LEGACY_DIAGNOSTIC_OUTPUT to an explicit local directory.");
        return RequireLocalDirectory(configured);
    }

    /// <summary>Validates the existing OS temporary root before the residue diagnostic creates its owned GUID file.</summary>
    /// <returns>The original OS temporary root after local-volume validation.</returns>
    /// <exception cref="InvalidOperationException">The temporary root is remote or on a prohibited volume.</exception>
    internal static string GetTemporaryDirectory() => RequireLocalDirectory(Path.GetTempPath());

    /// <summary>Rejects relative, UNC, SMB-mounted and prohibited Windows-volume scratch roots.</summary>
    /// <param name="configured">The runtime-supplied directory to validate.</param>
    /// <returns>A normalized directory on a local fixed or RAM volume.</returns>
    /// <exception cref="InvalidOperationException">The supplied root cannot be established as permitted local scratch.</exception>
    private static string RequireLocalDirectory(string configured)
    {
        if (!Path.IsPathFullyQualified(configured)
            || configured.StartsWith(@"\\", StringComparison.Ordinal)
            || configured.StartsWith("//", StringComparison.Ordinal))
            throw new InvalidOperationException("Diagnostic scratch requires an absolute local directory, never a UNC share.");

        var directory = Path.GetFullPath(configured);
        if (string.Equals(directory, "/mnt/legion2-github", StringComparison.Ordinal)
            || directory.StartsWith("/mnt/legion2-github/", StringComparison.Ordinal))
            throw new InvalidOperationException("Diagnostic scratch must not use the LEGION2 SMB mount.");
        if (OperatingSystem.IsWindows()
            && !directory.StartsWith(@"C:\", StringComparison.OrdinalIgnoreCase)
            && !directory.StartsWith(@"E:\", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Windows diagnostic scratch must use C: or E:.");

        var drive = DriveInfo.GetDrives()
            .Where(candidate => ContainsDirectory(candidate.Name, directory))
            .OrderByDescending(candidate => candidate.Name.Length)
            .FirstOrDefault();
        if (drive is null || drive.DriveType is not (DriveType.Fixed or DriveType.Ram))
            throw new InvalidOperationException("Diagnostic scratch must be on an identified local fixed or RAM volume.");
        return directory;
    }

    /// <summary>Matches a directory to a mounted drive at a path-component boundary.</summary>
    /// <param name="driveRoot">A root reported by the runtime drive inventory.</param>
    /// <param name="directory">The normalized configured directory.</param>
    /// <returns>Whether the configured directory belongs beneath this root.</returns>
    private static bool ContainsDirectory(string driveRoot, string directory)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return string.Equals(directory, Path.TrimEndingDirectorySeparator(driveRoot), comparison)
            || directory.StartsWith(Path.EndsInDirectorySeparator(driveRoot) ? driveRoot : driveRoot + Path.DirectorySeparatorChar, comparison);
    }
}
