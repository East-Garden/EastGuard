# API client example

This example illustrates DRY-06, API-06, API-09 and API-11. The handler logs the HTTP status.
The decorator logs the lookup outcome after the client interprets the response.

To run the example, copy the block into `ApiClientExample.cs` and use `dotnet run --file ApiClientExample.cs`
with .NET 10 or later. All four responses come from the in-memory handler.

```csharp
#:property PublishAot=false
// Run with .NET 10 or later using dotnet run --file ApiClientExample.cs
// All responses are generated in memory. No requests leave the process.
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

// This shows the whole chain. In an application, a module can register it through DI.
using var httpClient = new HttpClient(new RequestIdHandler(new SimulatedApi()))
{
    BaseAddress = new Uri("https://example.invalid/")
};

var client = new CaseClient(httpClient);
var loggedClient = new LoggedCaseClient(client);

Console.WriteLine("1. Valid response");
var caseRecord = await loggedClient.FindCaseByIdAsync(1, CancellationToken.None);

if (caseRecord == null || caseRecord.Id != 1)
{
    throw new InvalidOperationException("Expected a case with ID 1.");
}

Console.WriteLine("2. Missing case");
var missingCase = await loggedClient.FindCaseByIdAsync(2, CancellationToken.None);

if (missingCase != null)
{
    throw new InvalidOperationException("Expected a missing case to return null.");
}

Console.WriteLine("3. Malformed JSON");

try
{
    await loggedClient.FindCaseByIdAsync(3, CancellationToken.None);
    throw new InvalidOperationException("Expected the invalid response to throw JsonException.");
}
catch (JsonException)
{
    Console.WriteLine("   The caller received the original exception.");
}

Console.WriteLine("4. Unknown problem type");

try
{
    await loggedClient.FindCaseByIdAsync(4, CancellationToken.None);
    throw new InvalidOperationException("Expected an UnexpectedApiResponseException.");
}
catch (UnexpectedApiResponseException exception)
{
    if (exception.StatusCode != HttpStatusCode.Conflict ||
        exception.ProblemType != "https://example.invalid/problems/new-conflict")
    {
        throw new InvalidOperationException("Missing error details.", exception);
    }

    Console.WriteLine("   The caller received an integration error with the details intact.");
}

// The client interface uses the ID format and response type defined by the API.
public interface ICaseClient
{
    Task<CaseDto?> FindCaseByIdAsync(int id, CancellationToken cancellationToken);
}

// The external API contract.
public sealed record CaseDto
{
    public required int Id { get; init; }
}

internal sealed record ApiProblem(string? Type);

public sealed class UnexpectedApiResponseException(HttpStatusCode statusCode, string? problemType)
    : Exception($"Unexpected API response with HTTP status {(int)statusCode}.")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? ProblemType { get; } = problemType;
}

// The client interprets a missing record according to this API contract.
internal sealed class CaseClient(HttpClient httpClient) : ICaseClient
{
    public async Task<CaseDto?> FindCaseByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var path = $"cases/{id}";
        using var response = await httpClient.GetAsync(path, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode &&
            response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(
                cancellationToken: cancellationToken);

            // The lookup has no other documented business errors beyond the 404 handled above.
            throw new UnexpectedApiResponseException(response.StatusCode, problem?.Type);
        }

        response.EnsureSuccessStatusCode();

        var dto = await response.Content.ReadFromJsonAsync<CaseDto>(
            cancellationToken: cancellationToken);

        if (dto == null)
        {
            throw new JsonException("The API returned an empty case.");
        }

        return dto;
    }
}

// A decorator wraps the entire operation without needing to know about HTTP.
internal sealed class LoggedCaseClient(ICaseClient client) : ICaseClient
{
    public async Task<CaseDto?> FindCaseByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            var caseRecord = await client.FindCaseByIdAsync(id, cancellationToken);
            var result = caseRecord == null ? "Missing" : "Found";

            Console.WriteLine($"   Lookup – {result}");

            return caseRecord;
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("   Lookup – Canceled");
            throw;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"   Lookup – Failed ({exception.GetType().Name})");
            throw;
        }
    }
}

// The simulated API expects a unique request ID for each HTTP request.
// Console.WriteLine illustrates the sequence of events.
internal sealed class RequestIdHandler(HttpMessageHandler next) : DelegatingHandler(next)
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var requestId = Guid.NewGuid().ToString("N");
        request.Headers.Add("X-Request-Id", requestId);

        var response = await base.SendAsync(request, cancellationToken);
        Console.WriteLine($"   HTTP {(int)response.StatusCode}");

        return response;
    }
}

// The simulated transport checks whether the handler added the header.
internal sealed class SimulatedApi : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!request.Headers.Contains("X-Request-Id"))
        {
            throw new InvalidOperationException("Missing request ID.");
        }

        var response = request.RequestUri?.AbsolutePath switch
        {
            "/cases/1" => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new CaseDto { Id = 1 })
            },
            "/cases/2" => new HttpResponseMessage(HttpStatusCode.NotFound),
            "/cases/3" => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{", Encoding.UTF8, "application/json")
            },
            "/cases/4" => new HttpResponseMessage(HttpStatusCode.Conflict)
            {
                Content = new StringContent(
                    """{"type":"https://example.invalid/problems/new-conflict","status":409}""",
                    Encoding.UTF8,
                    "application/problem+json")
            },
            _ => throw new InvalidOperationException("Unknown path in this example.")
        };

        return Task.FromResult(response);
    }
}
```
