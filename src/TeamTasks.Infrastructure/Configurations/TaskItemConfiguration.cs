using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamTasks.Domain;

namespace TeamTasks.Infrastructure.Configurations;

internal class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.Property(t => t.Title).HasMaxLength(200);
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<User>().WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(t => t.SubTasks).WithOne().HasForeignKey(s => s.TaskItemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(t => t.StatusChanges).WithOne().HasForeignKey(c => c.TaskItemId).OnDelete(DeleteBehavior.Cascade);

        // Kişinin aktif görevlerini saymak ve listeyi kişi/duruma göre süzmek için.
        builder.HasIndex(t => new { t.AssigneeId, t.Status });

        // İş yükü raporu: açık görevler (null) ve son 30 günde bitenler tek indeksten bulunur.
        builder.HasIndex(t => t.CompletedAt);
    }
}
