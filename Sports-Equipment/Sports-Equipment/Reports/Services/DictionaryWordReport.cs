using System.Globalization;
using Microsoft.Extensions.Logging;
using Sports_Equipment.Entities;
using Sports_Equipment.Entities.Enums;
using Sports_Equipment.Repositories;
using Sports_Equipment.Reports.Builders;

namespace Sports_Equipment.Reports.Services
{
    /// <summary>
    /// Формирует Word-отчет с выбранными справочниками.
    /// </summary>
    public sealed class DictionaryWordReport
    {
        private readonly IClientRepository _clientRepository;
        private readonly ITariffRepository _tariffRepository;
        private readonly IInventoryItemRepository _inventoryRepository;
        private readonly ILogger<DictionaryWordReport> _logger;

        public DictionaryWordReport(
            IClientRepository clientRepository,
            ITariffRepository tariffRepository,
            IInventoryItemRepository inventoryRepository,
            ILogger<DictionaryWordReport> logger)
        {
            _clientRepository = clientRepository ?? throw new ArgumentNullException(nameof(clientRepository));
            _tariffRepository = tariffRepository ?? throw new ArgumentNullException(nameof(tariffRepository));
            _inventoryRepository = inventoryRepository ?? throw new ArgumentNullException(nameof(inventoryRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Generate(
            string filePath,
            bool includeClients,
            bool includeTariffs,
            bool includeInventory)
        {
            try
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
                if (!includeClients && !includeTariffs && !includeInventory)
                {
                    throw new InvalidOperationException("Выберите хотя бы один справочник для выгрузки.");
                }

                WordBuilder.Build(filePath, builder =>
                {
                    builder.AddTitle("Справочники пункта проката спортинвентаря");
                    builder.AddText($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}");

                    if (includeClients)
                    {
                        var clients = _clientRepository.ReadClients()
                            .OrderBy(client => client.Id)
                            .ToList();

                        builder.AddHeading("Справочник «Клиенты»");
                        builder.AddTable(
                            new[] { "ID", "ФИО", "Телефон", "Документ" },
                            clients.Select(client => new[]
                            {
                                client.Id.ToString(CultureInfo.InvariantCulture),
                                client.FullName,
                                client.Phone,
                                client.Document
                            }),
                            new[] { 650, 3100, 1800, 1800 });
                    }

                    if (includeTariffs)
                    {
                        var tariffs = _tariffRepository.ReadTariffs()
                            .OrderBy(tariff => tariff.Id)
                            .ToList();

                        builder.AddHeading("Справочник «Тарифы»");
                        builder.AddTable(
                            new[] { "ID", "Название тарифа", "Цена" },
                            tariffs.Select(tariff => new[]
                            {
                                tariff.Id.ToString(CultureInfo.InvariantCulture),
                                tariff.Name,
                                tariff.Price.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽"
                            }),
                            new[] { 800, 3900, 1800 });
                    }

                    if (includeInventory)
                    {
                        var inventory = _inventoryRepository.ReadInventoryItems()
                            .OrderBy(item => item.Id)
                            .ToList();

                        builder.AddHeading("Справочник «Инвентарь»");
                        builder.AddTable(
                            new[] { "ID", "Название", "Тип", "Размер", "Техническое состояние" },
                            inventory.Select(item => new[]
                            {
                                item.Id.ToString(CultureInfo.InvariantCulture),
                                item.Name,
                                GetInventoryTypeName(item.Type),
                                item.Size,
                                GetInventoryConditionName(item.Condition)
                            }),
                            new[] { 550, 2100, 1400, 1000, 3000 });
                    }
                });

                // Запись об успехе выполняется только после создания и закрытия DOCX-файла.
                _logger.LogInformation(
                    "Отчет Word успешно сформирован. Клиенты: {IncludeClients}; тарифы: {IncludeTariffs}; инвентарь: {IncludeInventory}; путь: {FilePath}.",
                    includeClients,
                    includeTariffs,
                    includeInventory,
                    filePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Ошибка при формировании Word-отчета. Клиенты: {IncludeClients}; тарифы: {IncludeTariffs}; инвентарь: {IncludeInventory}; путь: {FilePath}.",
                    includeClients,
                    includeTariffs,
                    includeInventory,
                    filePath);
                throw;
            }
        }

        private static string GetInventoryTypeName(InventoryType type)
        {
            return type switch
            {
                InventoryType.Skis => "Лыжи",
                InventoryType.Snowboard => "Сноуборд",
                InventoryType.Bicycle => "Велосипед",
                _ => "Не указан"
            };
        }

        private static string GetInventoryConditionName(InventoryCondition condition)
        {
            var parts = new List<string>();
            if ((condition & InventoryCondition.Good) == InventoryCondition.Good)
                parts.Add("Хорошее");
            if ((condition & InventoryCondition.NeedsRepair) == InventoryCondition.NeedsRepair)
                parts.Add("Требует ремонта");
            if ((condition & InventoryCondition.Broken) == InventoryCondition.Broken)
                parts.Add("Сломано");

            return parts.Count == 0 ? "Не указано" : string.Join(", ", parts);
        }
    }
}
