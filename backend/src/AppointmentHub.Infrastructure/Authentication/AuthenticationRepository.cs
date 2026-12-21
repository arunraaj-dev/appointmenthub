using System.Data;
using AppointmentHub.Application.Authentication.Login.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Authentication;

public sealed class AuthenticationRepository(string connectionString) : IAuthenticationRepository
{
    public async Task<IReadOnlyList<AuthenticationLoginCandidate>> GetLoginCandidatesAsync(
        string normalizedEmail,
        long? organizationId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedEmail);

        var parameters = new DynamicParameters();
        parameters.Add("NormalizedEmail", normalizedEmail, DbType.String, size: 254);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Authentication_GetLoginCandidates",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var candidates = await connection.QueryAsync<AuthenticationLoginCandidate>(command);
        return candidates.AsList();
    }
}
