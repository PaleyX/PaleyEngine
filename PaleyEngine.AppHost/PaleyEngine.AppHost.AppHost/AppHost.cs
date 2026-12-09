var builder = DistributedApplication.CreateBuilder(args);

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