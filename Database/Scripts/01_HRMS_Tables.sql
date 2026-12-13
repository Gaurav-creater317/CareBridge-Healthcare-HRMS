/*
===============================================================================
  01_HRMS_Tables.sql
  Creates the HRMS tables in HealthcareManagementDb (Microsoft SQL Server).
  Consistent with EF Core migration: 20261213153431_AddHrmsFoundation
  Prerequisite: Existing Healthcare tables (including dbo.Users) must exist.
===============================================================================
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'[dbo].[Departments]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Departments] (
        [Id]          INT            IDENTITY(1, 1) NOT NULL,
        [Name]        NVARCHAR(100)  NOT NULL,
        [Description] NVARCHAR(250)  NULL,
        [IsActive]    BIT            NOT NULL CONSTRAINT [DF_Departments_IsActive] DEFAULT (CAST(1 AS BIT)),
        [CreatedAt]   DATETIME2      NOT NULL,
        [UpdatedAt]   DATETIME2      NOT NULL,
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
    );
END
GO

IF OBJECT_ID(N'[dbo].[Holidays]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Holidays] (
        [Id]        INT            IDENTITY(1, 1) NOT NULL,
        [Date]      DATE           NOT NULL,
        [Name]      NVARCHAR(150)  NOT NULL,
        [CreatedAt] DATETIME2      NOT NULL,
        [UpdatedAt] DATETIME2      NOT NULL,
        CONSTRAINT [PK_Holidays] PRIMARY KEY ([Id])
    );
END
GO

IF OBJECT_ID(N'[dbo].[SalaryConfigurations]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SalaryConfigurations] (
        [Id]                         INT             IDENTITY(1, 1) NOT NULL,
        [ConfigName]                 NVARCHAR(100)   NOT NULL,
        [IsActive]                   BIT             NOT NULL,
        [BasicPercent]               DECIMAL(5, 2)   NOT NULL,
        [HraPercent]                 DECIMAL(5, 2)   NOT NULL,
        [OtStartsAfterHours]         DECIMAL(5, 2)   NOT NULL,
        [OtMultiplier]               DECIMAL(5, 2)   NOT NULL,
        [NightShiftAllowance]        DECIMAL(18, 2)  NOT NULL,
        [PfEnabled]                  BIT             NOT NULL,
        [PfRatePercent]              DECIMAL(5, 2)   NOT NULL,
        [PfCapAmount]                DECIMAL(18, 2)  NOT NULL,
        [EsiEnabled]                 BIT             NOT NULL,
        [EsiRatePercent]             DECIMAL(5, 2)   NOT NULL,
        [EsiGrossLimit]              DECIMAL(18, 2)  NOT NULL,
        [ProfessionalTaxEnabled]     BIT             NOT NULL,
        [ProfessionalTaxAmount]      DECIMAL(18, 2)  NOT NULL,
        [ProfessionalTaxMinEarnings] DECIMAL(18, 2)  NOT NULL,
        [TdsEnabled]                 BIT             NOT NULL,
        [TdsStandardDeduction]       DECIMAL(18, 2)  NOT NULL,
        [TdsCessPercent]             DECIMAL(5, 2)   NOT NULL,
        [CreatedAt]                  DATETIME2       NOT NULL,
        [UpdatedAt]                  DATETIME2       NOT NULL,
        CONSTRAINT [PK_SalaryConfigurations] PRIMARY KEY ([Id])
    );
END
GO

IF OBJECT_ID(N'[dbo].[Employees]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Employees] (
        [Id]                 INT             IDENTITY(1, 1) NOT NULL,
        [EmployeeCode]       NVARCHAR(30)    NOT NULL,
        [FirstName]          NVARCHAR(100)   NOT NULL,
        [LastName]           NVARCHAR(100)   NOT NULL,
        [Email]              NVARCHAR(150)   NULL,
        [Phone]              NVARCHAR(20)    NOT NULL,
        [Designation]        NVARCHAR(100)   NOT NULL,
        [DepartmentId]       INT             NOT NULL,
        [Shift]              NVARCHAR(20)    NOT NULL,
        [MonthlyGrossSalary] DECIMAL(18, 2)  NOT NULL,
        [DateOfJoining]      DATE            NOT NULL,
        [EmploymentStatus]   NVARCHAR(30)    NOT NULL,
        [UserId]             INT             NULL,
        [CreatedAt]          DATETIME2       NOT NULL,
        [UpdatedAt]          DATETIME2       NOT NULL,
        CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Employees_Departments_DepartmentId] FOREIGN KEY ([DepartmentId])
            REFERENCES [dbo].[Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Employees_Users_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE SET NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[SalaryComponents]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SalaryComponents] (
        [Id]                    INT             IDENTITY(1, 1) NOT NULL,
        [SalaryConfigurationId] INT             NOT NULL,
        [Name]                  NVARCHAR(100)   NOT NULL,
        [ComponentType]         NVARCHAR(20)    NOT NULL,
        [CalculationMode]       NVARCHAR(30)    NOT NULL,
        [Value]                 DECIMAL(18, 2)  NOT NULL,
        [IsActive]              BIT             NOT NULL,
        [CreatedAt]             DATETIME2       NOT NULL,
        [UpdatedAt]             DATETIME2       NOT NULL,
        CONSTRAINT [PK_SalaryComponents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SalaryComponents_SalaryConfigurations_SalaryConfigurationId] FOREIGN KEY ([SalaryConfigurationId])
            REFERENCES [dbo].[SalaryConfigurations] ([Id]) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'[dbo].[AttendanceRecords]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceRecords] (
        [Id]               INT            IDENTITY(1, 1) NOT NULL,
        [EmployeeId]       INT            NOT NULL,
        [Date]             DATE           NOT NULL,
        [Status]           NVARCHAR(20)   NOT NULL,
        [CheckInTime]      TIME           NULL,
        [CheckOutTime]     TIME           NULL,
        [WorkedHours]      DECIMAL(5, 2)  NOT NULL,
        [IsLate]           BIT            NOT NULL,
        [IsManualOverride] BIT            NOT NULL,
        [Remarks]          NVARCHAR(250)  NULL,
        [CreatedAt]        DATETIME2      NOT NULL,
        [UpdatedAt]        DATETIME2      NOT NULL,
        CONSTRAINT [PK_AttendanceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AttendanceRecords_Employees_EmployeeId] FOREIGN KEY ([EmployeeId])
            REFERENCES [dbo].[Employees] ([Id]) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'[dbo].[LeaveRequests]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LeaveRequests] (
        [Id]               INT            IDENTITY(1, 1) NOT NULL,
        [EmployeeId]       INT            NOT NULL,
        [LeaveType]        NVARCHAR(20)   NOT NULL,
        [FromDate]         DATE           NOT NULL,
        [ToDate]           DATE           NOT NULL,
        [Reason]           NVARCHAR(500)  NOT NULL,
        [Status]           NVARCHAR(20)   NOT NULL,
        [ReviewedByUserId] INT            NULL,
        [ReviewedAt]       DATETIME2      NULL,
        [ReviewerNotes]    NVARCHAR(500)  NULL,
        [CreatedAt]        DATETIME2      NOT NULL,
        [UpdatedAt]        DATETIME2      NOT NULL,
        CONSTRAINT [PK_LeaveRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LeaveRequests_Employees_EmployeeId] FOREIGN KEY ([EmployeeId])
            REFERENCES [dbo].[Employees] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_LeaveRequests_Users_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE SET NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[PayrollRuns]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PayrollRuns] (
        [Id]                 INT             IDENTITY(1, 1) NOT NULL,
        [PayrollMonth]       NVARCHAR(7)     NOT NULL,
        [Status]             NVARCHAR(20)    NOT NULL,
        [TotalGrossEarnings] DECIMAL(18, 2)  NOT NULL,
        [TotalDeductions]    DECIMAL(18, 2)  NOT NULL,
        [TotalNetPay]        DECIMAL(18, 2)  NOT NULL,
        [TotalLopAmount]     DECIMAL(18, 2)  NOT NULL,
        [LockedAt]           DATETIME2       NULL,
        [ApprovedAt]         DATETIME2       NULL,
        [DisbursedAt]        DATETIME2       NULL,
        [ProcessedByUserId]  INT             NULL,
        [CreatedAt]          DATETIME2       NOT NULL,
        [UpdatedAt]          DATETIME2       NOT NULL,
        CONSTRAINT [PK_PayrollRuns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PayrollRuns_Users_ProcessedByUserId] FOREIGN KEY ([ProcessedByUserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE SET NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[Payslips]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Payslips] (
        [Id]                     INT             IDENTITY(1, 1) NOT NULL,
        [PayrollRunId]           INT             NOT NULL,
        [EmployeeId]             INT             NOT NULL,
        [TotalDays]              INT             NOT NULL,
        [PaidDays]               DECIMAL(5, 2)   NOT NULL,
        [LopDays]                DECIMAL(5, 2)   NOT NULL,
        [OvertimeHours]          DECIMAL(5, 2)   NOT NULL,
        [NightShifts]            INT             NOT NULL,
        [BasicAmount]            DECIMAL(18, 2)  NOT NULL,
        [HraAmount]              DECIMAL(18, 2)  NOT NULL,
        [SpecialAllowanceAmount] DECIMAL(18, 2)  NOT NULL,
        [OvertimeAmount]         DECIMAL(18, 2)  NOT NULL,
        [NightAllowanceAmount]   DECIMAL(18, 2)  NOT NULL,
        [CustomEarningsAmount]   DECIMAL(18, 2)  NOT NULL,
        [CustomEarningsJson]     NVARCHAR(MAX)   NULL,
        [GrossEarnings]          DECIMAL(18, 2)  NOT NULL,
        [PfAmount]               DECIMAL(18, 2)  NOT NULL,
        [EsiAmount]              DECIMAL(18, 2)  NOT NULL,
        [ProfessionalTaxAmount]  DECIMAL(18, 2)  NOT NULL,
        [TdsAmount]              DECIMAL(18, 2)  NOT NULL,
        [CustomDeductionsAmount] DECIMAL(18, 2)  NOT NULL,
        [CustomDeductionsJson]   NVARCHAR(MAX)   NULL,
        [TotalDeductions]        DECIMAL(18, 2)  NOT NULL,
        [NetPay]                 DECIMAL(18, 2)  NOT NULL,
        [LopAmount]              DECIMAL(18, 2)  NOT NULL,
        [AttentionFlag]          NVARCHAR(50)    NULL,
        [CreatedAt]              DATETIME2       NOT NULL,
        [UpdatedAt]              DATETIME2       NOT NULL,
        CONSTRAINT [PK_Payslips] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payslips_Employees_EmployeeId] FOREIGN KEY ([EmployeeId])
            REFERENCES [dbo].[Employees] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Payslips_PayrollRuns_PayrollRunId] FOREIGN KEY ([PayrollRunId])
            REFERENCES [dbo].[PayrollRuns] ([Id]) ON DELETE CASCADE
    );
END
GO
