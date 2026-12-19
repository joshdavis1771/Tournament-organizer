variable "environment" {
  description = "Short environment name used in resource names, such as dev or prod."
  type        = string

  validation {
    condition     = can(regex("^[a-z0-9]{2,8}$", var.environment))
    error_message = "Use 2 to 8 lower case letters or numbers, so it fits in every resource name."
  }
}

variable "location" {
  description = "Azure region for everything except the Static Web App."
  type        = string
  default     = "australiaeast"
}

variable "static_web_app_location" {
  description = "Static Web Apps only runs in a few regions. The files are served from a global CDN either way; this is where the app's metadata lives."
  type        = string
  default     = "eastasia"
}

variable "app_service_sku" {
  description = "App Service plan size. B1 is the cheapest one that supports Always On."
  type        = string
  default     = "B1"
}

variable "alert_email" {
  description = "Where alert emails go (see alerts.tf). Leave empty to see alerts only in the portal."
  type        = string
  default     = ""
}

variable "sql_admin_login" {
  description = "SQL server admin user name. The password is generated and kept in Key Vault."
  type        = string
  default     = "bracketadmin"
}
