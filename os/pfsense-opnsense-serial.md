# pfSense / OPNsense on the MX84 (serial console on COM2)

Both are FreeBSD. FreeBSD's default serial console is COM1 (0x3F8), but the MX84
header is wired to COM2 (0x2F8), so you have to tell the loader once by hand,
then make it permanent.

## 1. Write the installer to a USB stick
- **OPNsense:** download the `serial` image (`OPNsense-<ver>-serial-amd64.img.bz2`)
  from https://opnsense.org/download/, then
  `bunzip2 -c OPNsense-*-serial-amd64.img.bz2 | sudo dd of=/dev/sdX bs=4M conv=fsync status=progress`
- **pfSense CE:** Netgate now ships the online "Netgate Installer" (needs a Netgate
  account). Use its **serial / memstick-serial** variant, written the same way.

## 2. First boot (on the serial console, 115200 8N1)
Press ESC for the SeaBIOS boot menu and pick the USB stick. Because the
patched ROM mirrors the screen to serial, you'll see the FreeBSD boot menu. Press
**3 / Esc** to drop to the loader `OK` prompt, then type:

```
set comconsole_port=0x2F8
set comconsole_speed=115200
set console=comconsole
set hint.uart.1.flags=0x10
boot
```

Install to the internal drive (or a second USB/SSD) as usual.

## 3. Make it permanent
Before rebooting the installed system, open a shell (option 8) and run:

```
cat >> /boot/loader.conf.local <<'X'
comconsole_port="0x2F8"
comconsole_speed="115200"
console="comconsole"
hint.uart.1.flags="0x10"
hint.uart.0.flags="0x0"
X
```

On pfSense also go to *System > Advanced > Admin Access > Serial Communications*,
set 115200, and choose **Serial Console** as the primary console.

## 4. Interfaces
Run `ifconfig -a` and `pciconf -lv | grep -B3 network`. The Atom C2358's built-in
GbE ports show up as `igb*` (Intel i354). Map them to the front-panel ports one at a
time with a cable and `ifconfig igbN | grep status`. If a front-panel port shows no
interface at all, it is behind a switch chip that FreeBSD has no driver for.
