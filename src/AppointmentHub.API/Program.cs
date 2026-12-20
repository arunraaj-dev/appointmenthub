using System.Threading.RateLimiting;
using AppointmentHub.API.Middleware;
using AppointmentHub.Application.Authentication.Login.Repositories;
using AppointmentHub.Application.Authentication.Login.Security;
using AppointmentHub.Application.Authentication.Login.Services;
using AppointmentHub.Application.Authentication.Login.Validators;
using AppointmentHub.Application.Organizations.Registration.Repositories;
using AppointmentHub.Application.Organizations.Current.Repositories;
using AppointmentHub.Application.Organizations.Current.Services;
using AppointmentHub.Application.Organizations.BusinessHours.Repositories;
using AppointmentHub.Application.Organizations.BusinessHours.Services;
using AppointmentHub.Application.Organizations.BusinessHours.Validators;
using AppointmentHub.Application.Organizations.Locations.Repositories;
using AppointmentHub.Application.Organizations.Locations.Services;
using AppointmentHub.Application.Organizations.Locations.Validators;
using AppointmentHub.Application.Organizations.Services.Repositories;
using AppointmentHub.Application.Organizations.Services.Services;
using AppointmentHub.Application.Organizations.Services.Validators;
using AppointmentHub.Application.Organizations.Staff.Repositories;
using AppointmentHub.Application.Organizations.Staff.Security;
using AppointmentHub.Application.Organizations.Staff.Services;
using AppointmentHub.Application.Organizations.Staff.Validators;
using AppointmentHub.Application.Organizations.Staff.Schedules.Repositories;
using AppointmentHub.Application.Organizations.Staff.Schedules.Services;
using AppointmentHub.Application.Organizations.Staff.Schedules.Validators;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Repositories;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Services;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Validators;
using AppointmentHub.Application.Organizations.Staff.Availability.Repositories;
using AppointmentHub.Application.Organizations.Staff.Availability.Services;
using AppointmentHub.Application.Organizations.Appointments.Repositories;
using AppointmentHub.Application.Organizations.Appointments.Services;
using AppointmentHub.Application.Organizations.Appointments.Validators;
using AppointmentHub.Application.Organizations.Bookings.Repositories;
using AppointmentHub.Application.Organizations.Bookings.Services;
using AppointmentHub.Application.Organizations.Bookings.Validators;
using AppointmentHub.Application.Security;
using AppointmentHub.Application.Organizations.Registration.Services;
using AppointmentHub.Application.Organizations.Registration.Validators;
using AppointmentHub.Infrastructure.Authentication;
using AppointmentHub.Infrastructure.Organizations.Registration;
using AppointmentHub.Infrastructure.Organizations.Current;
using AppointmentHub.Infrastructure.Organizations.BusinessHours;
using AppointmentHub.Infrastructure.Organizations.Locations;
using AppointmentHub.Infrastructure.Organizations.Services;
using AppointmentHub.Infrastructure.Organizations.Appointments;
using AppointmentHub.Infrastructure.Organizations.Bookings;
using AppointmentHub.Infrastructure.Organizations.Staff;
using AppointmentHub.Infrastructure.Security;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var connectionString = builder.Configuration.GetConnectionString("AppointmentHub")
    ?? throw new InvalidOperationException(
        "Connection string 'AppointmentHub' is not configured.");

var jwtOptionsSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwtOptions = jwtOptionsSection.Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT settings are not configured.");
var jwtSigningKey = jwtOptions.CreateSigningKey();

builder.Services.Configure<JwtOptions>(jwtOptionsSection);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtSigningKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "email",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/problem+json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too Many Requests",
                Detail = "Too many public booking requests were received. Try again later."
            },
            cancellationToken);
    };
    options.AddPolicy("PublicBookingRead", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 120,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));
    options.AddPolicy("GuestBookingWrite", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 10,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(15)
            }));
});

builder.Services.AddScoped<IAuthenticationRepository>(
    _ => new AuthenticationRepository(connectionString));
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IAccessTokenIssuer, JwtAccessTokenIssuer>();
builder.Services.AddScoped<ICurrentOrganizationRepository>(
    _ => new CurrentOrganizationRepository(connectionString));
