IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51040, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
   OR OBJECT_ID(N'dbo.OrganizationUsers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Locations', N'U') IS NULL
BEGIN
    ;THROW 51041, 'Organization Setup migrations must be applied before this migration.', 1;
END;
GO

IF TYPE_ID(N'dbo.IdList') IS NULL
BEGIN
    CREATE TYPE dbo.IdList AS TABLE (Id BIGINT NOT NULL PRIMARY KEY);
END;
GO

IF OBJECT_ID(N'dbo.StaffLocationAssignments', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.StaffInvitations', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.StaffInvitationLocationIds', N'U') IS NOT NULL
BEGIN
    ;THROW 51042, 'Staff Management migration cannot run because target tables already exist.', 1;
END;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    CREATE TABLE dbo.StaffInvitations
    (
        StaffInvitationId BIGINT IDENTITY(1,1) NOT NULL,
        OrganizationId BIGINT NOT NULL,
        DisplayName NVARCHAR(120) NOT NULL,
        Email NVARCHAR(254) NOT NULL,
        NormalizedEmail NVARCHAR(254) NOT NULL,
        RoleCode VARCHAR(20) NOT NULL,
        TokenHash CHAR(64) NOT NULL,
        ExpiresAtUtc DATETIME2(3) NOT NULL,
        AcceptedAtUtc DATETIME2(3) NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_StaffInvitations_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_StaffInvitations PRIMARY KEY CLUSTERED (StaffInvitationId),
        CONSTRAINT UQ_StaffInvitations_IdOrganization
            UNIQUE (StaffInvitationId, OrganizationId),
        CONSTRAINT FK_StaffInvitations_Organizations
            FOREIGN KEY (OrganizationId)
            REFERENCES dbo.Organizations (OrganizationId),
        CONSTRAINT UQ_StaffInvitations_TokenHash UNIQUE (TokenHash),
        CONSTRAINT CK_StaffInvitations_RoleCode
            CHECK (RoleCode IN ('Staff', 'Admin'))
    );

    CREATE UNIQUE INDEX UX_StaffInvitations_OrganizationPendingEmail
        ON dbo.StaffInvitations (OrganizationId, NormalizedEmail)
        WHERE AcceptedAtUtc IS NULL;

    CREATE TABLE dbo.StaffInvitationLocationIds
    (
        StaffInvitationId BIGINT NOT NULL,
        OrganizationId BIGINT NOT NULL,
        LocationId BIGINT NOT NULL,

        CONSTRAINT PK_StaffInvitationLocationIds
            PRIMARY KEY CLUSTERED (StaffInvitationId, LocationId),
        CONSTRAINT FK_StaffInvitationLocationIds_Invitations
            FOREIGN KEY (StaffInvitationId, OrganizationId)
            REFERENCES dbo.StaffInvitations (StaffInvitationId, OrganizationId),
        CONSTRAINT FK_StaffInvitationLocationIds_Locations
            FOREIGN KEY (OrganizationId, LocationId)
            REFERENCES dbo.Locations (OrganizationId, LocationId)
    );

    CREATE TABLE dbo.StaffLocationAssignments
    (
        OrganizationId BIGINT NOT NULL,
        UserId BIGINT NOT NULL,
        LocationId BIGINT NOT NULL,
        IsActive BIT NOT NULL
            CONSTRAINT DF_StaffLocationAssignments_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_StaffLocationAssignments_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,

        CONSTRAINT PK_StaffLocationAssignments
            PRIMARY KEY CLUSTERED (OrganizationId, UserId, LocationId),
        CONSTRAINT FK_StaffLocationAssignments_Memberships
            FOREIGN KEY (OrganizationId, UserId)
            REFERENCES dbo.OrganizationUsers (OrganizationId, UserId),
        CONSTRAINT FK_StaffLocationAssignments_Locations
            FOREIGN KEY (OrganizationId, LocationId)
            REFERENCES dbo.Locations (OrganizationId, LocationId)
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
    BEGIN
        ROLLBACK TRANSACTION;
    END;

    THROW;
END CATCH;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_GetAll
    @UserId BIGINT,
    @OrganizationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsAuthorized BIT = 0;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users AS u
        INNER JOIN dbo.OrganizationUsers AS ou
            ON ou.UserId = u.UserId
        INNER JOIN dbo.Organizations AS o
            ON o.OrganizationId = ou.OrganizationId
        WHERE u.UserId = @UserId
          AND ou.OrganizationId = @OrganizationId
          AND u.IsActive = 1
          AND ou.IsActive = 1
          AND ou.RoleCode IN ('Owner', 'Admin')
          AND o.IsActive = 1
    )
    BEGIN
        SET @IsAuthorized = 1;
    END;

    SELECT @IsAuthorized AS IsAuthorized;

    SELECT
        u.UserId,
        u.DisplayName,
        u.Email,
        ou.RoleCode,
        CONVERT(BIT, CASE WHEN u.IsActive = 1 AND ou.IsActive = 1 THEN 1 ELSE 0 END) AS IsActive
    FROM dbo.Users AS u
    INNER JOIN dbo.OrganizationUsers AS ou
        ON ou.UserId = u.UserId
    WHERE ou.OrganizationId = @OrganizationId
      AND ou.RoleCode IN ('Staff', 'Admin')
      AND @IsAuthorized = 1
    ORDER BY u.DisplayName, u.UserId;

    SELECT
        assignment.UserId,
        assignment.LocationId,
        location.LocationName,
        assignment.IsActive
    FROM dbo.StaffLocationAssignments AS assignment
    INNER JOIN dbo.Locations AS location
        ON location.OrganizationId = assignment.OrganizationId
       AND location.LocationId = assignment.LocationId
    WHERE assignment.OrganizationId = @OrganizationId
      AND @IsAuthorized = 1
    ORDER BY assignment.UserId, location.LocationName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_Invite
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @DisplayName NVARCHAR(120),
    @Email NVARCHAR(254),
    @NormalizedEmail NVARCHAR(254),
    @RoleCode VARCHAR(20),
    @TokenHash CHAR(64),
    @ExpiresAtUtc DATETIME2(3),
    @LocationIds dbo.IdList READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@DisplayName)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@Email)), N'') IS NULL
       OR @RoleCode NOT IN ('Staff', 'Admin')
    BEGIN
        ;THROW 51140, 'Staff invitation details are invalid.', 1;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM @LocationIds AS requested
        LEFT JOIN dbo.Locations AS location
            ON location.OrganizationId = @OrganizationId
           AND location.LocationId = requested.Id
           AND location.IsActive = 1
        WHERE location.LocationId IS NULL
    )
    BEGIN
        ;THROW 51141, 'Every assigned location must belong to the organization and be active.', 1;
    END;

    DECLARE @OrganizationName NVARCHAR(160);

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Users AS u WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.OrganizationUsers AS ou WITH (UPDLOCK, HOLDLOCK)
                ON ou.UserId = u.UserId
            INNER JOIN dbo.Organizations AS o WITH (UPDLOCK, HOLDLOCK)
                ON o.OrganizationId = ou.OrganizationId
            WHERE u.UserId = @UserId
              AND ou.OrganizationId = @OrganizationId
              AND u.IsActive = 1
              AND ou.IsActive = 1
              AND ou.RoleCode IN ('Owner', 'Admin')
              AND o.IsActive = 1
        )
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN;
        END;

        SELECT @OrganizationName = OrganizationName
        FROM dbo.Organizations
        WHERE OrganizationId = @OrganizationId;

        DELETE mapping
        FROM dbo.StaffInvitationLocationIds AS mapping
        INNER JOIN dbo.StaffInvitations AS invitation
            ON invitation.StaffInvitationId = mapping.StaffInvitationId
           AND invitation.OrganizationId = mapping.OrganizationId
        WHERE invitation.OrganizationId = @OrganizationId
          AND invitation.NormalizedEmail = @NormalizedEmail
          AND invitation.AcceptedAtUtc IS NULL;

        DELETE FROM dbo.StaffInvitations
        WHERE OrganizationId = @OrganizationId
          AND NormalizedEmail = @NormalizedEmail
          AND AcceptedAtUtc IS NULL;

        INSERT INTO dbo.StaffInvitations
        (
            OrganizationId,
            DisplayName,
            Email,
            NormalizedEmail,
            RoleCode,
            TokenHash,
            ExpiresAtUtc
        )
        VALUES
        (
            @OrganizationId,
            @DisplayName,
            @Email,
            @NormalizedEmail,
            @RoleCode,
            @TokenHash,
            @ExpiresAtUtc
        );

        DECLARE @InvitationId BIGINT = CONVERT(BIGINT, SCOPE_IDENTITY());

        INSERT INTO dbo.StaffInvitationLocationIds
        (
            StaffInvitationId,
            OrganizationId,
            LocationId
        )
        SELECT
            @InvitationId,
            @OrganizationId,
            requested.Id
        FROM @LocationIds AS requested;

        COMMIT TRANSACTION;

        SELECT @OrganizationName AS OrganizationName;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_AcceptInvitation
    @TokenHash CHAR(64),
    @PasswordHash NVARCHAR(512)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @InvitationId BIGINT;
        DECLARE @OrganizationId BIGINT;
        DECLARE @DisplayName NVARCHAR(120);
        DECLARE @Email NVARCHAR(254);
        DECLARE @NormalizedEmail NVARCHAR(254);
        DECLARE @RoleCode VARCHAR(20);
        DECLARE @UserId BIGINT;

        SELECT
            @InvitationId = StaffInvitationId,
            @OrganizationId = OrganizationId,
            @DisplayName = DisplayName,
            @Email = Email,
            @NormalizedEmail = NormalizedEmail,
            @RoleCode = RoleCode
        FROM dbo.StaffInvitations WITH (UPDLOCK, HOLDLOCK)
        WHERE TokenHash = @TokenHash
          AND AcceptedAtUtc IS NULL
          AND ExpiresAtUtc > SYSUTCDATETIME();

        IF @InvitationId IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(0 AS BIT);
            RETURN;
        END;

        SELECT @UserId = UserId
        FROM dbo.Users
        WHERE NormalizedEmail = @NormalizedEmail;

        IF @UserId IS NULL
        BEGIN
            INSERT INTO dbo.Users
            (
                DisplayName,
                Email,
                NormalizedEmail,
                PasswordHash,
                IsActive
            )
            VALUES
            (
                @DisplayName,
                @Email,
                @NormalizedEmail,
                @PasswordHash,
                1
            );

            SET @UserId = CONVERT(BIGINT, SCOPE_IDENTITY());
        END
        ELSE
        BEGIN
            UPDATE dbo.Users
            SET DisplayName = @DisplayName,
                PasswordHash = @PasswordHash,
                IsActive = 1,
                UpdatedAtUtc = SYSUTCDATETIME()
            WHERE UserId = @UserId;
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.OrganizationUsers
            WHERE OrganizationId = @OrganizationId
              AND UserId = @UserId
        )
        BEGIN
            INSERT INTO dbo.OrganizationUsers
            (
                OrganizationId,
                UserId,
                RoleCode,
                IsActive
            )
            VALUES
            (
                @OrganizationId,
                @UserId,
                @RoleCode,
                1
            );
        END
        ELSE
        BEGIN
            UPDATE dbo.OrganizationUsers
            SET RoleCode = @RoleCode,
                IsActive = 1
            WHERE OrganizationId = @OrganizationId
              AND UserId = @UserId
              AND RoleCode <> 'Owner';
        END;

        INSERT INTO dbo.StaffLocationAssignments
        (
            OrganizationId,
            UserId,
            LocationId,
            IsActive
        )
        SELECT
            @OrganizationId,
            @UserId,
            mapping.LocationId,
            1
        FROM dbo.StaffInvitationLocationIds AS mapping
        WHERE mapping.StaffInvitationId = @InvitationId
          AND mapping.OrganizationId = @OrganizationId
          AND NOT EXISTS
          (
              SELECT 1
              FROM dbo.StaffLocationAssignments AS assignment
              WHERE assignment.OrganizationId = @OrganizationId
                AND assignment.UserId = @UserId
                AND assignment.LocationId = mapping.LocationId
          );

        UPDATE assignment
        SET IsActive = 1,
            UpdatedAtUtc = SYSUTCDATETIME()
        FROM dbo.StaffLocationAssignments AS assignment
        INNER JOIN dbo.StaffInvitationLocationIds AS mapping
            ON mapping.LocationId = assignment.LocationId
           AND mapping.OrganizationId = assignment.OrganizationId
        WHERE mapping.StaffInvitationId = @InvitationId
          AND mapping.OrganizationId = @OrganizationId
          AND assignment.UserId = @UserId;

        UPDATE dbo.StaffInvitations
        SET AcceptedAtUtc = SYSUTCDATETIME()
        WHERE StaffInvitationId = @InvitationId;

        COMMIT TRANSACTION;
        SELECT CAST(1 AS BIT);
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_Deactivate
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Updated BIT = 0;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users AS u
        INNER JOIN dbo.OrganizationUsers AS ou
            ON ou.UserId = u.UserId
        WHERE u.UserId = @UserId
          AND ou.OrganizationId = @OrganizationId
          AND u.IsActive = 1
          AND ou.IsActive = 1
          AND ou.RoleCode IN ('Owner', 'Admin')
    )
    BEGIN
        UPDATE dbo.OrganizationUsers
        SET IsActive = 0
        WHERE OrganizationId = @OrganizationId
          AND UserId = @StaffUserId
          AND RoleCode IN ('Staff', 'Admin');

        SET @Updated = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;

        UPDATE dbo.StaffLocationAssignments
        SET IsActive = 0,
            UpdatedAtUtc = SYSUTCDATETIME()
        WHERE OrganizationId = @OrganizationId
          AND UserId = @StaffUserId;
    END;

    SELECT @Updated;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_ReplaceLocationAssignments
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationIds dbo.IdList READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS
    (
        SELECT 1
        FROM @LocationIds AS requested
        LEFT JOIN dbo.Locations AS location
            ON location.OrganizationId = @OrganizationId
           AND location.LocationId = requested.Id
           AND location.IsActive = 1
        WHERE location.LocationId IS NULL
    )
    BEGIN
        ;THROW 51142, 'Every assigned location must belong to the organization and be active.', 1;
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.OrganizationUsers AS ou
        INNER JOIN dbo.Users AS u
            ON u.UserId = ou.UserId
        WHERE u.UserId = @UserId
          AND ou.OrganizationId = @OrganizationId
          AND u.IsActive = 1
          AND ou.IsActive = 1
          AND ou.RoleCode IN ('Owner', 'Admin')
    )
       OR NOT EXISTS
    (
        SELECT 1
        FROM dbo.OrganizationUsers
        WHERE OrganizationId = @OrganizationId
          AND UserId = @StaffUserId
          AND IsActive = 1
          AND RoleCode IN ('Staff', 'Admin')
    )
    BEGIN
        SELECT CAST(0 AS BIT);
        RETURN;
    END;

    UPDATE assignment
    SET IsActive = 0,
        UpdatedAtUtc = SYSUTCDATETIME()
    FROM dbo.StaffLocationAssignments AS assignment
    WHERE assignment.OrganizationId = @OrganizationId
      AND assignment.UserId = @StaffUserId;

    INSERT INTO dbo.StaffLocationAssignments
    (
        OrganizationId,
        UserId,
        LocationId,
        IsActive
    )
    SELECT
        @OrganizationId,
        @StaffUserId,
        requested.Id,
        1
    FROM @LocationIds AS requested
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.StaffLocationAssignments AS assignment
        WHERE assignment.OrganizationId = @OrganizationId
          AND assignment.UserId = @StaffUserId
          AND assignment.LocationId = requested.Id
    );

    UPDATE assignment
    SET IsActive = 1,
        UpdatedAtUtc = SYSUTCDATETIME()
    FROM dbo.StaffLocationAssignments AS assignment
    INNER JOIN @LocationIds AS requested
        ON requested.Id = assignment.LocationId
    WHERE assignment.OrganizationId = @OrganizationId
      AND assignment.UserId = @StaffUserId;

    SELECT CAST(1 AS BIT);
END;
GO
