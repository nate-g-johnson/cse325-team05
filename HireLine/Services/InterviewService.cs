using HireLine.Data;
using HireLine.Models;
using Microsoft.EntityFrameworkCore;

namespace HireLine.Services;

/// <summary>
/// Create, read, update and delete for interviews.
/// An interview belongs to a job application, so every method checks that the
/// application belongs to the logged-in user.
/// </summary>
public class InterviewService
{
    private readonly ApplicationDbContext _db;

    /// <summary>Initializes the service with database access.</summary>
    /// <param name="db">The database context used to read and update interviews.</param>
    public InterviewService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>Gets the interviews for one application, soonest first.</summary>
    /// <param name="applicationId">Id of the job application.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>The interviews, or an empty list if the application is not the user's.</returns>
    public async Task<List<Interview>> GetForApplicationAsync(int applicationId, string userId)
    {
        return await _db.Interviews
            .AsNoTracking()
            .Where(i => i.JobApplicationId == applicationId && i.JobApplication!.UserId == userId)
            .OrderBy(i => i.ScheduledAt)
            .ToListAsync();
    }

    /// <summary>Adds an interview to one of the user's applications.</summary>
    /// <param name="interview">The interview to add. Its JobApplicationId says which application.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the application is not found for this user.</returns>
    public async Task<bool> CreateAsync(Interview interview, string userId)
    {
        var ownsApplication = await _db.JobApplications
            .AnyAsync(a => a.Id == interview.JobApplicationId && a.UserId == userId);
        if (!ownsApplication) return false;

        _db.Interviews.Add(interview);
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Saves changes to an interview. It stays on the same application.</summary>
    /// <param name="interview">The edited interview.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the interview is not found for this user.</returns>
    public async Task<bool> UpdateAsync(Interview interview, string userId)
    {
        var existing = await FindAsync(interview.Id, userId);
        if (existing == null) return false;

        existing.ScheduledAt = interview.ScheduledAt;
        existing.Type = interview.Type;
        existing.LocationOrLink = interview.LocationOrLink;
        existing.Notes = interview.Notes;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Deletes an interview.</summary>
    /// <param name="id">Id of the interview.</param>
    /// <param name="userId">Id of the logged-in user.</param>
    /// <returns>False if the interview is not found for this user.</returns>
    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var existing = await FindAsync(id, userId);
        if (existing == null) return false;

        _db.Interviews.Remove(existing);
        await _db.SaveChangesAsync();
        return true;
    }

    // Finds an interview only if its application belongs to the user.
    private async Task<Interview?> FindAsync(int id, string userId)
    {
        return await _db.Interviews
            .FirstOrDefaultAsync(i => i.Id == id && i.JobApplication!.UserId == userId);
    }
}
