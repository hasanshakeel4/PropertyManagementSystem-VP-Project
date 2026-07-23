using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers { get; set; }

    public DbSet<Project> Projects { get; set; }

    public DbSet<SubProject> SubProjects { get; set; }

    public DbSet<Property> Properties { get; set; }

    public DbSet<Allotment> Allotments { get; set; }

    public DbSet<Dealer> Dealers { get; set; }

    public DbSet<Possession> Possessions { get; set; }

    public DbSet<PaymentSchedule> PaymentSchedules { get; set; }

    public DbSet<Payment> Payments { get; set; }

    public DbSet<Ndc> Ndcs { get; set; }

    public DbSet<TransferPaymentPlan> TransferPaymentPlans { get; set; }

    public DbSet<Transfer> Transfers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PaymentSchedule>()
            .HasOne(s => s.Project)
            .WithMany()
            .HasForeignKey(s => s.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PaymentSchedule>()
            .HasOne(s => s.SubProject)
            .WithMany()
            .HasForeignKey(s => s.SubProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>()
    .HasOne(p => p.Customer)
    .WithMany()
    .HasForeignKey(p => p.CustomerId)
    .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.PaymentSchedule)
            .WithMany()
            .HasForeignKey(p => p.PaymentScheduleId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Ndc>()
    .HasOne(n => n.Customer)
    .WithMany()
    .HasForeignKey(n => n.CustomerId)
    .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Transfer>()
            .HasOne(t => t.Customer)
            .WithMany()
            .HasForeignKey(t => t.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Transfer>()
            .HasOne(t => t.TransferPaymentPlan)
            .WithMany()
            .HasForeignKey(t => t.TransferPaymentPlanId)
            .OnDelete(DeleteBehavior.Restrict);
    }




}
