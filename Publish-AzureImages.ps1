param(
    [Parameter(Mandatory = $true)]
    [string]$RegistryName
)

$ErrorActionPreference = "Stop"

# Verify that both local images exist.
$images = @(
    @{
        Source = "paleyengine-api-azure:local"
        Target = "paleyengine-api-azure:v1"
    },
    @{
        Source = "paleyengine-blazor:latest"
        Target = "paleyengine-blazor:v1"
    }
)

foreach ($image in $images) {
    docker image inspect $image.Source *> $null

    if ($LASTEXITCODE -ne 0) {
        throw "Missing Docker image: $($image.Source)"
    }
}

# Obtain the actual registry login server.
$loginServer = az acr show `
    --name $RegistryName `
    --query loginServer `
    --output tsv

if ($LASTEXITCODE -ne 0 -or
    [string]::IsNullOrWhiteSpace($loginServer)) {
    throw "Could not locate Azure Container Registry."
}

# Authenticate Docker with Azure Container Registry.
az acr login --name $RegistryName

if ($LASTEXITCODE -ne 0) {
    throw "Azure Container Registry login failed."
}

# Tag and publish both images.
foreach ($image in $images) {
    $target = "$loginServer/$($image.Target)"

    Write-Host "Publishing $target"

    docker tag $image.Source $target

    if ($LASTEXITCODE -ne 0) {
        throw "Docker tagging failed: $target"
    }

    docker push $target

    if ($LASTEXITCODE -ne 0) {
        throw "Docker push failed: $target"
    }
}

Write-Host "Both Azure images published successfully."