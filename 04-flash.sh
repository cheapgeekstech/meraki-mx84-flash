#!/usr/bin/env bash
# Write the patched image to the MX84 SPI flash and verify it.
source "$(dirname "$0")/common.sh"
mapfile -t FR < <(flashrom_args)
IMG="${1:-$PATCHED_ROM}"
[[ -f "$IMG" ]] || die "No image at $IMG"
[[ -f "$STOCK_ROM" ]] || die "Refusing to flash without a stock backup."
[[ $(stat -c %s "$IMG") -eq $ROM_SIZE ]] || die "Image is not 16 MiB."

echo "Image:   $IMG"
echo "Backup:  $STOCK_ROM ($(cut -c1-16 "$STOCK_ROM.sha256")...)"
echo "MX84 must be unplugged from power; programmer clipped on the SPI flash."
confirm "This rewrites the MX84 boot flash."

sudo flashrom "${FR[@]}" -w "$IMG"
sudo flashrom "${FR[@]}" -v "$IMG"
info "Flash written and verified. Remove the clip, connect serial (115200 8N1), power on."
