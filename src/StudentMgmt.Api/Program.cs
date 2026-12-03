using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using StudentMgmt.Api.DTOs;
using StudentMgmt.Api.Middleware;
using StudentMgmt.Api.Repositories;
using StudentMgmt.Api.Services;
using StudentMgmt.Api.Settings;

// Program.cs has two halves:
//   1) builder.Services...  = REGISTER services in the DI container
//   2) app.Use...           = build the request PIPELINE (order matters!)

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------- 1. Settings
// Bind the "Jwt" section of appsettings.json to the JwtSettings class.
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
                  ?? throw new InvalidOperationException("The 'Jwt' section is missing in appsettings.json.");

// ---------------------------------------------------------------- 2. Controllers
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // When a DTO fails its Data Annotations, return OUR ErrorResponse shape
        // (instead of the default ProblemDetails) so all errors look the same.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value!.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

            return new BadRequestObjectResult(
                new ErrorResponse(StatusCodes.Status400BadRequest, "One or more validation errors occurred.", errors));
        };
    });

// ---------------------------------------------------------------- 3. Dependency Injection
// "When someone asks for IStudentRepository, give them a StudentRepository."
// Scoped = one instance per HTTP request.
builder.Services.AddScoped<IStudentRepository, StudentRepository>();

// ---- AUTH (removable) - see README "Removing the auth endpoints" ----
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IAuthService, AuthService>();
// ---- END AUTH ----

// ---------------------------------------------------------------- 4. JWT authentication
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme) // "Bearer" is the default scheme
    .AddJwtBearer(options =>
    {
        // Keep claim names exactly as written in the token ("sub", "name", "role")
        // instead of converting them to long Microsoft URLs.
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,                                   // signature must match our key
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateLifetime = true,                                           // reject expired tokens
            ClockSkew = TimeSpan.Zero,                                         // no extra grace period
            NameClaimType = "name",
            RoleClaimType = "role"                                             // used by [Authorize(Roles = ...)]
        };

        // By default 401/403 have an EMPTY body. Write our JSON ErrorResponse instead.
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse(); // skip the default empty 401
                await ErrorResponseWriter.WriteAsync(context.HttpContext, StatusCodes.Status401Unauthorized,
                    "You are not logged in or your token is invalid/expired.");
            },
            OnForbidden = async context =>
            {
                await ErrorResponseWriter.WriteAsync(context.HttpContext, StatusCodes.Status403Forbidden,
                    "You do not have permission to perform this action.");
            }
        };
    });
builder.Services.AddAuthorization();

// ---------------------------------------------------------------- 5. CORS
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)   // only these browser origins may call the API
        .AllowAnyHeader()              // e.g. Authorization, Content-Type
        .AllowAnyMethod());            // GET, POST, PUT, DELETE
});

// ---------------------------------------------------------------- 6. Swagger (with "Authorize" button)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "StudentMgmt API (App 1 - ADO.NET)", Version = "v1" });

    // Describe how the token is sent, so Swagger UI shows the "Authorize" button.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste ONLY the token from /api/auth/login (Swagger adds 'Bearer ' for you)."
    });

    // Send that token with every request made from Swagger UI.
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ---------------------------------------------------------------- 7. HTTP pipeline (ORDER MATTERS)
app.UseMiddleware<ExceptionHandlingMiddleware>(); // first, so it catches errors from everything after it

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();    // /swagger/v1/swagger.json
    app.UseSwaggerUI();  // /swagger
}

app.UseDefaultFiles();   // "/" -> wwwroot/index.html (the AngularJS app)
app.UseStaticFiles();    // serve files from wwwroot (js, css, html)

app.UseCors("Frontend");
app.UseAuthentication(); // WHO are you?  (reads the JWT)
app.UseAuthorization();  // WHAT may you do? (checks [Authorize] / roles)

app.MapControllers();

app.Run();

// Makes the auto-generated Program class visible to the test project
// (WebApplicationFactory<Program> in the role tests).
public partial class Program { }
