using System.Data;
using AppointmentHub.Application.Organizations.Registration.DTOs;
using AppointmentHub.Application.Organizations.Registration.Exceptions;
using AppointmentHub.Application.Organizations.Registration.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Registration;

public sealed class OrganizationRegistrationRepository : IOrganizationRegistrationRepository
{
    private readonly string _connectionString;

    public OrganizationRegistrationRepository(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public async Task<OrganizationRegistrationResult> RegisterAsync(
        OrganizationRegistrationData registration,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registration);

        var parameters = new DynamicParameters();
        parameters.Add("DisplayName", registration.DisplayName, DbType.String, size: 120);
        parameters.Add("Email", registration.Email, DbType.String, size: 254);
        parameters.Add("NormalizedEmail", registration.NormalizedEmail, DbType.String, size: 254);
        parameters.Add("PasswordHash", registration.PasswordHash, DbType.String, size: 512);
        parameters.Add("OrganizationName", registration.OrganizationName, DbType.String, size: 160);
        parameters.Add("BusinessType", registration.BusinessType, DbType.String, size: 80);
        parameters.Add("ContactEmail", registration.ContactEmail, DbType.String, size: 254);
        parameters.Add("LocationName", registration.LocationName, DbType.String, size: 120);
        parameters.Add("AddressLine1", registration.AddressLine1, DbType.String, size: 200);
        parameters.Add("City", registration.City, DbType.String, size: 100);
        parameters.Add("TimeZoneId", registration.TimeZoneId, DbType.String, size: 100);
        parameters.Add("ContactPhone", registration.ContactPhone, DbType.String, size: 32);
        parameters.Add("AddressLine2", registration.AddressLine2, DbType.String, size: 200);
        parameters.Add("Region", registration.Region, DbType.String, size: 100);
        parameters.Add("PostalCode", registration.PostalCode, DbType.String, size: 20);
        parameters.Add("CountryCode", registration.CountryCode, DbType.AnsiStringFixedLength, size: 2);

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var dbCommand = new CommandDefinition(
            "dbo.usp_Organization_Register",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        try
        {
            return await connection.QuerySingleAsync<OrganizationRegistrationResult>(dbCommand);
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            throw new EmailAlreadyRegisteredException(exception);
        }
    }
}
