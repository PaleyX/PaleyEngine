@description('The location for the resource(s) to be deployed.')
param location string = resourceGroup().location

param userPrincipalId string = ''

param tags object = { }

param azure_acr_outputs_name string

resource azure_mi 'Microsoft.ManagedIdentity/userAssignedIdentities@2024-11-30' = {
  name: take('azure_mi-${uniqueString(resourceGroup().id)}', 128)
  location: location
  tags: tags
}

resource azure_acr 'Microsoft.ContainerRegistry/registries@2025-04-01' existing = {
  name: azure_acr_outputs_name
}

resource azure_acr_azure_mi_AcrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(azure_acr.id, azure_mi.id, subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '7f951dda-4ed3-4680-a7ca-43fe172d538d'))
  properties: {
    principalId: azure_mi.properties.principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '7f951dda-4ed3-4680-a7ca-43fe172d538d')
    principalType: 'ServicePrincipal'
  }
  scope: azure_acr
}

resource azure_law 'Microsoft.OperationalInsights/workspaces@2025-02-01' = {
  name: take('azurelaw-${uniqueString(resourceGroup().id)}', 63)
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
  }
  tags: tags
}

resource azure 'Microsoft.App/managedEnvironments@2025-07-01' = {
  name: take('azure${uniqueString(resourceGroup().id)}', 24)
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: azure_law.properties.customerId
        sharedKey: azure_law.listKeys().primarySharedKey
      }
    }
    workloadProfiles: [
      {
        name: 'consumption'
        workloadProfileType: 'Consumption'
      }
    ]
  }
  tags: tags
}

resource aspireDashboard 'Microsoft.App/managedEnvironments/dotNetComponents@2025-10-02-preview' = {
  name: 'aspire-dashboard'
  properties: {
    componentType: 'AspireDashboard'
  }
  parent: azure
}

output AZURE_LOG_ANALYTICS_WORKSPACE_NAME string = azure_law.name

output AZURE_LOG_ANALYTICS_WORKSPACE_ID string = azure_law.id

output AZURE_CONTAINER_REGISTRY_NAME string = azure_acr.name

output AZURE_CONTAINER_REGISTRY_ENDPOINT string = azure_acr.properties.loginServer

output AZURE_CONTAINER_REGISTRY_MANAGED_IDENTITY_ID string = azure_mi.id

output AZURE_CONTAINER_APPS_ENVIRONMENT_NAME string = azure.name

output AZURE_CONTAINER_APPS_ENVIRONMENT_ID string = azure.id

output AZURE_CONTAINER_APPS_ENVIRONMENT_DEFAULT_DOMAIN string = azure.properties.defaultDomain

output AZURE_CONTAINER_APPS_ENVIRONMENT_LOCATION string = toLower(replace(azure.location, ' ', ''))