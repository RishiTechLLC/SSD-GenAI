// Production Environment Parameters - T024
using '../main.bicep'

param environment = 'prod'
param location = 'eastus2'
param baseName = 'ssdgenai'
param tags = {
  project: 'ssd-genai'
  feature: 'document-ingestion'
  environment: 'prod'
  costCenter: 'production'
}
