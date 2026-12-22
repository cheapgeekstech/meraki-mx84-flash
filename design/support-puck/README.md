# Support hand-off for the puck

`CgtSupport.exe` is a small window the puck's Support tab opens. The client says what's wrong and asks for a chat or a screen session. The request goes through the MeshCentral agent already on that PC, so the client never signs in and no password or key is stored.

## Connect it to the puck

1. Put `CgtSupport.exe` and `CgtSupport.ini` together on the client PC.
2. In `CgtSupport.ini`, set `server=` to your MeshCentral host name. Requests are then never sent through another provider's agent.
3. Point the Support tab's buttons at:

   ```
   CgtSupport.exe --chat
   CgtSupport.exe --screen
   ```

If the puck has its own text box, pass the text and send at once:

```
CgtSupport.exe --chat --name "Jane" --message "Printer is offline" --send
```

If the puck is written in C#, you can use `src/SupportHandoff.cs` directly and draw your own tab.

## What you see

An open MeshCentral page shows a notification starting with `[CHAT]` or `[SCREEN]`, and a question-mark badge on the device.

- **Chat:** open the device and press Chat. It opens in the client's web browser.
- **Screen:** open the device's Desktop tab and connect. The request clears itself.
- **Dismiss** a chat request once you've answered it (click the badge). The client's window then says a technician has seen it.

To hear about requests when MeshCentral isn't open, turn on help request notifications for the device group in your account. This needs email or messaging set up on the server.

## Asking permission before viewing a screen

MeshCentral decides this, not the puck. In a device group's settings, under User Consent, you can turn on a notice, a prompt the client must accept, or a bar shown while you're connected. A prompt also applies to maintenance when nobody is there to accept it.

## Build it yourself

Double-click `build.cmd`. It uses the compiler built into Windows. The program is not signed, so Windows may warn the first time it runs.
