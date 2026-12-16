using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sports_Equipment.Data;
using Sports_Equipment.Entities;
using Sports_Equipment.Services;

namespace Sports_Equipment.Repositories.Implementations
{
    internal class RentalRepository : IRentalRepository
    {
        private readonly DataContext _context;
        private readonly ILogger<RentalRepository> _logger;

        public RentalRepository(DataContext context, ILogger<RentalRepository> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void CreateRental(Rental rental)
        {
            ArgumentNullException.ThrowIfNull(rental);

            try
            {
                using var transaction = _context.Database.BeginTransaction();
                try
                {
                    // EF Core отслеживает RentalItems по навигационной коллекции Rental.
                    // В рамках одной транзакции сохраняются основная запись и строки связующей таблицы.
                    _context.Rentals.Add(rental);
                    _context.SaveChanges();
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }

                // Успех фиксируется только после успешного Commit.
                _logger.LogInformation(
                    "Выдача успешно оформлена. Id: {RentalId}; клиент: {ClientId}; тариф: {TariffId}; количество единиц инвентаря: {ItemCount}.",
                    rental.Id,
                    rental.ClientId,
                    rental.TariffId,
                    rental.RentalItems.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при оформлении выдачи инвентаря.");
                throw;
            }
        }

        public IEnumerable<Rental> ReadRentals()
        {
            try
            {
                var rentalEntities = _context.Rentals
                    .AsNoTracking()
                    .Include(rental => rental.Client)
                    .Include(rental => rental.Tariff)
                    .OrderByDescending(rental => rental.IssueDate)
                    .ToList();

                var rentals = rentalEntities
                    .Select(rental => Rental.CreateEntity(
                        rental.Id,
                        rental.ClientId,
                        rental.TariffId,
                        rental.IssueDate,
                        rental.ReturnDate,
                        rental.TotalCost,
                        rental.Client.FullName,
                        rental.Tariff.Name))
                    .ToList();

                _logger.LogInformation("Список выдач успешно получен. Количество записей: {Count}.", rentals.Count);
                return rentals;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка выдач.");
                throw;
            }
        }

        /// <summary>
        /// Возвращает выдачи вместе с клиентами, тарифами и строками RentalItem
        /// для построения отчетов. Сущности загружаются без отслеживания изменений.
        /// </summary>
        public IEnumerable<Rental> ReadRentalsForReports()
        {
            try
            {
                var rentals = _context.Rentals
                    .AsNoTracking()
                    .Include(rental => rental.Client)
                    .Include(rental => rental.Tariff)
                    .Include(rental => rental.RentalItems)
                        .ThenInclude(rentalItem => rentalItem.InventoryItem)
                    .OrderBy(rental => rental.IssueDate)
                    .ToList();

                _logger.LogInformation(
                    "Данные выдач для отчетов успешно получены. Количество выдач: {Count}.",
                    rentals.Count);
                return rentals;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении данных выдач для отчетов.");
                throw;
            }
        }

        public decimal ReturnRental(int id, DateTime returnDate)
        {
            try
            {
                decimal totalCost;
                int itemCount;
                int tariffId;

                using (var transaction = _context.Database.BeginTransaction())
                {
                    try
                    {
                        var rental = _context.Rentals
                            .Include(current => current.Tariff)
                            .Include(current => current.RentalItems)
                            .SingleOrDefault(current => current.Id == id);

                        if (rental is null)
                        {
                            throw new KeyNotFoundException($"Выдача с идентификатором {id} не найдена.");
                        }

                        if (rental.ReturnDate.HasValue)
                        {
                            throw new InvalidOperationException("Возврат по этой выдаче уже оформлен.");
                        }

                        itemCount = rental.RentalItems.Count;
                        tariffId = rental.TariffId;
                        totalCost = RentalCostCalculator.Calculate(
                            rental.Tariff,
                            rental.IssueDate,
                            returnDate);

                        rental.RegisterReturn(returnDate, totalCost);
                        _context.SaveChanges();
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }

                // Успешная запись в лог выполняется только после сохранения и Commit.
                _logger.LogInformation(
                    "Возврат успешно оформлен. Id выдачи: {RentalId}; дата возврата: {ReturnDate}; тариф: {TariffId}; количество единиц инвентаря: {ItemCount}; итоговая стоимость: {TotalCost}.",
                    id,
                    returnDate,
                    tariffId,
                    itemCount,
                    totalCost);

                return totalCost;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при оформлении возврата выдачи с Id {RentalId}.", id);
                throw;
            }
        }

        public void DeleteRental(int id)
        {
            try
            {
                using var transaction = _context.Database.BeginTransaction();
                try
                {
                    var rental = _context.Rentals.SingleOrDefault(current => current.Id == id);
                    if (rental is null)
                    {
                        throw new KeyNotFoundException($"Выдача с идентификатором {id} не найдена.");
                    }

                    // Сначала удаляются записи связующей таблицы, затем сама выдача.
                    var rentalItems = _context.RentalItems
                        .Where(item => item.RentalId == id)
                        .ToList();

                    _context.RentalItems.RemoveRange(rentalItems);
                    _context.Rentals.Remove(rental);
                    _context.SaveChanges();
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }

                _logger.LogInformation("Выдача и связанные с ней записи успешно удалены. Id: {RentalId}.", id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при удалении выдачи с Id {RentalId}.", id);
                throw;
            }
        }
    }
}
