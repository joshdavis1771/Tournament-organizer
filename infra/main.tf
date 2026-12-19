# Everything for one environment of Bracket Night. See "What Terraform creates" in the README.

data "azurerm_client_config" "current" {}

# Some names (SQL server, Key Vault, Web App) must be unique across all of Azure
resource "random_string" "suffix" {
  length  = 5
  upper   = false
  special = false
}

locals {
  name   = "bracketnight-${var.environment}"
  suffix = random_string.suffix.result

  tags = {
    app         = "bracket-night"
    environment = var.environment
    managed_by  = "terraform"
  }
}

resource "azurerm_resource_group" "main" {
  name     = "rg-${local.name}"
  location = var.location
  tags     = local.tags
}

# ---------- Monitoring ----------

resource "azurerm_log_analytics_workspace" "main" {
  name                = "log-${local.name}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  sku                 = "PerGB2018"
  retention_in_days   = 30
  daily_quota_gb      = 1 # a cap so a logging mistake can't run up a bill
  tags                = local.tags
}

resource "azurerm_application_insights" "main" {
  name                = "appi-${local.name}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  workspace_id        = azurerm_log_analytics_workspace.main.id
  application_type    = "web"
  tags                = local.tags
}

# ---------- Database ----------

resource "random_password" "sql_admin" {
  length           = 32
  special          = true
  override_special = "!#%*-_=+"
  min_lower        = 2
  min_upper        = 2
  min_numeric      = 2
  min_special      = 2
}

resource "azurerm_mssql_server" "main" {
  name                         = "sql-${local.name}-${local.suffix}"
  location                     = azurerm_resource_group.main.location
  resource_group_name          = azurerm_resource_group.main.name
  version                      = "12.0"
  administrator_login          = var.sql_admin_login
  administrator_login_password = random_password.sql_admin.result
  minimum_tls_version          = "1.2"
  tags                         = local.tags
}

# 0.0.0.0 is Azure's special rule for "other Azure services": App Service, and the
# Microsoft-hosted pipeline agent that runs the migrations
resource "azurerm_mssql_firewall_rule" "azure_services" {
  name             = "AllowAzureServices"
  server_id        = azurerm_mssql_server.main.id
  start_ip_address = "0.0.0.0"
  end_ip_address   = "0.0.0.0"
}

# Serverless: pauses after an hour with no queries, so an idle demo costs very little.
# The first request after a pause waits a few seconds while it resumes.
resource "azurerm_mssql_database" "main" {
  name                        = "sqldb-bracketnight"
  server_id                   = azurerm_mssql_server.main.id
  sku_name                    = "GP_S_Gen5_1"
  min_capacity                = 0.5
  auto_pause_delay_in_minutes = 60
  max_size_gb                 = 32
  storage_account_type        = "Local"
  tags                        = local.tags
}

# ---------- Secrets ----------

resource "azurerm_key_vault" "main" {
  name                       = "kv-bn-${var.environment}-${local.suffix}"
  location                   = azurerm_resource_group.main.location
  resource_group_name        = azurerm_resource_group.main.name
  tenant_id                  = data.azurerm_client_config.current.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  soft_delete_retention_days = 7
  purge_protection_enabled   = false
  tags                       = local.tags
}

# Whoever runs Terraform (the pipeline, or me locally) writes the secret
resource "azurerm_role_assignment" "deployer_secrets" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets Officer"
  principal_id         = data.azurerm_client_config.current.object_id
}

# New role assignments take a minute to apply, and writing the secret before then fails
resource "time_sleep" "deployer_secrets" {
  depends_on      = [azurerm_role_assignment.deployer_secrets]
  create_duration = "60s"
}

resource "azurerm_key_vault_secret" "db_connection" {
  # "--" becomes ":" in .NET configuration, so this is ConnectionStrings:Default
  name         = "ConnectionStrings--Default"
  key_vault_id = azurerm_key_vault.main.id
  value = join(";", [
    "Server=tcp:${azurerm_mssql_server.main.fully_qualified_domain_name},1433",
    "Database=${azurerm_mssql_database.main.name}",
    "User ID=${var.sql_admin_login}",
    "Password=${random_password.sql_admin.result}",
    "Encrypt=True",
    "TrustServerCertificate=False",
    "Connection Timeout=60", # long enough for a paused serverless database to resume
  ])

  depends_on = [time_sleep.deployer_secrets]
}

# ---------- API ----------

resource "azurerm_service_plan" "main" {
  name                = "asp-${local.name}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  os_type             = "Linux"
  sku_name            = var.app_service_sku
  tags                = local.tags
}

resource "azurerm_linux_web_app" "api" {
  name                = "app-${local.name}-${local.suffix}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  service_plan_id     = azurerm_service_plan.main.id
  https_only          = true
  tags                = local.tags

  # The app's own identity in Entra ID, used to read Key Vault without a password
  identity {
    type = "SystemAssigned"
  }

  site_config {
    always_on                         = true
    health_check_path                 = "/health"
    health_check_eviction_time_in_min = 10
    minimum_tls_version               = "1.2"
    ftps_state                        = "Disabled"

    application_stack {
      dotnet_version = "10.0"
    }
  }

  app_settings = {
    ASPNETCORE_ENVIRONMENT = "Production"
    # App Service ends HTTPS in front of the app; this tells ASP.NET Core the request was HTTPS
    ASPNETCORE_FORWARDEDHEADERS_ENABLED   = "true"
    APPLICATIONINSIGHTS_CONNECTION_STRING = azurerm_application_insights.main.connection_string
    # App Service fetches the value from Key Vault; the app just sees a connection string
    ConnectionStrings__Default = "@Microsoft.KeyVault(SecretUri=${azurerm_key_vault_secret.db_connection.versionless_id})"
    # The React app's address, for CORS
    Cors__AllowedOrigins__0 = "https://${azurerm_static_web_app.web.default_host_name}"
  }
}

resource "azurerm_role_assignment" "api_secrets" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_linux_web_app.api.identity[0].principal_id
}

# ---------- Front end ----------

resource "azurerm_static_web_app" "web" {
  name                = "stapp-${local.name}"
  location            = var.static_web_app_location
  resource_group_name = azurerm_resource_group.main.name
  sku_tier            = "Free"
  sku_size            = "Free"
  tags                = local.tags
}
