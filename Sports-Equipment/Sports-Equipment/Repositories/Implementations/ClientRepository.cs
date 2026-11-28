using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sports_Equipment.Data;
using Sports_Equipment.Entities;

namespace Sports_Equipment.Repositories.Implementations
{
    internal class ClientRepository : IClientRepository
    {
        private readonly DataContext _context;
        private readonly ILogger<ClientRepository> _logger;

        public ClientRepository(DataContext context, ILogger<ClientRepository> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void CreateClient(Client client)
        {
            ArgumentNullException.ThrowIfNull(client);

            try
            {
                _context.Clients.Add(client);
                _context.SaveChanges();

                // Запись об успехе создаётся только после SaveChanges.
                _logger.LogInformation(
                    "Клиент успешно добавлен. Id: {ClientId}; данные: {ClientData}",
                    client.Id,
                    JsonSerializer.Serialize(client));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при добавлении клиента.");
                throw;
            }
        }

        public void UpdateClient(Client client)
        {
            ArgumentNullException.ThrowIfNull(client);

            try
            {
                var existingClient = _context.Clients
                    .SingleOrDefault(item => item.Id == client.Id);

                if (existingClient is null)
                {
                    throw new KeyNotFoundException($"Клиент с идентификатором {client.Id} не найден.");
                }

                _context.Entry(existingClient).CurrentValues.SetValues(client);
                _context.SaveChanges();

                _logger.LogInformation(
                    "Клиент успешно изменён. Id: {ClientId}; данные: {ClientData}",
                    client.Id,
                    JsonSerializer.Serialize(client));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при изменении клиента с Id {ClientId}.", client.Id);
                throw;
            }
        }

        public void DeleteClient(int id)
        {
            try
            {
                var client = _context.Clients.SingleOrDefault(item => item.Id == id);
                if (client is null)
                {
                    throw new KeyNotFoundException($"Клиент с идентификатором {id} не найден.");
                }

                _context.Clients.Remove(client);
                _context.SaveChanges();

                _logger.LogInformation("Клиент успешно удалён. Id: {ClientId}.", id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при удалении клиента с Id {ClientId}.", id);
                throw;
            }
        }

        public Client ReadClientById(int id)
        {
            try
            {
                var client = _context.Clients
                    .AsNoTracking()
                    .SingleOrDefault(item => item.Id == id);

                if (client is null)
                {
                    throw new KeyNotFoundException($"Клиент с идентификатором {id} не найден.");
                }

                _logger.LogInformation("Клиент успешно получен. Id: {ClientId}.", id);
                return client;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении клиента с Id {ClientId}.", id);
                throw;
            }
        }

        public IEnumerable<Client> ReadClients()
        {
            try
            {
                var clients = _context.Clients
                    .AsNoTracking()
                    .OrderBy(client => client.Id)
                    .ToList();

                _logger.LogInformation("Список клиентов успешно получен. Количество записей: {Count}.", clients.Count);
                return clients;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка клиентов.");
                throw;
            }
        }
    }
}
