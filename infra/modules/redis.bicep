// Azure Managed Redis Module - T018
// Redis cache for semantic cache invalidation

@description('The location for the Redis cache')
param location string = resourceGroup().location

@description('The name of the Redis cache')
param redisName string

@description('The SKU of the Redis cache')
@allowed(['Basic', 'Standard', 'Premium'])
param skuName string = 'Standard'

@description('The family of the Redis cache')
@allowed(['C', 'P'])
param skuFamily string = 'C'

@description('The capacity of the Redis cache')
@minValue(0)
@maxValue(6)
param skuCapacity int = 1

@description('Tags to apply to the resource')
param tags object = {}

resource redis 'Microsoft.Cache/redis@2024-03-01' = {
  name: redisName
  location: location
  tags: tags
  properties: {
    sku: {
      name: skuName
      family: skuFamily
      capacity: skuCapacity
    }
    enableNonSslPort: false
    minimumTlsVersion: '1.2'
    publicNetworkAccess: 'Disabled'
    redisConfiguration: {
      'maxmemory-policy': 'volatile-lru'
    }
  }
}

@description('The resource ID of Redis cache')
output redisId string = redis.id

@description('The hostname of Redis cache')
output hostName string = redis.properties.hostName

@description('The SSL port of Redis cache')
output sslPort int = redis.properties.sslPort

@description('The connection endpoint')
output endpoint string = '${redis.properties.hostName}:${redis.properties.sslPort}'
