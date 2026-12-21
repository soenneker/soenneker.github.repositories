using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.GitHub.OpenApiClient;

namespace Soenneker.GitHub.Repositories.Tests;

public sealed class PaginationTests
{
    [Test]
    public async Task FullFilteredPageDoesNotHideNextPage()
    {
        const string newer = """{"name":"new","created_at":"2025-01-01T00:00:00Z"}""";
        const string older = """[{"name":"old","created_at":"2024-01-01T00:00:00Z"}]""";
        using var handler = new PageHandler("[" + string.Join(",", Enumerable.Repeat(newer, 100)) + "]", older);
        using var http = new HttpClient(handler);
        using var adapter = new HttpClientRequestAdapter(new AnonymousAuthenticationProvider(), httpClient: http);
        using var provider = new RepositoryClient(new GitHubOpenApiClient(adapter));
        var util = new GitHubRepositoriesUtil(NullLogger<GitHubRepositoriesUtil>.Instance, provider, null!);
        var end = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var repos = await util.GetAllForOwner("owner", endAt: end);
        if (repos.Single().Name != "old" || handler.Requests != 2)
            throw new InvalidOperationException("Incorrect date filtering or pagination.");
    }

    [Test]
    public async Task StreamingStopsAtLowerBoundWithoutFetchingAnotherPage()
    {
        const string page = """[{"name":"first","created_at":"2025-01-01T00:00:00Z"},{"name":"old","created_at":"2023-01-01T00:00:00Z"}]""";
        using var handler = new PageHandler(page);
        using var http = new HttpClient(handler);
        using var adapter = new HttpClientRequestAdapter(new AnonymousAuthenticationProvider(), httpClient: http);
        using var provider = new RepositoryClient(new GitHubOpenApiClient(adapter));
        var util = new GitHubRepositoriesUtil(NullLogger<GitHubRepositoriesUtil>.Instance, provider, null!);
        var start = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
        int count = 0;
        await foreach (var item in util.GetAllForOwnerIncrementally("owner", startAt: start, pageSize: 2))
        {
            if (item.Name != "first")
                throw new InvalidOperationException("Repository outside the date range.");
            count++;
        }

        if (count != 1 || handler.Requests != 1)
            throw new InvalidOperationException("Unexpected streaming result.");
    }
}
