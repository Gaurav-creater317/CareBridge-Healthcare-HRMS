/*
===============================================================================
  02_HRMS_Indexes.sql
  Creates unique constraints and performance indexes for HRMS tables.
  Consistent with EF Core migration: 20261213153431_AddHrmsFoundation
===============================================================================
*/

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Departments_Name' AND object_id = OBJECT_ID(N'[dbo].[Departments]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Departments_Name] ON [dbo].[Departments] ([Name]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Holidays_Date' AND object_id = OBJECT_ID(N'[dbo].[Holidays]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Holidays_Date] ON [dbo].[Holidays] ([Date]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Employees_EmployeeCode' AND object_id = OBJECT_ID(N'[dbo].[Employees]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Employees_EmployeeCode] ON [dbo].[Employees] ([EmployeeCode]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Employees_Email' AND object_id = OBJECT_ID(N'[dbo].[Employees]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Employees_Email] ON [dbo].[Employees] ([Email])
    WHERE [Email] IS NOT NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Employees_UserId' AND object_id = OBJECT_ID(N'[dbo].[Employees]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Employees_UserId] ON [dbo].[Employees] ([UserId])
    WHERE [UserId] IS NOT NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Employees_DepartmentId_EmploymentStatus' AND object_id = OBJECT_ID(N'[dbo].[Employees]'))
BEGIN
    CREATE INDEX [IX_Employees_DepartmentId_EmploymentStatus] ON [dbo].[Employees] ([DepartmentId], [EmploymentStatus]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AttendanceRecords_Date' AND object_id = OBJECT_ID(N'[dbo].[AttendanceRecords]'))
BEGIN
    CREATE INDEX [IX_AttendanceRecords_Date] ON [dbo].[AttendanceRecords] ([Date]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AttendanceRecords_EmployeeId_Date' AND object_id = OBJECT_ID(N'[dbo].[AttendanceRecords]'))
BEGIN
    CREATE UNIQUE INDEX [IX_AttendanceRecords_EmployeeId_Date] ON [dbo].[AttendanceRecords] ([EmployeeId], [Date]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LeaveRequests_EmployeeId' AND object_id = OBJECT_ID(N'[dbo].[LeaveRequests]'))
BEGIN
    CREATE INDEX [IX_LeaveRequests_EmployeeId] ON [dbo].[LeaveRequests] ([EmployeeId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LeaveRequests_ReviewedByUserId' AND object_id = OBJECT_ID(N'[dbo].[LeaveRequests]'))
BEGIN
    CREATE INDEX [IX_LeaveRequests_ReviewedByUserId] ON [dbo].[LeaveRequests] ([ReviewedByUserId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LeaveRequests_Status_FromDate' AND object_id = OBJECT_ID(N'[dbo].[LeaveRequests]'))
BEGIN
    CREATE INDEX [IX_LeaveRequests_Status_FromDate] ON [dbo].[LeaveRequests] ([Status], [FromDate]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SalaryComponents_SalaryConfigurationId' AND object_id = OBJECT_ID(N'[dbo].[SalaryComponents]'))
BEGIN
    CREATE INDEX [IX_SalaryComponents_SalaryConfigurationId] ON [dbo].[SalaryComponents] ([SalaryConfigurationId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PayrollRuns_PayrollMonth' AND object_id = OBJECT_ID(N'[dbo].[PayrollRuns]'))
BEGIN
    CREATE UNIQUE INDEX [IX_PayrollRuns_PayrollMonth] ON [dbo].[PayrollRuns] ([PayrollMonth]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PayrollRuns_ProcessedByUserId' AND object_id = OBJECT_ID(N'[dbo].[PayrollRuns]'))
BEGIN
    CREATE INDEX [IX_PayrollRuns_ProcessedByUserId] ON [dbo].[PayrollRuns] ([ProcessedByUserId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payslips_EmployeeId' AND object_id = OBJECT_ID(N'[dbo].[Payslips]'))
BEGIN
    CREATE INDEX [IX_Payslips_EmployeeId] ON [dbo].[Payslips] ([EmployeeId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payslips_PayrollRunId_EmployeeId' AND object_id = OBJECT_ID(N'[dbo].[Payslips]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Payslips_PayrollRunId_EmployeeId] ON [dbo].[Payslips] ([PayrollRunId], [EmployeeId]);
END
GO
