# Alerts, so I hear about problems before players do. Each one fires an email through
# the action group when alert_email is set; they show in the portal under Alerts either way.

resource "azurerm_monitor_action_group" "main" {
  name                = "ag-${local.name}"
  resource_group_name = azurerm_resource_group.main.name
  short_name          = "bracketnite" # shown in alert emails, 12 characters at most
  tags                = local.tags

  dynamic "email_receiver" {
    for_each = var.alert_email == "" ? [] : [var.alert_email]
    content {
      name                    = "owner"
      email_address           = email_receiver.value
      use_common_alert_schema = true
    }
  }
}

# The API is returning errors: more than 5 failed requests (5xx) in 5 minutes
resource "azurerm_monitor_metric_alert" "failed_requests" {
  name                = "alert-${local.name}-failed-requests"
  resource_group_name = azurerm_resource_group.main.name
  scopes              = [azurerm_application_insights.main.id]
  description         = "The API returned more than 5 failed requests in 5 minutes. Check Failures in Application Insights."
  severity            = 1
  frequency           = "PT1M"
  window_size         = "PT5M"
  tags                = local.tags

  criteria {
    metric_namespace = "microsoft.insights/components"
    metric_name      = "requests/failed"
    aggregation      = "Count"
    operator         = "GreaterThan"
    threshold        = 5
  }

  action {
    action_group_id = azurerm_monitor_action_group.main.id
  }
}

# Unhandled exceptions on the server. Rule breaks like a drawn score are handled by
# DomainExceptionHandler and come back as 400s, so they don't count; anything here is a bug.
resource "azurerm_monitor_metric_alert" "exceptions" {
  name                = "alert-${local.name}-exceptions"
  resource_group_name = azurerm_resource_group.main.name
  scopes              = [azurerm_application_insights.main.id]
  description         = "The API threw unhandled exceptions. Check Failures > Exceptions in Application Insights."
  severity            = 2
  frequency           = "PT5M"
  window_size         = "PT15M"
  tags                = local.tags

  criteria {
    metric_namespace = "microsoft.insights/components"
    metric_name      = "exceptions/server"
    aggregation      = "Count"
    operator         = "GreaterThan"
    threshold        = 0
  }

  action {
    action_group_id = azurerm_monitor_action_group.main.id
  }
}

# The API is slow: requests taking over 2 seconds on average for 15 minutes
resource "azurerm_monitor_metric_alert" "slow_requests" {
  name                = "alert-${local.name}-slow-requests"
  resource_group_name = azurerm_resource_group.main.name
  scopes              = [azurerm_application_insights.main.id]
  description         = "API requests have averaged over 2 seconds for 15 minutes. Check Performance in Application Insights."
  severity            = 3
  frequency           = "PT5M"
  window_size         = "PT15M"
  tags                = local.tags

  criteria {
    metric_namespace = "microsoft.insights/components"
    metric_name      = "requests/duration"
    aggregation      = "Average"
    operator         = "GreaterThan"
    threshold        = 2000
  }

  action {
    action_group_id = azurerm_monitor_action_group.main.id
  }
}

# App Service's health check (GET /health) is failing, for example because the API
# can't reach the database
resource "azurerm_monitor_metric_alert" "health_check" {
  name                = "alert-${local.name}-health-check"
  resource_group_name = azurerm_resource_group.main.name
  scopes              = [azurerm_linux_web_app.api.id]
  description         = "GET /health has been failing for 5 minutes. The API is down or can't reach the database."
  severity            = 1
  frequency           = "PT1M"
  window_size         = "PT5M"
  tags                = local.tags

  criteria {
    metric_namespace = "Microsoft.Web/sites"
    metric_name      = "HealthCheckStatus"
    aggregation      = "Average"
    operator         = "LessThan"
    threshold        = 100
  }

  action {
    action_group_id = azurerm_monitor_action_group.main.id
  }
}
