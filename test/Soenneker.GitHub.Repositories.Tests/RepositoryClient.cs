using System.Threading;
using System.Threading.Tasks;
using Soenneker.GitHub.ClientUtil.Abstract;
using Soenneker.GitHub.OpenApiClient;

namespace Soenneker.GitHub.Repositories.Tests;

internal sealed class RepositoryClient(GitHubOpenApiClient client) : IGitHubOpenApiClientUtil
{
    public ValueTask<GitHubOpenApiClient> Get(CancellationToken cancellationToken = default) => new(client);
    public void Dispose() { }
    public ValueTask DisposeAsync() => default;
}
