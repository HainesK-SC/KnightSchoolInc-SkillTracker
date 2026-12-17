using Capstone.Identity.API.Auth;
using Capstone.Identity.API.Common;
using Capstone.Identity.API.Config;
using Capstone.Identity.API.Data;
using Capstone.Identity.API.Data.Seeding;
using Capstone.Identity.API.Mail;
using Capstone.Identity.API.Models;
using Capstone.Identity.API.Repositories;
using Capstone.Identity.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Amazon.SimpleEmailV2;

namespace Capstone.Identity.API
{ 
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            // This forces enums to display their given values, 
            // and not the underlying int they are associated with
            builder.Services.AddControllers()
                .AddJsonOptions(options => 
                    options.JsonSerializerOptions.Converters.Add(
                        new JsonStringEnumConverter(allowIntegerValues: false)));

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            // Register the DbContext class
            // Retrieve ConnectionString
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

            // Bind and validate JwtOptions
            builder.Services.AddOptions<JwtOptions>()
                .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Reading JwtBearer
            var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
                ?? throw new InvalidOperationException("Jwt section is not configured");

            // Registering and Configuring Identity
            builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 10;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
                options.SignIn.RequireConfirmedAccount = true;
                options.User.RequireUniqueEmail = false; // this is done for null dummy accounts not throwing errors
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            // JWT Authentication to override default cookie auth
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = jwt.GetSigningKey(),
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("AuthCookieDebug");

                        logger.LogInformation(
                            "Looking for cookie {ExpectedName}. Cookies received: [{ReceivedNames}]",
                            AuthCookie.Name,
                            string.Join(", ", context.Request.Cookies.Keys));

                        context.Token = context.Request.Cookies[AuthCookie.Name];
                        return Task.CompletedTask;
                    }
                };
            });

            // Setting default authorization
            builder.Services.AddAuthorization(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });

            builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
            {
                options.TokenLifespan = TimeSpan.FromMinutes(15);
            });

            // Defining CORS policy
            const string FrontendCorsPolicy = "Frontend";

            var allowedOrigins = builder.Configuration
                .GetSection("Cors:AllowedOrigins")
                .Get<string[]>() ?? [];

            builder.Services.AddCors(options =>
            {
                options.AddPolicy(FrontendCorsPolicy, policy =>
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
            });

            // Repository registrations
            builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
            builder.Services.AddScoped<IUserQueryRepository, UserQueryRepository>();
            builder.Services.AddScoped<IDisciplineRepository, DisciplineRepository>();
            builder.Services.AddScoped<ISkillRepository, SkillRepository>();
            builder.Services.AddScoped<IParticipantSkillProgressRepository, ParticipantSkillProgressRepository>();
            builder.Services.AddScoped<IEventRepository, EventRepository>();
            builder.Services.AddScoped<IEventStaffRepository, EventStaffRepository>();
            builder.Services.AddScoped<IEventSkillRepository, EventSkillRepository>();
            builder.Services.AddScoped<IEventEnrollmentRepository, EventEnrollmentRepository>();

            // Service registrations
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<IAuthService,  AuthService>();
            builder.Services.AddSingleton<IDisplayNameGenerator, DisplayNameGenerator>();
            builder.Services.AddScoped<ITokenService, TokenService>();
            builder.Services.AddScoped<IApplicationUserService, ApplicationUserService>();
            builder.Services.AddScoped<ISkillService, SkillService>();
            builder.Services.AddScoped<ISkillProgressService, SkillProgressService>();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddScoped<ISkillTreeService, SkillTreeService>();
            builder.Services.AddScoped<IEventService, EventService>();
            builder.Services.AddScoped<IEventStaffService, EventStaffService>();
            builder.Services.AddScoped<IEventSkillService, EventSkillService>();
            builder.Services.AddScoped<IEventEnrollmentService, EventEnrollmentService>();
            builder.Services.AddScoped<IEventSkillProgressService, EventSkillProgressService>();
            builder.Services.AddScoped<IPlaceholderService, PlaceholderService>();

            builder.Services
                .AddOptions<EmailOptions>()
                .Bind(builder.Configuration.GetSection(EmailOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();

            builder.Services
                .AddOptions<AppOptions>()
                .Bind(builder.Configuration.GetSection(AppOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddSingleton<EmailTemplates>();

            builder.Services.AddDataProtection()
                .PersistKeysToDbContext<AppDbContext>()
                .SetApplicationName("KnightSchool");

            // Rate-limiting for email sending based on IP
            // This was completely at the behest of AI when it reviewed my code.

            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Up to 5 email-sending requests per IP address every 15 minutes
                options.AddPolicy("email-sending", httpContext =>
                {
                    var clientIp = "unknown";
                    if (httpContext.Connection.RemoteIpAddress is not null)
                    {
                        clientIp = httpContext.Connection.RemoteIpAddress.ToString();
                    }

                    return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(15),
                        QueueLimit = 0
                    });
                });
            });

            builder.Services.AddOptions<EmailOptions>()
                .Bind(builder.Configuration.GetSection(EmailOptions.SectionName))
                .ValidateDataAnnotations()
                .Validate(options =>
                {
                    if (options.Provider != EmailProvider.Smtp)
                    {
                        return true;
                    }
                    if (string.IsNullOrWhiteSpace(options.Host))
                    {
                        return false;
                    }
                    return options.Port > 0 && options.Port <= 65535;
                }, "Email:Host and a valid Email:Port are required when Email:Provider is Smtp.")
                .ValidateOnStart();

                // Pick the sender once, at startup
                var emailProvider = builder.Configuration.GetValue<EmailProvider>("Email:Provider");

                if (emailProvider == EmailProvider.Ses)
                {
                    // No arguments: the SDK finds credentials (the instance role) and the region (AWS_REGION) itself
                    builder.Services.AddSingleton<IAmazonSimpleEmailServiceV2>(_ => new AmazonSimpleEmailServiceV2Client());
                    builder.Services.AddScoped<IEmailSender, SesEmailSender>();
                }
                else
                {
                    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
                }

                var app = builder.Build();

                // Applying database migrations
                await DatabaseMigrator.MigrateIfEnabledAsync(app);

                // Identity Seeding
                await IdentitySeeder.SeedAsync(app.Services);

                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment())
                {
                    app.MapOpenApi();
                }

                app.UseHttpsRedirection();

                app.UseExceptionHandler();
                app.UseCors(FrontendCorsPolicy);
                app.UseAuthentication();
                app.UseAuthorization();

                app.UseRateLimiter();

                app.MapControllers();

                app.Run();
            }
        }
        }
