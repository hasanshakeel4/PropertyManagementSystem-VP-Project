using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    public class PaymentSchedule
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int ProjectId { get; set; }

        [ForeignKey("ProjectId")]
        public Project? Project { get; set; }

        [Required]
        public int SubProjectId { get; set; }

        [ForeignKey("SubProjectId")]
        public SubProject? SubProject { get; set; }

        [Required]
        [StringLength(50)]
        public string Size { get; set; }

        [Required]
        [Display(Name = "Schedule Name")]
        [StringLength(100)]
        public string ScheduleName { get; set; }

        [Required]
        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; }

        [Required]
        [Display(Name = "Valid Date")]
        public DateTime ValidDate { get; set; }

        [Required]
        [Display(Name = "Amount (PKR)")]
        [Range(0, double.MaxValue, ErrorMessage = "Amount must be a positive number.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Display(Name = "Plan Type")]
        [StringLength(20)]
        public string PlanType { get; set; } = "Quarterly";
    }
}