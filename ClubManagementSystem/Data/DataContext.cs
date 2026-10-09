using ClubManagementSystem.Model;
using Microsoft.EntityFrameworkCore;

namespace ClubManagementSystem.Data
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Match> Matches { get; set; }

        public DbSet<Team> Teams { get; set; }

        public DbSet<PlayerProfile> PlayerProfiles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Match>()
            .HasOne(m => m.Home)
            .WithMany(m => m.HomeMatches)
            .HasForeignKey(m => m.HomeId)
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Match>()
                .HasOne(m => m.Away)
                .WithMany(m => m.AwayMatches)
                .HasForeignKey(m => m.AwayId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PlayerProfile>()
                .HasOne(p => p.User)
                .WithOne(u => u.PlayerProfile)
                .HasForeignKey<PlayerProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Team)
                .WithMany(t => t.Users)
                .OnDelete(DeleteBehavior.SetNull);
        }

    }
}

