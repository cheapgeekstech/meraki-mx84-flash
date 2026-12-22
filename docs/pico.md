# Using a Raspberry Pi Pico as the programmer and serial console

A Raspberry Pi Pico is a ~$5 board about the size of a stick of gum, with a
micro-USB port at one end and 40 pins along the edges. Load different
firmware (a `.uf2` file you drag onto it like a USB stick) and it acts as a
different tool. This kit uses it two ways:

1. **SPI flash programmer** (`pico-serprog.uf2`): reads and writes the MX84's boot chip.
2. **Serial console** (`debugprobe_on_pico.uf2`): lets you see the MX84 boot and type into installers.

## Shopping list

| Qty | Item | ~Price | Notes |
|---|---|---|---|
| 2 | **Raspberry Pi Pico H** | $5 each | The **H** has pin headers already soldered on, so jumper wires plug straight in. Get the original **Pico / Pico H (RP2040)**, *not* "Pico 2" or "Pico W": the firmware here is built for the original. Buy from an official reseller (Adafruit, SparkFun, PiShop.us, Micro Center, Digi-Key) to avoid clones. Two means one per job, with no reflashing or rewiring. |
| 1 | **Micro-USB data cable** | $3–5 | Must be a *data* cable. Many phone chargers' cables carry power only, and the Pico won't show up on the PC. |
| 1 | **Female-to-female jumper wires, 20 cm** (pack of 40) | $4–6 | Plug onto the Pico's pins. For the chip end, cut the connector off and solder the bare wire. |
| — | Flux pen, thin solder (0.5 mm), Kapton tape | $8–12 | Optional but makes soldering to tiny chip legs much easier. Tape holds wires down so they can't pull pads off. |
| — | Cheap multimeter | $15 | Optional but strongly recommended for finding the serial header pins. |

Total: about **$20–25** without the optional items.

## Step 1: Get the firmware

Download from this repo's **Releases → "Pico firmware"** page:
`pico-serprog.uf2` and `debugprobe_on_pico.uf2`. (GitHub builds these automatically. If
the release is missing, open the **Actions** tab, choose **Build Pico firmware** and click
**Run workflow**.)

## Step 2: Load firmware onto a Pico (do this for each Pico)

1. **Hold down the white BOOTSEL button** on the Pico.
2. While holding it, plug the Pico into your PC with the USB cable. Then let go.
3. A drive called **RPI-RP2** appears, like a USB stick.
4. Drag the `.uf2` file onto it. The drive disappears by itself; that means it worked.

Do Pico #1 with `pico-serprog.uf2` and Pico #2 with `debugprobe_on_pico.uf2`. Label them.

On Linux, Pico #1 now shows up as `/dev/ttyACM0` (check with `ls /dev/ttyACM*`).

## Step 3: Solder wires to the MX84's flash chip

**The MX84 must be unplugged from power the entire time.**

The flash chip is an 8-legged chip (SOIC-8) near the processor; the label usually starts
with `W25Q128`, `MX25L128`, `GD25Q127` or similar. Find **pin 1**: a small dot or dent in
one corner of the chip. Pins are numbered counter-clockwise from there when looking down:

```
          ┌─────────┐
  1 CS  ──┤●        ├── 8 VCC (3.3V)
  2 DO  ──┤         ├── 7 HOLD
  3 WP  ──┤         ├── 6 CLK
  4 GND ──┤         ├── 5 DI
          └─────────┘
```

Solder one wire to each of these **6** chip legs and plug the other ends onto Pico #1.
"Pico pin" means the physical pin number. Pin 1 is next to the USB port (top-left with
USB pointing up); the numbers are also printed on the underside of the board.

| Chip pin | Signal | Pico pin | Pico label |
|---|---|---|---|
| 1 | CS | **2** | GP1 |
| 2 | DO (data out of chip) | **6** | GP4 |
| 4 | GND | **3** | GND |
| 5 | DI (data into chip) | **5** | GP3 |
| 6 | CLK | **4** | GP2 |
| 8 | VCC 3.3V | **36** | 3V3(OUT) |

Leave chip pins 3 (WP) and 7 (HOLD) alone for now; the MX84 board normally holds them at
the right level. Keep wires short (≤20 cm). Tape them to the board so they can't tug on the legs.

Soldering tips: put flux on the leg, tin the wire end, then touch wire + leg with the iron
for about one second. Check with a magnifier (or your phone camera, zoomed in) that no
solder bridges two legs.

## Step 4: Back up, patch, flash

Plug Pico #1 into the PC (MX84 still unplugged), then in this repo:

```bash
export PROGRAMMER="serprog:dev=/dev/ttyACM0:115200,spispeed=2M"
./01-backup.sh
./03-patch-rom.sh
./04-flash.sh
```

`spispeed=2M` is slow but tolerant of long wires; a 16 MB read takes a few minutes.

**If the chip isn't detected:**
- Re-check every wire against the table, especially pin 1's orientation.
- Measure with a multimeter: chip pin 8 to pin 4 should read ~3.3 V while the Pico is plugged in.
  If it is much lower, the Pico can't power the rest of the board through the chip. Fix: carefully
  lift chip pin 8 off its pad with the iron and wire Pico pin 36 only to the lifted leg (solder it
  back down afterwards), or remove the chip entirely.
- If reads work but writes fail or report the chip as protected, also connect chip pins 3 and 7
  to chip pin 8 with short wires.

Leave the wires on until the MX84 boots SeaBIOS successfully, so you can restore with
`./05-restore-stock.sh` if needed. **Unplug Pico #1 from the wires before powering the MX84.**

## Step 5: Serial console with Pico #2

Find the MX84's 4-pin serial header. With the multimeter on DC volts and the MX84 **powered on**:
- **GND:** beeps (continuity mode, MX84 unplugged) to the metal case.
- **TX:** sits around 3.3 V and flickers during boot.
- **3.3V:** steady 3.3 V. **Never connect this one.**
- **RX:** whatever is left.

Wire Pico #2 (MX84 unplugged while you connect):

| MX84 header | Pico #2 pin | Pico label |
|---|---|---|
| GND | **3** | GND |
| TX (MX84 transmits) | **7** | GP5 (Pico receives) |
| RX (MX84 receives) | **6** | GP4 (Pico transmits) |

Plug Pico #2 into the PC; it appears as `/dev/ttyACM0` (or `ttyACM1` if Pico #1 is also plugged in). Then:

```bash
picocom -b 115200 /dev/ttyACM0
```

Power on the MX84. You should see coreboot, then SeaBIOS. **No text at all?** Swap the
GP4/GP5 wires (pins 6 and 7). **Garbage characters?** Check the baud rate is 115200.
Quit picocom with **Ctrl-A, then Ctrl-X**.

Windows instead of Linux: the Pico shows as a COM port in Device Manager. Use PuTTY → Serial,
that COM port, speed 115200.
