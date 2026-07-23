using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class Customer
    {
        public int Id { get; set; }

        [Display(Name = "BT No")]
        [ValidateNever]
        public string BtNo { get; set; }

        [Required]
        [Display(Name = "Full Name")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Full Name must be between 2 and 50 characters.")]
        public string Name { get; set; }

        [Required]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required]
        [Display(Name = "Phone Number")]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "Phone number must be exactly 11 digits.")]
        public string PhoneNumber { get; set; }

        [Required]
        [Display(Name = "CNIC")]
        [RegularExpression(@"^\d{13}$", ErrorMessage = "CNIC must be exactly 13 digits (no dashes).")]
        public string CNIC { get; set; }

        [Required]
        [Display(Name = "Project")]
        public string Project { get; set; }

        [Required]
        [Display(Name = "Sub Project")]
        [StringLength(50, MinimumLength = 1, ErrorMessage = "Sub Project must be between 1 and 50 characters.")]
        public string SubProject { get; set; }

        [Required]
        [Display(Name = "Size")]
        [StringLength(50, ErrorMessage = "Size must be under 50 characters.")]
        public string Size { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}