using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sports_Equipment.Data;
using Sports_Equipment.Entities;

namespace Sports_Equipment.Repositories.Implementations
{
    internal class TariffRepository : ITariffRepository
    {
        private readonly DataContext _context;
        private readonly ILogger<TariffRepository> _logger;

        public TariffRepository(DataContext context, ILogger<TariffRepository> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void CreateTariff(Tariff tariff)
        {
            ArgumentNullException.ThrowIfNull(tariff);

            try
            {
                _context.Tariffs.Add(tariff);
                _context.SaveChanges();

                _logger.LogInformation(
                    "Тариф успешно добавлен. Id: {TariffId}; данные: {TariffData}",
                    tariff.Id,
                    JsonSerializer.Serialize(tariff));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при добавлении тарифа.");
                throw;
            }
        }

        public void UpdateTariff(Tariff tariff)
        {
            ArgumentNullException.ThrowIfNull(tariff);

            try
            {
                var existingTariff = _context.Tariffs
                    .SingleOrDefault(item => item.Id == tariff.Id);

                if (existingTariff is null)
                {
                    throw new KeyNotFoundException($"Тариф с идентификатором {tariff.Id} не найден.");
                }

                _context.Entry(existingTariff).CurrentValues.SetValues(tariff);
                _context.SaveChanges();

                _logger.LogInformation(
                    "Тариф успешно изменён. Id: {TariffId}; данные: {TariffData}",
                    tariff.Id,
                    JsonSerializer.Serialize(tariff));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при изменении тарифа с Id {TariffId}.", tariff.Id);
                throw;
            }
        }

        public void DeleteTariff(int id)
        {
            try
            {
                var tariff = _context.Tariffs.SingleOrDefault(item => item.Id == id);
                if (tariff is null)
                {
                    throw new KeyNotFoundException($"Тариф с идентификатором {id} не найден.");
                }

                _context.Tariffs.Remove(tariff);
                _context.SaveChanges();

                _logger.LogInformation("Тариф успешно удалён. Id: {TariffId}.", id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при удалении тарифа с Id {TariffId}.", id);
                throw;
            }
        }

        public Tariff ReadTariffById(int id)
        {
            try
            {
                var tariff = _context.Tariffs
                    .AsNoTracking()
                    .SingleOrDefault(item => item.Id == id);

                if (tariff is null)
                {
                    throw new KeyNotFoundException($"Тариф с идентификатором {id} не найден.");
                }

                _logger.LogInformation("Тариф успешно получен. Id: {TariffId}.", id);
                return tariff;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении тарифа с Id {TariffId}.", id);
                throw;
            }
        }

        public IEnumerable<Tariff> ReadTariffs()
        {
            try
            {
                var tariffs = _context.Tariffs
                    .AsNoTracking()
                    .OrderBy(tariff => tariff.Id)
                    .ToList();

                _logger.LogInformation("Список тарифов успешно получен. Количество записей: {Count}.", tariffs.Count);
                return tariffs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка тарифов.");
                throw;
            }
        }
    }
}
