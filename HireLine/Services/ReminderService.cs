using HireLine.Data;
using HireLine.Models;
using Microsoft.EntityFrameworkCore;

namespace HireLine.Services;

/// <summary>
/// Create, read, update and delete for follow-up reminders.
/// A reminder belongs to a job application, so every method checks that the
/// application belongs to the logged-in user.
/// </summary>
public class ReminderService
{
    private readonly ApplicationDbContext _db;

    /// <summary>Initializes the service with database access.</summary>
    /// <param name="db">The database context used to read and update reminders.</param>
    public ReminderService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>Gets the reminders for one application: open ones first, then by due date.</summary>
    /// <param name="applicationId">Id of the job application.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>The reminders, or an empty list if the application is not the user's.</returns>
    public async Task<List<Reminder>> GetForApplicationAsync(int applicationId, string userId)
    {
        return await _db.Reminders
            .AsNoTracking()
            .Where(r => r.JobApplicationId == applicationId && r.JobApplication!.UserId == userId)
            .OrderBy(r => r.IsCompleted)
            .ThenBy(r => r.DueDate)
            .ToListAsync();
    }

    /// <summary>Adds a reminder to one of the user's applications.</summary>
    /// <param name="reminder">The reminder to add. Its JobApplicationId says which application.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the application is not found for this user.</returns>
    public async Task<bool> CreateAsync(Reminder reminder, string userId)
    {
        var ownsApplication = await _db.JobApplications
            .AnyAsync(a => a.Id == reminder.JobApplicationId && a.UserId == userId);
        if (!ownsApplication) return false;

        _db.Reminders.Add(reminder);
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Saves a new due date and note. The reminder stays on the same application.</summary>
    /// <param name="reminder">The edited reminder.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the reminder is not found for this user.</returns>
    public async Task<bool> UpdateAsync(Reminder reminder, string userId)
    {
        var existing = await FindAsync(reminder.Id, userId);
        if (existing == null) return false;

        existing.DueDate = reminder.DueDate;
        existing.Note = reminder.Note;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Saves a new due date only. The dashboard uses this one.</summary>
    /// <param name="id">Id of the reminder.</param>
    /// <param name="dueDate">New due date.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the reminder is not found for this user.</returns>
    public async Task<bool> UpdateAsync(int id, DateTime dueDate, string userId)
    {
        var existing = await FindAsync(id, userId);
        if (existing == null) return false;

        existing.DueDate = dueDate;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Marks a reminder as done or not done.</summary>
    /// <param name="id">Id of the reminder.</param>
    /// <param name="isCompleted">True to mark it as done.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the reminder is not found for this user.</returns>
    public async Task<bool> SetCompletedAsync(int id, bool isCompleted, string userId)
    {
        var existing = await FindAsync(id, userId);
        if (existing == null) return false;

        existing.IsCompleted = isCompleted;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Deletes a reminder.</summary>
    /// <param name="id">Id of the reminder.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the reminder is not found for this user.</returns>
    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var existing = await FindAsync(id, userId);
        if (existing == null) return false;

        _db.Reminders.Remove(existing);
        await _db.SaveChangesAsync();
        return true;
    }

    // Finds a reminder only if its application belongs to the user.
    private async Task<Reminder?> FindAsync(int id, string userId)
    {
        return await _db.Reminders
            .FirstOrDefaultAsync(r => r.Id == id && r.JobApplication!.UserId == userId);
    }
}
