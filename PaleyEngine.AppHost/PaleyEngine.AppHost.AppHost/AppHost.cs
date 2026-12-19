var builder = DistributedApplication.CreateBuilder(args);

Console.WriteLine(
    $"Aspire Run Mode: {builder.ExecutionContext.IsRunMode}");

Console.WriteLine(
    $"Aspire Publish Mode: {builder.ExecutionContext.IsPublishMode}");

builder.AddAzureContainerAppEnvironment("azure");

var api =
    builder.AddDotnetProject(
        "api",
        "../../PaleyEngine.Api/PaleyEngine.Api.csproj");

builder.AddDotnetProject(
        "ui",
        "../../PaleyEngine.Blazor/PaleyEngine.Blazor.csproj")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();