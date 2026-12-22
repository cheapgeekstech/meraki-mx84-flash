# Bridge theme for MeshCentral

Tested on MeshCentral 1.3.2, desktop Modern UI and login page, in light and dark mode.

1. Copy `meshcentral-web` into the folder that contains `node_modules` (for example `/opt/meshcentral/meshcentral-web`). If you already have that folder, merge into it: only `public/styles/custom.css`, `public/fonts/` and `public/images/logoback.png` are used.
2. In `meshcentral-data/config.json`, set the Modern UI for the domain: `"domains": { "": { "siteStyle": 3 } }`.
3. Restart MeshCentral, then hard-refresh the browser.

## If clients sign in

Put a transparent PNG of your logo, light enough for a dark background, in `meshcentral-data`, then add to the same domain:

```json
"title": "Your business name",
"titlePicture": "logo.png",
"loginPicture": "logo.png",
"nightMode": 1,
"newAccounts": false
```

`titlePicture` replaces the name in the header and `loginPicture` replaces it on the login page. `nightMode: 1` keeps everyone on the dark version, which a light logo needs. `newAccounts: false` stops strangers creating accounts; you then create each client's account yourself.

Clients also see "Add Device Group" and "MeshCmd" links by default. To hide them, edit the user in My Users and tick "No New Device Groups" and "No Tools", or run `meshctrl edituser --userid NAME --rights nonewgroups,notools`.

## Notes

Upgrades leave the folder alone. To remove the theme, delete those files and restart.

Not themed: the phone layout, the classic UI (`siteStyle` 1 or 2), and the pop-out terminal, sharing and chat pages.
Windows are translucent; people who turn on "reduce transparency" in their system settings get solid ones.
Remote desktops, terminals, device icons and power-state colours are deliberately left as they are.

To change it, edit `../tokens.json` or `theme.css`, then run `python3 ../build.py`. The build stops if any text colour falls below WCAG AA contrast.
