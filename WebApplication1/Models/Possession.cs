using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    public class Possession
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int AllotmentId { get; set; }

        [ForeignKey("AllotmentId")]
        public Allotment? Allotment { get; set; }

        [Display(Name = "Possession Date")]
        public DateTime PossessionDate { get; set; } = DateTime.Now;
    }
}