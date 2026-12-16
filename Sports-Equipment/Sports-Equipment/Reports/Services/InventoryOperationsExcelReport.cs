using System.Globalization;
using Microsoft.Extensions.Logging;
using Sports_Equipment.Entities;
using Sports_Equipment.Entities.Enums;
using Sports_Equipment.Repositories;
using Sports_Equipment.Reports.Builders;
using Sports_Equipment.Reports.Models;

namespace Sports_Equipment.Reports.Services
{
    /// <summary>
    /// Формирует единый Excel-журнал движения инвентаря за период.
    /// События «Выдача» и «Возврат» берутся из существующей операции Rental;
    /// состав инвентаря читается из связующей сущности RentalItem.
    /// </summary>
    public sealed class InventoryOperationsExcelReport
    {
        private readonly IRentalRepository _rentalRepository;
        private readonly ILogger<InventoryOperationsExcelReport> _logger;

        public InventoryOperationsExcelReport(
            IRentalRepository rentalRepository,
            ILogger<InventoryOperationsExcelReport> logger)
        {
            _rentalRepository = rentalRepository ?? throw new ArgumentNullException(nameof(rentalRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Generate(string filePath, string directoryName, DateTime dateFrom, DateTime dateTo)
        {
            try
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
                ArgumentException.ThrowIfNullOrWhiteSpace(directoryName);
                if (!string.Equals(directoryName, "Инвентарь", StringComparison.Ordinal))
                {
                    throw new ArgumentException("Для этого отчета доступен справочник «Инвентарь».", nameof(directoryName));
                }

                if (dateFrom.Date > dateTo.Date)
                {
                    throw new ArgumentException("Начальная дата периода не может быть позже конечной даты.");
                }

                var rentalRecords = _rentalRepository.ReadRentalsForReports().ToList();

                var operations = rentalRecords
                    .SelectMany(CreateOperationRows)
                    .Where(operation => operation.OperationDate.Date >= dateFrom.Date
                        && operation.OperationDate.Date <= dateTo.Date)
                    .OrderBy(operation => operation.OperationDate)
                    .ThenBy(operation => operation.OperationName)
                    .ThenBy(operation => operation.RentalId)
                    .Select(operation => operation)
                    .ToList();

                // Группировка по виду события формирует сводную таблицу отчета.
                var summaryRows = operations
                    .GroupBy(operation => operation.OperationName)
                    .Select(group => new
                    {
                        OperationName = group.Key,
                        OperationCount = group.Count(),
                        InventoryQuantity = group.Sum(item => item.IssuedQuantity + item.ReturnedQuantity),
                        Revenue = group.Sum(item => item.TotalCost ?? 0m)
                    })
                    .OrderBy(item => item.OperationName)
                    .ToList();

                var totalIssued = operations.Sum(operation => operation.IssuedQuantity);
                var totalReturned = operations.Sum(operation => operation.ReturnedQuantity);
                var totalRevenue = operations.Sum(operation => operation.TotalCost ?? 0m);

                using var builder = new ExcelBuilder();
                builder.Create(filePath, "Движение инвентаря");
                builder.SetColumnWidths(new double[] { 19, 14, 12, 21, 24, 34, 14, 16, 17 });
                builder.AddTitle("Отчет о движении спортивного инвентаря");
                builder.AddText($"Справочник: {directoryName}. Период: {dateFrom:dd.MM.yyyy} — {dateTo:dd.MM.yyyy}.");
                builder.AddText("В отчете отдельно отражены события выдачи инвентаря и его возврата.");

                builder.AddSectionHeading("Сводка по видам операций");
                builder.AddTable(
                    new[] { "Операция", "Количество событий", "Количество единиц инвентаря", "Выручка, ₽" },
                    summaryRows.Select(item => (IReadOnlyList<object?>)new object?[]
                    {
                        item.OperationName,
                        item.OperationCount,
                        item.InventoryQuantity,
                        item.Revenue
                    }));

                builder.AddSectionHeading("Детализация операций");
                var detailRows = operations
                    .Select(operation => (IReadOnlyList<object?>)new object?[]
                    {
                        operation.OperationDate.ToString("dd.MM.yyyy HH:mm", CultureInfo.GetCultureInfo("ru-RU")),
                        operation.OperationName,
                        operation.RentalId,
                        operation.ClientName,
                        operation.TariffName,
                        operation.InventoryNames,
                        operation.IssuedQuantity,
                        operation.ReturnedQuantity,
                        operation.TotalCost
                    })
                    .ToList();

                var totalRow = new object?[]
                {
                    "Итого", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
                    totalIssued, totalReturned, totalRevenue
                };

                builder.AddTable(
                    new[]
                    {
                        "Дата и время", "Операция", "№ выдачи", "Клиент", "Тариф", "Инвентарь",
                        "Выдано, шт.", "Возвращено, шт.", "Стоимость, ₽"
                    },
                    detailRows,
                    totalRow);
                builder.Save();

                // Лог успеха записывается только после полного сохранения XLSX-книги.
                _logger.LogInformation(
                    "Отчет Excel успешно сформирован. Справочник: {DirectoryName}; период: {DateFrom} — {DateTo}; количество событий: {OperationCount}; выдано: {Issued}; возвращено: {Returned}; выручка: {Revenue}; путь: {FilePath}.",
                    directoryName,
                    dateFrom.Date,
                    dateTo.Date,
                    operations.Count,
                    totalIssued,
                    totalReturned,
                    totalRevenue,
                    filePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Ошибка при формировании Excel-отчета по справочнику {DirectoryName} за период {DateFrom} — {DateTo}. Путь: {FilePath}.",
                    directoryName,
                    dateFrom,
                    dateTo,
                    filePath);
                throw;
            }
        }

        private static IEnumerable<RentalOperationReportRow> CreateOperationRows(Rental rental)
        {
            var inventoryNames = rental.RentalItems
                .Select(item => item.InventoryItem is null
                    ? $"Инвентарь №{item.InventoryItemId}"
                    : $"{GetInventoryTypeName(item.InventoryItem.Type)}: {item.InventoryItem.Name} ({item.InventoryItem.Size})")
                .OrderBy(name => name)
                .ToList();

            var inventoryCount = rental.RentalItems.Count;
            var clientName = rental.Client?.FullName ?? "Неизвестный клиент";
            var tariffName = rental.Tariff?.Name ?? "Неизвестный тариф";
            var inventoryText = inventoryNames.Count == 0 ? "Состав не указан" : string.Join("; ", inventoryNames);

            yield return new RentalOperationReportRow(
                rental.IssueDate,
                "Выдача",
                rental.Id,
                clientName,
                tariffName,
                inventoryText,
                inventoryCount,
                0,
                null);

            if (rental.ReturnDate.HasValue)
            {
                yield return new RentalOperationReportRow(
                    rental.ReturnDate.Value,
                    "Возврат",
                    rental.Id,
                    clientName,
                    tariffName,
                    inventoryText,
                    0,
                    inventoryCount,
                    rental.TotalCost);
            }
        }

        private static string GetInventoryTypeName(InventoryType type)
        {
            return type switch
            {
                InventoryType.Skis => "Лыжи",
                InventoryType.Snowboard => "Сноуборд",
                InventoryType.Bicycle => "Велосипед",
                _ => "Инвентарь"
            };
        }
    }
}
