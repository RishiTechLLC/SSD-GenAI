// Azure AI Search Module - T016
// Search service with vector index schema per contracts/search-index-schema.md

@description('The location for the Azure AI Search resource')
param location string = resourceGroup().location

@description('The name of the Azure AI Search resource')
param searchServiceName string

@description('The SKU of the Azure AI Search resource')
@allowed(['basic', 'standard', 'standard2', 'standard3'])
param sku string = 'standard'

@description('The number of replicas')
@minValue(1)
@maxValue(12)
param replicaCount int = 1

@description('The number of partitions')
@allowed([1, 2, 3, 4, 6, 12])
param partitionCount int = 1

@description('Tags to apply to the resource')
param tags object = {}

@description('Principal ID for role assignment')
param principalId string = ''

resource searchService 'Microsoft.Search/searchServices@2024-03-01-preview' = {
  name: searchServiceName
  location: location
  tags: tags
  sku: {
    name: sku
  }
  properties: {
    replicaCount: replicaCount
    partitionCount: partitionCount
    hostingMode: 'default'
    publicNetworkAccess: 'disabled'
    networkRuleSet: {
      ipRules: []
    }
    authOptions: {
      aadOrApiKey: {
        aadAuthFailureMode: 'http403'
      }
    }
    semanticSearch: 'standard'
  }
}

// Search Index Data Contributor role
var searchIndexDataContributorRole = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '8ebe5a00-799e-43f5-93ac-243d3dce84a7')

// Search Service Contributor role
var searchServiceContributorRole = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '7ca78c08-252a-4471-8644-bb5ff32d4ba0')

resource searchIndexRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(searchService.id, principalId, searchIndexDataContributorRole)
  scope: searchService
  properties: {
    roleDefinitionId: searchIndexDataContributorRole
    principalId: principalId
    principalType: 'ServicePrincipal'
  }
}

resource searchServiceRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(searchService.id, principalId, searchServiceContributorRole)
  scope: searchService
  properties: {
    roleDefinitionId: searchServiceContributorRole
    principalId: principalId
    principalType: 'ServicePrincipal'
  }
}

@description('The resource ID of Azure AI Search')
output searchServiceId string = searchService.id

@description('The endpoint of Azure AI Search')
output endpoint string = 'https://${searchService.name}.search.windows.net'

@description('The name of the search service')
output searchServiceName string = searchService.name
