using EduEscape.Api.Exceptions;

namespace EduEscape.Api.Middleware;

/// <summary>يحوّل الاستثناءات إلى أكواد HTTP وصيغة خطأ موحدة {error:{code,message}} (جدول 3.15).</summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            await WriteAsync(context, ex.StatusCode, ex.Code, ex.Message);
        }
        catch (Exception ex)
        {
            // نسجّل نوع الخطأ فقط، ولا نسجّل جسم الطلب (إجابات اللاعب) حسب NFR-11
            logger.LogError("Unhandled exception of type {ExceptionType}", ex.GetType().Name);
            await WriteAsync(context, 500, "INTERNAL_ERROR", "An unexpected error occurred.");
        }
    }

    private static async Task WriteAsync(HttpContext context, int status, string code, string message)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = new { code, message } });
    }
}
