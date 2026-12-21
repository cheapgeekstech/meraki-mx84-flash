#!/usr/bin/env bash
# Build cbfstool (to edit the coreboot image) and SeaBIOS (the new payload).
#
# Why this works without a full coreboot build: Meraki's coreboot hands off to
# "miles", their own payload, which boots only the signed-by-SHA1 FIT kernels
# stored in SPI. We keep Meraki's coreboot (and its FSP/ME blobs, which are not
# in the public source) exactly as dumped from your unit and only swap the
# payload for SeaBIOS, a normal PC BIOS that boots USB/SATA.
source "$(dirname "$0")/common.sh"
cd "$BUILD_DIR"

# ---- cbfstool -------------------------------------------------------------
if [[ ! -x "$CBFSTOOL" ]]; then
  info "Building cbfstool from Meraki's MX84 coreboot tree (same CBFS format as the stock ROM)..."
  [[ -d coreboot-mx84 ]] || git clone --depth 1 "$COREBOOT_MX84_REPO" coreboot-mx84
  if make -C coreboot-mx84/util/cbfstool -j"$(nproc)" \
       CFLAGS="-O2 -w -fcommon" HOSTCFLAGS="-O2 -w -fcommon" >cbfstool-mx84.log 2>&1 \
     && [[ -x coreboot-mx84/util/cbfstool/cbfstool ]]; then
    cp coreboot-mx84/util/cbfstool/cbfstool "$CBFSTOOL"
  else
    info "Old cbfstool did not build with this compiler (see cbfstool-mx84.log); using upstream coreboot $COREBOOT_UPSTREAM_TAG."
    [[ -d coreboot ]] || git clone --depth 1 -b "$COREBOOT_UPSTREAM_TAG" "$COREBOOT_UPSTREAM_REPO" coreboot
    git -C coreboot submodule update --init --depth 1 3rdparty/vboot || true
    make -C coreboot/util/cbfstool -j"$(nproc)" cbfstool
    cp coreboot/util/cbfstool/cbfstool "$CBFSTOOL"
  fi
fi
info "cbfstool: $CBFSTOOL"

# ---- SeaBIOS --------------------------------------------------------------
if [[ ! -f "$SEABIOS_ELF" ]]; then
  info "Building SeaBIOS $SEABIOS_TAG for coreboot, console on COM2 ($SERIAL_PORT)..."
  [[ -d seabios ]] || git clone --depth 1 -b "$SEABIOS_TAG" "$SEABIOS_REPO" seabios
  cat > seabios/.config <<CFG
CONFIG_COREBOOT=y
CONFIG_DEBUG_SERIAL=y
CONFIG_DEBUG_SERIAL_PORT=$SERIAL_PORT
CONFIG_DEBUG_LEVEL=1
CONFIG_BOOTMENU=y
CONFIG_USB=y
CONFIG_USB_EHCI=y
CONFIG_USB_XHCI=y
CONFIG_USB_MSC=y
CONFIG_AHCI=y
CFG
  make -C seabios olddefconfig
  make -C seabios -j"$(nproc)"
fi
[[ -f "$SEABIOS_ELF" ]] || die "SeaBIOS build failed."
info "SeaBIOS: $SEABIOS_ELF"
