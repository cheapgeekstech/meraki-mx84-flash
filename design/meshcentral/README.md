# Bridge theme for MeshCentral

Tested on MeshCentral 1.3.2: desktop Modern UI and login page.

## Install

1. Copy `meshcentral-web` into the folder that contains `node_modules` (for example `/opt/meshcentral/meshcentral-web`). If you already have that folder, merge into it. The theme only adds `public/styles/custom.css` and `public/fonts/`; if you already have a `custom.css`, back it up first.
2. In `meshcentral-data/config.json`, add these to your domain, keeping your other settings:

   ```json
   "title": "Cheap Geeks Technology",
   "siteStyle": 3,
   "nightMode": 1,
   "newAccounts": false
   ```

3. Restart MeshCentral, then hard-refresh the browser.

`nightMode: 1` gives everyone the dark version, with no per-person switch. `newAccounts: false` stops strangers creating accounts; you create each client's account yourself.

## Logo

Leave your existing logo settings as they are. If you ever need to set it again, put a light, transparent PNG in `meshcentral-data` and add `"titlePicture": "logo.png"` (header) and `"loginPicture": "logo.png"` (login page). Each replaces the written name in that spot.

If you have no logo and see MeshCentral's blue swirl behind the name, copy `optional/logoback.png` to `meshcentral-web/public/images/`. Do not do this if a file with that name is already there: it may be your logo.

## Client accounts

Clients see "Add Device Group" and "MeshCmd" links by default. To hide them, edit the user in My Users and tick "No New Device Groups" and "No Tools", or run `meshctrl edituser --userid NAME --rights nonewgroups,notools`.

## Notes

Upgrades leave the folder alone. To remove the theme, delete those files and restart.

Not themed: the phone layout, the classic UI (`siteStyle` 1 or 2), and the pop-out terminal, sharing and chat pages.
Windows are translucent; people who turn on "reduce transparency" in their system settings get solid ones.
Remote desktops, terminals, device icons and power-state colours are deliberately left as they are.

To change it, edit `../tokens.json` or `theme.css`, then run `python3 ../build.py`. The build stops if any text colour falls below WCAG AA contrast.
