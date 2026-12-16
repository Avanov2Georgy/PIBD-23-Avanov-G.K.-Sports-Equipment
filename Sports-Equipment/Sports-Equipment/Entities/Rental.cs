using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sports_Equipment.Entities
{
    [Table("Rental")]
    public class Rental
    {
        // Пустой конструктор используется Entity Framework Core при материализации сущностей.
        public Rental() { }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }

        [Required]
        public int ClientId { get; private set; }

        [Browsable(false)]
        [ForeignKey(nameof(ClientId))]
        public Client Client { get; private set; } = null!;

        [Required]
        public int TariffId { get; private set; }

        [Browsable(false)]
        [ForeignKey(nameof(TariffId))]
        public Tariff Tariff { get; private set; } = null!;

        [Required]
        [Column(TypeName = "timestamp without time zone")]
        [DisplayName("Дата выдачи")]
        public DateTime IssueDate { get; private set; }

        [Column(TypeName = "timestamp without time zone")]
        [DisplayName("Дата возврата")]
        public DateTime? ReturnDate { get; private set; }

        [Required]
        [Column(TypeName = "numeric(10,2)")]
        [DisplayName("Стоимость")]
        public decimal TotalCost { get; private set; }

        // Свойства используются только для отображения данных в таблице формы.
        [NotMapped]
        [DisplayName("Клиент")]
        public string ClientName { get; private set; } = string.Empty;

        [NotMapped]
        [DisplayName("Тариф")]
        public string TariffName { get; private set; } = string.Empty;

        // Промежуточная сущность существующей связи многие-ко-многим.
        public List<RentalItem> RentalItems { get; private set; } = new();

        public static Rental CreateEntity(
            int id,
            int clientId,
            int tariffId,
            DateTime issueDate,
            DateTime? returnDate,
            decimal totalCost,
            string clientName = "",
            string tariffName = "")
        {
            return new Rental
            {
                Id = id,
                ClientId = clientId,
                TariffId = tariffId,
                IssueDate = issueDate,
                ReturnDate = returnDate,
                TotalCost = totalCost,
                ClientName = clientName ?? string.Empty,
                TariffName = tariffName ?? string.Empty
            };
        }

        public void SetRentalItems(List<RentalItem> items)
        {
            RentalItems = items ?? new List<RentalItem>();
        }

        /// <summary>
        /// Фиксирует возврат инвентаря и итоговую стоимость проката.
        /// Свойства и состав сущности БД не меняются.
        /// </summary>
        public void RegisterReturn(DateTime returnDate, decimal totalCost)
        {
            if (ReturnDate.HasValue)
            {
                throw new InvalidOperationException("Для этой выдачи возврат уже оформлен.");
            }

            if (returnDate <= IssueDate)
            {
                throw new InvalidOperationException("Дата и время возврата должны быть позже даты и времени выдачи.");
            }

            if (totalCost < 0)
            {
                throw new InvalidOperationException("Стоимость проката не может быть отрицательной.");
            }

            ReturnDate = returnDate;
            TotalCost = totalCost;
        }
    }
}
