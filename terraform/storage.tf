# A file share that the agent sees as a folder:
#   inbox/        put the invoices to decide here
#   audit.jsonl   the agent writes one line per decision

resource "azurerm_storage_account" "data" {
  name                     = "st${local.name}"
  location                 = azurerm_resource_group.rg.location
  resource_group_name      = azurerm_resource_group.rg.name
  account_tier             = "Standard"
  account_replication_type = "LRS"
  min_tls_version          = "TLS1_2"
  tags                     = var.tags
}

resource "azurerm_storage_share" "work" {
  name               = "work"
  storage_account_id = azurerm_storage_account.data.id
  quota              = 5
}

resource "azurerm_storage_share_directory" "inbox" {
  name             = "inbox"
  storage_share_id = azurerm_storage_share.work.url
}
