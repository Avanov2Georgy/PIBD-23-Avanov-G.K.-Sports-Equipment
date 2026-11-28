using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Serilog;
using Sports_Equipment.Data;
using Sports_Equipment.Forms;
using Sports_Equipment.Repositories;
using Sports_Equipment.Repositories.Implementations;
using Sports_Equipment.Reports.Services;
using Unity;
using Unity.Lifetime;

namespace Sports_Equipment
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            var loggerFactory = CreateLoggerFactory();
            using var container = CreateContainer(loggerFactory);
            var applicationLogger = loggerFactory.CreateLogger("Application");

            try
            {
                Application.Run(container.Resolve<MainForm>());
                applicationLogger.LogInformation("Приложение завершило работу.");
            }
            catch (Exception ex)
            {
                applicationLogger.LogCritical(ex, "Критическая ошибка приложения.");
                MessageBox.Show(
                    ex.Message,
                    "Ошибка приложения",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static UnityContainer CreateContainer(ILoggerFactory loggerFactory)
        {
            var container = new UnityContainer();

            // Контекст и репозитории регистрируются в IoC-контейнере.
            container.RegisterType<DataContext>(new TransientLifetimeManager());
            container.RegisterType<IClientRepository, ClientRepository>(new TransientLifetimeManager());
            container.RegisterType<ITariffRepository, TariffRepository>(new TransientLifetimeManager());
            container.RegisterType<IInventoryItemRepository, InventoryItemRepository>(new TransientLifetimeManager());
            container.RegisterType<IRentalRepository, RentalRepository>(new TransientLifetimeManager());

            // Сервисы отчетов и формы отчетов также создаются через IoC-контейнер.
            container.RegisterType<DictionaryWordReport>(new TransientLifetimeManager());
            container.RegisterType<InventoryOperationsExcelReport>(new TransientLifetimeManager());
            container.RegisterType<DailyRentalPdfReport>(new TransientLifetimeManager());
            container.RegisterType<DictionaryWordReportForm>(new TransientLifetimeManager());
            container.RegisterType<InventoryOperationsExcelReportForm>(new TransientLifetimeManager());
            container.RegisterType<DailyRentalPdfReportForm>(new TransientLifetimeManager());

            // ILogger<T> создаётся через общий LoggerFactory.
            container.RegisterInstance<ILoggerFactory>(loggerFactory);
            container.RegisterType(typeof(ILogger<>), typeof(Logger<>), new TransientLifetimeManager());

            return container;
        }

        private static ILoggerFactory CreateLoggerFactory()
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .Build();

            var serilogLogger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .CreateLogger();

            return LoggerFactory.Create(loggingBuilder =>
                loggingBuilder.AddSerilog(serilogLogger, dispose: true));
        }
    }
}
