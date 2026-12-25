using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace EduEscape.Api.Documentation;

/// <summary>Error reply of every endpoint. Documentation only: ExceptionHandlingMiddleware writes the real one.</summary>
public record ErrorResponse(ErrorDetails Error);

/// <param name="Code">Fixed code for programs, for example VALIDATION_ERROR.</param>
/// <param name="Message">Text for people.</param>
public record ErrorDetails(string Code, string Message);

/// <summary>The interactive OpenAPI page at /swagger: both actors, headers, bodies and reply codes.</summary>
public static class ApiDocumentation
{
    public static void AddApiDocumentation(this IServiceCollection services) => services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "EduEscape VR API",
            Version = "v1",
            Description =
                "**Player** (VR game): no login and no header. Reads devices and questions, sends the five answers.\n\n" +
                "**Administrator** (admin panel): log in with `POST /api/v1/admin/login`, press **Authorize** and paste the " +
                "`accessToken`. It is sent as the header `Authorization: Bearer <token>` and is valid for 60 minutes.\n\n" +
                "Bodies are `application/json`. Errors look like `{ \"error\": { \"code\": \"...\", \"message\": \"...\" } }`; " +
                "401 for a missing, wrong or expired token has no body. Players' answers and scores are never stored."
        });
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header
        });
        c.OperationFilter<AdminOperationFilter>();
        c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"));
    });

    /// <summary>Shows the lock and the 401/403 replies only on endpoints that need the administrator.</summary>
    private sealed class AdminOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var admin = context.MethodInfo.GetCustomAttribute<AuthorizeAttribute>() is not null;
            operation.Tags = [new OpenApiTag { Name = admin || context.MethodInfo.Name == "Login" ? "Administrator" : "Player" }];
            if (!admin) return;

            operation.Responses["401"] = new OpenApiResponse { Description = "Token missing, wrong or expired" };
            operation.Responses["403"] = new OpenApiResponse { Description = "The token is not an administrator token" };
            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = []
                }
            ];
        }
    }
}
