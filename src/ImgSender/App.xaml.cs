using ImgSender.Pages;

namespace ImgSender;

public partial class App : Application
{
	private bool _landed;

	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		// Once per launch: not when coming back to the app while it's still in memory.
		if (_landed)
			return new Window(new AppShell());

		_landed = true;
		var window = new Window();
		window.Page = new LandingPage(() => window.Page = new AppShell());
		return window;
	}
}
