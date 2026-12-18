using System.Net.Http;
using FluentAssertions;
using RomM.Client;
using RomM.Client.Models;
using ViceSharp.Library.Tests.Adapter;
using ViceSharp.Library.ViewModels;
using ViceSharp.RomM;
using Xunit;

namespace ViceSharp.Library.Tests.Csdb;

/// <summary>A RomM tasks client that records scan calls.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class FakeTasksClient : IRomMTasksClient
{
    public int ScanCalls { get; private set; }

    public Task<IReadOnlyList<TaskInfo>> ListAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<TaskExecutionResponse> RunAsync(string taskName, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<TaskStatusResponse> GetStatusAsync(string taskId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task WaitAsync(string taskId, TimeSpan pollInterval, TimeSpan timeout, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task ScanLibraryAsync(CancellationToken cancellationToken = default)
    {
        ScanCalls++;
        return Task.CompletedTask;
    }
}
