using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using BookingService.Models;
using BookingService.Models.Models;

namespace BookingService.DAL;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // ===================== DBSETS =====================

    public virtual DbSet<AppUser> AppUsers { get; set; }
    public virtual DbSet<Booking> Bookings { get; set; }
    public virtual DbSet<BookingHistory> BookingHistories { get; set; }
    public virtual DbSet<Category> Categories { get; set; }
    public virtual DbSet<ChatMessage> ChatMessages { get; set; }
    public virtual DbSet<BookingAudit> BookingAudits { get; set; }
    public virtual DbSet<Complaint> Complaints { get; set; }
    public virtual DbSet<ContactMessage> ContactMessages { get; set; }
    public virtual DbSet<CouponMaster> CouponMasters { get; set; }
    public virtual DbSet<FraudDetection> FraudDetections { get; set; }
    public virtual DbSet<Invoice> Invoices { get; set; }
    public virtual DbSet<Notify> Notifies { get; set; }
    public virtual DbSet<Otpverification> Otpverifications { get; set; }
    public virtual DbSet<Payment> Payments { get; set; }
    public virtual DbSet<ProviderAttendance> ProviderAttendances { get; set; }
    public virtual DbSet<ProviderAvailability> ProviderAvailabilities { get; set; }
    public virtual DbSet<ProviderLiveLocation> ProviderLiveLocations { get; set; }
    public virtual DbSet<ProviderLocationHistory> ProviderLocationHistories { get; set; }
    public virtual DbSet<ProviderProfile> ProviderProfiles { get; set; }
    public virtual DbSet<RevenuePrediction> RevenuePredictions { get; set; }
    public virtual DbSet<Review> Reviews { get; set; }
    public virtual DbSet<Service> Services { get; set; }
    public virtual DbSet<ServiceHistory> ServiceHistories { get; set; }
    public virtual DbSet<Wishlist> Wishlists { get; set; }

    // 👇 ADDED FROM YOUR FIRST CODE
    public virtual DbSet<ProviderCategory> ProviderCategories { get; set; }
    public virtual DbSet<ProviderService> ProviderServices { get; set; }

    public virtual DbSet<UserLiveLocation> UserLiveLocations { get; set; }

    // ===================== CONFIG =====================

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    { }

    // ===================== MODEL BUILDING =====================

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ================= YOUR EXISTING FULL MAPPING =================

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__AppUsers__1788CC4CDD5BFB30");

            entity.HasIndex(e => e.Email, "UQ__AppUsers__A9D105340DEB81D9").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(255);
            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.IsBlocked).HasDefaultValue(false);
            entity.Property(e => e.LastLogin).HasColumnType("datetime");
            entity.Property(e => e.Otpverified)
                .HasDefaultValue(false)
                .HasColumnName("OTPVerified");
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.PhoneNumber).HasMaxLength(15);
            entity.Property(e => e.ProfileImage).HasMaxLength(255);
            entity.Property(e => e.Role).HasMaxLength(20);
            entity.Property(e => e.Status).HasMaxLength(20);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(e => e.BookingId).HasName("PK__Booking__73951AED2B2F3D55");

            entity.ToTable("Booking");

            entity.Property(e => e.BookingAddress).HasMaxLength(255);
            entity.Property(e => e.BookingDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            // Store enum as string in database but expose as BookingStatus? in model
            entity.Property(e => e.BookingStatus)
                .HasMaxLength(50)
                .HasConversion<string?>();
            entity.Property(e => e.IsOtpverified)
                .HasDefaultValue(false)
                .HasColumnName("IsOTPVerified");
            entity.Property(e => e.Otpcode)
                .HasMaxLength(10)
                .HasColumnName("OTPCode");
            entity.Property(e => e.ServiceDate).HasColumnType("datetime");
            entity.Property(e => e.ServiceTime).HasMaxLength(20);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Provider).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK__Booking__Provide__40F9A68C");

            entity.HasOne(d => d.Service).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.ServiceId)
                .HasConstraintName("FK__Booking__Service__41EDCAC5");

            entity.HasOne(d => d.User).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Booking__UserId__40058253");
        });

        modelBuilder.Entity<BookingHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId).HasName("PK__BookingH__4D7B4ABDDC016061");

            entity.ToTable("BookingHistory");

            entity.Property(e => e.Remarks).HasMaxLength(500);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.UpdatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Booking).WithMany(p => p.BookingHistories)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK__BookingHi__Booki__6FB49575");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("PK__Category__19093A0B71AE8ED7");

            entity.ToTable("Category");

            entity.Property(e => e.CategoryImage).HasMaxLength(255);
            entity.Property(e => e.CategoryName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(e => e.MessageId).HasName("PK__ChatMess__C87C0C9C7076A560");

            entity.ToTable("ChatMessage");

            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.MessageText).HasMaxLength(1000);
            entity.Property(e => e.SentDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Booking).WithMany(p => p.ChatMessages)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK__ChatMessa__Booki__55F4C372");

            entity.HasOne(d => d.Receiver).WithMany(p => p.ChatMessageReceivers)
                .HasForeignKey(d => d.ReceiverId)
                .HasConstraintName("FK__ChatMessa__Recei__55009F39");

            entity.HasOne(d => d.Sender).WithMany(p => p.ChatMessageSenders)
                .HasForeignKey(d => d.SenderId)
                .HasConstraintName("FK__ChatMessa__Sende__540C7B00");
        });

        modelBuilder.Entity<Complaint>(entity =>
        {
            entity.HasKey(e => e.ComplaintId).HasName("PK__Complain__740D898F2657B067");

            entity.ToTable("Complaint");

            entity.Property(e => e.ComplaintDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ComplaintStatus).HasMaxLength(50);
            entity.Property(e => e.ComplaintText).HasMaxLength(1000);

            entity.HasOne(d => d.Booking).WithMany(p => p.Complaints)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK__Complaint__Booki__503BEA1C");

            entity.HasOne(d => d.User).WithMany(p => p.Complaints)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Complaint__UserI__4F47C5E3");
        });

        modelBuilder.Entity<ContactMessage>(entity =>
        {
            entity.HasKey(e => e.ContactId).HasName("PK__ContactM__5C66259B72B27196");

            entity.ToTable("ContactMessage");

            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.Subject).HasMaxLength(200);
        });

        modelBuilder.Entity<CouponMaster>(entity =>
        {
            entity.HasKey(e => e.CouponId).HasName("PK__CouponMa__384AF1BA09B15DB3");

            entity.ToTable("CouponMaster");

            entity.Property(e => e.CouponCode).HasMaxLength(50);
            entity.Property(e => e.DiscountPercent).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.ExpiryDate).HasColumnType("datetime");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<FraudDetection>(entity =>
        {
            entity.HasKey(e => e.FraudId).HasName("PK__FraudDet__F6A9B6B418CBCA3A");

            entity.ToTable("FraudDetection");

            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.FraudReason).HasMaxLength(500);
            entity.Property(e => e.FraudScore).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.IsBlocked).HasDefaultValue(false);

            entity.HasOne(d => d.Booking).WithMany(p => p.FraudDetections)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK__FraudDete__Booki__11158940");

            entity.HasOne(d => d.User).WithMany(p => p.FraudDetections)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__FraudDete__UserI__10216507");
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(e => e.InvoiceId).HasName("PK__Invoice__D796AAB5F1536E36");

            entity.ToTable("Invoice");

            entity.Property(e => e.FinalAmount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.InvoiceDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Booking).WithMany(p => p.Invoices)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK__Invoice__Booking__662B2B3B");
        });

        modelBuilder.Entity<Notify>(entity =>
        {
            entity.HasKey(e => e.NotificationId).HasName("PK__Notify__20CF2E128721F0DC");

            entity.ToTable("Notify");

            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.NotificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.NotificationText).HasMaxLength(500);

            entity.HasOne(d => d.User).WithMany(p => p.Notifies)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Notify__UserId__5AB9788F");
        });

        modelBuilder.Entity<Otpverification>(entity =>
        {
            entity.HasKey(e => e.Otpid).HasName("PK__OTPVerif__5C2EC48251BCDB73");

            entity.ToTable("OTPVerification");

            entity.Property(e => e.Otpid).HasColumnName("OTPId");
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ExpiryTime).HasColumnType("datetime");
            entity.Property(e => e.IsVerified).HasDefaultValue(false);
            entity.Property(e => e.Otpcode)
                .HasMaxLength(10)
                .HasColumnName("OTPCode");

            entity.HasOne(d => d.User).WithMany(p => p.Otpverifications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__OTPVerifi__UserI__0880433F");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId).HasName("PK__Payment__9B556A386BB8BBA7");

            entity.ToTable("Payment");

            entity.Property(e => e.Amount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.PaymentDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.PaymentMethod).HasMaxLength(50);
            entity.Property(e => e.PaymentStatus).HasMaxLength(50);
            entity.Property(e => e.TransactionId).HasMaxLength(100);

            entity.HasOne(d => d.Booking).WithMany(p => p.Payments)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK__Payment__Booking__45BE5BA9");
        });

        modelBuilder.Entity<ProviderAttendance>(entity =>
        {
            entity.HasKey(e => e.AttendanceId).HasName("PK__Provider__8B69261CB24A5952");

            entity.ToTable("ProviderAttendance");

            entity.Property(e => e.CheckInTime).HasColumnType("datetime");
            entity.Property(e => e.CheckOutTime).HasColumnType("datetime");
            entity.Property(e => e.Status).HasMaxLength(20);

            entity.HasOne(d => d.Provider).WithMany(p => p.ProviderAttendances)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK__ProviderA__Provi__0D44F85C");
        });

        modelBuilder.Entity<ProviderAvailability>(entity =>
        {
            entity.HasKey(e => e.AvailabilityId).HasName("PK__Provider__DA3979B19A4F67B9");

            entity.ToTable("ProviderAvailability");

            entity.Property(e => e.Status).HasMaxLength(20);

            entity.HasOne(d => d.Provider).WithMany(p => p.ProviderAvailabilities)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK__ProviderA__Provi__69FBBC1F");
        });

        modelBuilder.Entity<ProviderLiveLocation>(entity =>
        {
            entity.HasKey(e => e.LocationId).HasName("PK__Provider__E7FEA4977F28009D");

            entity.ToTable("ProviderLiveLocation");

            entity.Property(e => e.Latitude).HasColumnType("decimal(10, 7)");
            entity.Property(e => e.Longitude).HasColumnType("decimal(10, 7)");
            entity.Property(e => e.UpdatedTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Provider).WithMany(p => p.ProviderLiveLocations)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK__ProviderL__Provi__5F7E2DAC");
        });

        modelBuilder.Entity<ProviderLocationHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId).HasName("PK__Provider__4D7B4ABD1063B909");

            entity.ToTable("ProviderLocationHistory");

            entity.Property(e => e.Latitude).HasColumnType("decimal(10, 7)");
            entity.Property(e => e.Longitude).HasColumnType("decimal(10, 7)");
            entity.Property(e => e.RecordedTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Provider).WithMany(p => p.ProviderLocationHistories)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK__ProviderL__Provi__18B6AB08");
        });

        modelBuilder.Entity<ProviderProfile>(entity =>
        {
            entity.HasKey(e => e.ProviderId).HasName("PK__Provider__B54C687D03305A2E");

            entity.ToTable("ProviderProfile");

            entity.Property(e => e.AadhaarNumber).HasMaxLength(20);
            entity.Property(e => e.CurrentLatitude).HasColumnType("decimal(10, 7)");
            entity.Property(e => e.CurrentLongitude).HasColumnType("decimal(10, 7)");
            entity.Property(e => e.IsAvailable).HasDefaultValue(true);
            entity.Property(e => e.IsVerified).HasDefaultValue(false);
            entity.Property(e => e.Rating).HasColumnType("decimal(3, 2)");
            entity.Property(e => e.Skills).HasMaxLength(500);
            entity.Property(e => e.TotalJobsCompleted).HasDefaultValue(0);

            entity.HasOne(d => d.User).WithMany(p => p.ProviderProfiles)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__ProviderP__UserI__3B40CD36");
        });

        modelBuilder.Entity<RevenuePrediction>(entity =>
        {
            entity.HasKey(e => e.PredictionId).HasName("PK__RevenueP__BAE4C1A069E3490E");

            entity.ToTable("RevenuePrediction");

            entity.Property(e => e.ActualRevenue).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ExpectedRevenue).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.PredictionMonth).HasMaxLength(20);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasKey(e => e.ReviewId).HasName("PK__Review__74BC79CE322E6C1E");

            entity.ToTable("Review");

            entity.Property(e => e.ReviewDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ReviewText).HasMaxLength(500);

            entity.HasOne(d => d.Booking).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK__Review__BookingI__498EEC8D");

            entity.HasOne(d => d.Provider).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK__Review__Provider__4B7734FF");

            entity.HasOne(d => d.User).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Review__UserId__4A8310C6");
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.HasKey(e => e.ServiceId).HasName("PK__Services__C51BB00AE6AF5F9A");

            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Price).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.ServiceImage).HasMaxLength(255);
            entity.Property(e => e.ServiceName).HasMaxLength(100);

            entity.HasOne(d => d.Category).WithMany(p => p.Services)
                .HasForeignKey(d => d.CategoryId)
                .HasConstraintName("FK__Services__Catego__37703C52");
        });

        modelBuilder.Entity<ServiceHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId).HasName("PK__ServiceH__4D7B4ABDF5B71579");

            entity.ToTable("ServiceHistory");

            entity.Property(e => e.Remarks).HasMaxLength(500);
            entity.Property(e => e.ServiceStatus).HasMaxLength(50);
            entity.Property(e => e.UpdatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Booking).WithMany(p => p.ServiceHistories)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK__ServiceHi__Booki__1C873BEC");

            entity.HasOne(d => d.Provider).WithMany(p => p.ServiceHistories)
                .HasForeignKey(d => d.ProviderId)
                .HasConstraintName("FK__ServiceHi__Provi__1D7B6025");
        });

        modelBuilder.Entity<Wishlist>(entity =>
        {
            entity.HasKey(e => e.WishlistId).HasName("PK__Wishlist__233189EB17950B96");

            entity.ToTable("Wishlist");

            entity.Property(e => e.AddedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Service).WithMany(p => p.Wishlists)
                .HasForeignKey(d => d.ServiceId)
                .HasConstraintName("FK__Wishlist__Servic__74794A92");

            entity.HasOne(d => d.User).WithMany(p => p.Wishlists)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Wishlist__UserId__73852659");
        });

        // ================= ADDED PROVIDER TABLES =================

        modelBuilder.Entity<ProviderCategory>(entity =>
        {
            entity.HasKey(e => e.ProviderCategoryId)
                  .HasName("PK__Provider__3B83737D55DFA74E");

            entity.ToTable("ProviderCategory");
        });

        modelBuilder.Entity<ProviderService>(entity =>
        {
            entity.HasKey(e => e.ProviderServiceId)
                  .HasName("PK__Provider__BC3F6609C188A316");

            entity.ToTable("ProviderService");
        });

        OnModelCreatingPartial(modelBuilder);

        modelBuilder.Entity<UserLiveLocation>(entity =>
        {
            entity.HasKey(e => e.LocationId)
                .HasName("PK__UserLive__E7FEA4977F28009D");

            entity.ToTable("UserLiveLocation");

            entity.Property(e => e.Latitude)
                .HasColumnType("decimal(18, 10)");

            entity.Property(e => e.Longitude)
                .HasColumnType("decimal(18, 10)");

            entity.Property(e => e.UpdatedTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.User)
                .WithMany(p => p.UserLiveLocations)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__UserLiveL__UserI");
        });
    }



    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
