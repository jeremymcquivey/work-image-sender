# Image Sender

Take work photos and text them to coworkers without the photos landing in the phone's gallery or cloud backup.

- **Camera**: take one or more photos, then Send.
- **Photos**: tap a photo to see it full screen, where you can pinch to zoom and drag to pan. Hold to select photos to send, pin or delete. Emptying the folder deletes everything except pinned photos.
- **Coworkers**: your short list of who to send to. Add people from the phone's contacts or type them in. Names and numbers are copied, so if a contact changes, edit or re-add them here.

Photos live in the app's private storage. Uninstalling the app or clearing its data deletes them, along with the coworker list.

## Put it on the phone

1. On the phone, turn on Developer options (Settings > About phone > Software information, tap Build number 7 times), then turn on USB debugging. If that's blocked, turn off Auto Blocker under Settings > Security and privacy.
2. Plug the phone in and accept the debugging prompt.
3. Run:

   ```
   dotnet build src/ImgSender -c Release -t:Install
   ```

Use Release for daily use, since it starts faster and runs without the PC. For debugging, open `ImgSender.slnx` in Visual Studio and press F5.

## How sending works

Each coworker gets their own messages, not a group text. Each photo is its own MMS, shrunk to fit the carrier's size limit, and the RO# and description go with the first one. If something fails, Retry sends only what's missing.

Messages go out from the phone's own number, so Android also records them in the default messaging app, and replies arrive there.

## Switching to Google Voice or something else

Everything that sends goes through `IMessageSender` (in `src/ImgSender.Core/Messaging`). To switch:

1. Write a class that implements it. For Google Voice, set `PicksRecipients` to true and open Android's share screen for the Voice app with the photos and text.
2. Register it in place of `MmsSender` in `src/ImgSender/MauiProgram.cs`.

The send page hides the coworker list when `PicksRecipients` is true.

## Tests

```
dotnet test tests/ImgSender.Core.Tests
```
