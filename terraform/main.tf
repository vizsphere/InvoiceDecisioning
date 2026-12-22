# The invoice decisioning agent on Azure.
#
#   resource group
#   ├── managed identity      the agent signs in with it, so there are no keys in the app
#   ├── Azure AI Foundry      foundry.tf    the model that reads the invoices
#   ├── Storage account       storage.tf    the inbox for invoices, and the audit log
#   └── Container Apps        apps.tf       Docling (converts PDFs) and the agent, run as a job

data "azurerm_client_config" "current" {}

resource "random_string" "suffix" {
  length  = 5
  upper   = false
  special = false
}

locals {
  name = "${var.prefix}${random_string.suffix.result}"
}

resource "azurerm_resource_group" "rg" {
  name     = "rg-${local.name}"
  location = var.location
  tags     = var.tags
}

resource "azurerm_user_assigned_identity" "agent" {
  name                = "id-${local.name}"
  location            = azurerm_resource_group.rg.location
  resource_group_name = azurerm_resource_group.rg.name
  tags                = var.tags
}
