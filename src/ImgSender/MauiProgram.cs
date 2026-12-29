using CommunityToolkit.Maui;
using ImgSender.Core.Contacts;
using ImgSender.Core.Messaging;
using ImgSender.Core.Photos;
using ImgSender.Pages;
using ImgSender.Services;
using Microsoft.Extensions.Logging;

namespace ImgSender;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkitCamera()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// AppDataDirectory is private to the app: Amazon Photos and the gallery can't see it.
		var data = FileSystem.AppDataDirectory;
		builder.Services.AddSingleton(_ => new PhotoStore(Path.Combine(data, "photos")));
		builder.Services.AddSingleton(_ => new CoworkerStore(Path.Combine(data, "coworkers.json")));
		builder.Services.AddSingleton<Draft>();

#if ANDROID
		builder.Services.AddSingleton<IPhotoResizer, Platforms.Android.PhotoResizer>();
		builder.Services.AddSingleton<IContactPicker, Platforms.Android.ContactPicker>();

		// How messages go out. To switch to Google Voice, register its IMessageSender here instead.
		builder.Services.AddSingleton<IMessageSender, Platforms.Android.MmsSender>();
#endif

		builder.Services.AddTransient<CameraPage>();
		builder.Services.AddTransient<PhotosPage>();
		builder.Services.AddTransient<CoworkersPage>();
		builder.Services.AddTransient<SendPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
