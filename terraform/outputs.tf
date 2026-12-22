output "resource_group" {
  value = azurerm_resource_group.rg.name
}

output "foundry_endpoint" {
  description = "Set it as FOUNDRY_ENDPOINT to use this model from your machine."
  value       = local.foundry_endpoint
}

output "foundry_deployment" {
  description = "Set it as FOUNDRY_DEPLOYMENT."
  value       = azurerm_cognitive_deployment.model.name
}

output "registry_name" {
  value = azurerm_container_registry.acr.name
}

output "registry_server" {
  value = azurerm_container_registry.acr.login_server
}

output "storage_account" {
  value = azurerm_storage_account.data.name
}

output "job_name" {
  value = var.container_image == "" ? "(created on the second apply)" : azurerm_container_app_job.agent[0].name
}
