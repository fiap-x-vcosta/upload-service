output "database_name" {
  description = "Nome do database PostgreSQL deste serviço."
  value       = google_sql_database.service.name
}

output "db_user" {
  description = "Usuário SQL da aplicação."
  value       = google_sql_user.app.name
}

output "instance_name" {
  description = "Nome da instância Cloud SQL deste serviço."
  value       = google_sql_database_instance.main.name
}

output "connection_name" {
  description = "Connection name do Cloud SQL (project:region:instance)."
  value       = google_sql_database_instance.main.connection_name
}

output "app_config_secret_id" {
  description = "Secret Manager id do JSON de app config (ConnectionStrings)."
  value       = google_secret_manager_secret.app_config.secret_id
}

output "originais_bucket_name" {
  description = "Bucket frio do vídeo original."
  value       = google_storage_bucket.originais.name
}

output "thumbs_bucket_name" {
  description = "Bucket quente das thumbs de catálogo."
  value       = google_storage_bucket.thumbs.name
}

output "processamento_subscription_id" {
  description = "Subscription inbox de processamento-video-atualizado."
  value       = google_pubsub_subscription.processamento_video_atualizado.name
}

output "processamento_dlq_topic_id" {
  description = "Tópico DLQ da subscription de processamento."
  value       = google_pubsub_topic.processamento_dlq.name
}
