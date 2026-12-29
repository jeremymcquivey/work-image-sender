using System.Text;
using Android.App;
using Android.Content;
using Android.Telephony;
using AndroidX.Core.Content;
using ImgSender.Core.Contacts;
using ImgSender.Core.Messaging;
using ImgSender.Core.Photos;
using ImgSender.Services;

namespace ImgSender.Platforms.Android;

/// <summary>
/// Sends picture messages from the phone's own number, without opening a messaging app.
/// Android also records them in the default messaging app, where replies arrive.
/// </summary>
public sealed class MmsSender(IPhotoResizer resizer) : PerRecipientSender
{
    private const int FallbackMaxMessageSize = 300 * 1024;
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    protected override async Task SendOneAsync(Coworker recipient, string text, string photoPath)
    {
        var permission = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.Sms>);
        if (permission != PermissionStatus.Granted)
            throw new InvalidOperationException("Image Sender needs the SMS permission. Allow it in Android's app settings.");

        var context = Platform.AppContext;
        var sms = (SmsManager?)context.GetSystemService(Java.Lang.Class.FromType(typeof(SmsManager)))
            ?? throw new InvalidOperationException("This device can't send text messages.");

        var limit = sms.CarrierConfigValues?.GetInt(SmsManager.MmsConfigMaxMessageSize, 0) ?? 0;
        if (limit <= 0)
            limit = FallbackMaxMessageSize;
        var photoLimit = limit - MmsPdu.Overhead - Encoding.UTF8.GetByteCount(text);

        var id = Guid.NewGuid().ToString("N");
        var file = Path.Combine(FileSystem.CacheDirectory, "mms", id + ".pdu");
        await Task.Run(() =>
        {
            var jpeg = JpegFitter.Fit(photoLimit, (edge, quality) => resizer.Resize(photoPath, edge, quality));
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, MmsPdu.Encode(recipient.PhoneNumber, text, jpeg, id));
        });

        var action = $"{context.PackageName}.MMS_SENT.{id}";
        using var receiver = new SentReceiver();
        ContextCompat.RegisterReceiver(context, receiver, new IntentFilter(action), ContextCompat.ReceiverNotExported);
        try
        {
            var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(
                context, context.PackageName + ".mms", new Java.IO.File(file))!;

            // Mutable so Android can attach the HTTP status when the carrier refuses the message.
            var sent = PendingIntent.GetBroadcast(
                context, 0, new Intent(action).SetPackage(context.PackageName),
                PendingIntentFlags.OneShot | PendingIntentFlags.Mutable);

            sms.SendMultimediaMessage(context, uri, null, null, sent);
            await receiver.Result.WaitAsync(Timeout);
        }
        catch (TimeoutException)
        {
            throw new InvalidOperationException(
                "No confirmation from the carrier. It may still go through, so check your messaging app before retrying.");
        }
        finally
        {
            context.UnregisterReceiver(receiver);
            File.Delete(file);
        }
    }

    private sealed class SentReceiver : BroadcastReceiver
    {
        private readonly TaskCompletionSource _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Result => _result.Task;

        public override void OnReceive(Context? context, Intent? intent)
        {
            var code = (int)ResultCode;
            if (code == (int)global::Android.App.Result.Ok)
            {
                _result.TrySetResult();
                return;
            }

            var http = intent?.GetIntExtra(SmsManager.ExtraMmsHttpStatus, 0) ?? 0;
            _result.TrySetException(new InvalidOperationException(Describe(code, http)));
        }

        // Codes are SmsManager.MMS_ERROR_*.
        private static string Describe(int code, int http) => code switch
        {
            2 or 7 => "The phone's carrier (APN) settings don't allow picture messages.",
            3 or 5 => "Couldn't reach the carrier. Check your signal.",
            4 => $"The carrier refused the message (HTTP {http}).",
            6 => "The carrier is busy. Try again.",
            8 => "Picture messages need mobile data. Turn it on and try again.",
            _ => $"The message wasn't sent (error {code}).",
        };
    }
}
