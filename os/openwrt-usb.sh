#!/usr/bin/env bash
# Write OpenWrt x86-64 to a USB stick or SSD and point its console at COM2
# (ttyS1 / 0x2f8), where the MX84's serial header is.
#
# Usage: sudo ./os/openwrt-usb.sh /dev/sdX [openwrt-version]
# The image is the legacy-BIOS "combined" one (SeaBIOS is not UEFI).
set -euo pipefail
DEV="${1:?usage: $0 /dev/sdX [version]}"
VER="${2:-24.10.5}"
URL="https://downloads.openwrt.org/releases/$VER/targets/x86/64/openwrt-$VER-x86-64-generic-ext4-combined.img.gz"
WORK="$(cd "$(dirname "$0")/.." && pwd)/work/openwrt"; mkdir -p "$WORK"
IMG="$WORK/openwrt-$VER-combined.img"

[[ -b "$DEV" ]] || { echo "$DEV is not a block device"; exit 1; }
[[ $EUID -eq 0 ]] || { echo "run as root (sudo)"; exit 1; }
lsblk -o NAME,SIZE,MODEL,MOUNTPOINT "$DEV"
read -r -p "ALL DATA ON $DEV WILL BE ERASED. Type YES: " a; [[ "$a" == YES ]] || exit 1

if [[ ! -f "$IMG" ]]; then
  curl -fL -o "$IMG.gz" "$URL"
  curl -fsL "https://downloads.openwrt.org/releases/$VER/targets/x86/64/sha256sums" -o "$WORK/sha256sums"
  want=$(grep "x86-64-generic-ext4-combined.img.gz" "$WORK/sha256sums" | grep -v efi | awk '{print $1}')
  echo "$want  $IMG.gz" | sha256sum -c -
  gunzip -f "$IMG.gz" || true   # OpenWrt images carry trailing padding; gunzip warns, that is normal
fi

# Patch grub.cfg on the boot partition before writing.
LOOP=$(losetup -fP --show "$IMG")
MNT=$(mktemp -d)
trap 'umount "$MNT" 2>/dev/null || true; losetup -d "$LOOP"; rmdir "$MNT"' EXIT
mount "${LOOP}p1" "$MNT"
CFG="$MNT/boot/grub/grub.cfg"
sed -i -E \
  -e 's/serial --unit=0 --speed=115200.*/serial --port=0x2f8 --speed=115200 --word=8 --parity=no --stop=1/' \
  -e 's/console=ttyS0,115200n8/console=ttyS1,115200n8/g' \
  -e 's/console=tty0 //g' \
  "$CFG"
echo "--- grub.cfg after patch ---"; cat "$CFG"
umount "$MNT"

dd if="$IMG" of="$DEV" bs=4M conv=fsync status=progress
sync
echo "Done. Plug into the MX84 and pick it in the SeaBIOS boot menu (press ESC on serial)."
echo "Default LAN IP 192.168.1.1. Check which port is which with: ip link; dmesg | grep -i eth"
