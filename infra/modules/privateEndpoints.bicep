// Private Endpoints Module - T020
// Private endpoints and DNS zones for all services per research.md section 12

@description('The location for the resources')
param location string = resourceGroup().location

@description('The name of the VNet')
param vnetName string

@description('The address prefix for the VNet')
param vnetAddressPrefix string = '10.0.0.0/16'

@description('The address prefix for the functions subnet')
param functionsSubnetPrefix string = '10.0.1.0/24'

@description('The address prefix for the private endpoints subnet')
param privateEndpointsSubnetPrefix string = '10.0.2.0/24'

@description('Tags to apply to resources')
param tags object = {}

@description('Storage account ID for private endpoint')
param storageAccountId string = ''

@description('Storage account name')
param storageAccountName string = ''

@description('OpenAI account ID for private endpoint')
param openAiId string = ''

@description('OpenAI account name')
param openAiName string = ''

@description('Content Safety account ID for private endpoint')
param contentSafetyId string = ''

@description('Content Safety account name')
param contentSafetyName string = ''

@description('Search service ID for private endpoint')
param searchServiceId string = ''

@description('Search service name')
param searchServiceName string = ''

@description('SignalR service ID for private endpoint')
param signalRId string = ''

@description('SignalR service name')
param signalRName string = ''

@description('Redis cache ID for private endpoint')
param redisId string = ''

@description('Redis cache name')
param redisName string = ''

// Virtual Network
resource vnet 'Microsoft.Network/virtualNetworks@2024-01-01' = {
  name: vnetName
  location: location
  tags: tags
  properties: {
    addressSpace: {
      addressPrefixes: [
        vnetAddressPrefix
      ]
    }
    subnets: [
      {
        name: 'functions'
        properties: {
          addressPrefix: functionsSubnetPrefix
          delegations: [
            {
              name: 'delegation'
              properties: {
                serviceName: 'Microsoft.Web/serverfarms'
              }
            }
          ]
        }
      }
      {
        name: 'private-endpoints'
        properties: {
          addressPrefix: privateEndpointsSubnetPrefix
          privateEndpointNetworkPolicies: 'Disabled'
        }
      }
    ]
  }
}

// Private DNS Zones
resource blobDnsZone 'Microsoft.Network/privateDnsZones@2020-06-01' = {
  name: 'privatelink.blob.core.windows.net'
  location: 'global'
  tags: tags
}

resource tableDnsZone 'Microsoft.Network/privateDnsZones@2020-06-01' = {
  name: 'privatelink.table.core.windows.net'
  location: 'global'
  tags: tags
}

resource cognitiveServicesDnsZone 'Microsoft.Network/privateDnsZones@2020-06-01' = {
  name: 'privatelink.cognitiveservices.azure.com'
  location: 'global'
  tags: tags
}

resource openAiDnsZone 'Microsoft.Network/privateDnsZones@2020-06-01' = {
  name: 'privatelink.openai.azure.com'
  location: 'global'
  tags: tags
}

resource searchDnsZone 'Microsoft.Network/privateDnsZones@2020-06-01' = {
  name: 'privatelink.search.windows.net'
  location: 'global'
  tags: tags
}

resource signalRDnsZone 'Microsoft.Network/privateDnsZones@2020-06-01' = {
  name: 'privatelink.service.signalr.net'
  location: 'global'
  tags: tags
}

resource redisDnsZone 'Microsoft.Network/privateDnsZones@2020-06-01' = {
  name: 'privatelink.redis.cache.windows.net'
  location: 'global'
  tags: tags
}

// VNet Links for DNS Zones
resource blobDnsVnetLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2020-06-01' = {
  parent: blobDnsZone
  name: '${vnetName}-blob-link'
  location: 'global'
  properties: {
    virtualNetwork: {
      id: vnet.id
    }
    registrationEnabled: false
  }
}

resource tableDnsVnetLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2020-06-01' = {
  parent: tableDnsZone
  name: '${vnetName}-table-link'
  location: 'global'
  properties: {
    virtualNetwork: {
      id: vnet.id
    }
    registrationEnabled: false
  }
}

resource cognitiveServicesDnsVnetLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2020-06-01' = {
  parent: cognitiveServicesDnsZone
  name: '${vnetName}-cognitive-link'
  location: 'global'
  properties: {
    virtualNetwork: {
      id: vnet.id
    }
    registrationEnabled: false
  }
}

resource openAiDnsVnetLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2020-06-01' = {
  parent: openAiDnsZone
  name: '${vnetName}-openai-link'
  location: 'global'
  properties: {
    virtualNetwork: {
      id: vnet.id
    }
    registrationEnabled: false
  }
}

