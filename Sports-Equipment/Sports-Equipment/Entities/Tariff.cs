using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sports_Equipment.Entities
{
    [Table("Tariff")]
    public class Tariff
    {
        // Пустой конструктор используется Entity Framework Core при материализации сущностей.
        public Tariff() { }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }

        [Required]
        [MaxLength(100)]
        [DisplayName("Название")]
        public string Name { get; private set; } = string.Empty;

        [Required]
        [Column(TypeName = "numeric(10,2)")]
        [DisplayName("Цена")]
        public decimal Price { get; private set; }

        public static Tariff CreateEntity(int id, string name, decimal price)
        {
            return new Tariff
            {
                Id = id,
                Name = name ?? string.Empty,
                Price = price
            };
        }
    }
}
