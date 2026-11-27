using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("EduHub");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Set the ConnectionStrings__EduHub environment variable before starting the API.");
}

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

var app = builder.Build();

app.MapGet(
    "/api/v1/courses/{courseId}/registrations",
    async (int courseId, NpgsqlDataSource dataSource) =>
    {
        if (courseId <= 0)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid course ID",
                detail: "courseId must be a positive integer.");
        }

        await using var connection = await dataSource.OpenConnectionAsync();
        await using var courseCommand = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM courses WHERE id = @courseId)",
            connection);
        courseCommand.Parameters.AddWithValue("courseId", courseId);

        if (!Convert.ToBoolean(await courseCommand.ExecuteScalarAsync()))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Course not found",
                detail: $"Course {courseId} does not exist.");
        }

        await using var registrationsCommand = new NpgsqlCommand(
            """
            SELECT id, member_id, course_id, status
            FROM registrations
            WHERE course_id = @courseId
            ORDER BY id
            """,
            connection);
        registrationsCommand.Parameters.AddWithValue("courseId", courseId);

        var registrations = new List<RegistrationResponse>();
        await using var reader = await registrationsCommand.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            registrations.Add(new RegistrationResponse(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetString(3)));
        }

        return Results.Ok(registrations);
    });

app.MapPost(
    "/api/v1/courses/{courseId}/registrations",
    async (int courseId, CreateRegistrationRequest request, NpgsqlDataSource dataSource) =>
    {
        if (courseId <= 0 || request.MemberId <= 0)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid registration data",
                detail: "courseId and memberId must be positive integers.");
        }

        await using var connection = await dataSource.OpenConnectionAsync();

        await using var courseCommand = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM courses WHERE id = @courseId)",
            connection);
        courseCommand.Parameters.AddWithValue("courseId", courseId);
        if (!Convert.ToBoolean(await courseCommand.ExecuteScalarAsync()))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Course not found",
                detail: $"Course {courseId} does not exist.");
        }

        await using var memberCommand = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM members WHERE id = @memberId)",
            connection);
        memberCommand.Parameters.AddWithValue("memberId", request.MemberId);
        if (!Convert.ToBoolean(await memberCommand.ExecuteScalarAsync()))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Member not found",
                detail: $"Member {request.MemberId} does not exist.");
        }

        await using var capacityCommand = new NpgsqlCommand(
            """
            SELECT c.capacity,
                   COUNT(r.id) FILTER (WHERE r.status IN ('pending', 'confirmed'))
            FROM courses c
            LEFT JOIN registrations r ON r.course_id = c.id
            WHERE c.id = @courseId
            GROUP BY c.id, c.capacity
            """,
            connection);
        capacityCommand.Parameters.AddWithValue("courseId", courseId);

        await using var capacityReader = await capacityCommand.ExecuteReaderAsync();
        if (await capacityReader.ReadAsync())
        {
            var capacity = capacityReader.GetInt32(0);
            var activeRegistrations = Convert.ToInt32(capacityReader.GetInt64(1));
            if (activeRegistrations >= capacity)
            {
                await capacityReader.CloseAsync();
                return Results.Problem(
                    type: "https://api.eduhub.example/problems/course-capacity-reached",
                    title: "Course capacity reached",
                    statusCode: StatusCodes.Status409Conflict,
                    detail: $"Course {courseId} has reached its capacity of {capacity} active registrations.",
                    instance: $"/api/v1/courses/{courseId}/registrations");
            }
        }
        await capacityReader.CloseAsync();

        await using var insertCommand = new NpgsqlCommand(
            """
            INSERT INTO registrations (member_id, course_id)
            VALUES (@memberId, @courseId)
            ON CONFLICT (member_id, course_id) DO NOTHING
            RETURNING id, member_id, course_id, status
            """,
            connection);
        insertCommand.Parameters.AddWithValue("memberId", request.MemberId);
        insertCommand.Parameters.AddWithValue("courseId", courseId);

        await using var reader = await insertCommand.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return Results.Problem(
                type: "https://api.eduhub.example/problems/duplicate-registration",
                title: "Registration already exists",
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Member {request.MemberId} is already registered for course {courseId}.",
                instance: $"/api/v1/courses/{courseId}/registrations");
        }

        var registration = new RegistrationResponse(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetString(3));

        return Results.Created(
            $"/api/v1/registrations/{registration.Id}",
            registration);
    });

app.MapPatch(
    "/api/v1/registrations/{registrationId}/status",
    async (int registrationId, UpdateRegistrationStatusRequest request, NpgsqlDataSource dataSource) =>
    {
        if (registrationId <= 0)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid registration ID",
                detail: "registrationId must be a positive integer.");
        }

        if (request.Status is not ("confirmed" or "cancelled"))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid registration status",
                detail: "status must be either 'confirmed' or 'cancelled'.");
        }

        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using var statusCommand = new NpgsqlCommand(
            """
            SELECT status
            FROM registrations
            WHERE id = @registrationId
            FOR UPDATE
            """,
            connection,
            transaction);
        statusCommand.Parameters.AddWithValue("registrationId", registrationId);

        var currentStatus = await statusCommand.ExecuteScalarAsync() as string;
        if (currentStatus is null)
        {
            await transaction.RollbackAsync();
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Registration not found",
                detail: $"Registration {registrationId} does not exist.",
                instance: $"/api/v1/registrations/{registrationId}/status");
        }

        var canUpdate =
            (currentStatus == "pending" && request.Status is ("confirmed" or "cancelled")) ||
            (currentStatus == "confirmed" && request.Status == "cancelled");

        if (!canUpdate)
        {
            await transaction.RollbackAsync();
            return Results.Problem(
                type: "https://api.eduhub.example/problems/invalid-status-transition",
                title: "Invalid status transition",
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Registration {registrationId} cannot be changed from '{currentStatus}' to '{request.Status}'.",
                instance: $"/api/v1/registrations/{registrationId}/status");
        }

        await using var updateCommand = new NpgsqlCommand(
            """
            UPDATE registrations
            SET status = @status
            WHERE id = @registrationId
            RETURNING id, member_id, course_id, status
            """,
            connection,
            transaction);
        updateCommand.Parameters.AddWithValue("registrationId", registrationId);
        updateCommand.Parameters.AddWithValue("status", request.Status);

        await using var reader = await updateCommand.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            await transaction.RollbackAsync();
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Registration not found",
                detail: $"Registration {registrationId} does not exist.");
        }

        var registration = new RegistrationResponse(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetString(3));

        await reader.CloseAsync();
        await transaction.CommitAsync();
        return Results.Ok(registration);
    });

app.Run();

internal sealed record CreateRegistrationRequest(int MemberId);

internal sealed record RegistrationResponse(
    int Id,
    int MemberId,
    int CourseId,
    string Status);

internal sealed record UpdateRegistrationStatusRequest(string Status);
