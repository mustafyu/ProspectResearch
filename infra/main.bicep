// =====================================================================================================
// Infrastructure as code for the Prospect Research API on Azure (Bicep).
//
// What it creates, in an existing resource group (the pipeline runs "az deployment group create"):
//   1. an App Service Plan: the Linux server the API runs on (F1 Free on a free trial, B1 when paid for);
//   2. a Web App: the .NET 10 API itself, with its settings and secrets.
//
// Deploying it again with the same values changes nothing ("idempotent"): Azure compares what is described
// here with what exists and only makes the differences. Non-secret values are in main.bicepparam; the
// secrets come from the pipeline's secret variables, never from git.
// =====================================================================================================

// Everything is created inside one resource group, chosen when deploying.
targetScope = 'resourceGroup'

// ---- Parameters: what can differ between deployments ----

@description('Azure region for the App Service Plan and the Web App, e.g. "northeurope". It may differ from the resource group\'s region: the group only holds information about its resources. Default: the resource group\'s region.')
param location string = resourceGroup().location

@description('Short name used in every resource name, e.g. "prospectresearch" (letters, digits and hyphens).')
@minLength(3)
@maxLength(20)
param appName string

@description('Which copy this is, e.g. "demo"; also part of the resource names.')
@maxLength(10)
param environmentName string = 'demo'

@description('Size of the App Service Plan. F1 (Free) works on a free trial, but has no "Always On" and 60 CPU minutes a day. B1 (Basic) is the cheapest tier with "Always On", which the background collector needs; a free trial has no B1 quota.')
@allowed([
  'F1'
  'B1'
  'B2'
  'S1'
])
param skuName string = 'F1'

@description('Run the background collector (TED, Doffin, NAV, Brønnøysund every 6 hours) inside the API.')
param collectorEnabled bool = true

@description('The website address allowed to call the API from a browser (CORS), e.g. "https://www.example.no". Empty = none yet.')
param allowedOrigin string = ''

// Secrets: "@secure()" means Azure never shows them in the deployment's logs or history.
@secure()
@description('Doffin "Public API" key. Empty = the collector reads TED only.')
param doffinApiKey string = ''

@secure()
@description('NAV job feed token. Empty = NAV\'s public test token (for experiments only).')
param navApiToken string = ''

@secure()
@description('Claude API key for the AI check of tenders. Empty = no AI and no AI cost (the rules alone decide).')
param anthropicApiKey string = ''

// ---- Names ----

// The Web App's name is its web address (<name>.azurewebsites.net), so it must be unique in all of Azure:
// uniqueString() adds a short code that is always the same for this resource group.
var planName = 'plan-${appName}-${environmentName}'

// "Always On" keeps the app loaded when nobody visits it, so the background collector keeps running.
// The Free tier (F1) doesn't support it: there the app is unloaded after about 20 idle minutes and the
// collector only runs while the app is awake.
var alwaysOn = skuName != 'F1'
var webAppName = 'app-${appName}-${environmentName}-${uniqueString(resourceGroup().id)}'

// ---- Settings the API reads (as environment variables; "__" means ":" in .NET, so
// "Database__Path" is "Database:Path" in appsettings.json) ----

var baseSettings = [
  {
    name: 'ASPNETCORE_ENVIRONMENT'
    value: 'Production' // no test page (Scalar), https redirection on
  }
  {
    // App Service sits in front of the app and forwards each request. This makes ASP.NET Core read the
    // real visitor's address and https from the forwarded headers, so the login rate limit works per visitor.
    name: 'ASPNETCORE_FORWARDEDHEADERS_ENABLED'
    value: 'true'
  }
  {
    // /home is the App Service storage that survives restarts and redeploys (the rest of the disk doesn't).
    name: 'Database__Path'
    value: '/home/data/prospects.db'
  }
  {
    name: 'Collector__Enabled'
    value: string(collectorEnabled)
  }
  {
    // The pipeline uploads a ready-built package, so App Service mustn't try to build the code itself.
    name: 'SCM_DO_BUILD_DURING_DEPLOYMENT'
    value: 'false'
  }
  {
    name: 'DOFFIN_API_KEY'
    value: doffinApiKey
  }
  {
    name: 'NAV_API_TOKEN'
    value: navApiToken
  }
  {
    name: 'ANTHROPIC_API_KEY'
    value: anthropicApiKey
  }
]

// The website's address for CORS only when one is given (otherwise appsettings.json's localhost stays).
var corsSettings = empty(allowedOrigin) ? [] : [
  {
    name: 'Cors__AllowedOrigins__0'
    value: allowedOrigin
  }
]

// ---- 1. App Service Plan: the server ----

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: planName
  location: location
  kind: 'linux'
  sku: {
    name: skuName
  }
  properties: {
    reserved: true // required for a Linux plan
  }
}

// ---- 2. Web App: the API ----

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: webAppName
  location: location
  kind: 'app,linux'
  properties: {
    serverFarmId: plan.id
    httpsOnly: true // plain http is redirected to https
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0' // the .NET 10 runtime
      alwaysOn: alwaysOn                // false on F1 (not supported there), see the variable above
      healthCheckPath: '/health'        // App Service pings this and restarts the app if it keeps failing
      ftpsState: 'Disabled'             // no FTP uploads: only the pipeline deploys
      minTlsVersion: '1.2'
      http20Enabled: true
      appSettings: concat(baseSettings, corsSettings)
    }
  }
}

// ---- Outputs: what the pipeline needs after deploying ----

@description('The Web App\'s name, for the deploy step.')
output webAppName string = webApp.name

@description('The API\'s address, for the smoke test (https://<host>/health).')
output webAppHostName string = webApp.properties.defaultHostName
