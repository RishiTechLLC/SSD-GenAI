// Program.cs - T038
// DI registration with DefaultAzureCredential per constitution III

using Azure.AI.ContentSafety;
using Azure.AI.DocumentIntelligence;
using Azure.AI.OpenAI;
using Azure.Identity;
using Azure.Search.Documents;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using StackExchange.Redis;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Get configuration
var configuration = builder.Configuration;

// Azure credential using Managed Identity per constitution III
var credential = new DefaultAzureCredential();

// OpenTelemetry per research.md section 11
var appInsightsConnectionString = configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
builder.Services.AddDocumentIngestionTelemetry(appInsightsConnectionString);

// Azure AI Document Intelligence
var documentIntelligenceEndpoint = configuration["DocumentIntelligence:Endpoint"];
if (!string.IsNullOrEmpty(documentIntelligenceEndpoint))
{
    builder.Services.AddSingleton(sp =>
        new DocumentIntelligenceClient(new Uri(documentIntelligenceEndpoint), credential));
}

// Azure OpenAI for embeddings
var openAiEndpoint = configuration["OpenAI:Endpoint"];
if (!string.IsNullOrEmpty(openAiEndpoint))
{
    builder.Services.AddSingleton(sp =>
        new AzureOpenAIClient(new Uri(openAiEndpoint), credential));
}

// Azure AI Content Safety
var contentSafetyEndpoint = configuration["ContentSafety:Endpoint"];
if (!string.IsNullOrEmpty(contentSafetyEndpoint))
{
    builder.Services.AddSingleton(sp =>
        new ContentSafetyClient(new Uri(contentSafetyEndpoint), credential));
}

// Azure AI Search
var searchEndpoint = configuration["Search:Endpoint"];
var searchIndexName = configuration["Search:IndexName"] ?? "documents";
if (!string.IsNullOrEmpty(searchEndpoint))
{
    builder.Services.AddSingleton(sp =>
        new SearchClient(new Uri(searchEndpoint), searchIndexName, credential));

    builder.Services.AddSingleton(sp =>
        new Azure.Search.Documents.Indexes.SearchIndexClient(new Uri(searchEndpoint), credential));
}

// Azure Managed Redis
var redisConnectionString = configuration["Redis:ConnectionString"];
if (!string.IsNullOrEmpty(redisConnectionString))
{
    builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
        ConnectionMultiplexer.Connect(redisConnectionString));
}

// HTTP client for SignalR and other services
builder.Services.AddHttpClient();

builder.Build().Run();
