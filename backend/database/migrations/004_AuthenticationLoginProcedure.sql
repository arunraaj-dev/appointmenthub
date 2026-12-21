USE [AppointmentHubDB];
GO

CREATE OR ALTER PROCEDURE dbo.usp_Authentication_GetLoginCandidates
    @NormalizedEmail NVARCHAR(254),
    @OrganizationId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.UserId,
        u.DisplayName,
        u.Email,
        u.PasswordHash,
        ou.OrganizationId,
        ou.RoleCode
    FROM dbo.Users AS u
    INNER JOIN dbo.OrganizationUsers AS ou
        ON ou.UserId = u.UserId
    INNER JOIN dbo.Organizations AS o
        ON o.OrganizationId = ou.OrganizationId
    WHERE u.NormalizedEmail = @NormalizedEmail
      AND u.IsActive = 1
      AND ou.IsActive = 1
      AND o.IsActive = 1
      AND (@OrganizationId IS NULL OR ou.OrganizationId = @OrganizationId)
    ORDER BY ou.OrganizationId;
END;
GO
