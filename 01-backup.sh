#!/usr/bin/env bash
# Read the MX84's SPI flash three times with an external programmer and make
# sure all three reads match. DO NOT skip this: the dump holds the Intel flash
# descriptor, ME/FSP data and your unit's Meraki boot kernels. It is the only
# way back to stock.
source "$(dirname "$0")/common.sh"
mapfile -t FR < <(flashrom_args)

[[ -f "$STOCK_ROM" ]] && die "$STOCK_ROM already exists. Move it aside first; never overwrite a good backup."

info "Probing chip (MX84 must be UNPLUGGED from power; clip on the 8-pin SPI flash)..."
sudo flashrom "${FR[@]}" || die "Probe failed. Check clip orientation (pin 1), 3.3V, or desolder the chip. If several chips are listed, rerun with CHIP=\"<name>\"."

for i in 1 2 3; do
  info "Read $i/3"
  sudo flashrom "${FR[@]}" -r "$BACKUP_DIR/read$i.rom"
done
sudo chown "$(id -u):$(id -g)" "$BACKUP_DIR"/read*.rom

sz=$(stat -c %s "$BACKUP_DIR/read1.rom")
[[ "$sz" -eq "$ROM_SIZE" ]] || die "Dump is $sz bytes, expected $ROM_SIZE (16 MiB). Wrong chip?"

h1=$(sha256sum < "$BACKUP_DIR/read1.rom"); h2=$(sha256sum < "$BACKUP_DIR/read2.rom"); h3=$(sha256sum < "$BACKUP_DIR/read3.rom")
[[ "$h1" == "$h2" && "$h2" == "$h3" ]] || die "Reads differ: bad contact. Reseat the clip and run again (delete read*.rom)."

if [[ $(tr -d '\377' < "$BACKUP_DIR/read1.rom" | head -c 1 | wc -c) -eq 0 ]]; then
  die "Dump is all 0xFF: the chip was not really read."
fi

cp "$BACKUP_DIR/read1.rom" "$STOCK_ROM"
chmod a-w "$STOCK_ROM"
sha256sum "$STOCK_ROM" | tee "$STOCK_ROM.sha256"
info "Backup OK: $STOCK_ROM  -> copy it somewhere off this PC as well."
