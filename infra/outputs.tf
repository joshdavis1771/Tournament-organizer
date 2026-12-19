# The pipeline reads these after "terraform apply" to know where to deploy

output "resource_group_name" {
  value = azurerm_resource_group.main.name
}

output "api_app_name" {
  value = azurerm_linux_web_app.api.name
}

output "api_url" {
  value = "https://${azurerm_linux_web_app.api.default_hostname}"
}

output "static_web_app_name" {
  value = azurerm_static_web_app.web.name
}

output "web_url" {
  value = "https://${azurerm_static_web_app.web.default_host_name}"
}

output "key_vault_name" {
  value = azurerm_key_vault.main.name
}

output "sql_server_name" {
  value = azurerm_mssql_server.main.name
}

output "application_insights_name" {
  value = azurerm_application_insights.main.name
}
