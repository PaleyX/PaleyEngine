targetScope = 'subscription'

param resourceGroupName string

param location string

param principalId string

resource rg 'Microsoft.Resources/resourceGroups@2023-07-01' = {
  name: resourceGroupName
  location: location
}

module azure_acr 'azure-acr/azure-acr.bicep' = {
  name: 'azure-acr'
  scope: rg
  params: {
    location: location
  }
}

module azure 'azure/azure.bicep' = {
  name: 'azure'
  scope: rg
  params: {
    location: location
    azure_acr_outputs_name: azure_acr.outputs.name
    userPrincipalId: principalId
  }
}

output azure_AZURE_CONTAINER_APPS_ENVIRONMENT_DEFAULT_DOMAIN string = azure.outputs.AZURE_CONTAINER_APPS_ENVIRONMENT_DEFAULT_DOMAIN

output azure_AZURE_CONTAINER_APPS_ENVIRONMENT_ID string = azure.outputs.AZURE_CONTAINER_APPS_ENVIRONMENT_ID