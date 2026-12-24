namespace MinhaComanda
{
	public partial class AppShell : Shell
	{
		public AppShell(MainPage mainPage)
		{
			InitializeComponent();
			Routing.RegisterRoute(nameof(PrivacyPolicyPage), typeof(PrivacyPolicyPage));
			MainShellContent.Content = mainPage;
		}
	}
}
