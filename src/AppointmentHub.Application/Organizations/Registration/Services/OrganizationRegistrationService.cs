using AppointmentHub.Application.Organizations.Registration.DTOs;
using AppointmentHub.Application.Organizations.Registration.Repositories;
using AppointmentHub.Application.Security;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Registration.Services;

public sealed class OrganizationRegistrationService(
    IOrganizationRegistrationRepository repository,
    IPasswordHashingService passwordHashingService,
    IValidator<RegisterOrganizationRequest> validator) : IOrganizationRegistrationService
{
    public async Task<OrganizationRegistrationResult> RegisterAsync(
        RegisterOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var passwordHash = passwordHashingService.HashPassword(request.Password);
        var registration = OrganizationRegistrationData.From(request, passwordHash);

        return await repository.RegisterAsync(registration, cancellationToken);
    }
}
