using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sports_Equipment.Entities.Enums;

namespace Sports_Equipment.Entities
{
    [Table("InventoryItem")]
    public class InventoryItem
    {
        // Пустой конструктор используется Entity Framework Core при материализации сущностей.
        public InventoryItem() { }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }

        [Required]
        [MaxLength(100)]
        [DisplayName("Название")]
        public string Name { get; private set; } = string.Empty;

        [Required]
        [Column(TypeName = "integer")]
        [DisplayName("Тип")]
        public InventoryType Type { get; private set; }

        [Required]
        [MaxLength(20)]
        [DisplayName("Размер")]
        public string Size { get; private set; } = string.Empty;

        [Required]
        [Column(TypeName = "integer")]
        [DisplayName("Состояние")]
        public InventoryCondition Condition { get; private set; }

        public static InventoryItem CreateEntity(
            int id,
            string name,
            InventoryType type,
            string size,
            InventoryCondition condition)
        {
            return new InventoryItem
            {
                Id = id,
                Name = name ?? string.Empty,
                Type = type,
                Size = size ?? string.Empty,
                Condition = condition
            };
        }
    }
}
