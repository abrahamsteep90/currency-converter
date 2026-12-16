// Everything the converter needs in Azure, in one resource group:
//   - a free Linux App Service plan and the web app (the API, which also serves the UI);
//   - an identity that GitHub Actions signs in as, trusted only for this repository's "production"
//     environment (where each deployment waits for the owner's approval), and allowed only to deploy
//     to this web app. No passwords or keys are stored anywhere.
//
// Deploy with:
//   az group create --name rg-currency-converter --location uksouth
//   az deployment group create --resource-group rg-currency-converter --template-file infra/main.bicep \
//     --parameters location=ukwest
// (UK West because, on this subscription, UK South refused the free F1 plan with a regional capacity limit.)

@description('Prefix for resource names.')
param name string = 'currency-converter'

@description('Azure region. Defaults to the resource group\'s region.')
param location string = resourceGroup().location

// GitHub puts both the names and the numeric IDs of the owner and repository in its token's subject
// (owner@ownerId/repo@repoId). Names can be reused after a rename or deletion; the IDs cannot, so only
// this exact repository is trusted. Find them with: gh api repos/<owner>/<repo> --jq '.owner.id, .id'
@description('The GitHub repository allowed to deploy, as owner@ownerId/name@repoId.')
param gitHubRepository string = 'abrahamsteep90@67268095/currency-converter@1497961347'

// Built-in role: can manage and deploy web apps, but not change who has access.
var websiteContributorRoleId = 'de139f84-1756-47ae-9be6-808fbbe84772'

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: '${name}-plan'
  location: location
  kind: 'linux'
  sku: {
    name: 'F1' // Free: no cost, but the app is unloaded after about 20 idle minutes.
  }
  properties: {
    reserved: true // Linux
  }
}

resource site 'Microsoft.Web/sites@2024-04-01' = {
  // A unique suffix, because web app names are global (they become <name>.azurewebsites.net).
  name: '${name}-${uniqueString(resourceGroup().id)}'
  location: location
  kind: 'app,linux'
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      appCommandLine: 'dotnet CurrencyConverter.Api.dll'
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
    }
  }
}

// Deployments sign in with Microsoft Entra ID only: no FTP or Kudu username and password.
resource ftpBasicAuth 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2024-04-01' = {
  parent: site
  name: 'ftp'
  properties: {
    allow: false
  }
}

resource scmBasicAuth 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2024-04-01' = {
  parent: site
  name: 'scm'
  properties: {
    allow: false
  }
}

resource deployer 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${name}-github-deployer'
  location: location
}

// GitHub Actions can exchange its own short-lived token for this identity, but only in jobs that use the
// repository's "production" environment. That environment is limited to main and needs the owner's approval.
resource gitHubTrust 'Microsoft.ManagedIdentity/userAssignedIdentities/federatedIdentityCredentials@2023-01-31' = {
  parent: deployer
  name: 'github-production'
  properties: {
    issuer: 'https://token.actions.githubusercontent.com'
    subject: 'repo:${gitHubRepository}:environment:production'
    audiences: [
      'api://AzureADTokenExchange'
    ]
  }
}

// The identity may deploy to this one web app and nothing else.
resource deployerCanDeploy 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: site
  name: guid(site.id, deployer.id, websiteContributorRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', websiteContributorRoleId)
    principalId: deployer.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// The values GitHub needs, set as repository variables (they are identifiers, not secrets).
output AZURE_WEBAPP_NAME string = site.name
output AZURE_CLIENT_ID string = deployer.properties.clientId
output AZURE_TENANT_ID string = tenant().tenantId
output AZURE_SUBSCRIPTION_ID string = subscription().subscriptionId
output url string = 'https://${site.properties.defaultHostName}'
