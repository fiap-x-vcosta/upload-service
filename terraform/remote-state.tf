data "terraform_remote_state" "bootstrap" {
  backend = "gcs"

  config = {
    bucket = "fiap-x-vcosta-tfstate"
    prefix = "infra-bootstrap"
  }
}

data "google_project" "current" {
  project_id = var.project_id
}

data "google_storage_project_service_account" "gcs" {
  project = var.project_id
}

locals {
  runtime_sa_email  = data.terraform_remote_state.bootstrap.outputs.runtime_service_account_emails["upload-service"]
  runtime_sa_member = "serviceAccount:${local.runtime_sa_email}"

  # Ids do catálogo (tópicos provisionados por infra-events; não dependem do state da demo).
  topic_upload_video_atualizado        = "upload-video-atualizado"
  topic_processamento_video_atualizado = "processamento-video-atualizado"

  pubsub_service_agent = "serviceAccount:service-${data.google_project.current.number}@gcp-sa-pubsub.iam.gserviceaccount.com"
  gcs_service_agent    = "serviceAccount:${data.google_storage_project_service_account.gcs.email_address}"
}
