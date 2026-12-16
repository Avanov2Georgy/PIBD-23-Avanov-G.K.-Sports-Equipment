using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sports_Equipment.Entities
{
    [Table("Client")]
    public class Client
    {
        // Пустой конструктор используется Entity Framework Core при материализации сущностей.
        public Client() { }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }

        [Required]
        [MaxLength(255)]
        [DisplayName("ФИО")]
        public string FullName { get; private set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        [DisplayName("Телефон")]
        public string Phone { get; private set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        [DisplayName("Документ")]
        public string Document { get; private set; } = string.Empty;

        public static Client CreateEntity(int id, string fullName, string phone, string document)
        {
            return new Client
            {
                Id = id,
                FullName = fullName ?? string.Empty,
                Phone = phone ?? string.Empty,
                Document = document ?? string.Empty
            };
        }
    }
}
