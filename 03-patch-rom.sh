#!/usr/bin/env bash
# Make mx84-seabios.rom from YOUR stock dump: replace Meraki's "miles" payload
# with SeaBIOS and redirect SeaBIOS's screen output to serial COM2.
source "$(dirname "$0")/common.sh"
[[ -f "$STOCK_ROM" ]] || die "No backup at $STOCK_ROM. Run 01-backup.sh first."
[[ -x "$CBFSTOOL" && -f "$SEABIOS_ELF" ]] || die "Run 02-build-tools.sh first."

TMP="$WORK/patch.tmp.rom"
cp "$STOCK_ROM" "$TMP"; chmod u+w "$TMP"

info "Stock CBFS contents:"
"$CBFSTOOL" "$TMP" print | tee "$WORK/cbfs-stock.txt"

PAYLOAD_NAME="${PAYLOAD_NAME:-fallback/payload}"
grep -q "^$PAYLOAD_NAME[[:space:]]" "$WORK/cbfs-stock.txt" \
  || die "No '$PAYLOAD_NAME' in CBFS. Inspect $WORK/cbfs-stock.txt and rerun with PAYLOAD_NAME=<name>."

"$CBFSTOOL" "$TMP" remove -n "$PAYLOAD_NAME"
"$CBFSTOOL" "$TMP" add-payload -f "$SEABIOS_ELF" -n "$PAYLOAD_NAME" -c lzma

# SeaBIOS reads etc/sercon-port to mirror VGA text output to a serial port.
# The MX84 has no video, so this makes boot menus/loaders visible on serial.
if "$CBFSTOOL" 2>&1 | grep -q add-int; then
  "$CBFSTOOL" "$TMP" add-int -i "$SERIAL_PORT" -n etc/sercon-port
else
  printf '\xf8\x02\x00\x00\x00\x00\x00\x00' > "$WORK/sercon-port.bin"
  "$CBFSTOOL" "$TMP" add -f "$WORK/sercon-port.bin" -n etc/sercon-port -t raw
fi

info "Patched CBFS contents:"
"$CBFSTOOL" "$TMP" print | tee "$WORK/cbfs-patched.txt"

# Safety check: only the coreboot region (top 2 MiB) may differ from stock.
sz=$(stat -c %s "$TMP"); [[ "$sz" -eq "$ROM_SIZE" ]] || die "Patched image size $sz != $ROM_SIZE"
first=$(cmp -l "$STOCK_ROM" "$TMP" | head -n1 | awk '{print $1-1}')
[[ -n "$first" ]] || die "Patched image is identical to stock?!"
(( first >= CBFS_START )) || die "Change at offset $(printf 0x%x "$first") is below the coreboot region (0xE00000). Refusing."
info "First changed byte at $(printf 0x%x "$first") (inside coreboot region). Descriptor, ME and boot kernels untouched."

mv "$TMP" "$PATCHED_ROM"
sha256sum "$PATCHED_ROM" | tee "$PATCHED_ROM.sha256"
info "Ready: $PATCHED_ROM"
