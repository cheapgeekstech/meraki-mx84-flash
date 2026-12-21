#!/usr/bin/env bash
# Install build/flash dependencies (Debian/Ubuntu). Run once on the host PC.
source "$(dirname "$0")/common.sh"
sudo apt-get update
sudo apt-get install -y flashrom git build-essential python3 bison flex \
  uuid-dev zlib1g-dev pkg-config libssl-dev xz-utils gzip parted e2fsprogs \
  picocom
info "Dependencies installed."
