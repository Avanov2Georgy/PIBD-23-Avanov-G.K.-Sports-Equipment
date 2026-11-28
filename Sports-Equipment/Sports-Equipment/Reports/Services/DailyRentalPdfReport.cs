using Microsoft.Extensions.Logging;
using Sports_Equipment.Entities.Enums;
using Sports_Equipment.Repositories;
using Sports_Equipment.Reports.Builders;
using Sports_Equipment.Reports.Models;

namespace Sports_Equipment.Reports.Services
{
    /// <summary>
    /// Создает PDF-отчет с круговой диаграммой количества выданного инвентаря по типам за день.
    /// </summary>
    public sealed class DailyRentalPdfReport
    {
        private readonly IRentalRepository _rentalRepository;
        private readonly ILogger<DailyRentalPdfReport> _logger;

        public DailyRentalPdfReport(
            IRentalRepository rentalRepository,
            ILogger<DailyRentalPdfReport> logger)
        {
            _rentalRepository = rentalRepository ?? throw new ArgumentNullException(nameof(rentalRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Generate(string filePath, DateTime reportDate)
        {
            try
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
                var targetDate = reportDate.Date;

                var distribution = _rentalRepository.ReadRentalsForReports()
                    .Where(rental => rental.IssueDate.Date == targetDate)
                    .SelectMany(rental => rental.RentalItems)
                    .Where(rentalItem => rentalItem.InventoryItem is not null)
                    .GroupBy(rentalItem => rentalItem.InventoryItem.Type)
                    .Select(group => new PieChartItem(GetInventoryTypeName(group.Key), group.Count()))
                    .OrderByDescending(item => item.Value)
                    .ToList();

                var totalQuantity = distribution.Sum(item => item.Value);

                var builder = new PdfBuilder();
                builder.AddTitle("Распределение выданного спортинвентаря");
                builder.AddText($"Дата операции: {targetDate:dd.MM.yyyy}");
                builder.AddText($"Показатель: количество единиц инвентаря, выданных клиентам за выбранную дату. Всего: {totalQuantity} шт.");

                if (distribution.Count == 0)
                {
                    builder.AddText("За выбранную дату выдач инвентаря не зарегистрировано. Диаграмма не построена, поскольку отсутствуют данные для распределения.");
                }
                else
                {
                    builder.AddPieChart(distribution);
                }

                builder.Save(filePath);

                // Записываем успешное формирование только после сохранения PDF-файла.
                _logger.LogInformation(
                    "PDF-отчет успешно сформирован. Дата: {ReportDate}; количество типов инвентаря: {TypeCount}; количество единиц: {TotalQuantity}; путь: {FilePath}.",
                    targetDate,
                    distribution.Count,
                    totalQuantity,
                    filePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при формировании PDF-отчета за дату {ReportDate}. Путь: {FilePath}.", reportDate.Date, filePath);
                throw;
            }
        }

        private static string GetInventoryTypeName(InventoryType type)
        {
            return type switch
            {
                InventoryType.Skis => "Лыжи",
                InventoryType.Snowboard => "Сноуборды",
                InventoryType.Bicycle => "Велосипеды",
                _ => "Не указан"
            };
        }
    }
}
