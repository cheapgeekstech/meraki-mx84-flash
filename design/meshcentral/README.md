# Bridge theme for MeshCentral

Tested on MeshCentral 1.3.2, desktop Modern UI and login page, in light and dark mode.

1. Copy `meshcentral-web` into the folder that contains `node_modules` (for example `/opt/meshcentral/meshcentral-web`). If you already have that folder, merge into it: only `public/styles/custom.css` and `public/fonts/` are used.
2. In `meshcentral-data/config.json`, set the Modern UI for the domain: `"domains": { "": { "siteStyle": 3 } }`.
3. Restart MeshCentral, then hard-refresh the browser.

Upgrades leave the folder alone. To remove the theme, delete those files and restart.

Not themed: the phone layout, the classic UI (`siteStyle` 1 or 2), and the pop-out terminal, sharing and chat pages.
Remote desktops, terminals, device icons and power-state colours are deliberately left as they are.

To change it, edit `../tokens.json` or `theme.css`, then run `python3 ../build.py`. The build stops if any text colour falls below WCAG AA contrast.
