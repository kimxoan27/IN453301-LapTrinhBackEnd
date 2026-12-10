using Serilog.Context;

namespace EduHub.Api.Middleware;

/// <summary>
/// Gives every request a correlation id: reuse the one sent by the client (X-Correlation-Id) or create a new one,
/// echo it in the response, and attach it to every log event written while the request is handled.
/// </summary>
public class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";

    private readonly RequestDelegate _next;
    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        // 1 - Yêu cầu: đọc ID từ request; chỉ nhận giá trị an toàn, nếu không thì tạo ID mới.
        var id = ctx.Request.Headers[HeaderName].ToString();
        if (!IsSafe(id))
            id = Guid.NewGuid().ToString("N");

        // 2 - Yêu cầu: gửi ID đã chọn về client trong response header.
        ctx.Response.Headers[HeaderName] = id;

        // 3 - Yêu cầu: gắn ID vào mọi log phát sinh trong lúc xử lý request.
        using (LogContext.PushProperty("CorrelationId", id))
        {
            await _next(ctx);
        }
    }

    // Kiểm tra ID không rỗng, dài tối đa 64 ký tự và chỉ gồm chữ ASCII, chữ số, '-' hoặc '_'.
    private static bool IsSafe(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 64)
            return false;

        foreach (var character in value)
        {
            var isAsciiLetter = character >= 'A' && character <= 'Z'
                                || character >= 'a' && character <= 'z';
            var isAsciiDigit = character >= '0' && character <= '9';

            if (!isAsciiLetter && !isAsciiDigit && character != '-' && character != '_')
                return false;
        }

        return true;
    }
}
