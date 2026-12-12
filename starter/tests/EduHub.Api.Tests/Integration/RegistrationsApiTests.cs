using System.Net;
using System.Net.Http.Json;
using EduHub.Api.Dtos;
using EduHub.Api.Tests.Support;

namespace EduHub.Api.Tests.Integration;

// ch3c-T4: integration tests for registrations. Each test creates its own course and members,
// so the tests do not depend on each other or on the order they run in.
public class RegistrationsApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;
    public RegistrationsApiTests(ApiFactory factory) => _client = factory.CreateClient();

    private async Task<int> NewCourseAsync(int capacity)
    {
        var response = await _client.PostJsonAsync("/api/courses",
            new { title = $"Course {Guid.NewGuid():N}", capacity, fee = 0 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadAsync<CourseDto>()).Id;
    }

    private async Task<int> NewMemberAsync()
    {
        var response = await _client.PostJsonAsync("/api/members",
            new { fullName = "Member", email = $"m.{Guid.NewGuid():N}@dthu.edu.vn" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadAsync<MemberDto>()).Id;
    }

    [Fact]
    public async Task Register_Returns201_WithPendingStatus()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();

        var response = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.ReadAsync<RegistrationDto>();
        Assert.Equal(EduHub.Api.Domain.RegistrationStatus.Pending, dto.Status);
    }

    [Fact]
    public async Task Register_Twice_Returns409()
    {
        var course = await NewCourseAsync(2);
        var member = await NewMemberAsync();
        var request = new { memberId = member };

        var first = await _client.PostJsonAsync($"/api/courses/{course}/registrations", request);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await _client.PostJsonAsync($"/api/courses/{course}/registrations", request);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_WhenCourseIsFull_Returns409()
    {
        var course = await NewCourseAsync(1);
        var firstMember = await NewMemberAsync();
        var secondMember = await NewMemberAsync();

        var first = await _client.PostJsonAsync($"/api/courses/{course}/registrations",
            new { memberId = firstMember });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await _client.PostJsonAsync($"/api/courses/{course}/registrations",
            new { memberId = secondMember });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_MissingCourseOrMember_Returns404()
    {
        var member = await NewMemberAsync();
        var missingCourse = await _client.PostJsonAsync("/api/courses/999999/registrations",
            new { memberId = member });
        Assert.Equal(HttpStatusCode.NotFound, missingCourse.StatusCode);

        var course = await NewCourseAsync(2);
        var missingMember = await _client.PostJsonAsync($"/api/courses/{course}/registrations",
            new { memberId = 999999 });
        Assert.Equal(HttpStatusCode.NotFound, missingMember.StatusCode);
    }

    [Fact]
    public async Task Register_MemberIdZero_Returns400()
    {
        var course = await NewCourseAsync(2);
        var response = await _client.PostJsonAsync($"/api/courses/{course}/registrations",
            new { memberId = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_ConfirmThenCancel_Returns200_ThenConfirmAgainReturns409()
    {
        var course = await NewCourseAsync(2);
        var member = await NewMemberAsync();
        var create = await _client.PostJsonAsync($"/api/courses/{course}/registrations",
            new { memberId = member });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var registration = await create.ReadAsync<RegistrationDto>();

        var confirm = await _client.PatchAsJsonAsync(
            $"/api/registrations/{registration.Id}", new { status = "confirmed" });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.Equal(EduHub.Api.Domain.RegistrationStatus.Confirmed,
            (await confirm.ReadAsync<RegistrationDto>()).Status);

        var cancel = await _client.PatchAsJsonAsync(
            $"/api/registrations/{registration.Id}", new { status = "cancelled" });
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(EduHub.Api.Domain.RegistrationStatus.Cancelled,
            (await cancel.ReadAsync<RegistrationDto>()).Status);

        var reconfirm = await _client.PatchAsJsonAsync(
            $"/api/registrations/{registration.Id}", new { status = "confirmed" });
        Assert.Equal(HttpStatusCode.Conflict, reconfirm.StatusCode);
    }

    [Fact]
    public async Task ListByCourse_FiltersByStatus()
    {
        var course = await NewCourseAsync(3);
        var firstMember = await NewMemberAsync();
        var secondMember = await NewMemberAsync();

        var first = await _client.PostJsonAsync($"/api/courses/{course}/registrations",
            new { memberId = firstMember });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstRegistration = await first.ReadAsync<RegistrationDto>();

        var second = await _client.PostJsonAsync($"/api/courses/{course}/registrations",
            new { memberId = secondMember });
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var secondRegistration = await second.ReadAsync<RegistrationDto>();

        var confirm = await _client.PatchAsJsonAsync(
            $"/api/registrations/{secondRegistration.Id}", new { status = "confirmed" });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        var response = await _client.GetAsync(
            $"/api/courses/{course}/registrations?status=confirmed");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var registrations = await response.ReadAsync<List<RegistrationDto>>();

        var registration = Assert.Single(registrations);
        Assert.Equal(secondRegistration.Id, registration.Id);
        Assert.NotEqual(firstRegistration.Id, registration.Id);
        Assert.Equal(EduHub.Api.Domain.RegistrationStatus.Confirmed, registration.Status);
    }
}
