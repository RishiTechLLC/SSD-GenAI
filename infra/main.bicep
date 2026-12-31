// Main Bicep Deployment - T021
// Document Ingestion Pipeline Infrastructure

targetScope = 'resourceGroup'

@description('The environment name (dev, staging, prod)')
@allowed(['dev', 'staging', 'prod'])
param environment string

@description('The location for all resources')
param location string = resourceGroup().location

@description('The base name for resources')
param baseName string = 'ssdgenai'

@description('Tags to apply to all resources')
param tags object = {
  project: 'ssd-genai'
  feature: 'document-ingestion'
  environment: environment
}

// Naming convention
var resourcePrefix = '${baseName}-${environment}'
var uniqueSuffix = uniqueString(resourceGroup().id)

// Module: Managed Identity
module managedIdentity 'modules/managedIdentity.bicep' = {
  name: 'managedIdentity'
  params: {
    location: location
    identityName: '${resourcePrefix}-identity'
    tags: tags
  }
}

// Module: Storage Account
module storage 'modules/storageAccount.bicep' = {
  name: 'storageAccount'
  params: {
    location: location
    storageAccountName: replace('${baseName}${environment}${uniqueSuffix}', '-', '')
    storageSku: environment == 'prod' ? 'Standard_GRS' : 'Standard_LRS'
    tags: tags
    principalId: managedIdentity.outputs.principalId
  }
}

// Module: Application Insights
module appInsights 'modules/applicationInsights.bicep' = {
  name: 'applicationInsights'
  params: {
    location: location
    appInsightsName: '${resourcePrefix}-insights'
    logAnalyticsName: '${resourcePrefix}-logs'
    tags: tags
  }
}

// Module: Azure OpenAI
module openAi 'modules/openai.bicep' = {
  name: 'openAi'
  params: {
    location: location
    openAiName: '${resourcePrefix}-openai-${uniqueSuffix}'
    tags: tags
    principalId: managedIdentity.outputs.principalId
  }
}

// Module: Content Safety
module contentSafety 'modules/contentSafety.bicep' = {
  name: 'contentSafety'
  params: {
    location: location
    contentSafetyName: '${resourcePrefix}-safety-${uniqueSuffix}'
    tags: tags
    principalId: managedIdentity.outputs.principalId
  }
}

// Module: Azure AI Search
module search 'modules/aiSearch.bicep' = {
  name: 'aiSearch'
  params: {
    location: location
    searchServiceName: '${resourcePrefix}-search-${uniqueSuffix}'
    sku: environment == 'prod' ? 'standard2' : 'standard'
    replicaCount: environment == 'prod' ? 2 : 1
    tags: tags
    principalId: managedIdentity.outputs.principalId
  }
}

// Module: SignalR Service
module signalR 'modules/signalr.bicep' = {
  name: 'signalR'
  params: {
    location: location
    signalRName: '${resourcePrefix}-signalr-${uniqueSuffix}'
    sku: environment == 'prod' ? 'Premium_P1' : 'Standard_S1'
    tags: tags
    principalId: managedIdentity.outputs.principalId
  }
}

// Module: Redis Cache
module redis 'modules/redis.bicep' = {
  name: 'redis'
  params: {
    location: location
    redisName: '${resourcePrefix}-redis-${uniqueSuffix}'
    skuName: environment == 'prod' ? 'Premium' : 'Standard'
    skuFamily: environment == 'prod' ? 'P' : 'C'
    skuCapacity: environment == 'prod' ? 1 : 1
    tags: tags
  }
}

// Module: Private Endpoints and VNet
module privateEndpoints 'modules/privateEndpoints.bicep' = {
  name: 'privateEndpoints'
  params: {
    location: location
    vnetName: '${resourcePrefix}-vnet'
    tags: tags
    storageAccountId: storage.outputs.storageAccountId
    storageAccountName: storage.outputs.storageAccountName
    openAiId: openAi.outputs.openAiId
    openAiName: '${resourcePrefix}-openai-${uniqueSuffix}'
    contentSafetyId: contentSafety.outputs.contentSafetyId
    contentSafetyName: '${resourcePrefix}-safety-${uniqueSuffix}'
    searchServiceId: search.outputs.searchServiceId
    searchServiceName: search.outputs.searchServiceName
    signalRId: signalR.outputs.signalRId
    signalRName: '${resourcePrefix}-signalr-${uniqueSuffix}'
    redisId: redis.outputs.redisId
    redisName: '${resourcePrefix}-redis-${uniqueSuffix}'
  }
}

// Module: Function App
module functionApp 'modules/functionApp.bicep' = {
  name: 'functionApp'
  params: {
    location: location
    functionAppName: '${resourcePrefix}-func-${uniqueSuffix}'
    appServicePlanName: '${resourcePrefix}-plan'
    appServicePlanSku: environment == 'prod' ? 'EP2' : 'EP1'
    userAssignedIdentityId: managedIdentity.outputs.identityId
    userAssignedIdentityClientId: managedIdentity.outputs.clientId
    storageAccountName: storage.outputs.storageAccountName
    appInsightsConnectionString: appInsights.outputs.connectionString
    openAiEndpoint: openAi.outputs.endpoint
    embeddingDeploymentName: openAi.outputs.embeddingDeploymentName
    contentSafetyEndpoint: contentSafety.outputs.endpoint
    searchEndpoint: search.outputs.endpoint
    signalRConnectionString: signalR.outputs.connectionString
    redisEndpoint: redis.outputs.endpoint
    vnetSubnetId: privateEndpoints.outputs.functionsSubnetId
    tags: tags
  }
  dependsOn: [
    privateEndpoints
  ]
}

// Outputs
output functionAppName string = functionApp.outputs.functionAppName
output functionAppHostName string = functionApp.outputs.defaultHostName
output storageAccountName string = storage.outputs.storageAccountName
output searchServiceName string = search.outputs.searchServiceName
output appInsightsConnectionString string = appInsights.outputs.connectionString
