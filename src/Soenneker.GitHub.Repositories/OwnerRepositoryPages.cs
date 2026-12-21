using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Kiota.Abstractions;
using Soenneker.Extensions.Task;
using Soenneker.GitHub.OpenApiClient.Models;
using Soenneker.GitHub.OpenApiClient.Users.Item.Repos;

namespace Soenneker.GitHub.Repositories;

internal sealed class OwnerRepositoryPages
{
    private readonly ReposRequestBuilder _endpoint;
    private readonly DateTimeOffset? _startAt;
    private readonly DateTimeOffset? _endAt;
    private readonly int _pageSize;
    private readonly Action<RequestConfiguration<ReposRequestBuilder.ReposRequestBuilderGetQueryParameters>> _configure;
    private int _page = 1;

    internal OwnerRepositoryPages(ReposRequestBuilder endpoint, DateTimeOffset? startAt, DateTimeOffset? endAt, int pageSize)
    {
        _endpoint = endpoint;
        _startAt = startAt;
        _endAt = endAt;
        _pageSize = pageSize;
        _configure = Configure;
    }

    private void Configure(RequestConfiguration<ReposRequestBuilder.ReposRequestBuilderGetQueryParameters> config)
    {
        config.QueryParameters.Page = _page;
        config.QueryParameters.PerPage = _pageSize;
        if (_startAt != null || _endAt != null)
        {
            config.QueryParameters.Sort = ReposListForUserSortParameter.Created;
            config.QueryParameters.Direction = ReposListForUserDirectionParameter.Desc;
        }
    }

    internal async ValueTask<List<MinimalRepository>?> ReadNext(CancellationToken cancellationToken)
    {
        while (_page != 0 && !cancellationToken.IsCancellationRequested)
        {
            List<MinimalRepository>? items = await _endpoint.GetAsync(_configure, cancellationToken).NoSync();
            if (items is not { Count: > 0 })
                return null;

            // Decide pagination before filtering. A full page may have no matches.
            _page = items.Count < _pageSize ? 0 : _page + 1;
            if (_startAt == null && _endAt == null)
                return items;

            int kept = 0;
            for (int i = 0; i < items.Count; i++)
            {
                MinimalRepository repository = items[i];
                if (repository.CreatedAt < _startAt)
                {
                    // Date-filtered pages are sorted newest first.
                    _page = 0;
                    break;
                }

                if (repository.CreatedAt > _endAt)
                    continue;

                if (kept != i)
                    items[kept] = repository;
                kept++;
            }

            if (kept != 0)
            {
                items.RemoveRange(kept, items.Count - kept);
                return items;
            }
        }

        return null;
    }
}
