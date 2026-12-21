using Microsoft.Extensions.Logging;
using System;

namespace Soenneker.GitHub.Repositories;

internal static class GitHubRepositoriesLog
{
    internal static readonly Action<ILogger, string?, bool, Exception?> Create =
        LoggerMessage.Define<string?, bool>(LogLevel.Information, default, "Creating user repository: {Name}, Private: {IsPrivate}");

    internal static readonly Action<ILogger, string?, Exception?> SendCreate =
        LoggerMessage.Define<string?>(LogLevel.Debug, default, "Sending user repository creation request for: {Repo}");

    internal static readonly Action<ILogger, string?, string?, bool, Exception?> CreateOrg =
        LoggerMessage.Define<string?, string?, bool>(LogLevel.Information, default, "Creating org repository: {Org}/{Name}, Private: {IsPrivate}");

    internal static readonly Action<ILogger, string?, string?, Exception?> SendCreateOrg =
        LoggerMessage.Define<string?, string?>(LogLevel.Debug, default, "Sending org repository creation request for: {Org}/{Repo}");

    internal static readonly Action<ILogger, string?, string?, Exception?> Get =
        LoggerMessage.Define<string?, string?>(LogLevel.Debug, default, "Fetching repository: {Owner}/{Name}");

    internal static readonly Action<ILogger, string?, string?, Exception?> NotFound =
        LoggerMessage.Define<string?, string?>(LogLevel.Debug, default, "Repository not found: {Owner}/{Name}");

    internal static readonly Action<ILogger, string?, DateTimeOffset?, DateTimeOffset?, Exception?> List =
        LoggerMessage.Define<string?, DateTimeOffset?, DateTimeOffset?>(LogLevel.Information, default, "Getting all repositories for owner: {Owner}, Start: {Start}, End: {End}");

    internal static readonly Action<ILogger, int, string?, Exception?> Listed =
        LoggerMessage.Define<int, string?>(LogLevel.Information, default, "Fetched {Count} repositories for {Owner}");

    internal static readonly Action<ILogger, string?, DateTimeOffset?, DateTimeOffset?, Exception?> ListIncremental =
        LoggerMessage.Define<string?, DateTimeOffset?, DateTimeOffset?>(LogLevel.Information, default, "Getting repositories incrementally for owner: {Owner}, Start: {Start}, End: {End}");

    internal static readonly Action<ILogger, string?, string?, Exception?> ReplaceTopics =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Replacing topics for repository: {Owner}/{Name}");

    internal static readonly Action<ILogger, string?, string?, Exception?> Missing =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Repository does not exist: {Owner}/{Name}");

    internal static readonly Action<ILogger, string?, string?, Exception?> Delete =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Deleting repository: {Owner}/{Name}");

    internal static readonly Action<ILogger, string?, string?, bool, Exception?> Exists =
        LoggerMessage.Define<string?, string?, bool>(LogLevel.Debug, default, "Checked existence of {Owner}/{Name}: {Exists}");

    internal static readonly Action<ILogger, string?, string?, bool, Exception?> ToggleAutoMerge =
        LoggerMessage.Define<string?, string?, bool>(LogLevel.Information, default, "Toggling auto-merge for {Owner}/{Name}: {Enabled}");

    internal static readonly Action<ILogger, string?, string?, bool, Exception?> ToggleSponsorships =
        LoggerMessage.Define<string?, string?, bool>(LogLevel.Information, default, "Toggling sponsorships for {Owner}/{Name}: {Enabled}");

    internal static readonly Action<ILogger, string?, bool, Exception?> ToggleAll =
        LoggerMessage.Define<string?, bool>(LogLevel.Information, default, "Toggling auto-merge on all repositories for {Owner}. Enable: {Enable}");

    internal static readonly Action<ILogger, string?, string?, Exception?> CreateUnique =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Creating unique org repo: {Org}/{Name}");
}
