# Shared settings for the MX84 toolkit. Sourced by the other scripts.
set -euo pipefail

TOOLKIT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
WORK="${WORK:-$TOOLKIT_DIR/work}"
BACKUP_DIR="$WORK/backup"
BUILD_DIR="$WORK/build"
mkdir -p "$WORK" "$BACKUP_DIR" "$BUILD_DIR"

# Programmer used by flashrom. CH341A by default; override e.g.
#   PROGRAMMER="serprog:dev=/dev/ttyACM0:115200,spispeed=2M"  (Raspberry Pi Pico, see docs/pico.md)
#   PROGRAMMER="linux_spi:dev=/dev/spidev0.0,spispeed=4000"     (Raspberry Pi)
PROGRAMMER="${PROGRAMMER:-ch341a_spi}"
# If flashrom finds several matching chip definitions, set CHIP to one of them.
CHIP="${CHIP:-}"

ROM_SIZE=$((0x1000000))     # 16 MiB SPI flash (CONFIG_ROM_SIZE in Meraki's config)
CBFS_START=$((0xE00000))    # coreboot/CBFS lives in the top 2 MiB (CONFIG_CBFS_SIZE)
SERIAL_PORT=0x2f8           # coreboot console is COM2 (CONFIG_TTYS0_BASE=0x2f8) -> ttyS1 in Linux

STOCK_ROM="$BACKUP_DIR/mx84-stock.rom"
PATCHED_ROM="$WORK/mx84-seabios.rom"
SEABIOS_ELF="$BUILD_DIR/seabios/out/bios.bin.elf"
CBFSTOOL="$BUILD_DIR/cbfstool"

SEABIOS_REPO="${SEABIOS_REPO:-https://github.com/coreboot/seabios.git}"
SEABIOS_TAG="${SEABIOS_TAG:-rel-1.16.3}"
COREBOOT_MX84_REPO="https://github.com/halmartin/coreboot-mx84.git"
COREBOOT_UPSTREAM_REPO="https://github.com/coreboot/coreboot.git"
COREBOOT_UPSTREAM_TAG="${COREBOOT_UPSTREAM_TAG:-24.08}"

flashrom_args() {
  local a=(-p "$PROGRAMMER")
  [[ -n "$CHIP" ]] && a+=(-c "$CHIP")
  printf '%s\n' "${a[@]}"
}

die()  { echo "ERROR: $*" >&2; exit 1; }
info() { echo "==> $*"; }

confirm() {
  read -r -p "$1 Type YES to continue: " ans
  [[ "$ans" == "YES" ]] || die "Aborted."
}
