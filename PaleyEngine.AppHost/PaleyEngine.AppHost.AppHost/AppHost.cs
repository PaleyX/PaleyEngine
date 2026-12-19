var builder = DistributedApplication.CreateBuilder(args);

if (builder.ExecutionContext.IsRunMode)
{
    // Local development: run the .NET projects.
    var api =
        builder.AddDotnetProject(
            "api",
            "../../PaleyEngine.Api/PaleyEngine.Api.csproj");

    builder.AddDotnetProject(
            "ui",
            "../../PaleyEngine.Blazor/PaleyEngine.Blazor.csproj")
        .WithReference(api)
        .WaitFor(api);
}
else
{
    // Publishing: describe the container deployment.
    builder.AddAzureContainerAppEnvironment("azure");

    var api =
        builder.AddContainer(
                "api",
                "azureacr5vkkvco4csv4a.azurecr.io/paleyengine-api-azure",
                "v1")
            .WithHttpEndpoint(targetPort: 8080)
            .WithEnvironment(
                "PaleyEngine__DatabasePath",
                "/database/info.lki");

    builder.AddContainer(
            "ui",
            "azureacr5vkkvco4csv4a.azurecr.io/paleyengine-blazor",
            "v1")
        .WithHttpEndpoint(targetPort: 8080)
        .WithExternalHttpEndpoints()
        .WithEnvironment(
            "PaleyEngineApi__BaseAddress",
            api.GetEndpoint("http"))
        .WithReference(api.GetEndpoint("http"))
        .WaitFor(api);
}

builder.Build().Run();