terraform {
  required_version = ">= 1.9"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 5.16"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.9"
    }
    time = {
      source  = "hashicorp/time"
      version = "~> 0.14"
    }
  }

  # State lives in the storage account made by bootstrap.sh, so the pipeline and a
  # laptop share it. The account details are passed to "terraform init" with
  # -backend-config (see the README), so they aren't hard-coded here.
  backend "azurerm" {}
}

provider "azurerm" {
  features {
    key_vault {
      # Lets "terraform destroy" followed by "apply" reuse the vault name straight away
      purge_soft_delete_on_destroy = true
    }
    resource_group {
      prevent_deletion_if_contains_resources = false
    }
  }
}
