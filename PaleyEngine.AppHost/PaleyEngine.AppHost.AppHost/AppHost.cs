// Create the Aspire application builder.
var builder = DistributedApplication.CreateBuilder(args);

if (builder.ExecutionContext.IsRunMode)
{
    // LOCAL DEVELOPMENT
    //
    // Run the API and Blazor UI as .NET projects.
    // Aspire manages their startup, endpoints and dependencies.

    // Start the PaleyEngine API.
    var api =
        builder.AddDotnetProject(
            "api",
            "../../PaleyEngine.Api/PaleyEngine.Api.csproj");

    // Start the Blazor UI.
    //
    // Reference the API and inject its actual HTTPS address
    // into the UI configuration.
    //
    // Wait for the API before starting the UI.
    builder.AddDotnetProject(
            "ui",
            "../../PaleyEngine.Blazor/PaleyEngine.Blazor.csproj")
        .WithReference(api)
        .WithEnvironment(
            "PaleyEngineApi__BaseAddress",
            api.GetEndpoint("https"))
        .WaitFor(api);
}
else
{
    // AZURE DEPLOYMENT
    //
    // Describe the container-based application that Aspire
    // will publish to Azure Container Apps.

    // Create the Azure Container Apps environment.
    builder.AddAzureContainerAppEnvironment("azure");

    // Define the API container.
    //
    // Expose its HTTP endpoint on port 8080 and configure
    // the database location inside the container.
    var api =
        builder.AddContainer(
                "api",
                "azureacr5vkkvco4csv4a.azurecr.io/paleyengine-api-azure",
                "v1")
            .WithHttpEndpoint(targetPort: 8080)
            .WithEnvironment(
                "PaleyEngine__DatabasePath",
                "/database/info.lki");

    // Define the Blazor UI container.
    //
    // Expose the UI externally, configure its API address,
    // and ensure the API starts before the UI.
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

// Build and run the Aspire application.
builder.Build().Run();