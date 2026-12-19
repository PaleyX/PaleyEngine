@description('The location for the resource(s) to be deployed.')
param location string = resourceGroup().location

resource azure_acr 'Microsoft.ContainerRegistry/registries@2025-04-01' = {
  name: take('azureacr${uniqueString(resourceGroup().id)}', 50)
  location: location
  sku: {
    name: 'Basic'
  }
  tags: {
    'aspire-resource-name': 'azure-acr'
  }
}

output name string = azure_acr.name

output loginServer string = azure_acr.properties.loginServer

output id string = azure_acr.id