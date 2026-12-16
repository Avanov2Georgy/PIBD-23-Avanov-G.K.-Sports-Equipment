using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sports_Equipment.Entities
{
    [Table("RentalItem")]
    public class RentalItem
    {
        // Пустой конструктор используется Entity Framework Core при материализации сущностей.
        public RentalItem() { }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }

        [Required]
        public int RentalId { get; private set; }

        [Browsable(false)]
        [ForeignKey(nameof(RentalId))]
        public Rental Rental { get; private set; } = null!;

        [Required]
        public int InventoryItemId { get; private set; }

        [Browsable(false)]
        [ForeignKey(nameof(InventoryItemId))]
        public InventoryItem InventoryItem { get; private set; } = null!;

        public static RentalItem CreateEntity(int id, int rentalId, int inventoryItemId)
        {
            return new RentalItem
            {
                Id = id,
                RentalId = rentalId,
                InventoryItemId = inventoryItemId
            };
        }
    }
}
