using System;
using System.Collections.Generic;

namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record DashboardWeeklyTrendDto(
    int WeekNumber,
    string WeekLabel,
    DateTime StartDate,
    DateTime EndDate,
    int TasksCreated,
    int TasksCompleted,
    int TasksInProgress,
    double CompletionRate
);

public sealed record DashboardWeeklyTrendResponse(
    int TotalTasksCreated,
    int TotalTasksCompleted,
    double AverageCompletionRate,
    IReadOnlyList<DashboardWeeklyTrendDto> Weeks
);

