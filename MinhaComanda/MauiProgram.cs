using Microsoft.Extensions.Logging;
using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Infrastructure;

namespace MinhaComanda
{
	public static class MauiProgram
	{
		public static MauiApp CreateMauiApp()
		{
			var builder = MauiApp.CreateBuilder();
			builder
				.UseMauiApp<App>()
				.ConfigureFonts(fonts =>
				{
					fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
					fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				});
			builder.Services.AddSingleton<ITabRepository, JsonTabRepository>();
			builder.Services.AddSingleton<TabService>();
			builder.Services.AddSingleton<GetDashboardReport>();
			builder.Services.AddSingleton<MainPage>();
			builder.Services.AddTransient<PrivacyPolicyPage>();
			builder.Services.AddSingleton<AppShell>();

#if DEBUG
			builder.Logging.AddDebug();
#endif

			return builder.Build();
		}
	}
}
