# Meraki MX84 → OpenWrt / pfSense / OPNsense

The MX84 is an x86 box (Intel Atom C2358 "Rangeley", 4 GB ECC RAM, 16 MiB SPI
boot flash). Stock firmware is **coreboot + "miles"**. miles is Meraki's own
payload, and it boots only the Meraki kernels stored in SPI flash. There is no
BIOS menu and no USB boot. This kit leaves Meraki's coreboot alone (it holds
the Intel FSP/ME bits that aren't in the public source) and swaps the payload
for **SeaBIOS**, a normal PC BIOS. Once that's done, the MX84 boots USB and SATA
like any PC.

Facts below are taken from Meraki's published MX84 coreboot source
(github.com/halmartin/coreboot-mx84, `meraki/configs/config.mx84`,
`meraki/miles/main/plat-mx84.c`):

| Item | Value |
|---|---|
| SPI flash | 16 MiB, coreboot/CBFS in top 2 MiB (0xE00000–0xFFFFFF) |
| Meraki boot kernels | FIT images at 0x010000 and 0x710000 (SHA1-checked, not signed) |
| Serial console | **COM2 / I/O 0x2F8, 115200 8N1** → `ttyS1` in Linux, `uart1` in FreeBSD |

## What you need
- An SPI programmer. **Cheapest: two Raspberry Pi Pico H boards (~$10 total) plus a soldering iron.**
  See **[docs/pico.md](docs/pico.md)** for the shopping list, firmware and wiring.
  Alternatives: a **CH341A** (if it's a black one, use a 3.3 V-fixed board) with a **SOIC8 clip**,
  or a Raspberry Pi with `linux_spi`
- A 3.3 V serial adapter: the second Pico (see docs/pico.md), or an FTDI/CP2102 USB-TTL adapter
- A Linux PC (Debian/Ubuntu) and a USB stick

## Steps
1. **Open the MX84.** Unplug it and remove the lid. Find the 8-pin SPI flash next to
   the SoC and the UART header (4 pins: GND, TX, RX, 3V3; **never connect 3V3**).
   Check the pinout with a multimeter before you connect: GND has continuity to the
   chassis, and TX idles at ~3.3 V while the unit is powered.
2. `./00-install-deps.sh`
3. Clip onto the flash chip (red wire = pin 1 = the dot) with the MX84 **unplugged**, then run
   `./01-backup.sh`. It reads the chip 3× and refuses to continue unless all reads match.
   **Copy `work/backup/mx84-stock.rom` somewhere safe.** It's your only way back.
   - If the chip won't probe in-circuit (the board back-powers through the clip), desolder
     it, or put a SOIC8 socket in its place.
   - If flashrom lists several chip names: `CHIP="W25Q128.V" ./01-backup.sh`
4. `./02-build-tools.sh` builds cbfstool and SeaBIOS (COM2 console).
5. `./03-patch-rom.sh` builds `work/mx84-seabios.rom` from *your* dump. It aborts if
   anything outside the top 2 MiB would change.
6. `./04-flash.sh` writes the image and verifies it.
7. Connect serial: `picocom -b 115200 /dev/ttyACM0` (Pico) or `/dev/ttyUSB0` (FTDI/CP2102), then power on. You should see coreboot
   followed by `SeaBIOS (version rel-1.16.3)`. Press **ESC** for the boot menu.
8. Install an OS:
   - **OpenWrt:** `sudo ./os/openwrt-usb.sh /dev/sdX` writes x86-64 OpenWrt with
     its console already pointed at ttyS1. Run OpenWrt from the stick, or `dd` the same image to the internal
     drive from a live Linux stick.
   - **pfSense / OPNsense:** see `os/pfsense-opnsense-serial.md`. You'll need to set the COM2
     console in the loader once.

**Going back to Meraki:** `./05-restore-stock.sh` writes your original dump back.

## Notes and caveats
- **Check the ports on first boot.** Built-in SoC NICs show up as Intel i354 (`igb`). Before
  you plan your network, check `lspci -nn`, `ip link` / `ifconfig -a` and which front-panel
  ports actually link up. Ports that sit behind an onboard switch chip may not work, or may
  need extra setup, especially on FreeBSD.
- **Intel Atom C2000 AVR54 erratum.** This SoC family has a known clock-degradation defect
  that can kill the board over time. Nothing in this kit causes it or fixes it.
- **If SeaBIOS doesn't show up:** run `./05-restore-stock.sh` (the ROM is external-flashable, so
  the unit can't be bricked for good while you have the backup). Then try again with
  `SEABIOS_TAG=rel-1.15.0 ./02-build-tools.sh` after deleting `work/build/seabios`.
- Only use this on hardware you own. It disconnects the unit from Meraki cloud management,
  and the Meraki license doesn't carry over.
