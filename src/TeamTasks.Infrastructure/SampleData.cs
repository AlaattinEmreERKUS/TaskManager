using TeamTasks.Domain;

namespace TeamTasks.Infrastructure;

/// <summary>Raporu büyük veriyle denemek için örnek görev üretir.</summary>
public static class SampleData
{
    public static async Task AddTasksAsync(AppDbContext context, int count, DateTimeOffset now)
    {
        var random = new Random(42); // her çalıştırmada aynı veri
        // Can'a (4) görev verilmez; raporda hiç görevi olmayan bir kullanıcı da görünsün.
        var assignees = context.Users.Where(u => u.Id != 4).OrderBy(u => u.Id).ToList();

        for (var i = 1; i <= count; i++)
        {
            var assignee = assignees[random.Next(assignees.Count)];
            var createdAt = now.AddDays(-random.Next(11, 365));
            var dueDate = DateOnly.FromDateTime(createdAt.UtcDateTime).AddDays(random.Next(5, 60));
            var task = new TaskItem(
                $"Örnek görev {i}", assignee.Id, (TaskPriority)random.Next(3), dueDate, createdAt);

            // Yaklaşık %20 To Do, %10 In Progress, %70 Done.
            var progress = random.Next(10);
            var startedAt = createdAt.AddHours(random.Next(1, 48));
            // Örnek veride 3 aktif görev sınırına uyulması gerekmediği için sayı 0 veriliyor.
            if (progress >= 2)
                task.ChangeStatus(TaskItemStatus.InProgress, assignee, 0, startedAt);
            if (progress >= 3)
                task.ChangeStatus(TaskItemStatus.Done, assignee, 0, startedAt.AddHours(random.Next(1, 200)));

            context.Tasks.Add(task);
        }

        await context.SaveChangesAsync();
    }
}
