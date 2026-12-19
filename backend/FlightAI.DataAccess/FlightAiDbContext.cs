using FlightAI.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace FlightAI.DataAccess;

public sealed class FlightAiDbContext(DbContextOptions<FlightAiDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ApplicationUser> ApplicationUsers => Set<ApplicationUser>();
    public DbSet<SyntheticCustomer> SyntheticCustomers => Set<SyntheticCustomer>();
    public DbSet<DemoCustomerLink> DemoCustomerLinks => Set<DemoCustomerLink>();
    public DbSet<FlightOffer> FlightOffers => Set<FlightOffer>();
    public DbSet<DemoFlight> DemoFlights => Set<DemoFlight>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationLeg> ReservationLegs => Set<ReservationLeg>();
    public DbSet<SyntheticPurchase> SyntheticPurchases => Set<SyntheticPurchase>();
    public DbSet<CampaignDefinition> CampaignDefinitions => Set<CampaignDefinition>();
    public DbSet<ReservationCampaign> ReservationCampaigns => Set<ReservationCampaign>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<CampaignDefinition>(campaign =>
        {
            campaign.HasKey(x => x.Id);
            campaign.Property(x => x.Id).HasMaxLength(100);
            campaign.Property(x => x.Name).HasMaxLength(200);
            campaign.Property(x => x.Condition).HasMaxLength(20);
            campaign.Property(x => x.Airline).HasMaxLength(100);
            campaign.ToTable(t => { t.HasCheckConstraint("CK_Campaign_Percent", "\"Percent\" BETWEEN 1 AND 100"); t.HasCheckConstraint("CK_Campaign_Segment", "\"Segment\" BETWEEN 0 AND 3"); });
            campaign.HasData(
                new CampaignDefinition { Id = "economy10", Name = "Ekonomi uçuşlarına özel indirim", Segment = 0, Percent = 10, Condition = "economy", Active = true },
                new CampaignDefinition { Id = "direct8", Name = "Direkt uçuşlara özel indirim", Segment = 1, Percent = 8, Condition = "direct", Active = true },
                new CampaignDefinition { Id = "business10", Name = "Business uçuşlarına özel indirim", Segment = 2, Percent = 10, Condition = "business", Active = true },
                new CampaignDefinition { Id = "frequent8", Name = "Sık seyahat edenlere indirim", Segment = 3, Percent = 8, Condition = "all", Active = true });
        });
        modelBuilder.Entity<ReservationCampaign>(snapshot =>
        {
            snapshot.HasKey(x => new { x.ReservationId, x.CampaignId });
            snapshot.Property(x => x.CampaignId).HasMaxLength(100);
            snapshot.Property(x => x.Name).HasMaxLength(200);
            snapshot.HasOne<Reservation>().WithMany().HasForeignKey(x => x.ReservationId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ApplicationUser>(user =>
        {
            user.ToTable("ApplicationUsers");
            user.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            user.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            user.Property(x => x.ManagedAirline).HasMaxLength(100);
            user.HasIndex(x => x.NormalizedEmail).IsUnique();
        });
        modelBuilder.Entity<SyntheticPurchase>(purchase =>
        {
            purchase.HasKey(x => x.Id);
            purchase.Property(x => x.Id).ValueGeneratedNever();
            purchase.HasOne(x => x.SyntheticCustomer).WithMany()
                .HasForeignKey(x => x.SyntheticCustomerId).OnDelete(DeleteBehavior.Restrict);
            purchase.HasOne(x => x.FlightOffer).WithMany()
                .HasForeignKey(x => x.FlightOfferId).OnDelete(DeleteBehavior.Restrict);
            purchase.HasIndex(x => new { x.SyntheticCustomerId, x.PurchaseDate });
        });
        modelBuilder.Entity<FlightOffer>(offer =>
        {
            // Keep the identifier assigned by the source rather than generating one.
            offer.HasKey(x => x.Id);
            offer.Property(x => x.Id).ValueGeneratedNever();
            offer.HasIndex(x => new { x.OriginCity, x.DestinationCity, x.DaysLeft });
            offer.ToTable(table =>
            {
                table.HasCheckConstraint("CK_FlightOffers_Id_NotEmpty", "length(trim(\"Id\")) > 0");
                table.HasCheckConstraint("CK_FlightOffers_DataSource", "\"DataSource\" IN ('original', 'synthetic')");
            });
        });
        modelBuilder.Entity<Reservation>(reservation =>
        {
            reservation.Property(x => x.PassengerFirstName).HasMaxLength(100);
            reservation.Property(x => x.PassengerLastName).HasMaxLength(100);
            reservation.Property(x => x.PassengerGender).HasMaxLength(30);
            reservation.Property(x => x.PassengerPhone).HasMaxLength(30);
            reservation.Property(x => x.SeatNumber).HasMaxLength(3);
            reservation.Property(x => x.ContactEmail).HasMaxLength(256);
            reservation.HasOne(x => x.ApplicationUser).WithMany()
                .HasForeignKey(x => x.ApplicationUserId).OnDelete(DeleteBehavior.Restrict);
            reservation.HasOne(x => x.DemoFlight).WithMany()
                .HasForeignKey(x => x.DemoFlightId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ReservationLeg>(leg =>
        {
            leg.HasOne(x => x.Reservation).WithMany().HasForeignKey(x => x.ReservationId).OnDelete(DeleteBehavior.Cascade);
            leg.HasOne(x => x.DemoFlight).WithMany().HasForeignKey(x => x.DemoFlightId).OnDelete(DeleteBehavior.Restrict);
            leg.HasIndex(x => new { x.ReservationId, x.Direction }).IsUnique();
            leg.HasIndex(x => new { x.DemoFlightId, x.SeatNumber });
            leg.Property(x => x.SeatNumber).HasMaxLength(3);
            leg.ToTable(table => table.HasCheckConstraint("CK_ReservationLegs_Direction", "\"Direction\" IN (0, 1)"));
        });
        modelBuilder.Entity<DemoFlight>(flight =>
        {
            flight.HasIndex(x => new { x.FlightOfferId, x.DepartureDate }).IsUnique();
            flight.HasOne(x => x.FlightOffer).WithMany()
                .HasForeignKey(x => x.FlightOfferId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<DemoCustomerLink>(link =>
        {
            link.HasKey(x => x.ApplicationUserId);
            link.HasOne(x => x.ApplicationUser).WithOne(x => x.DemoCustomerLink)
                .HasForeignKey<DemoCustomerLink>(x => x.ApplicationUserId).OnDelete(DeleteBehavior.Cascade);
            link.HasOne(x => x.SyntheticCustomer).WithMany(x => x.DemoCustomerLinks)
                .HasForeignKey(x => x.SyntheticCustomerId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
