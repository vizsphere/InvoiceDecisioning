variable "subscription_id" {
  description = "The Azure subscription to create the resources in."
  type        = string
}

variable "location" {
  description = "Azure region. It must offer the model below with the GlobalStandard deployment type."
  type        = string
  default     = "uksouth"
}

variable "prefix" {
  description = "Short name at the start of every resource name: 3 to 10 lowercase letters or digits."
  type        = string
  default     = "invdec"

  validation {
    condition     = can(regex("^[a-z0-9]{3,10}$", var.prefix))
    error_message = "Use 3 to 10 lowercase letters or digits."
  }
}

variable "model_name" {
  description = "The model that reads invoices. Check that your region offers it."
  type        = string
  default     = "gpt-4.1-mini"
}

variable "model_version" {
  type    = string
  default = "2025-04-14"
}

variable "model_capacity" {
  description = "Thousands of tokens per minute."
  type        = number
  default     = 30
}

variable "container_image" {
  description = "The agent's image, for example acrinvdecab12c.azurecr.io/invoice-decisioning:1.0. Leave empty on the first apply."
  type        = string
  default     = ""
}

variable "docling_always_on" {
  description = "Keep Docling running. If false, it starts when needed, and the first document waits while it starts."
  type        = bool
  default     = true
}

variable "tags" {
  type = map(string)
  default = {
    workload = "invoice-decisioning"
    purpose  = "demo"
  }
}
