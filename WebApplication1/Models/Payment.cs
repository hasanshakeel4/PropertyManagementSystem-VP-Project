using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    public class Payment
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public Customer? Customer { get; set; }

        [Required]
        public int PaymentScheduleId { get; set; }

        [ForeignKey("PaymentScheduleId")]
        public PaymentSchedule? PaymentSchedule { get; set; }

        [Required]
        [Display(Name = "Amount Paid")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountPaid { get; set; }

        [Display(Name = "Payment Date")]
        public DateTime PaymentDate { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Bank Name")]
        [StringLength(100)]
        public string BankName { get; set; }

        [Display(Name = "Transaction ID")]
        [StringLength(100)]
        public string TransactionId { get; set; }

        [Required]
        [Display(Name = "Paid By")]
        [StringLength(100)]
        public string PaidBy { get; set; }

        
    }
}