// Azure Function App Module - T019
// Function App with VNet integration and managed identity assignment

@description('The location for the Function App')
param location string = resourceGroup().location

@description('The name of the Function App')
param functionAppName string

@description('The name of the App Service Plan')
param appServicePlanName string

@description('The SKU of the App Service Plan')
param appServicePlanSku string = 'EP1'

@description('The resource ID of the user-assigned managed identity')
param userAssignedIdentityId string

@description('The client ID of the user-assigned managed identity')
param userAssignedIdentityClientId string

@description('The resource ID of the storage account')
param storageAccountName string

@description('The Application Insights connection string')
param appInsightsConnectionString string

@description('The Azure OpenAI endpoint')
param openAiEndpoint string

@description('The Azure OpenAI embedding deployment name')
param embeddingDeploymentName string

@description('The Content Safety endpoint')
param contentSafetyEndpoint string

@description('The Azure AI Search endpoint')
param searchEndpoint string

@description('The SignalR connection string')
param signalRConnectionString string

@description('The Redis endpoint')
param redisEndpoint string

@description('The VNet subnet ID for integration')
param vnetSubnetId string = ''

@description('Tags to apply to the resource')
param tags object = {}

resource appServicePlan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: appServicePlanName
  location: location
  tags: tags
  sku: {
    name: appServicePlanSku
  }
  kind: 'elastic'
  properties: {
    reserved: true // Linux
    maximumElasticWorkerCount: 20
  }
}

resource functionApp 'Microsoft.Web/sites@2023-12-01' = {
  name: functionAppName
  location: location
  tags: tags
  kind: 'functionapp,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${userAssignedIdentityId}': {}
    }
  }
  properties: {
    serverFarmId: appServicePlan.id
    reserved: true
    virtualNetworkSubnetId: !empty(vnetSubnetId) ? vnetSubnetId : null
    siteConfig: {
      linuxFxVersion: 'DOTNET-ISOLATED|10.0'
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      cors: {
        allowedOrigins: [
          'https://portal.azure.com'
        ]
        supportCredentials: false
      }
      appSettings: [
        {
          name: 'AzureWebJobsStorage__accountName'
          value: storageAccountName
        }
        {
          name: 'AzureWebJobsStorage__credential'
          value: 'managedidentity'
        }
        {
          name: 'AzureWebJobsStorage__clientId'
          value: userAssignedIdentityClientId
        }
        {
          name: 'FUNCTIONS_EXTENSION_VERSION'
          value: '~4'
        }
        {
          name: 'FUNCTIONS_WORKER_RUNTIME'
          value: 'dotnet-isolated'
        }
        {
          name: 'AZURE_CLIENT_ID'
          value: userAssignedIdentityClientId
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: appInsightsConnectionString
        }
        {
          name: 'AzureOpenAI__Endpoint'
          value: openAiEndpoint
        }
        {
          name: 'AzureOpenAI__EmbeddingDeployment'
          value: embeddingDeploymentName
        }
        {
          name: 'ContentSafety__Endpoint'
          value: contentSafetyEndpoint
        }
        {
          name: 'AzureSearch__Endpoint'
          value: searchEndpoint
        }
        {
          name: 'AzureSearch__IndexName'
          value: 'documents'
        }
        {
          name: 'AzureSignalRConnectionString'
          value: signalRConnectionString
        }
        {
          name: 'Redis__Endpoint'
          value: redisEndpoint
        }
        {
          name: 'Processing__MaxFileSizeBytes'
          value: '52428800'
        }
        {
          name: 'Processing__TargetChunkTokens'
          value: '500'
        }
        {
          name: 'Processing__ChunkOverlapTokens'
          value: '50'
        }
        {
          name: 'Processing__MaxRetryCount'
          value: '3'
        }
        {
          name: 'Processing__IndexVersion'
          value: 'v1'
        }
      ]
    }
    httpsOnly: true
  }
}

@description('The resource ID of the Function App')
output functionAppId string = functionApp.id

@description('The default hostname of the Function App')
output defaultHostName string = functionApp.properties.defaultHostName

@description('The name of the Function App')
output functionAppName string = functionApp.name
