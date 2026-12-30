using Microsoft.Extensions.DependencyInjection;

namespace MinhaComanda
{
	public partial class App : Application
	{
		private readonly AppShell _shell;

		public App(IServiceProvider services)
		{
			InitializeComponent();
			// As páginas usam recursos globais definidos em App.xaml.
			_shell = services.GetRequiredService<AppShell>();
		}

		protected override Window CreateWindow(IActivationState? activationState)
		{
			return new Window(_shell);
		}
	}
}
