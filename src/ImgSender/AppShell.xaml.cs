using ImgSender.Pages;

namespace ImgSender;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute("send", typeof(SendPage));
	}
}
