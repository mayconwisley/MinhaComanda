namespace MinhaComanda
{
	public partial class AppShell : Shell
	{
		public AppShell(MainPage mainPage)
		{
			InitializeComponent();
			var shellContent = Items[0].Items[0].Items[0];
			shellContent.Content = mainPage;
		}
	}
}
