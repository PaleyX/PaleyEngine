@description('The location for the resource(s) to be deployed.')
param location string = resourceGroup().location

param azure_outputs_azure_container_apps_environment_default_domain string

param azure_outputs_azure_container_apps_environment_id string

resource api 'Microsoft.App/containerApps@2025-07-01' = {
  name: 'api'
  location: location
  properties: {
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: false
        targetPort: 8080
        transport: 'http'
      }
    }
    environmentId: azure_outputs_azure_container_apps_environment_id
    template: {
      containers: [
        {
          image: 'azureacr5vkkvco4csv4a.azurecr.io/paleyengine-api-azure:v1'
          name: 'api'
          env: [
            {
              name: 'PaleyEngine__DatabasePath'
              value: '/database/info.lki'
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