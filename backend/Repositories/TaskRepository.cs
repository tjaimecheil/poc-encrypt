using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Models;

using ExpertsEncryption.Sdk.Services;
using ExpertsEncryption.Sdk.Models;

namespace backend.Repositories;

/// <summary>
/// Repository implementation for Task operations
/// </summary>
public class TaskRepository : ITaskRepository
{
    private readonly TaskDbContext _context;
    private readonly IPiiEncryptionService _encryptionService;

    public TaskRepository(TaskDbContext context , IPiiEncryptionService encryptionService)
    {
        _context = context;
        _encryptionService = encryptionService;
    }

    // Helper para mantener el contexto de seguridad de ExpertS consistente
        private EncryptionContext GetContext(string fieldName) => new EncryptionContext
        {
            System = "ExpertS",
            Environment = "dev",
            Field = fieldName
        };

    public async Task<IEnumerable<TaskItem>> GetAllTasksAsync()
    {
//         return await _context.Tasks
//             .OrderByDescending(t => t.CreatedDate)
//             .ToListAsync();
        var tasks = await _context.Tasks.ToListAsync();

        // Desciframos los títulos antes de enviarlos a Angular
        foreach (var task in tasks)
        {
            if (_encryptionService.IsEncrypted(task.Title))
            {
                    Console.WriteLine($"[DEBUG] ANTES de desencriptar - Id: {task.Id}, Title: {task.Title}");

                    task.Title = await _encryptionService.DecryptAsync(task.Title, GetContext("TaskTitle"));

                    Console.WriteLine($"[DEBUG] DESPUÉS de desencriptar - Id: {task.Id}, Title: {task.Title}");
                }
        }
        return tasks;
    }

    public async Task<TaskItem?> GetTaskByIdAsync(int id)
    {
        // return await _context.Tasks.FindAsync(id);

         var task = await _context.Tasks.FindAsync(id);

                if (task != null && _encryptionService.IsEncrypted(task.Title))
                {
                    task.Title = await _encryptionService.DecryptAsync(task.Title, GetContext("TaskTitle"));
                }

                return task;

    }

    public async Task<TaskItem> AddTaskAsync(TaskItem task)
    {
        // Ensure CreatedDate is set
        task.CreatedDate = DateTime.UtcNow;

        if (!_encryptionService.IsEncrypted(task.Title))
                {
                    task.Title = await _encryptionService.EncryptAsync(task.Title, GetContext("TaskTitle"));
                }

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();
        return task;
    }

    public async Task<TaskItem?> UpdateTaskAsync(TaskItem task)
    {
        var existingTask = await _context.Tasks.FindAsync(task.Id);
        if (existingTask == null)
        {
            return null;
        }

        existingTask.Title = task.Title;
        existingTask.Description = task.Description;
        existingTask.IsCompleted = task.IsCompleted;

        await _context.SaveChangesAsync();
        return existingTask;
    }

    public async Task<bool> DeleteTaskAsync(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task == null)
        {
            return false;
        }

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> MarkTaskAsCompleteAsync(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task == null)
        {
            return false;
        }

        task.IsCompleted = true;
        await _context.SaveChangesAsync();
        return true;
    }
}
