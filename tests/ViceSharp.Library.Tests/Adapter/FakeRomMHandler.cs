using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RomM.Client;
using RomM.Client.Auth;

namespace ViceSharp.Library.Tests.Adapter;

/// <summary>
/// A canned <see cref="HttpMessageHandler"/> for driving <see cref="RomMClient"/> in tests. It records
/// each request (method, absolute URI, Authorization header) as it passes through, and returns a
/// response chosen by an absolute-path router supplied by the test.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class FakeRomMHandler : HttpMessageHandler
{
    public sealed record Captured(HttpMethod Method, Uri Uri, string? Authorization, string? Body);

    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public FakeRomMHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;

    public List<Captured> Requests { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string? body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        Requests.Add(new Captured(request.Method, request.RequestUri!, request.Headers.Authorization?.ToString(), body));
        return _responder(request);
    }

    /// <summary>Number of recorded requests whose absolute path starts with <paramref name="prefix"/>.</summary>
    public int CountPathPrefix(string prefix) =>
        Requests.Count(r => r.Uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal));

    public static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public static HttpResponseMessage Bytes(byte[] payload) =>
        new(HttpStatusCode.OK) { Content = new ByteArrayContent(payload) };

    public static HttpResponseMessage NotFound() => new(HttpStatusCode.NotFound);
}
