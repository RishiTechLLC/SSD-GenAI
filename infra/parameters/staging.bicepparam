// Staging Environment Parameters - T023
using '../main.bicep'

param environment = 'staging'
param location = 'eastus2'
param baseName = 'ssdgenai'
param tags = {
  project: 'ssd-genai'
  feature: 'document-ingestion'
  environment: 'staging'
  costCenter: 'staging'
}
