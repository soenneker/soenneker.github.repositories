using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.GitHub.Repositories.Tests;

internal sealed class PageHandler(params string[] pages) : HttpMessageHandler
{
    internal int Requests { get; private set; }
    internal int Reads { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests++;
        string json;
        if (request.Method == HttpMethod.Get)
        {
            string query = request.RequestUri!.Query;
            if (Reads >= pages.Length || !(query.Contains($"?page={Reads + 1}", StringComparison.Ordinal) ||
                                          query.Contains($"&page={Reads + 1}", StringComparison.Ordinal)))
                throw new InvalidOperationException("Unexpected page request.");
            json = pages[Reads++];
        }
        else
            throw new InvalidOperationException("Unexpected request or deletion order.");

        var response = new HttpResponseMessage { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        return Task.FromResult(response);
    }
}
