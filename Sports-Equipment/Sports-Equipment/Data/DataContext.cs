using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Sports_Equipment.Entities;

namespace Sports_Equipment.Data
{
    /// <summary>
    /// Контекст базы данных приложения пункта проката спортинвентаря.
    /// </summary>
    public class DataContext : DbContext
    {
        public DbSet<Client> Clients => Set<Client>();
        public DbSet<Tariff> Tariffs => Set<Tariff>();
        public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
        public DbSet<Rental> Rentals => Set<Rental>();
        public DbSet<RentalItem> RentalItems => Set<RentalItem>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (optionsBuilder.IsConfigured)
            {
                return;
            }

            var settingsPath = FindAppSettingsPath();
            var settingsDirectory = Path.GetDirectoryName(settingsPath) ?? AppContext.BaseDirectory;
            var configuration = new ConfigurationBuilder()
                .SetBasePath(settingsDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .Build();

            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "В appsettings.json не задана строка подключения DefaultConnection.");
            }

            optionsBuilder.UseNpgsql(connectionString);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Client>(entity =>
            {
                entity.ToTable("Client");
                entity.HasKey(client => client.Id);
                entity.Property(client => client.Id).ValueGeneratedOnAdd();
                entity.Property(client => client.FullName).HasMaxLength(255).IsRequired();
                entity.Property(client => client.Phone).HasMaxLength(50).IsRequired();
                entity.Property(client => client.Document).HasMaxLength(100).IsRequired();
            });

            modelBuilder.Entity<Tariff>(entity =>
            {
                entity.ToTable("Tariff");
                entity.HasKey(tariff => tariff.Id);
                entity.Property(tariff => tariff.Id).ValueGeneratedOnAdd();
                entity.Property(tariff => tariff.Name).HasMaxLength(100).IsRequired();
                entity.Property(tariff => tariff.Price).HasColumnType("numeric(10,2)").IsRequired();
            });

            modelBuilder.Entity<InventoryItem>(entity =>
            {
                entity.ToTable("InventoryItem");
                entity.HasKey(item => item.Id);
                entity.Property(item => item.Id).ValueGeneratedOnAdd();
                entity.Property(item => item.Name).HasMaxLength(100).IsRequired();
                entity.Property(item => item.Type).HasColumnType("integer").IsRequired();
                entity.Property(item => item.Size).HasMaxLength(20).IsRequired();
                entity.Property(item => item.Condition).HasColumnType("integer").IsRequired();
            });

            modelBuilder.Entity<Rental>(entity =>
            {
                entity.ToTable("Rental");
                entity.HasKey(rental => rental.Id);
                entity.Property(rental => rental.Id).ValueGeneratedOnAdd();
                entity.Property(rental => rental.IssueDate)
                    .HasColumnType("timestamp without time zone")
                    .IsRequired();
                entity.Property(rental => rental.ReturnDate)
                    .HasColumnType("timestamp without time zone");
                entity.Property(rental => rental.TotalCost)
                    .HasColumnType("numeric(10,2)")
                    .IsRequired();

                entity.HasOne(rental => rental.Client)
                    .WithMany()
                    .HasForeignKey(rental => rental.ClientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(rental => rental.Tariff)
                    .WithMany()
                    .HasForeignKey(rental => rental.TariffId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Свойства предназначены только для отображения в таблице формы.
                entity.Ignore(rental => rental.ClientName);
                entity.Ignore(rental => rental.TariffName);
            });

            modelBuilder.Entity<RentalItem>(entity =>
            {
                entity.ToTable("RentalItem");
                entity.HasKey(rentalItem => rentalItem.Id);
                entity.Property(rentalItem => rentalItem.Id).ValueGeneratedOnAdd();

                entity.HasOne(rentalItem => rentalItem.Rental)
                    .WithMany(rental => rental.RentalItems)
                    .HasForeignKey(rentalItem => rentalItem.RentalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(rentalItem => rentalItem.InventoryItem)
                    .WithMany()
                    .HasForeignKey(rentalItem => rentalItem.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static string FindAppSettingsPath()
        {
            var searchRoots = new[]
            {
                AppContext.BaseDirectory,
                Directory.GetCurrentDirectory()
            };

            foreach (var root in searchRoots)
            {
                var directCandidate = Path.Combine(root, "Sports-Equipment", "appsettings.json");
                if (File.Exists(directCandidate))
                {
                    return directCandidate;
                }

                var directory = new DirectoryInfo(root);
                while (directory is not null)
                {
                    var candidate = Path.Combine(directory.FullName, "appsettings.json");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }

                    directory = directory.Parent;
                }
            }

            throw new FileNotFoundException(
                "Не найден файл appsettings.json. Убедитесь, что он находится в проекте и копируется в каталог приложения.");
        }
    }
}
