using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamTasks.Domain;

namespace TeamTasks.Infrastructure.Configurations;

internal class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.Id).ValueGeneratedNever();
        builder.Property(u => u.Name).HasMaxLength(100);
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

        builder.HasData(
            new User(1, "Ayşe", UserRole.Manager),
            new User(2, "Mehmet", UserRole.Member),
            new User(3, "Zeynep", UserRole.Member),
            new User(4, "Can", UserRole.Member));
    }
}
