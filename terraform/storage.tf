resource "google_storage_bucket" "access_logs" {
  name                        = "${var.originais_bucket_name}-logs"
  project                     = var.project_id
  location                    = var.region
  storage_class               = "STANDARD"
  force_destroy               = true
  uniform_bucket_level_access = true
  public_access_prevention    = "enforced"

  versioning {
    enabled = true
  }

  logging {
    log_bucket        = "${var.originais_bucket_name}-logs"
    log_object_prefix = "self"
  }

  labels = {
    service = "upload-service"
    purpose = "access-logs"
  }
}

resource "google_storage_bucket" "originais" {
  name                        = var.originais_bucket_name
  project                     = var.project_id
  location                    = var.region
  storage_class               = "STANDARD"
  force_destroy               = true
  uniform_bucket_level_access = true
  public_access_prevention    = "enforced"

  versioning {
    enabled = true
  }

  logging {
    log_bucket = google_storage_bucket.access_logs.name
  }

  cors {
    origin          = var.web_cors_origins
    method          = ["PUT", "OPTIONS", "HEAD"]
    response_header = ["Content-Type", "Content-Length", "x-goog-content-length-range"]
    max_age_seconds = 3600
  }

  labels = {
    service = "upload-service"
    tier    = "frio"
  }
}

resource "google_storage_bucket" "thumbs" {
  name                        = var.thumbs_bucket_name
  project                     = var.project_id
  location                    = var.region
  storage_class               = "STANDARD"
  force_destroy               = true
  uniform_bucket_level_access = true
  public_access_prevention    = "enforced"

  versioning {
    enabled = true
  }

  logging {
    log_bucket = google_storage_bucket.access_logs.name
  }

  labels = {
    service = "upload-service"
    tier    = "quente"
  }
}

resource "google_storage_bucket_iam_member" "originais_object_user" {
  bucket = google_storage_bucket.originais.name
  role   = "roles/storage.objectUser"
  member = local.runtime_sa_member
}

resource "google_storage_bucket_iam_member" "thumbs_object_user" {
  bucket = google_storage_bucket.thumbs.name
  role   = "roles/storage.objectUser"
  member = local.runtime_sa_member
}

resource "google_service_account_iam_member" "runtime_token_creator" {
  service_account_id = "projects/${var.project_id}/serviceAccounts/${local.runtime_sa_email}"
  role               = "roles/iam.serviceAccountTokenCreator"
  member             = local.runtime_sa_member
}
