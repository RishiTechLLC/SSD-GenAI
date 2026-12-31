// Azure SignalR Service Module - T017
// SignalR Service in serverless mode for real-time status updates

@description('The location for the SignalR Service')
param location string = resourceGroup().location

@description('The name of the SignalR Service')
param signalRName string

@description('The SKU of the SignalR Service')
@allowed(['Free_F1', 'Standard_S1', 'Premium_P1'])
param sku string = 'Standard_S1'

@description('The capacity (unit count)')
param capacity int = 1

@description('Tags to apply to the resource')
param tags object = {}

@description('Principal ID for role assignment')
param principalId string = ''

resource signalR 'Microsoft.SignalRService/signalR@2024-03-01' = {
  name: signalRName
  location: location
  tags: tags
  sku: {
    name: sku
    capacity: capacity
  }
  kind: 'SignalR'
  properties: {
    features: [
      {
        flag: 'ServiceMode'
        value: 'Serverless'
      }
      {
        flag: 'EnableConnectivityLogs'
        value: 'true'
      }
      {
        flag: 'EnableMessagingLogs'
        value: 'true'
      }
    ]
    cors: {
      allowedOrigins: ['*']
    }
    publicNetworkAccess: 'Disabled'
    tls: {
      clientCertEnabled: false
    }
  }
}

// SignalR App Server role
var signalRAppServerRole = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '420fcaa2-552c-430f-98ca-3264be4806c7')

resource signalRRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(signalR.id, principalId, signalRAppServerRole)
  scope: signalR
  properties: {
    roleDefinitionId: signalRAppServerRole
    principalId: principalId
    principalType: 'ServicePrincipal'
  }
}

@description('The resource ID of SignalR Service')
output signalRId string = signalR.id

@description('The hostname of SignalR Service')
output hostName string = signalR.properties.hostName

@description('The connection string for SignalR (Managed Identity)')
output connectionString string = 'Endpoint=https://${signalR.properties.hostName};AuthType=azure.msi;Version=1.0;'
