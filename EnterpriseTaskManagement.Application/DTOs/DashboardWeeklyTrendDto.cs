using System;
using System.Collections.Generic;

namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record DashboardWeeklyTrendDto(
    int WeekNumber,
    string WeekLabel,
    DateTime StartDate,
    DateTime EndDate,
    int TasksCreated,
    int TasksCompleted
);

public sealed record DashboardWeeklyTrendResponse(
    int TotalTasksCreated,
    int TotalTasksCompleted,
    IReadOnlyList<DashboardWeeklyTrendDto> Weeks
);

