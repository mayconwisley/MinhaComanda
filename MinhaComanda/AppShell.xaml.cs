namespace MinhaComanda
{
	public partial class AppShell : Shell
	{
		public AppShell(MainPage mainPage)
		{
			InitializeComponent();
			((ShellContent)Items[0]).Content = mainPage;
		}
	}
}
