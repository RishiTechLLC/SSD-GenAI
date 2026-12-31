// Azure OpenAI Module - T014
// Azure OpenAI service with text-embedding-3-small deployment

@description('The location for the Azure OpenAI resource')
param location string = resourceGroup().location

@description('The name of the Azure OpenAI resource')
param openAiName string

@description('The SKU of the Azure OpenAI resource')
param sku string = 'S0'

@description('Tags to apply to the resource')
param tags object = {}

@description('Principal ID for role assignment')
param principalId string = ''

resource openAi 'Microsoft.CognitiveServices/accounts@2024-04-01-preview' = {
  name: openAiName
  location: location
  tags: tags
  kind: 'OpenAI'
  sku: {
    name: sku
  }
  properties: {
    customSubDomainName: openAiName
    publicNetworkAccess: 'Disabled'
    networkAcls: {
      defaultAction: 'Deny'
    }
  }
}

resource embeddingDeployment 'Microsoft.CognitiveServices/accounts/deployments@2024-04-01-preview' = {
  parent: openAi
  name: 'text-embedding-3-small'
  sku: {
    name: 'Standard'
    capacity: 120
  }
  properties: {
    model: {
      format: 'OpenAI'
      name: 'text-embedding-3-small'
      version: '1'
    }
    raiPolicyName: 'Microsoft.DefaultV2'
  }
}

// Cognitive Services OpenAI User role
var cognitiveServicesOpenAiUserRole = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd')

resource openAiRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(openAi.id, principalId, cognitiveServicesOpenAiUserRole)
  scope: openAi
  properties: {
    roleDefinitionId: cognitiveServicesOpenAiUserRole
    principalId: principalId
    principalType: 'ServicePrincipal'
  }
}

@description('The resource ID of Azure OpenAI')
output openAiId string = openAi.id

@description('The endpoint of Azure OpenAI')
output endpoint string = openAi.properties.endpoint

@description('The name of the embedding deployment')
output embeddingDeploymentName string = embeddingDeployment.name
