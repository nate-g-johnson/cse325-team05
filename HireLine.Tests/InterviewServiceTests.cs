using HireLine.Models;
using HireLine.Services;
using Microsoft.EntityFrameworkCore;

namespace HireLine.Tests;

// Tests for InterviewService.
public class InterviewServiceTests : DatabaseTest
{
    // A new context each time, like a new request in the app.
    private InterviewService CreateService() => new(CreateContext());

    private async Task<int> AddApplicationAsync(string userId)
    {
        var application = new JobApplication { Company = "Contoso", JobTitle = "Developer" };
        await new JobApplicationService(CreateContext()).CreateAsync(application, userId);
        return application.Id;
    }

    private static Interview NewInterview(int applicationId, int day = 1) => new()
    {
        JobApplicationId = applicationId,
        ScheduledAt = new DateTime(2026, 12, day, 9, 0, 0),
        Type = "Phone"
    };

    private async Task<Interview> AddInterviewAsync(string userId)
    {
        var interview = NewInterview(await AddApplicationAsync(userId));
        await CreateService().CreateAsync(interview, userId);
        return interview;
    }

    [Fact]
    public async Task CreateAsync_SavesInterview_ForOwner()
    {
        var applicationId = await AddApplicationAsync(UserA);

        var created = await CreateService().CreateAsync(NewInterview(applicationId), UserA);

        Assert.True(created);
        using var db = CreateContext();
        Assert.Equal(applicationId, (await db.Interviews.SingleAsync()).JobApplicationId);
    }

    [Fact]
    public async Task CreateAsync_ReturnsFalse_ForAnotherUsersApplication()
    {
        var applicationId = await AddApplicationAsync(UserA);

        var created = await CreateService().CreateAsync(NewInterview(applicationId), UserB);

        Assert.False(created);
        using var db = CreateContext();
        Assert.Empty(db.Interviews);
    }

    [Fact]
    public async Task GetForApplicationAsync_ReturnsSoonestFirst()
    {
        var applicationId = await AddApplicationAsync(UserA);
        await CreateService().CreateAsync(NewInterview(applicationId, day: 20), UserA);
        await CreateService().CreateAsync(NewInterview(applicationId, day: 5), UserA);

        var results = await CreateService().GetForApplicationAsync(applicationId, UserA);

        Assert.Equal(new[] { 5, 20 }, results.Select(i => i.ScheduledAt.Day));
    }

    [Fact]
    public async Task GetForApplicationAsync_ReturnsNothing_ForAnotherUser()
    {
        var interview = await AddInterviewAsync(UserA);

        var results = await CreateService().GetForApplicationAsync(interview.JobApplicationId, UserB);

        Assert.Empty(results);
    }

    [Fact]
    public async Task UpdateAsync_SavesChanges_ForOwner()
    {
        var interview = await AddInterviewAsync(UserA);
        var edited = NewInterview(interview.JobApplicationId, day: 9);
        edited.Id = interview.Id;
        edited.Type = "Video";

        var updated = await CreateService().UpdateAsync(edited, UserA);

        Assert.True(updated);
        using var db = CreateContext();
        var saved = await db.Interviews.SingleAsync();
        Assert.Equal("Video", saved.Type);
        Assert.Equal(9, saved.ScheduledAt.Day);
    }

    [Fact]
    public async Task UpdateAsync_DoesNotMoveInterviewToAnotherApplication()
    {
        var interview = await AddInterviewAsync(UserA);
        var otherApplicationId = await AddApplicationAsync(UserB);
        var edited = NewInterview(otherApplicationId);
        edited.Id = interview.Id;

        await CreateService().UpdateAsync(edited, UserA);

        using var db = CreateContext();
        Assert.Equal(interview.JobApplicationId, (await db.Interviews.SingleAsync()).JobApplicationId);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalse_ForAnotherUser()
    {
        var interview = await AddInterviewAsync(UserA);
        var edited = NewInterview(interview.JobApplicationId);
        edited.Id = interview.Id;
        edited.Type = "Video";

        var updated = await CreateService().UpdateAsync(edited, UserB);

        Assert.False(updated);
        using var db = CreateContext();
        Assert.Equal("Phone", (await db.Interviews.SingleAsync()).Type);
    }

    [Fact]
    public async Task DeleteAsync_RemovesInterview_ForOwner()
    {
        var interview = await AddInterviewAsync(UserA);

        var deleted = await CreateService().DeleteAsync(interview.Id, UserA);

        Assert.True(deleted);
        using var db = CreateContext();
        Assert.Empty(db.Interviews);
        Assert.Single(db.JobApplications);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_ForAnotherUser()
    {
        var interview = await AddInterviewAsync(UserA);

        var deleted = await CreateService().DeleteAsync(interview.Id, UserB);

        Assert.False(deleted);
        using var db = CreateContext();
        Assert.Single(db.Interviews);
    }
}
