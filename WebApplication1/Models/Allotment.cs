using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    public class Allotment
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public Customer? Customer { get; set; }

        [Required]
        public int PropertyId { get; set; }

        [ForeignKey("PropertyId")]
        public Property? Property { get; set; }

        [Display(Name = "Allotment Date")]
        public DateTime AllotmentDate { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Applied By")]
        [StringLength(100)]
        public string AppliedBy { get; set; }

        [Required]
        [Display(Name = "Relation")]
        [StringLength(100)]
        public string Relation { get; set; }

        [Display(Name = "Attachment")]
        [StringLength(300)]
        public string? AttachmentPath { get; set; }
    }
}