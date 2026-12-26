using System.Net;
using Folium.Search;

namespace Folium.Tests;

public sealed class OpenLibraryOrderTests
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);
    private static readonly string[] SearchFirst = ["/b/id/1-M.jpg", "/search.json", "/b/id/2-M.jpg"];
    private static readonly string[] CanceledCover = ["/b/id/1-M.jpg", "/b/id/3-M.jpg"];

    [Fact]
    public async Task ARequestOfThePersonGoesBeforeWaitingCovers()
    {
        ManualClock clock = new();
        using Provider provider = new(clock);
        CancellationToken token = TestContext.Current.CancellationToken;
        _ = await provider.Client.CoverAsync(1, token).ConfigureAwait(true);

        Task<byte[]?> cover = provider.Client.CoverAsync(2, token);
        Task<SearchPage<SearchWork>> search = provider.Client.SearchAsync("Dune", 1, token);
        clock.Move(Second);
        _ = await search.ConfigureAwait(true);
        Assert.False(cover.IsCompleted);
        clock.Move(Second);
        _ = await cover.ConfigureAwait(true);

        Assert.Equal(SearchFirst, provider.Paths, StringComparer.Ordinal);
    }

    [Fact]
    public async Task ACanceledCoverSendsNoRequestAndHoldsNothingUp()
    {
        ManualClock clock = new();
        using Provider provider = new(clock);
        using CancellationTokenSource cancel = new();
        CancellationToken token = TestContext.Current.CancellationToken;
        _ = await provider.Client.CoverAsync(1, token).ConfigureAwait(true);

        Task<byte[]?> canceled = provider.Client.CoverAsync(2, cancel.Token);
        Task<byte[]?> next = provider.Client.CoverAsync(3, token);
        await cancel.CancelAsync().ConfigureAwait(true);
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled).ConfigureAwait(true);
        clock.Move(Second);
        _ = await next.ConfigureAwait(true);

        Assert.Equal(CanceledCover, provider.Paths, StringComparer.Ordinal);
    }

    [Fact]
    public async Task RequestsStartAtMostOncePerSecond()
    {
        ManualClock clock = new();
        using Provider provider = new(clock);
        CancellationToken token = TestContext.Current.CancellationToken;
        _ = await provider.Client.CoverAsync(1, token).ConfigureAwait(true);

        Task<byte[]?> next = provider.Client.CoverAsync(2, token);
        clock.Move(TimeSpan.FromMilliseconds(999));
        _ = Assert.Single(provider.Paths);
        clock.Move(TimeSpan.FromMilliseconds(1));
        _ = await next.ConfigureAwait(true);

        Assert.Equal(2, provider.Paths.Count);
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(3)]
    public async Task AClockChangeDoesNotChangeTheWait(int hours)
    {
        ManualClock clock = new();
        using Provider provider = new(clock);
        CancellationToken token = TestContext.Current.CancellationToken;
        _ = await provider.Client.CoverAsync(1, token).ConfigureAwait(true);

        clock.Set(TimeSpan.FromHours(hours));
        Task<SearchPage<SearchWork>> search = provider.Client.SearchAsync("Dune", 1, token);
        clock.Move(TimeSpan.FromMilliseconds(999));
        await AssertStillWaitsAsync(search).ConfigureAwait(true);
        clock.Move(TimeSpan.FromMilliseconds(1));
        _ = await search.WaitAsync(TimeSpan.FromSeconds(5), TimeProvider.System, token).ConfigureAwait(true);

        Assert.Equal(2, provider.Paths.Count);
    }

    [Fact]
    public async Task ALongRetryAfterHoldsCoversAndSearches()
    {
        ManualClock clock = new();
        using Provider provider = new(clock) { RetryAfter = TimeSpan.FromDays(60) };
        CancellationToken token = TestContext.Current.CancellationToken;
        _ = await Assert.ThrowsAsync<SearchException>(() => provider.Client.CoverAsync(1, token));
        provider.RetryAfter = null;

        Task<SearchPage<SearchWork>> search = provider.Client.SearchAsync("Dune", 1, token);
        clock.Move(TimeSpan.FromDays(59));
        _ = Assert.Single(provider.Paths);
        clock.Move(TimeSpan.FromDays(1));
        _ = await search.ConfigureAwait(true);

        Assert.Equal(2, provider.Paths.Count);
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(0)]
    [InlineData(3)]
    public async Task ARetryAfterDateHoldsTheNextRequest(int hours)
    {
        ManualClock clock = new();
        using Provider provider = new(clock) { RetryAt = clock.GetUtcNow().AddMinutes(1) };
        CancellationToken token = TestContext.Current.CancellationToken;
        _ = await Assert.ThrowsAsync<SearchException>(() => provider.Client.CoverAsync(1, token));
        provider.RetryAt = null;

        clock.Set(TimeSpan.FromHours(hours));
        Task<SearchPage<SearchWork>> search = provider.Client.SearchAsync("Dune", 1, token);
        clock.Move(TimeSpan.FromSeconds(59));
        await AssertStillWaitsAsync(search).ConfigureAwait(true);
        clock.Move(Second);
        _ = await search.WaitAsync(TimeSpan.FromSeconds(5), TimeProvider.System, token).ConfigureAwait(true);

        Assert.Equal(2, provider.Paths.Count);
    }

    [Fact]
    public async Task ACoverThatIsAlreadyLoadedDoesNotWait()
    {
        ManualClock clock = new();
        using Provider provider = new(clock);
        CancellationToken token = TestContext.Current.CancellationToken;
        _ = await provider.Client.CoverAsync(1, token).ConfigureAwait(true);

        Task<byte[]?> again = provider.Client.CoverAsync(1, token);

        Assert.True(again.IsCompletedSuccessfully);
        _ = Assert.Single(provider.Paths);
    }

    private static async Task AssertStillWaitsAsync(Task request)
    {
        // A request that starts too early runs on another thread, so give it time to finish.
        _ = await Assert.ThrowsAsync<TimeoutException>(
            () => request.WaitAsync(TimeSpan.FromMilliseconds(200), TimeProvider.System, TestContext.Current.CancellationToken)).ConfigureAwait(true);
    }

    private sealed class Provider : HttpMessageHandler
    {
        private readonly HttpClient _http;

        public Provider(TimeProvider clock)
        {
            _http = new HttpClient(this, disposeHandler: false);
            Client = new OpenLibrary(_http, clock);
        }

        public OpenLibrary Client { get; }

        public List<string> Paths { get; } = [];

        public TimeSpan? RetryAfter { get; set; }

        public DateTimeOffset? RetryAt { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Paths.Add(request.RequestUri!.AbsolutePath);
            HttpResponseMessage response = new(RetryAfter is null && RetryAt is null ? HttpStatusCode.OK : HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent(/*lang=json,strict*/ "{\"docs\":[]}"),
            };
            if (RetryAfter is TimeSpan wait)
            {
                response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(wait);
            }

            if (RetryAt is DateTimeOffset date)
            {
                response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(date);
            }

            return Task.FromResult(response);
        }

        protected override void Dispose(bool disposing)
        {
            Client.Dispose();
            _http.Dispose();
            base.Dispose(disposing);
        }
    }
}
