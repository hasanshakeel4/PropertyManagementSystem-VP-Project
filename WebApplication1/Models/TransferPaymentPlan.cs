using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    public class TransferPaymentPlan
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Transfer Type")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Transfer Type must be between 2 and 100 characters.")]
        public string TransferType { get; set; }

        [Required]
        [Display(Name = "Fee (PKR)")]
        [Range(0, double.MaxValue, ErrorMessage = "Fee must be a positive number.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Fee { get; set; }

        [Display(Name = "Description")]
        [StringLength(250, ErrorMessage = "Description must be under 250 characters.")]
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}