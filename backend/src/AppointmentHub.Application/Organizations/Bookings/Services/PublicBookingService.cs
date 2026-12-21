using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AppointmentHub.Application.Organizations.Appointments.DTOs;
using AppointmentHub.Application.Organizations.Appointments.Exceptions;
using AppointmentHub.Application.Organizations.Appointments.Repositories;
using AppointmentHub.Application.Organizations.Appointments.Services;
using AppointmentHub.Application.Organizations.Bookings.DTOs;
using AppointmentHub.Application.Organizations.Bookings.Exceptions;
using AppointmentHub.Application.Organizations.Bookings.Repositories;
using AppointmentHub.Application.Organizations.Staff.Availability.DTOs;
using AppointmentHub.Application.Organizations.Staff.Availability.Services;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Bookings.Services;

public sealed class PublicBookingService(
    IPublicBookingRepository repository,
    IStaffAvailabilityService availabilityService,
    IGuestBookingEmailSender emailSender,
    IValidator<RequestGuestBookingVerificationRequest> requestValidator,
    IValidator<ConfirmGuestBookingRequest> confirmValidator)
    : IPublicBookingService
{
    public async Task<PublicBookingSettingsResponse?> GetSettingsAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken)
    {
        var settings = await repository.GetSettingsAsync(
            userId,
            organizationId,
            cancellationToken);

        return settings is null
            ? null
            : new PublicBookingSettingsResponse(settings.PublicSlug, settings.IsEnabled);
    }

    public Task<bool> SetEnabledAsync(
        long userId,
        long organizationId,
        bool isEnabled,
        CancellationToken cancellationToken) =>
        repository.SetEnabledAsync(userId, organizationId, isEnabled, cancellationToken);

    public async Task<IReadOnlyList<PublicBookingOptionResponse>?> GetOptionsAsync(
        string publicSlug,
        CancellationToken cancellationToken)
    {
        var options = await repository.GetOptionsAsync(publicSlug, cancellationToken);

        return options?.Select(option => new PublicBookingOptionResponse(
            option.PublicSlug,
            option.OrganizationName,
            option.LocationId,
            option.LocationName,
            option.AddressLine1,
            option.AddressLine2,
            option.City,
            option.Region,
            option.PostalCode,
            option.CountryCode,
            option.LocationTimeZoneId,
            option.ServiceId,
            option.ServiceName,
            option.ServiceDescription,
            option.DurationMinutes,
            option.Price,
            option.StaffUserId,
            option.StaffDisplayName)).ToArray();
    }

    public Task<AvailabilityResponse?> GetAvailabilityAsync(
        string publicSlug,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        int slotIntervalMinutes,
        CancellationToken cancellationToken) =>
        availabilityService.GetPublicAsync(
            publicSlug,
            staffUserId,
            locationId,
            serviceId,
            date,
            slotIntervalMinutes,
            cancellationToken);

    public async Task<GuestBookingVerificationResponse?> RequestVerificationAsync(
        string publicSlug,
        RequestGuestBookingVerificationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await requestValidator.ValidateAndThrowAsync(request, cancellationToken);

        if (!emailSender.IsConfigured)
        {
            throw new GuestBookingEmailNotConfiguredException();
        }

        var context = await repository.GetContextAsync(
            publicSlug,
            request.StaffUserId,
            request.LocationId,
            request.ServiceId,
            cancellationToken);

        if (context is null)
        {
            return null;
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(context.LocationTimeZoneId);
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
        var today = DateOnly.FromDateTime(localNow.DateTime);
        if (request.Date < today ||
            (request.Date == today && request.StartsAt <= TimeOnly.FromDateTime(localNow.DateTime)))
        {
            throw new AppointmentConflictException(
                new InvalidOperationException("The selected appointment time has already passed."));
        }

        var customerEmail = request.CustomerEmail.Trim();
        var availability = await availabilityService.GetPublicAsync(
            publicSlug,
            request.StaffUserId,
            request.LocationId,
            request.ServiceId,
            request.Date,
            15,
            cancellationToken);

        if (availability is null ||
            availability.Slots.All(slot => slot.StartsAt != request.StartsAt))
        {
            throw new AppointmentConflictException(
                new InvalidOperationException("The selected time is no longer available."));
        }

        var endsAt = request.StartsAt.AddMinutes(context.DurationMinutes);

        if (endsAt < request.StartsAt ||
            !AppointmentTimeConverter.TryConvertToUtc(
                request.Date,
                request.StartsAt,
                timeZone,
                out var startsAtUtc) ||
            !AppointmentTimeConverter.TryConvertToUtc(
                request.Date,
                endsAt,
                timeZone,
                out var endsAtUtc) ||
            endsAtUtc - startsAtUtc != TimeSpan.FromMinutes(context.DurationMinutes))
        {
            throw new AppointmentConflictException(
                new ArgumentException("The selected local time is invalid or ambiguous."));
        }

        var code = RandomNumberGenerator.GetInt32(0, 100_000_000)
            .ToString("D8", CultureInfo.InvariantCulture);
        var salt = RandomNumberGenerator.GetBytes(16);
        var codeHash = HashCode(code, salt);
        var normalizedEmail = customerEmail.ToUpperInvariant();
        var verification = await repository.CreateVerificationAsync(
            publicSlug,
            request with { CustomerEmail = customerEmail },
            startsAtUtc,
            endsAtUtc,
            context,
            salt,
            codeHash,
            normalizedEmail,
            cancellationToken);

        if (verification is null)
        {
            return null;
        }

        await emailSender.SendVerificationCodeAsync(
            customerEmail,
            request.CustomerName,
            context.OrganizationName,
            code,
            new DateTimeOffset(DateTime.SpecifyKind(verification.ExpiresAtUtc, DateTimeKind.Utc)),
            cancellationToken);

        return new GuestBookingVerificationResponse(
            verification.VerificationId,
            new DateTimeOffset(DateTime.SpecifyKind(verification.ExpiresAtUtc, DateTimeKind.Utc)));
    }

    public async Task<AppointmentResponse?> ConfirmVerificationAsync(
        string publicSlug,
        Guid verificationId,
        ConfirmGuestBookingRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await confirmValidator.ValidateAndThrowAsync(request, cancellationToken);

        var salt = await repository.GetVerificationSaltAsync(
            verificationId,
            cancellationToken);

        if (salt is null)
        {
            return null;
        }

        var codeHash = HashCode(request.Code, salt);
        var result = await repository.ConfirmVerificationAsync(
            publicSlug,
            verificationId,
            codeHash,
            cancellationToken);

        return result.OutcomeCode switch
        {
            0 => null,
            1 => throw new GuestBookingCodeException(),
            2 when result.Appointment is not null => ToResponse(result.Appointment),
            _ => throw new InvalidOperationException(
                $"Unexpected guest booking verification result: {result.OutcomeCode}.")
        };
    }

    private static byte[] HashCode(string code, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(code),
            salt,
            120_000,
            HashAlgorithmName.SHA256,
            32);

    private static AppointmentResponse ToResponse(AppointmentData appointment) =>
        new(
            appointment.AppointmentId,
            appointment.StaffUserId,
            appointment.LocationId,
            appointment.ServiceId,
            appointment.ServiceName,
            appointment.LocationTimeZoneId,
            DateOnly.FromDateTime(appointment.AppointmentDate),
            TimeOnly.FromDateTime(appointment.StartsAtLocal),
            TimeOnly.FromDateTime(appointment.EndsAtLocal),
            new DateTimeOffset(DateTime.SpecifyKind(appointment.StartsAtUtc, DateTimeKind.Utc)),
            new DateTimeOffset(DateTime.SpecifyKind(appointment.EndsAtUtc, DateTimeKind.Utc)),
            appointment.DurationMinutes,
            appointment.Price,
            appointment.CustomerName,
            appointment.CustomerPhone,
            appointment.CustomerEmail,
            appointment.Note,
            appointment.StatusCode,
            new DateTimeOffset(DateTime.SpecifyKind(appointment.CreatedAtUtc, DateTimeKind.Utc)));
}
