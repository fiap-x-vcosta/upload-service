resource "google_pubsub_topic" "originais_finalize" {
  name    = "upload-originais-object-finalize"
  project = var.project_id

  message_storage_policy {
    allowed_persistence_regions = [var.region]
  }

  labels = {
    service = "upload-service"
    purpose = "gcs-finalize"
  }
}

resource "google_pubsub_topic" "originais_finalize_dlq" {
  name    = "upload-originais-object-finalize-dlq"
  project = var.project_id

  message_storage_policy {
    allowed_persistence_regions = [var.region]
  }

  labels = {
    service = "upload-service"
    purpose = "dlq"
  }
}

resource "google_pubsub_subscription" "originais_finalize" {
  name    = "upload-originais-object-finalize"
  project = var.project_id
  topic   = google_pubsub_topic.originais_finalize.id

  ack_deadline_seconds = 30

  retry_policy {
    minimum_backoff = "10s"
    maximum_backoff = "600s"
  }

  dead_letter_policy {
    dead_letter_topic     = google_pubsub_topic.originais_finalize_dlq.id
    max_delivery_attempts = var.pubsub_max_delivery_attempts
  }

  expiration_policy {
    ttl = ""
  }

  labels = {
    service = "upload-service"
  }
}

resource "google_pubsub_topic_iam_member" "gcs_originais_finalize_publisher" {
  topic   = google_pubsub_topic.originais_finalize.name
  role    = "roles/pubsub.publisher"
  member  = "serviceAccount:service-${data.google_project.current.number}@gs-project-accounts.iam.gserviceaccount.com"
  project = var.project_id
}

resource "google_pubsub_subscription_iam_member" "originais_finalize_subscriber" {
  subscription = google_pubsub_subscription.originais_finalize.name
  role         = "roles/pubsub.subscriber"
  member       = local.runtime_sa_member
  project      = var.project_id
}

resource "google_pubsub_topic_iam_member" "originais_finalize_dlq_pubsub_publisher" {
  topic   = google_pubsub_topic.originais_finalize_dlq.name
  role    = "roles/pubsub.publisher"
  member  = local.pubsub_service_agent
  project = var.project_id
}

resource "google_pubsub_subscription_iam_member" "originais_finalize_pubsub_subscriber" {
  subscription = google_pubsub_subscription.originais_finalize.name
  role         = "roles/pubsub.subscriber"
  member       = local.pubsub_service_agent
  project      = var.project_id
}

resource "google_storage_notification" "originais_finalize" {
  bucket         = google_storage_bucket.originais.name
  payload_format = "JSON_API_V1"
  topic          = google_pubsub_topic.originais_finalize.id
  event_types    = ["OBJECT_FINALIZE"]
  depends_on     = [google_pubsub_topic_iam_member.gcs_originais_finalize_publisher]
}

resource "google_pubsub_topic" "processamento_dlq" {
  name    = "upload-processamento-video-atualizado-dlq"
  project = var.project_id

  message_storage_policy {
    allowed_persistence_regions = [var.region]
  }

  labels = {
    service = "upload-service"
    purpose = "dlq"
  }
}

resource "google_pubsub_subscription" "processamento_video_atualizado" {
  name    = "upload-processamento-video-atualizado"
  project = var.project_id
  topic   = local.topic_processamento_video_atualizado

  ack_deadline_seconds = 30

  retry_policy {
    minimum_backoff = "10s"
    maximum_backoff = "600s"
  }

  dead_letter_policy {
    dead_letter_topic     = google_pubsub_topic.processamento_dlq.id
    max_delivery_attempts = var.pubsub_max_delivery_attempts
  }

  expiration_policy {
    ttl = ""
  }

  labels = {
    service = "upload-service"
  }
}

resource "google_pubsub_topic_iam_member" "upload_publisher" {
  topic   = local.topic_upload_video_atualizado
  role    = "roles/pubsub.publisher"
  member  = local.runtime_sa_member
  project = var.project_id
}

resource "google_pubsub_subscription_iam_member" "processamento_subscriber" {
  subscription = google_pubsub_subscription.processamento_video_atualizado.name
  role         = "roles/pubsub.subscriber"
  member       = local.runtime_sa_member
  project      = var.project_id
}

resource "google_pubsub_topic_iam_member" "dlq_pubsub_publisher" {
  topic   = google_pubsub_topic.processamento_dlq.name
  role    = "roles/pubsub.publisher"
  member  = local.pubsub_service_agent
  project = var.project_id
}

resource "google_pubsub_subscription_iam_member" "processamento_pubsub_subscriber" {
  subscription = google_pubsub_subscription.processamento_video_atualizado.name
  role         = "roles/pubsub.subscriber"
  member       = local.pubsub_service_agent
  project      = var.project_id
}
