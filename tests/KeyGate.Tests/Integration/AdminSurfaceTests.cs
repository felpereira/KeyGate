using KeyGate.API.Controllers.Admin;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace KeyGate.Tests.Integration;

public sealed class AdminSurfaceTests : IAsyncLifetime
{
    private readonly KeyGateFactory _factory = new();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    /// <summary>Every operation the administrative API offers, read from the routing table.</summary>
    private List<(string Method, string Route)> ListOperations() =>
        [.. _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerTypeInfo
                .IsSubclassOf(typeof(AdminController)) == true)
            .SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
                .Select(method => (method, endpoint.RoutePattern.RawText!)))];

    [Fact(DisplayName = "CLI-06 no operation physically deletes a user, an application or a client")]
    public void CheckDeletions()
    {
        var deletions = ListOperations()
            .Where(operation => operation.Method == "DELETE")
            .Select(operation => operation.Route)
            .Order(StringComparer.Ordinal);

        // Only a role and a user's assignment of one can be deleted.
        Assert.Equal(["api/admin/roles/{id:guid}", "api/admin/users/{id:guid}/roles/{roleId:guid}"], deletions);
    }

    [Fact(DisplayName = "AUD-05 audit entries can only be read")]
    public void CheckAuditOperations()
    {
        var operations = ListOperations()
            .Where(operation => operation.Route.Contains("audit", StringComparison.Ordinal));

        Assert.Equal([("GET", "api/admin/audit-entries")], operations);
    }
}
