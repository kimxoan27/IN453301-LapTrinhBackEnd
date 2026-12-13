using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Services;
using EduHub.Api.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace EduHub.Api.Tests.Unit;

// ch3c-T3: unit tests of RegistrationService. It uses the DbContext directly, so the test gives it an InMemory
// database (TestDb.Create) and a FakeClock instead of PostgreSQL and the system clock.
public class RegistrationServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeClock _clock = new();
    private readonly RegistrationService _service;

    public RegistrationServiceTests()
        => _service = new RegistrationService(_db, _clock, NullLogger<RegistrationService>.Instance);

    public void Dispose() => _db.Dispose();

    private async Task<(Course course, Member member)> ArrangeAsync(int capacity = 5)
    {
        var course = new Course { Title = "Course " + Guid.NewGuid(), Capacity = capacity };
        var member = new Member { FullName = "Member", Email = Guid.NewGuid() + "@dthu.edu.vn" };
        _db.AddRange(course, member);
        await _db.SaveChangesAsync();
        return (course, member);
    }

    [Fact]
    public async Task Register_UsesTheClockForRegisteredAt()
    {
        var (course, member) = await ArrangeAsync();

        var result = await _service.RegisterAsync(course.Id, member.Id);

        Assert.Equal(ErrorKind.None, result.Error);
        Assert.Equal(RegistrationStatus.Pending, result.Value!.Status);
        Assert.Equal(_clock.UtcNow, result.Value.RegisteredAt);   // frozen time: an exact comparison is possible
    }

    [Fact]
    public async Task Register_SameMemberTwice_ReturnsConflict()
    {
        // TODO(ch3c-T3): register the same member twice; the second call returns ErrorKind.Conflict.
        var (course, member) = await ArrangeAsync();

        var firstResult = await _service.RegisterAsync(course.Id, member.Id);
        var secondResult = await _service.RegisterAsync(course.Id, member.Id);

        Assert.Equal(ErrorKind.None, firstResult.Error);
        Assert.Equal(ErrorKind.Conflict, secondResult.Error);
    }

    // TODO(ch3c-T3): a [Theory] with [InlineData(RegistrationStatus.Pending, ErrorKind.Conflict)], (Confirmed, Conflict)
    //   and (Cancelled, None): a course with capacity 1 already holds one registration of that status;
    //   a second member tries to register. Only a non-cancelled registration occupies a seat.
    [Theory]
    [InlineData(RegistrationStatus.Pending, ErrorKind.Conflict)]
    [InlineData(RegistrationStatus.Confirmed, ErrorKind.Conflict)]
    [InlineData(RegistrationStatus.Cancelled, ErrorKind.None)]
    public async Task Register_FullnessIgnoresCancelledRegistrations(
        RegistrationStatus existingStatus,
        ErrorKind expectedError)
    {
        var (course, _) = await ArrangeAsync(capacity: 1);

        var existingMember = new Member
        {
            FullName = "Existing Member",
            Email = "existing-" + Guid.NewGuid() + "@dthu.edu.vn"
        };
        _db.Members.Add(existingMember);
        await _db.SaveChangesAsync();

        _db.Registrations.Add(new Registration
        {
            CourseId = course.Id,
            MemberId = existingMember.Id,
            Status = existingStatus,
            RegisteredAt = _clock.UtcNow
        });
        await _db.SaveChangesAsync();

        var newMember = new Member
        {
            FullName = "New Member",
            Email = "new-" + Guid.NewGuid() + "@dthu.edu.vn"
        };
        _db.Members.Add(newMember);
        await _db.SaveChangesAsync();

        var result = await _service.RegisterAsync(course.Id, newMember.Id);

        Assert.Equal(expectedError, result.Error);
    }

    [Fact]
    public async Task Register_UnknownCourseOrMember_ReturnsNotFound()
    {
        // TODO(ch3c-T3): RegisterAsync(999, member.Id) and RegisterAsync(course.Id, 999) both return ErrorKind.NotFound.
        var (course, member) = await ArrangeAsync();

        var unknownCourseResult = await _service.RegisterAsync(999, member.Id);
        var unknownMemberResult = await _service.RegisterAsync(course.Id, 999);

        Assert.Equal(ErrorKind.NotFound, unknownCourseResult.Error);
        Assert.Equal(ErrorKind.NotFound, unknownMemberResult.Error);
    }

    // TODO(ch3c-T3): a [Theory] over all status transitions, e.g.
    //   [InlineData(Pending, Confirmed, true)], [InlineData(Pending, Cancelled, true)], [InlineData(Confirmed, Cancelled, true)],
    //   [Inlingit eData(Confirmed, Pending, false)], [InlineData(Cancelled, Confirmed, false)], ...
    //   Allowed -> ErrorKind.None and the new status is stored; not allowed -> Conflict and the status is unchanged.
    [Theory]
    [InlineData(RegistrationStatus.Pending, RegistrationStatus.Confirmed, true)]
    [InlineData(RegistrationStatus.Pending, RegistrationStatus.Cancelled, true)]
    [InlineData(RegistrationStatus.Confirmed, RegistrationStatus.Cancelled, true)]
    [InlineData(RegistrationStatus.Confirmed, RegistrationStatus.Pending, false)]
    [InlineData(RegistrationStatus.Cancelled, RegistrationStatus.Confirmed, false)]
    [InlineData(RegistrationStatus.Cancelled, RegistrationStatus.Cancelled, false)]
    [InlineData(RegistrationStatus.Pending, RegistrationStatus.Pending, false)]
    [InlineData(RegistrationStatus.Confirmed, RegistrationStatus.Confirmed, false)]
    public async Task ChangeStatus_OnlyAllowedTransitionsSucceed(
        RegistrationStatus fromStatus,
        RegistrationStatus toStatus,
        bool isAllowed)
    {
        var (course, member) = await ArrangeAsync();

        var registration = new Registration
        {
            CourseId = course.Id,
            MemberId = member.Id,
            Status = fromStatus,
            RegisteredAt = _clock.UtcNow
        };
        _db.Registrations.Add(registration);
        await _db.SaveChangesAsync();

        var result = await _service.ChangeStatusAsync(registration.Id, toStatus);

        if (isAllowed)
        {
            Assert.Equal(ErrorKind.None, result.Error);
            Assert.Equal(toStatus, registration.Status);
        }
        else
        {
            Assert.Equal(ErrorKind.Conflict, result.Error);
            Assert.Equal(fromStatus, registration.Status);
        }
    }
}
