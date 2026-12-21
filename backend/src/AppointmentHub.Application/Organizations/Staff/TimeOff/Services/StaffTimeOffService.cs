using AppointmentHub.Application.Organizations.Staff.TimeOff.DTOs;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Repositories;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Validators;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Staff.TimeOff.Services;

public sealed class StaffTimeOffService(
    IStaffTimeOffRepository repository,
    IValidator<CreateStaffTimeOffRequest> validator)
    : IStaffTimeOffService
{
    public Task<IReadOnlyList<StaffTimeOffResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken) =>
        repository.GetAllAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            fromDate,
            toDate,
            cancellationToken);

    public Task<StaffTimeOffResponse?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long timeOffId,
        CancellationToken cancellationToken) =>
        repository.GetAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            timeOffId,
            cancellationToken);

    public async Task<StaffTimeOffResponse?> CreateAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        CreateStaffTimeOffRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        return await repository.CreateAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            request,
            cancellationToken);
    }

    public Task<bool> CancelAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long timeOffId,
        CancellationToken cancellationToken) =>
        repository.CancelAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            timeOffId,
            cancellationToken);
}
