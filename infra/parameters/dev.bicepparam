// Development Environment Parameters - T022
using '../main.bicep'

param environment = 'dev'
param location = 'eastus2'
param baseName = 'ssdgenai'
param tags = {
  project: 'ssd-genai'
  feature: 'document-ingestion'
  environment: 'dev'
  costCenter: 'development'
}