resource searchDnsVnetLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2020-06-01' = {
  parent: searchDnsZone
  name: '${vnetName}-search-link'
  location: 'global'
  properties: {
    virtualNetwork: {
      id: vnet.id
    }
    registrationEnabled: false
  }
}

resource signalRDnsVnetLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2020-06-01' = {
  parent: signalRDnsZone
  name: '${vnetName}-signalr-link'
  location: 'global'
  properties: {
    virtualNetwork: {
      id: vnet.id
    }
    registrationEnabled: false
  }
}

resource redisDnsVnetLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2020-06-01' = {
  parent: redisDnsZone
  name: '${vnetName}-redis-link'
  location: 'global'
  properties: {
    virtualNetwork: {
      id: vnet.id
    }
    registrationEnabled: false
  }
}

// Private Endpoints
resource storageBlobPe 'Microsoft.Network/privateEndpoints@2024-01-01' = if (!empty(storageAccountId)) {
  name: '${storageAccountName}-blob-pe'
  location: location
  tags: tags
  properties: {
    subnet: {
      id: vnet.properties.subnets[1].id
    }
    privateLinkServiceConnections: [
      {
        name: '${storageAccountName}-blob-plsc'
        properties: {
          privateLinkServiceId: storageAccountId
          groupIds: ['blob']
        }
      }
    ]
  }
}

resource storageTablePe 'Microsoft.Network/privateEndpoints@2024-01-01' = if (!empty(storageAccountId)) {
  name: '${storageAccountName}-table-pe'
  location: location
  tags: tags
  properties: {
    subnet: {
      id: vnet.properties.subnets[1].id
    }
    privateLinkServiceConnections: [
      {
        name: '${storageAccountName}-table-plsc'
        properties: {
          privateLinkServiceId: storageAccountId
          groupIds: ['table']
        }
      }
    ]
  }
}

resource openAiPe 'Microsoft.Network/privateEndpoints@2024-01-01' = if (!empty(openAiId)) {
  name: '${openAiName}-pe'
  location: location
  tags: tags
  properties: {
    subnet: {
      id: vnet.properties.subnets[1].id
    }
    privateLinkServiceConnections: [
      {
        name: '${openAiName}-plsc'
        properties: {
          privateLinkServiceId: openAiId
          groupIds: ['account']
        }
      }
    ]
  }
}

resource contentSafetyPe 'Microsoft.Network/privateEndpoints@2024-01-01' = if (!empty(contentSafetyId)) {
  name: '${contentSafetyName}-pe'
  location: location
  tags: tags
  properties: {
    subnet: {
      id: vnet.properties.subnets[1].id
    }
    privateLinkServiceConnections: [
      {
        name: '${contentSafetyName}-plsc'
        properties: {
          privateLinkServiceId: contentSafetyId
          groupIds: ['account']
        }
      }
    ]
  }
}

resource searchPe 'Microsoft.Network/privateEndpoints@2024-01-01' = if (!empty(searchServiceId)) {
  name: '${searchServiceName}-pe'
  location: location
  tags: tags
  properties: {
    subnet: {
      id: vnet.properties.subnets[1].id
    }
    privateLinkServiceConnections: [
      {
        name: '${searchServiceName}-plsc'
        properties: {
          privateLinkServiceId: searchServiceId
          groupIds: ['searchService']
        }
      }
    ]
  }
}

resource signalRPe 'Microsoft.Network/privateEndpoints@2024-01-01' = if (!empty(signalRId)) {
  name: '${signalRName}-pe'
  location: location
  tags: tags
  properties: {
    subnet: {
      id: vnet.properties.subnets[1].id
    }
    privateLinkServiceConnections: [
      {
        name: '${signalRName}-plsc'
        properties: {
          privateLinkServiceId: signalRId
          groupIds: ['signalr']
        }
      }
    ]
  }
}

resource redisPe 'Microsoft.Network/privateEndpoints@2024-01-01' = if (!empty(redisId)) {
  name: '${redisName}-pe'
  location: location
  tags: tags
  properties: {
    subnet: {
      id: vnet.properties.subnets[1].id
    }
    privateLinkServiceConnections: [
      {
        name: '${redisName}-plsc'
        properties: {
          privateLinkServiceId: redisId
          groupIds: ['redisCache']
        }
      }
    ]
  }
}

@description('The resource ID of the VNet')
output vnetId string = vnet.id

@description('The functions subnet ID')
output functionsSubnetId string = vnet.properties.subnets[0].id

@description('The private endpoints subnet ID')
output privateEndpointsSubnetId string = vnet.properties.subnets[1].id
