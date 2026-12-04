using HireLine.Data;
using HireLine.Models;
using Microsoft.EntityFrameworkCore;

namespace HireLine.Services;

/// <summary>Manages follow-up reminders for applications owned by the current user.</summary>
public class ReminderService
{
    private readonly ApplicationDbContext _db;

    /// <summary>Initializes the service with database access.</summary>
    /// <param name="db">The database context used to read and update reminders.</param>
    public ReminderService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>Adds a reminder to one of the user's applications.</summary>
    /// <param name="reminder">The reminder to add.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the application is not found for this user.</returns>
    public async Task<bool> CreateAsync(Reminder reminder, string userId)
    {
        var ownsApplication = await _db.JobApplications
            .AnyAsync(application => application.Id == reminder.JobApplicationId && application.UserId == userId);
        if (!ownsApplication)
        {
            return false;
        }

        _db.Reminders.Add(reminder);
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Updates the due date of one of the user's reminders.</summary>
    /// <param name="id">Id of the reminder.</param>
    /// <param name="dueDate">New due date.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the reminder is not found for this user.</returns>
    public async Task<bool> UpdateAsync(int id, DateTime dueDate, string userId)
    {
        var reminder = await _db.Reminders
            .FirstOrDefaultAsync(item => item.Id == id && item.JobApplication!.UserId == userId);
        if (reminder is null)
        {
            return false;
        }

        reminder.DueDate = dueDate;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Deletes one of the user's reminders.</summary>
    /// <param name="id">Id of the reminder.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the reminder is not found for this user.</returns>
    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var reminder = await _db.Reminders
            .FirstOrDefaultAsync(item => item.Id == id && item.JobApplication!.UserId == userId);
        if (reminder is null)
        {
            return false;
        }

        _db.Reminders.Remove(reminder);
        await _db.SaveChangesAsync();
        return true;
    }
}
