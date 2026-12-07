using HireLine.Models;
using HireLine.Services;
using Microsoft.EntityFrameworkCore;

namespace HireLine.Tests;

// Tests for ReminderService and the overdue rule.
public class ReminderServiceTests : DatabaseTest
{
    // A new context each time, like a new request in the app.
    private ReminderService CreateService() => new(CreateContext());

    private async Task<int> AddApplicationAsync(string userId)
    {
        var application = new JobApplication { Company = "Contoso", JobTitle = "Developer" };
        await new JobApplicationService(CreateContext()).CreateAsync(application, userId);
        return application.Id;
    }

    private static Reminder NewReminder(int applicationId, int day = 1) => new()
    {
        JobApplicationId = applicationId,
        DueDate = new DateTime(2026, 12, day),
        Note = "Follow up"
    };

    private async Task<Reminder> AddReminderAsync(string userId)
    {
        var reminder = NewReminder(await AddApplicationAsync(userId));
        await CreateService().CreateAsync(reminder, userId);
        return reminder;
    }

    [Fact]
    public async Task CreateAsync_SavesReminder_ForOwner()
    {
        var applicationId = await AddApplicationAsync(UserA);

        var created = await CreateService().CreateAsync(NewReminder(applicationId), UserA);

        Assert.True(created);
        using var db = CreateContext();
        Assert.Equal(applicationId, (await db.Reminders.SingleAsync()).JobApplicationId);
    }

    [Fact]
    public async Task CreateAsync_ReturnsFalse_ForAnotherUsersApplication()
    {
        var applicationId = await AddApplicationAsync(UserA);

        var created = await CreateService().CreateAsync(NewReminder(applicationId), UserB);

        Assert.False(created);
        using var db = CreateContext();
        Assert.Empty(db.Reminders);
    }

    [Fact]
    public async Task GetForApplicationAsync_ReturnsOpenRemindersFirst_ThenByDueDate()
    {
        var applicationId = await AddApplicationAsync(UserA);
        var done = NewReminder(applicationId, day: 1);
        done.IsCompleted = true;
        await CreateService().CreateAsync(done, UserA);
        await CreateService().CreateAsync(NewReminder(applicationId, day: 20), UserA);
        await CreateService().CreateAsync(NewReminder(applicationId, day: 5), UserA);

        var results = await CreateService().GetForApplicationAsync(applicationId, UserA);

        Assert.Equal(new[] { 5, 20, 1 }, results.Select(r => r.DueDate.Day));
    }

    [Fact]
    public async Task GetForApplicationAsync_ReturnsNothing_ForAnotherUser()
    {
        var reminder = await AddReminderAsync(UserA);

        var results = await CreateService().GetForApplicationAsync(reminder.JobApplicationId, UserB);

        Assert.Empty(results);
    }

    [Fact]
    public async Task UpdateAsync_SavesChanges_ForOwner()
    {
        var reminder = await AddReminderAsync(UserA);
        var edited = NewReminder(reminder.JobApplicationId, day: 9);
        edited.Id = reminder.Id;
        edited.Note = "Send thank-you email";

        var updated = await CreateService().UpdateAsync(edited, UserA);

        Assert.True(updated);
        using var db = CreateContext();
        var saved = await db.Reminders.SingleAsync();
        Assert.Equal("Send thank-you email", saved.Note);
        Assert.Equal(9, saved.DueDate.Day);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalse_ForAnotherUser()
    {
        var reminder = await AddReminderAsync(UserA);
        var edited = NewReminder(reminder.JobApplicationId);
        edited.Id = reminder.Id;
        edited.Note = "Changed";

        var updated = await CreateService().UpdateAsync(edited, UserB);

        Assert.False(updated);
        using var db = CreateContext();
        Assert.Equal("Follow up", (await db.Reminders.SingleAsync()).Note);
    }

    [Fact]
    public async Task SetCompletedAsync_MarksReminderDone_ForOwner()
    {
        var reminder = await AddReminderAsync(UserA);

        var saved = await CreateService().SetCompletedAsync(reminder.Id, true, UserA);

        Assert.True(saved);
        using var db = CreateContext();
        Assert.True((await db.Reminders.SingleAsync()).IsCompleted);
    }

    [Fact]
    public async Task SetCompletedAsync_ReturnsFalse_ForAnotherUser()
    {
        var reminder = await AddReminderAsync(UserA);

        var saved = await CreateService().SetCompletedAsync(reminder.Id, true, UserB);

        Assert.False(saved);
        using var db = CreateContext();
        Assert.False((await db.Reminders.SingleAsync()).IsCompleted);
    }

    [Fact]
    public async Task DeleteAsync_RemovesReminder_ForOwner()
    {
        var reminder = await AddReminderAsync(UserA);

        var deleted = await CreateService().DeleteAsync(reminder.Id, UserA);

        Assert.True(deleted);
        using var db = CreateContext();
        Assert.Empty(db.Reminders);
        Assert.Single(db.JobApplications);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_ForAnotherUser()
    {
        var reminder = await AddReminderAsync(UserA);

        var deleted = await CreateService().DeleteAsync(reminder.Id, UserB);

        Assert.False(deleted);
        using var db = CreateContext();
        Assert.Single(db.Reminders);
    }

    [Theory]
    [InlineData(-1, false, true)]   // yesterday, not done
    [InlineData(0, false, false)]   // due today is not overdue yet
    [InlineData(1, false, false)]   // tomorrow
    [InlineData(-1, true, false)]   // done reminders are never overdue
    public void IsOverdue_DependsOnDueDateAndCompletion(int daysFromToday, bool isCompleted, bool expected)
    {
        var reminder = new Reminder { DueDate = DateTime.Today.AddDays(daysFromToday), IsCompleted = isCompleted };

        Assert.Equal(expected, reminder.IsOverdue);
    }
}
