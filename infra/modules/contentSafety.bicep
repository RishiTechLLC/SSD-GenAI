// Azure AI Content Safety Module - T015
// Content Safety service for Prompt Shields and PII detection

@description('The location for the Content Safety resource')
param location string = resourceGroup().location

@description('The name of the Content Safety resource')
param contentSafetyName string

@description('The SKU of the Content Safety resource')
param sku string = 'S0'

@description('Tags to apply to the resource')
param tags object = {}

@description('Principal ID for role assignment')
param principalId string = ''

resource contentSafety 'Microsoft.CognitiveServices/accounts@2024-04-01-preview' = {
  name: contentSafetyName
  location: location
  tags: tags
  kind: 'ContentSafety'
  sku: {
    name: sku
  }
  properties: {
    customSubDomainName: contentSafetyName
    publicNetworkAccess: 'Disabled'
    networkAcls: {
      defaultAction: 'Deny'
    }
  }
}

// Cognitive Services User role
var cognitiveServicesUserRole = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', 'a97b65f3-24c7-4388-baec-2e87135dc908')

resource contentSafetyRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(contentSafety.id, principalId, cognitiveServicesUserRole)
  scope: contentSafety
  properties: {
    roleDefinitionId: cognitiveServicesUserRole
    principalId: principalId
    principalType: 'ServicePrincipal'
  }
}

@description('The resource ID of Content Safety')
output contentSafetyId string = contentSafety.id

@description('The endpoint of Content Safety')
output endpoint string = contentSafety.properties.endpoint
