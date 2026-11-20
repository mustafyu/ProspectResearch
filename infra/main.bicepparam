// The values for main.bicep in the demo environment. Only non-secret values are written here.
// The secrets are read from environment variables that the pipeline sets from its secret variables
// (Azure DevOps library "prospectresearch-secrets"), so they never appear in git or on a command line.
// readEnvironmentVariable('NAME', '') gives '' when the variable isn't set.
using './main.bicep'

param appName = 'prospectresearch'

// North Europe (Ireland, inside the EU/EEA), decided 2026-11-20: the free trial has 0 App Service quota in
// Norway East (even for F1), and West Europe isn't accepting new customers. North Europe passed the portal's
// validation. The resource group itself stays in Norway East.
param location = 'northeurope'
param environmentName = 'demo'
// F1 (Free): the free trial subscription has no quota for B1 (decided 2026-11-20). Change to 'B1' on a
// pay-as-you-go subscription (or after a quota increase) to get "Always On" for the collector.
param skuName = 'F1'
param collectorEnabled = true

// No website on Azure yet: fill in its address when there is one.
param allowedOrigin = ''

param doffinApiKey = readEnvironmentVariable('DOFFIN_API_KEY', '')
param navApiToken = readEnvironmentVariable('NAV_API_TOKEN', '')

// Left empty on purpose for now (decided 2026-11-19): no AI and no AI cost on Azure.
param anthropicApiKey = readEnvironmentVariable('ANTHROPIC_API_KEY', '')