builder.Services.AddScoped<ICurrentOrganizationService, CurrentOrganizationService>();
builder.Services.AddScoped<ILocationBusinessHoursRepository>(
    _ => new LocationBusinessHoursRepository(connectionString));
builder.Services.AddScoped<IGetLocationBusinessHoursService, GetLocationBusinessHoursService>();
builder.Services.AddScoped<IUpdateLocationBusinessHoursService, UpdateLocationBusinessHoursService>();
builder.Services.AddScoped<ILocationRepository>(
    _ => new LocationRepository(connectionString));
builder.Services.AddScoped<ILocationManagementService, LocationManagementService>();
builder.Services.AddScoped<IServiceManagementRepository>(
    _ => new ServiceManagementRepository(connectionString));
builder.Services.AddScoped<IServiceManagementService, ServiceManagementService>();
builder.Services.AddScoped<IStaffManagementRepository>(
    _ => new StaffManagementRepository(connectionString));
builder.Services.AddScoped<IStaffManagementService, StaffManagementService>();
builder.Services.AddScoped<IStaffInvitationEmailSender, DevelopmentStaffInvitationEmailSender>();
builder.Services.AddScoped<IStaffWorkScheduleRepository>(
    _ => new StaffWorkScheduleRepository(connectionString));
builder.Services.AddScoped<IStaffWorkScheduleService, StaffWorkScheduleService>();
builder.Services.AddScoped<IStaffTimeOffRepository>(
    _ => new StaffTimeOffRepository(connectionString));
builder.Services.AddScoped<IStaffTimeOffService, StaffTimeOffService>();
builder.Services.AddScoped<IStaffAvailabilityRepository>(
    _ => new StaffAvailabilityRepository(connectionString));
builder.Services.AddScoped<IStaffAvailabilityService, StaffAvailabilityService>();
builder.Services.AddScoped<IAppointmentRepository>(
    _ => new AppointmentRepository(connectionString));
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IPublicBookingRepository>(
    _ => new PublicBookingRepository(connectionString));
builder.Services.AddScoped<IPublicBookingService, PublicBookingService>();
builder.Services.AddScoped<IGuestBookingEmailSender>(serviceProvider =>
    builder.Environment.IsDevelopment()
        ? new DevelopmentGuestBookingEmailSender(
            serviceProvider.GetRequiredService<ILogger<DevelopmentGuestBookingEmailSender>>())
        : new UnconfiguredGuestBookingEmailSender());
builder.Services.AddScoped<IOrganizationRegistrationRepository>(
    _ => new OrganizationRegistrationRepository(connectionString));
builder.Services.AddScoped<IOrganizationRegistrationService, OrganizationRegistrationService>();
builder.Services.AddScoped<IPasswordHashingService, AspNetPasswordHashingService>();
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<UpdateLocationBusinessHoursRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterOrganizationRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateLocationRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateServiceRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<InviteStaffRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<ReplaceStaffWeeklyScheduleRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateStaffTimeOffRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateAppointmentRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<RequestGuestBookingVerificationRequestValidator>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddOperationTransformer((operation, context, _) =>
    {
        var routeValues = context.Description.ActionDescriptor.RouteValues;
        if (string.IsNullOrWhiteSpace(operation.OperationId) &&
            routeValues.TryGetValue("controller", out var controllerName) &&
            routeValues.TryGetValue("action", out var actionName))
        {
            operation.OperationId = $"{controllerName}_{actionName}";
        }

        if (operation.RequestBody?.Content is { } requestContent)
        {
            KeepJsonMediaTypes(requestContent);
        }

        if (operation.Responses is not null)
        {
            foreach (var response in operation.Responses.Values)
            {
                if (response.Content is { } responseContent)
                {
                    KeepJsonMediaTypes(responseContent);
                }
            }
        }

        return Task.CompletedTask;
    });
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

static void KeepJsonMediaTypes<T>(IDictionary<string, T> content)
{
    var supported = content
        .Where(pair =>
            pair.Key.Equals("application/json", StringComparison.OrdinalIgnoreCase) ||
            pair.Key.Equals("application/problem+json", StringComparison.OrdinalIgnoreCase))
        .ToArray();

    if (supported.Length == 0)
    {
        return;
    }

    content.Clear();
    foreach (var mediaType in supported)
    {
        content.Add(mediaType.Key, mediaType.Value);
    }
}
