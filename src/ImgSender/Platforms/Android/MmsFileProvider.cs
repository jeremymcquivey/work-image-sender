using Android.App;
using Android.Content;

namespace ImgSender.Platforms.Android;

/// <summary>Lets the system's MMS service read an outgoing message from the app's private cache.</summary>
[ContentProvider(["${applicationId}.mms"], Name = "app.imgsender.MmsFileProvider", Exported = false, GrantUriPermissions = true)]
[MetaData("android.support.FILE_PROVIDER_PATHS", Resource = "@xml/mms_paths")]
public class MmsFileProvider : AndroidX.Core.Content.FileProvider;
