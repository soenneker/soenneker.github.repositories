using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Soenneker.Extensions.String;
using Soenneker.Extensions.Object;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using Soenneker.GitHub.Client.Http.Abstract;
using Soenneker.GitHub.ClientUtil.Abstract;
using Soenneker.GitHub.OpenApiClient;
using Soenneker.GitHub.OpenApiClient.Models;
using Soenneker.GitHub.Repositories.Abstract;

namespace Soenneker.GitHub.Repositories;

public sealed class GitHubRepositoriesUtil : IGitHubRepositoriesUtil
{
    private readonly ILogger<GitHubRepositoriesUtil> _logger;
    private readonly IGitHubOpenApiClientUtil _gitHubClientUtil;
    private readonly IGitHubHttpClient _gitHubHttpClient;

    public GitHubRepositoriesUtil(ILogger<GitHubRepositoriesUtil> logger, IGitHubOpenApiClientUtil gitHubClientUtil, IGitHubHttpClient gitHubHttpClient)
    {
        _logger = logger;
        _gitHubClientUtil = gitHubClientUtil;
        _gitHubHttpClient = gitHubHttpClient;
    }

    public ValueTask<FullRepository> Create(string name, string? description = null, bool isPrivate = false, bool? allowAutoMerge = null,
        bool? allowMergeCommit = null, bool? allowRebaseMerge = null, bool? allowSquashMerge = null, bool? hasDiscussions = null, string? homepage = null,
        bool? hasWiki = null, bool? hasDownloads = null, bool? hasProjects = null, CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesLog.Create(_logger, name, isPrivate, null);

        var requestBody = new ReposCreateForAuthenticatedUserRequest
        {
            Name = name,
            Description = description,
            Private = isPrivate,
            Homepage = homepage,
            HasWiki = hasWiki,
            HasDownloads = hasDownloads,
            AllowAutoMerge = allowAutoMerge,
            AllowMergeCommit = allowMergeCommit,
            AllowRebaseMerge = allowRebaseMerge,
            AllowSquashMerge = allowSquashMerge,
            HasDiscussions = hasDiscussions,
            HasProjects = hasProjects
        };

        return Create(requestBody, cancellationToken);
    }

