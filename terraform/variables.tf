variable "project_id" {
  type        = string
  description = "GCP project ID da demo."
  default     = "fiap-x-vcosta"
}

variable "region" {
  type        = string
  description = "Região primária."
  default     = "us-central1"
}

variable "db_instance_name" {
  type        = string
  description = "Nome da instância Cloud SQL deste serviço."
  default     = "upload-service-pg"
}

variable "db_tier" {
  type        = string
  description = "Tier da instância Cloud SQL."
  default     = "db-f1-micro"
}

variable "originais_bucket_name" {
  type        = string
  description = "Bucket frio do vídeo original."
  default     = "fiap-x-upload-originais"
}

variable "thumbs_bucket_name" {
  type        = string
  description = "Bucket quente das thumbs de catálogo."
  default     = "fiap-x-upload-thumbs"
}

variable "pubsub_max_delivery_attempts" {
  type        = number
  description = "Tentativas antes da DLQ (mínimo GCP = 5)."
  default     = 5
}

variable "web_cors_origins" {
  type        = list(string)
  description = "Origens CORS permitidas no bucket frio de originais (PUT da URL assinada)."
  default     = ["https://www.vcosta-fiap.online", "https://vcosta-fiap.online"]
}
