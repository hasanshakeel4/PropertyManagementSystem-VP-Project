using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models
{
    public class Property
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Project")]
        public int ProjectId { get; set; }

        [ForeignKey("ProjectId")]
        public Project? Project { get; set; }

        [Display(Name = "Sub Project")]
        public int? SubProjectId { get; set; }

        [ForeignKey("SubProjectId")]
        public SubProject? SubProject { get; set; }

        [Required]
        [Display(Name = "Plot Number")]
        [StringLength(50)]
        public string PlotNumber { get; set; }

        [Required]
        [Display(Name = "Street")]
        [StringLength(100)]
        public string Street { get; set; }

        [Required]
        [Display(Name = "Block")]
        [StringLength(50)]
        public string Block { get; set; }

        [Required]
        [Display(Name = "Plot Type")]
        public string PlotType { get; set; }

        [Required]
        [Display(Name = "Property Type")]
        public string PropertyType { get; set; }

        [Required]
        [Display(Name = "Size")]
        [StringLength(50)]
        public string Size { get; set; }

        [Required]
        [Display(Name = "Status")]
        public string Status { get; set; } = "Vacant";

        [Display(Name = "Dealer")]
        [StringLength(100)]
        public string? Dealer { get; set; }

        [Display(Name = "Additional Info")]
        [StringLength(1000)]
        public string? AdditionalInfo { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}