    public async ValueTask<FullRepository> Create(ReposCreateForAuthenticatedUserRequest request, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
            GitHubRepositoriesLog.SendCreate(_logger, request.Name, null);
        GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken)
                                                            .NoSync();
        return await client.User.Repos.PostAsync(request, null, cancellationToken)
                           .NoSync() ?? throw new InvalidOperationException("GitHub returned no repository after creating it.");
    }

    public async ValueTask<FullRepository> CreateForOrg(string org, string name, string? description = null, bool isPrivate = false,
        bool? allowAutoMerge = null, bool? allowMergeCommit = null, bool? allowRebaseMerge = null, bool? allowSquashMerge = null, string? homepage = null,
        bool? hasWiki = null, bool? hasDownloads = null, bool? hasProjects = null, CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesLog.CreateOrg(_logger, org, name, isPrivate, null);

        var requestBody = new ReposCreateInOrgRequest
        {
            Name = name,
            Description = description,
            Private = isPrivate,
            Homepage = homepage,
            HasWiki = hasWiki,
            HasDownloads = hasDownloads,
            AllowAutoMerge = allowAutoMerge,
            AllowMergeCommit = allowMergeCommit,
            AllowRebaseMerge = allowRebaseMerge,
            AllowSquashMerge = allowSquashMerge,
            HasProjects = hasProjects
        };

        return await CreateForOrg(org, requestBody, cancellationToken)
            .NoSync();
    }

    public async ValueTask<FullRepository> CreateForOrg(string org, ReposCreateInOrgRequest request, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
            GitHubRepositoriesLog.SendCreateOrg(_logger, org, request.Name, null);
        GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken)
                                                            .NoSync();
        return await client.Orgs[org]
                           .Repos.PostAsync(request, null, cancellationToken)
                           .NoSync() ?? throw new InvalidOperationException($"GitHub returned no repository after creating {org}/{request.Name}.");
    }

    public async ValueTask<FullRepository?> GetByName(string owner, string name, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Debug))
                GitHubRepositoriesLog.Get(_logger, owner, name, null);
            GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken)
                                                                .NoSync();
            return await client.Repos[owner][name]
                               .GetAsync(cancellationToken: cancellationToken)
                               .NoSync();
        }
        catch (BasicError ex) when (ex.ResponseStatusCode == 404)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
                GitHubRepositoriesLog.NotFound(_logger, owner, name, null);
            return null;
        }
    }

    public async ValueTask<List<MinimalRepository>> GetAllForOwner(string owner, DateTimeOffset? startAt = null, DateTimeOffset? endAt = null,
        CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesLog.List(_logger, owner, startAt, endAt, null);

        List<MinimalRepository>? allRepositories = null;
        OwnerRepositoryPages pages = await GetOwnerPages(owner, startAt, endAt, 100, cancellationToken).NoSync();
        while (await pages.ReadNext(cancellationToken).NoSync() is { } page)
        {
            if (allRepositories is null)
                allRepositories = page;
            else
                allRepositories.AddRange(page);
        }

        allRepositories ??= [];
        GitHubRepositoriesLog.Listed(_logger, allRepositories.Count, owner, null);
        return allRepositories;
    }

    public async IAsyncEnumerable<MinimalRepository> GetAllForOwnerIncrementally(string owner, DateTimeOffset? startAt = null, DateTimeOffset? endAt = null,
        int pageSize = 100, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        OwnerRepositoryPages pages = await GetOwnerPages(owner, startAt, endAt, pageSize, cancellationToken).NoSync();
        while (await pages.ReadNext(cancellationToken).NoSync() is { } page)
        {
            foreach (MinimalRepository repository in page)
                yield return repository;
        }
    }

    private async ValueTask<OwnerRepositoryPages> GetOwnerPages(string owner, DateTimeOffset? startAt, DateTimeOffset? endAt,
        int pageSize, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "Page size must be greater than 0.");

        GitHubRepositoriesLog.ListIncremental(_logger, owner, startAt, endAt, null);

        GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken)
                                                            .NoSync();

        return new OwnerRepositoryPages(client.Users[owner].Repos, startAt, endAt, pageSize);
    }

    public async ValueTask ReplaceTopics(string owner, string name, List<string> topics, CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesLog.ReplaceTopics(_logger, owner, name, null);

        GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken)
                                                            .NoSync();
        var requestBody = new ReposReplaceAllTopicsRequest
        {
            Names = topics
        };

        await client.Repos[owner][name]
                    .Topics.PutAsync(requestBody, cancellationToken: cancellationToken)
                    .NoSync();
    }

    public async ValueTask DeleteIfExists(string owner, string repository, CancellationToken cancellationToken = default)
    {
        string name = repository.ToLowerInvariantFast();
        if (!await DoesExist(owner, name, cancellationToken)
                .NoSync())
        {
            GitHubRepositoriesLog.Missing(_logger, owner, name, null);
            return;
        }

        GitHubRepositoriesLog.Delete(_logger, owner, name, null);
        GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken)
                                                            .NoSync();
        await client.Repos[owner][name]
                    .DeleteAsync(cancellationToken: cancellationToken)
                    .NoSync();
    }

    public async ValueTask<bool> DoesExist(string owner, string name, CancellationToken cancellationToken = default)
    {
        FullRepository? result = await GetByName(owner, name, cancellationToken)
            .NoSync();
        bool exists = result != null;
        if (_logger.IsEnabled(LogLevel.Debug))
            GitHubRepositoriesLog.Exists(_logger, owner, name, exists, null);
        return exists;
    }

    public async ValueTask ToggleAutoMerge(string owner, string name, bool enable, CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesLog.ToggleAutoMerge(_logger, owner, name, enable, null);

        GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken)
                                                            .NoSync();
        var requestBody = new ReposUpdateRequest
        {
            AllowAutoMerge = enable
        };

        await client.Repos[owner][name]
                    .PatchAsync(requestBody, cancellationToken: cancellationToken)
                    .NoSync();
    }

    public async ValueTask ToggleSponsorships(string owner, string name, bool enable, CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesLog.ToggleSponsorships(_logger, owner, name, enable, null);

        FullRepository? repository = await GetByName(owner, name, cancellationToken)
            .NoSync();
        string repositoryId = repository?.NodeId ??
                              throw new InvalidOperationException($"GitHub did not return a node ID for {owner}/{name}.");

        var payload = new SponsorshipsRequest
        {
            Query =
                "mutation($repositoryId:ID!,$enabled:Boolean!){updateRepository(input:{repositoryId:$repositoryId,hasSponsorshipsEnabled:$enabled}){repository{hasSponsorshipsEnabled}}}",
            Variables = new SponsorshipsVariables { RepositoryId = repositoryId, Enabled = enable }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "graphql");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        request.Headers.Add("User-Agent", "soenneker.github.repositories");
        request.Content = payload.ToHttpContent(RepositoriesJsonContext.Default.SponsorshipsRequest);

        HttpClient client = await _gitHubHttpClient.Get(cancellationToken)
                                                   .NoSync();
        using HttpResponseMessage response = await client.SendAsync(request, cancellationToken)
                                                         .NoSync();
        response.EnsureSuccessStatusCode();

        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken).NoSync();
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken).NoSync();

        if (document.RootElement.TryGetProperty("errors", out JsonElement errors) && errors.GetArrayLength() > 0)
            throw new InvalidOperationException($"GitHub GraphQL request failed: {errors}");

        bool actual = document.RootElement.GetProperty("data")
                                     .GetProperty("updateRepository")
                                     .GetProperty("repository")
                                     .GetProperty("hasSponsorshipsEnabled")
                                     .GetBoolean();

        if (actual != enable)
            throw new InvalidOperationException($"GitHub did not set sponsorships to {enable} for {owner}/{name}.");
    }

    public async ValueTask ToggleAutoMergeOnAllRepos(string owner, bool enable, DateTimeOffset? startAt = null, DateTimeOffset? endAt = null,
        CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesLog.ToggleAll(_logger, owner, enable, null);

        IReadOnlyList<MinimalRepository> repositories = await GetAllForOwner(owner, startAt, endAt, cancellationToken)
            .NoSync();

        if (repositories.Count == 0)
        {
            _logger.LogWarning("No repositories found for auto-merge toggle: {Owner}", owner);
            return;
        }

        List<Exception>? failures = null;

        foreach (MinimalRepository repo in repositories)
        {
            try
            {
                if (repo.Name == null)
                    continue;

                await ToggleAutoMerge(owner, repo.Name, enable, cancellationToken)
                    .NoSync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to toggle auto-merge on: {Repo}", repo.Name);
                (failures ??= []).Add(ex);
            }
        }

        if (failures is not null)
            throw new AggregateException($"Failed to update auto-merge on {failures.Count} repository/repositories for {owner}.", failures);
    }

    public async ValueTask<string> CreateUnique(string owner, string baseName, string? description = null, bool isPrivate = false, bool? allowAutoMerge = null,
        bool? allowMergeCommit = null, bool? allowRebaseMerge = null, bool? allowSquashMerge = null, string? homepage = null, bool? hasWiki = null,
        bool? hasDownloads = null, bool? hasProjects = null, CancellationToken cancellationToken = default)
    {
        string candidate = baseName;
        var counter = 1;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            bool exists = await DoesExist(owner, candidate, cancellationToken)
                .NoSync();
            if (!exists)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                    GitHubRepositoriesLog.CreateUnique(_logger, owner, candidate, null);
                await CreateForOrg(owner, candidate, description, isPrivate, allowAutoMerge, allowMergeCommit, allowRebaseMerge, allowSquashMerge, homepage,
                        hasWiki, hasDownloads, hasProjects, cancellationToken)
                    .NoSync();

                return candidate;
            }

            candidate = $"{baseName}-{counter++}";
        }
    }
}
