using HireLine.Models;
using HireLine.Services;
using Microsoft.EntityFrameworkCore;

namespace HireLine.Tests;

// Tests for JobApplicationService.
public class JobApplicationServiceTests : DatabaseTest
{
    // A new context each time, like a new request in the app.
    private JobApplicationService CreateService() => new(CreateContext());

    private async Task<JobApplication> AddApplicationAsync(string userId, string company = "Contoso")
    {
        var application = new JobApplication { Company = company, JobTitle = "Developer" };
        await CreateService().CreateAsync(application, userId);
        return application;
    }

    [Fact]
    public async Task CreateAsync_SavesApplicationForLoggedInUser()
    {
        // Even if the object names another owner, the logged-in user is used.
        var application = new JobApplication { Company = "Contoso", JobTitle = "Developer", UserId = UserB };

        await CreateService().CreateAsync(application, UserA);

        using var db = CreateContext();
        var saved = await db.JobApplications.SingleAsync();
        Assert.Equal(UserA, saved.UserId);
        Assert.Equal("Contoso", saved.Company);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyTheUsersApplications_NewestFirst()
    {
        var service = CreateService();
        await service.CreateAsync(new JobApplication { Company = "Older", JobTitle = "Developer", DateApplied = new DateTime(2026, 11, 1) }, UserA);
        await service.CreateAsync(new JobApplication { Company = "Newer", JobTitle = "Developer", DateApplied = new DateTime(2026, 11, 20) }, UserA);
        await AddApplicationAsync(UserB, "Someone else");

        var results = await CreateService().GetAllAsync(UserA);

        Assert.Equal(new[] { "Newer", "Older" }, results.Select(a => a.Company));
    }

    [Fact]
    public async Task GetByIdAsync_IncludesInterviewsAndReminders()
    {
        var application = new JobApplication
        {
            Company = "Contoso",
            JobTitle = "Developer",
            Interviews = { new Interview { ScheduledAt = new DateTime(2026, 12, 1), Type = "Phone" } },
            Reminders = { new Reminder { DueDate = new DateTime(2026, 12, 3), Note = "Follow up" } }
        };
        await CreateService().CreateAsync(application, UserA);

        var result = await CreateService().GetByIdAsync(application.Id, UserA);

        Assert.NotNull(result);
        Assert.Single(result.Interviews);
        Assert.Single(result.Reminders);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_ForAnotherUser()
    {
        var application = await AddApplicationAsync(UserA);

        var result = await CreateService().GetByIdAsync(application.Id, UserB);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_SavesChanges_ForOwner()
    {
        var application = await AddApplicationAsync(UserA);
        var edited = new JobApplication { Id = application.Id, Company = "Fabrikam", JobTitle = "Developer", Status = ApplicationStatus.Offer };

        var updated = await CreateService().UpdateAsync(edited, UserA);

        Assert.True(updated);
        using var db = CreateContext();
        var saved = await db.JobApplications.SingleAsync();
        Assert.Equal("Fabrikam", saved.Company);
        Assert.Equal(ApplicationStatus.Offer, saved.Status);
        Assert.Equal(UserA, saved.UserId);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalse_ForAnotherUser()
    {
        var application = await AddApplicationAsync(UserA);
        var edited = new JobApplication { Id = application.Id, Company = "Changed", JobTitle = "Developer" };

        var updated = await CreateService().UpdateAsync(edited, UserB);

        Assert.False(updated);
        using var db = CreateContext();
        var saved = await db.JobApplications.SingleAsync();
        Assert.Equal("Contoso", saved.Company);
        Assert.Equal(UserA, saved.UserId);
    }

    [Fact]
    public async Task DeleteAsync_RemovesApplicationWithInterviewsAndReminders()
    {
        var application = new JobApplication
        {
            Company = "Contoso",
            JobTitle = "Developer",
            Interviews = { new Interview { ScheduledAt = new DateTime(2026, 12, 1), Type = "Phone" } },
            Reminders = { new Reminder { DueDate = new DateTime(2026, 12, 3), Note = "Follow up" } }
        };
        await CreateService().CreateAsync(application, UserA);

        var deleted = await CreateService().DeleteAsync(application.Id, UserA);

        Assert.True(deleted);
        using var db = CreateContext();
        Assert.Empty(db.JobApplications);
        Assert.Empty(db.Interviews);
        Assert.Empty(db.Reminders);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_ForAnotherUser()
    {
        var application = await AddApplicationAsync(UserA);

        var deleted = await CreateService().DeleteAsync(application.Id, UserB);

        Assert.False(deleted);
        using var db = CreateContext();
        Assert.Single(db.JobApplications);
    }
}
