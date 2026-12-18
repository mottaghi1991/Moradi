using Domain;
using Domain.Dr;

using Domain.Main;
using Domain.Payment;

using Domain.Shop;
using Domain.SMS;

using Domain.User;
using Domain.User.Permission;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Persistence
{
    public class MyContext : DbContext
    {
        public MyContext(DbContextOptions<MyContext> options) : base(options)
        {
            ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.TrackAll; 
        }
        public virtual DbSet<MyUser> MyUser { get; set; }
        public virtual DbSet<DietProfile> DietProfiles { get; set; }
        public virtual DbSet<PermissionList> PermissionList { get; set; }
        public virtual DbSet<Role> Role { get; set; }
        public virtual DbSet<RolePermission> RolePermission { get; set; }
        public virtual DbSet<PopUp> PopUps { get; set; }

        #region Dr
        public virtual DbSet<Diet> Diets { get; set; }
        public virtual DbSet<Question> Questions { get; set; }
        public DbSet<DietQuestion> DietQuestions { get; set; }
        public DbSet<UserDiet> UserDiet { get; set; }
        public DbSet<UserAnswer> userAnswers { get; set; }
        public DbSet<QuestionOption> questionOptions { get; set; }
        public DbSet<Post> posts { get; set; }


        #endregion


        #region Shop
        public virtual DbSet<Category> Categories { get; set; }
        public virtual DbSet<Product> Products { get; set; }
        public virtual DbSet<Cart> Carts { get; set; }
        public virtual DbSet<CartItem> CartItems { get; set; }
        public virtual DbSet<City> Cities { get; set; }
        public virtual DbSet<Province> Provinces { get; set; }
        public virtual DbSet<ShippingAddres> ShippingAddres { get; set; }
        public virtual DbSet<PostPrice> PostPrices { get; set; }
        public virtual DbSet<ProductBatch> ProductBatches { get; set; }
        public virtual DbSet<ProductCategory> ProductCategories{ get; set; }
        public virtual DbSet<Discount> Discounts { get; set; }
        #endregion
        public virtual DbSet<Setting> Settings { get; set; }
        public DbSet<PaymentTransaction> PaymentTransactions { get; set; }
        public virtual DbSet<Slider> Sliders { get; set; }
        public virtual DbSet<Comment> Comments { get; set; }

        #region SMS
        public virtual DbSet<UserOtp> UserOtps { get; set; }
        #endregion



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("dbo");
            modelBuilder.Entity<Setting>().Property(setting => setting.ActivePaymentGateway)
                .IsRequired().HasMaxLength(50).HasDefaultValue("Zarinpal");
            modelBuilder.Entity<Setting>().Property(setting => setting.EnabledPaymentGateways)
                .IsRequired().HasMaxLength(500).HasDefaultValue("Zarinpal");
            modelBuilder.Entity<PaymentTransaction>(entity =>
            {
                entity.ToTable("PaymentTransactions", "dbo");
                entity.HasKey(transaction => transaction.Id);
                entity.Property(transaction => transaction.Id).ValueGeneratedNever();
                entity.Property(transaction => transaction.Gateway).IsRequired().HasMaxLength(50);
                entity.Property(transaction => transaction.Amount).HasPrecision(18, 2);
                entity.Property(transaction => transaction.GatewayToken).HasMaxLength(256);
                entity.Property(transaction => transaction.ReferenceId).HasMaxLength(256);
                entity.HasIndex(transaction => new { transaction.OrderType, transaction.OrderId });
                entity.HasIndex(transaction => new { transaction.Gateway, transaction.GatewayToken })
                    .IsUnique().HasFilter("[GatewayToken] IS NOT NULL");
            });
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (typeof(Base).IsAssignableFrom(entityType.ClrType))
                {
                    var prop = entityType.FindProperty(nameof(Base.IsDeleted));
                    if (prop != null)
                    {
                        prop.SetDefaultValue(false);
                    }
                }
            }

            modelBuilder.Entity<Category>()
    .HasQueryFilter(c => !c.IsDeleted);

            modelBuilder.Entity<Product>()
    .HasQueryFilter(c => !c.IsDeleted);
            modelBuilder.Entity<Question>().Property(a => a.FieldType).HasConversion<string>();
            modelBuilder.Entity<UserDiet>().Property(a => a.Status).HasConversion<string>();
            modelBuilder.Entity<UserDiet>()
                .HasIndex(a => new { a.UserId, a.DietId, a.ParentId });
            modelBuilder.Entity<DietProfile>(entity =>
            {
                entity.ToTable("DietProfile", "dbo");
                entity.HasKey(profile => profile.Id);
                entity.Property(profile => profile.FullName).HasMaxLength(200).IsRequired();
                entity.Property(profile => profile.Relationship).HasMaxLength(100).IsRequired();
                entity.HasIndex(profile => profile.OwnerUserId);
                entity.HasOne(profile => profile.OwnerUser)
                    .WithMany(user => user.DietProfiles)
                    .HasForeignKey(profile => profile.OwnerUserId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
            modelBuilder.Entity<UserDiet>()
                .HasOne(order => order.Profile)
                .WithMany(profile => profile.UserDiets)
                .HasForeignKey(order => order.ProfileId)
                .OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<UserDiet>().HasIndex(order => order.ProfileId);
            modelBuilder.Entity<Comment>().Property(a => a.EntityType).HasConversion<string>();
            modelBuilder.Entity<DietQuestion>().HasKey(a => new { a.DietId, a.QuestionId });
            modelBuilder.Entity<DietQuestion>().ToTable("DietQuestions");
            modelBuilder.Entity<Comment>()
                .HasOne(a => a.myUser)
                .WithMany(u => u.Comments)
                .HasForeignKey(a => a.UserId)
                .HasPrincipalKey(u => u.ItUserId);
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<UserDiet>()
       .HasOne(ud => ud.Parent)          // یک UserDiet می‌تونه یک پدر داشته باشه
       .WithMany(ud => ud.Children)      // یک پدر می‌تونه چند فرزند داشته باشه
       .HasForeignKey(ud => ud.ParentId) // کلید خارجی برای Parent
       .OnDelete(DeleteBehavior.Restrict); // حذف پدر، بچه‌ها رو حذف نکن


            modelBuilder.Entity<OrderItem>()
                .HasOne(o => o.ProductBatch)
                .WithMany()
                .HasForeignKey(o => o.ProductBatchId)
                .OnDelete(DeleteBehavior.NoAction); // 🚀 جلوگیری از multiple cascade path

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.ProductBatch)
                .WithMany(pb => pb.OrderItems)
                .HasForeignKey(oi => oi.ProductBatchId)
                .OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<CartItem>()
                .HasOne(ci => ci.ProductBatch)
                .WithMany()
                .HasForeignKey(ci => ci.ProductBatchId)
                .OnDelete(DeleteBehavior.NoAction);

        }

    }
}
