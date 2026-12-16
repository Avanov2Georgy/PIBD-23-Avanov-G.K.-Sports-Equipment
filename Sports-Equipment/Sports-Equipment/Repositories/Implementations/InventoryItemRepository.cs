using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sports_Equipment.Data;
using Sports_Equipment.Entities;

namespace Sports_Equipment.Repositories.Implementations
{
    internal class InventoryItemRepository : IInventoryItemRepository
    {
        private readonly DataContext _context;
        private readonly ILogger<InventoryItemRepository> _logger;

        public InventoryItemRepository(DataContext context, ILogger<InventoryItemRepository> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void CreateInventoryItem(InventoryItem item)
        {
            ArgumentNullException.ThrowIfNull(item);

            try
            {
                _context.InventoryItems.Add(item);
                _context.SaveChanges();

                _logger.LogInformation(
                    "Инвентарь успешно добавлен. Id: {InventoryItemId}; данные: {InventoryItemData}",
                    item.Id,
                    JsonSerializer.Serialize(item));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при добавлении инвентаря.");
                throw;
            }
        }

        public void UpdateInventoryItem(InventoryItem item)
        {
            ArgumentNullException.ThrowIfNull(item);

            try
            {
                var existingItem = _context.InventoryItems
                    .SingleOrDefault(current => current.Id == item.Id);

                if (existingItem is null)
                {
                    throw new KeyNotFoundException($"Инвентарь с идентификатором {item.Id} не найден.");
                }

                _context.Entry(existingItem).CurrentValues.SetValues(item);
                _context.SaveChanges();

                _logger.LogInformation(
                    "Инвентарь успешно изменён. Id: {InventoryItemId}; данные: {InventoryItemData}",
                    item.Id,
                    JsonSerializer.Serialize(item));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при изменении инвентаря с Id {InventoryItemId}.", item.Id);
                throw;
            }
        }

        public void DeleteInventoryItem(int id)
        {
            try
            {
                var item = _context.InventoryItems.SingleOrDefault(current => current.Id == id);
                if (item is null)
                {
                    throw new KeyNotFoundException($"Инвентарь с идентификатором {id} не найден.");
                }

                _context.InventoryItems.Remove(item);
                _context.SaveChanges();

                _logger.LogInformation("Инвентарь успешно удалён. Id: {InventoryItemId}.", id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при удалении инвентаря с Id {InventoryItemId}.", id);
                throw;
            }
        }

        public InventoryItem ReadInventoryItemById(int id)
        {
            try
            {
                var item = _context.InventoryItems
                    .AsNoTracking()
                    .SingleOrDefault(current => current.Id == id);

                if (item is null)
                {
                    throw new KeyNotFoundException($"Инвентарь с идентификатором {id} не найден.");
                }

                _logger.LogInformation("Инвентарь успешно получен. Id: {InventoryItemId}.", id);
                return item;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении инвентаря с Id {InventoryItemId}.", id);
                throw;
            }
        }

        public IEnumerable<InventoryItem> ReadInventoryItems()
        {
            try
            {
                var items = _context.InventoryItems
                    .AsNoTracking()
                    .OrderBy(item => item.Id)
                    .ToList();

                _logger.LogInformation("Список инвентаря успешно получен. Количество записей: {Count}.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка инвентаря.");
                throw;
            }
        }
    }
}
