using Android.App;
using Android.Content;
using Android.Provider;
using ImgSender.Services;

namespace ImgSender.Platforms.Android;

/// <summary>
/// Uses the system picker, which grants access to just the picked number, so the app
/// doesn't need permission to read contacts.
/// </summary>
public sealed class ContactPicker : IContactPicker
{
    private const int RequestCode = 4201;
    private static TaskCompletionSource<global::Android.Net.Uri?>? _pending;

    public async Task<PickedContact?> PickAsync()
    {
        var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("The app isn't open.");

        _pending?.TrySetResult(null);
        var pending = _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        activity.StartActivityForResult(
            new Intent(Intent.ActionPick, ContactsContract.CommonDataKinds.Phone.ContentUri), RequestCode);

        return await pending.Task is { } uri ? Read(uri) : null;
    }

    /// <summary>Called by MainActivity with every activity result.</summary>
    internal static void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode == RequestCode)
            _pending?.TrySetResult(resultCode == Result.Ok ? data?.Data : null);
    }

    private static PickedContact? Read(global::Android.Net.Uri uri)
    {
        // ContactsContract columns: DISPLAY_NAME, Phone.NUMBER, Phone.NORMALIZED_NUMBER.
        using var cursor = Platform.AppContext.ContentResolver!.Query(uri, ["display_name", "data1", "data4"], null, null, null);
        if (cursor is null || !cursor.MoveToFirst())
            return null;

        var number = cursor.GetString(2) is { Length: > 0 } normalized ? normalized : cursor.GetString(1);
        return new(cursor.GetString(0) ?? "", number ?? "");
    }
}
