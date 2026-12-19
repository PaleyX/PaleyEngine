@description('The location for the resource(s) to be deployed.')
param location string = resourceGroup().location

param azure_outputs_azure_container_apps_environment_default_domain string

param azure_outputs_azure_container_apps_environment_id string

resource ui 'Microsoft.App/containerApps@2025-07-01' = {
  name: 'ui'
  location: location
  properties: {
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'http'
      }
    }
    environmentId: azure_outputs_azure_container_apps_environment_id
    template: {
      containers: [
        {
          image: 'azureacr5vkkvco4csv4a.azurecr.io/paleyengine-blazor:v1'
          name: 'ui'
          env: [
            {
              name: 'PaleyEngineApi__BaseAddress'
              value: 'https://api.internal.${azure_outputs_azure_container_apps_environment_default_domain}'
            }
            {
              name: 'API_HTTP'
              value: 'https://api.internal.${azure_outputs_azure_container_apps_environment_default_domain}'
            }
            {
              name: 'services__api__http__0'
              value: 'https://api.internal.${azure_outputs_azure_container_apps_environment_default_domain}'
            }
          ]
        }
      ]
      scale: {
        minReplicas: 1
      }
    }
  }
}