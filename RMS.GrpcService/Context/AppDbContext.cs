using Microsoft.EntityFrameworkCore;
using RMS.Utility.Models;
using RMS.Utility.Models.Commitee;
using RMS.Utility.Models.Inquiry;
using RMS.Utility.Models.Panics;

namespace RMS.GrpcService.Context
{
	public class AppDbContext : DbContext
	{
		public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			optionsBuilder.UseSnakeCaseNamingConvention();
			optionsBuilder.EnableSensitiveDataLogging();
			optionsBuilder.UseLazyLoadingProxies();
			base.OnConfiguring(optionsBuilder);
		}

		public virtual DbSet<User> Users { get; set; } = null!;
		public virtual DbSet<OtpTracker> OtpTrackers { get; set; } = null!;
		public virtual DbSet<Residence> Residences { get; set; } = default!;
		public virtual DbSet<ResidenceDoc> ResidenceDocs { get; set; } = default!;
		public virtual DbSet<Building> Buildings { get; set; } = default!;
		public virtual DbSet<Unit> Units { get; set; } = default!;
		public virtual DbSet<UnitDoc> UnitDocs { get; set; } = default!;
		public virtual DbSet<Tenant> AddTenants { get; set; } = default!;
		public virtual DbSet<Facility> Facilitys { get; set; } = default!;
		public virtual DbSet<ResidenceFacility> ResidenceFacilities { get; set; } = default!;
		public virtual DbSet<Management> Managements { get; set; } = default!;
		public virtual DbSet<ManagementDoc> ManagementDocs { get; set; } = default!;
		public virtual DbSet<Technician> Technicians { get; set; } = default!;
		public virtual DbSet<TechnicianDocs> TechnicianDocs { get; set; } = default!;
		public virtual DbSet<Accounts> Accounts { get; set; } = default!;
		public virtual DbSet<DocBanner> DocBanners { get; set; } = default!;
		public virtual DbSet<DocBannerDocs> DocBannerDocs { get; set; } = default!;
		public virtual DbSet<Complaint> Complaints { get; set; } = default!;
		public virtual DbSet<ComplaintDocs> ComplaintDocs { get; set; } = default!;
		public virtual DbSet<Announcement> Announcements { get; set; } = default!;
		public virtual DbSet<AnnouncementDocs> AnnouncementDocs { get; set; } = default!;
		public virtual DbSet<Visitor> Visitors { get; set; } = default!;
		public virtual DbSet<FacilityBooking> FacilityBookings { get; set; } = default!;		
		public virtual DbSet<SerProvider> SerProviders { get; set; } = default!;
		public virtual DbSet<Checkpoint> Checkpoints { get; set; } = default!;
		public virtual DbSet<Slot> Slots { get; set; } = default!;
		public virtual DbSet<Inquiry> Inquirys { get; set; } = default!;
		public virtual DbSet<Commitee> Commitees { get; set; } = default!;
		public virtual DbSet<Panic> Panics { get; set; } = default!;
		public virtual DbSet<GuardCheckpoint> GuardCheckpoints { get; set; } = default!;
		public virtual DbSet<Parking> Parkings { get; set; } = default!;
		public virtual DbSet<UnitParking> UnitParkings { get; set; } = default!;
    }
}
