using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    public class Transfer
    {
        public int Id { get; set; }

        [Required]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        [ValidateNever]
        public Customer? Customer { get; set; }

        [Required]
        public int TransferPaymentPlanId { get; set; }

        [ForeignKey("TransferPaymentPlanId")]
        [ValidateNever]
        public TransferPaymentPlan? TransferPaymentPlan { get; set; }

        // Snapshot of the type name / fee at time of transfer, so history
        // stays accurate even if the master Transfer Payment Plan changes later.
        [Required]
        [Display(Name = "Transfer Type")]
        [StringLength(100)]
        [ValidateNever]
        public string TransferType { get; set; }

        [Display(Name = "Fee (PKR)")]
        [Column(TypeName = "decimal(18,2)")]
        [ValidateNever]
        public decimal Fee { get; set; }

        [Required]
        [Display(Name = "BT No")]
        [StringLength(50)]
        public string BtNo { get; set; }

        [Required]
        [Display(Name = "New Owner Name")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 50 characters.")]
        public string NewOwnerName { get; set; }

        [Required]
        [Display(Name = "New Owner CNIC")]
        [RegularExpression(@"^\d{13}$", ErrorMessage = "CNIC must be exactly 13 digits (no dashes).")]
        public string NewOwnerCNIC { get; set; }

        [Required]
        [Display(Name = "New Owner Address")]
        [StringLength(250, ErrorMessage = "Address must be under 250 characters.")]
        public string NewOwnerAddress { get; set; }

        [Display(Name = "New Owner Photo")]
        [ValidateNever]
        public string? NewOwnerPhotoPath { get; set; }

        [Display(Name = "Transfer Date")]
        public DateTime TransferDate { get; set; } = DateTime.Now;

        [Display(Name = "Is Paid")]
        public bool IsPaid { get; set; } = false;

        [Display(Name = "Payment Date")]
        public DateTime? PaymentDate { get; set; }

        [Display(Name = "Bank Name")]
        [StringLength(50)]
        public string? BankName { get; set; }

        [Display(Name = "Transaction ID")]
        [StringLength(50)]
        public string? TransactionId { get; set; }

        [Display(Name = "Paid By")]
        [StringLength(50)]
        public string? PaidBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}