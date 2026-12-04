resource "google_storage_bucket" "originais" {
  name                        = var.originais_bucket_name
  project                     = var.project_id
  location                    = var.region
  storage_class               = "STANDARD"
  force_destroy               = true
  uniform_bucket_level_access = true
  public_access_prevention    = "enforced"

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

  labels = {
    service = "upload-service"
    tier    = "quente"
  }
}

resource "google_storage_bucket_iam_member" "originais_object_admin" {
  bucket = google_storage_bucket.originais.name
  role   = "roles/storage.objectAdmin"
  member = local.runtime_sa_member
}

resource "google_storage_bucket_iam_member" "thumbs_object_admin" {
  bucket = google_storage_bucket.thumbs.name
  role   = "roles/storage.objectAdmin"
  member = local.runtime_sa_member
}

resource "google_service_account_iam_member" "runtime_token_creator" {
  service_account_id = "projects/${var.project_id}/serviceAccounts/${local.runtime_sa_email}"
  role               = "roles/iam.serviceAccountTokenCreator"
  member             = local.runtime_sa_member
}
