#!/usr/bin/env bash
# One-off setup: makes the storage account that holds Terraform's state.
# Run it once, signed in with "az login", before the first "terraform init".
#
#   ./infra/bootstrap.sh            # uses australiaeast
#   LOCATION=westeurope ./infra/bootstrap.sh
#
# Terraform can't create the place its own state is stored, so this is the only
# part of the environment that isn't in main.tf.
set -euo pipefail

LOCATION="${LOCATION:-australiaeast}"
RESOURCE_GROUP="${RESOURCE_GROUP:-rg-bracketnight-tfstate}"
CONTAINER="tfstate"

# Storage account names are global, 3-24 lower case letters and numbers
STORAGE_ACCOUNT="${STORAGE_ACCOUNT:-stbntfstate$(openssl rand -hex 3)}"

echo "Creating resource group $RESOURCE_GROUP in $LOCATION"
az group create --name "$RESOURCE_GROUP" --location "$LOCATION" --output none

echo "Creating storage account $STORAGE_ACCOUNT"
az storage account create \
  --name "$STORAGE_ACCOUNT" \
  --resource-group "$RESOURCE_GROUP" \
  --location "$LOCATION" \
  --sku Standard_LRS \
  --kind StorageV2 \
  --min-tls-version TLS1_2 \
  --allow-blob-public-access false \
  --output none

# Versioning keeps old copies of the state file, in case one gets corrupted
az storage account blob-service-properties update \
  --account-name "$STORAGE_ACCOUNT" \
  --resource-group "$RESOURCE_GROUP" \
  --enable-versioning true \
  --output none

az storage container create \
  --name "$CONTAINER" \
  --account-name "$STORAGE_ACCOUNT" \
  --auth-mode key \
  --output none

cat <<EOF

Done. Use these for "terraform init" and the pipeline's variable group:

  tfStateResourceGroup  = $RESOURCE_GROUP
  tfStateStorageAccount = $STORAGE_ACCOUNT

  cd infra
  terraform init \\
    -backend-config="resource_group_name=$RESOURCE_GROUP" \\
    -backend-config="storage_account_name=$STORAGE_ACCOUNT" \\
    -backend-config="container_name=$CONTAINER" \\
    -backend-config="key=dev.tfstate"
EOF
