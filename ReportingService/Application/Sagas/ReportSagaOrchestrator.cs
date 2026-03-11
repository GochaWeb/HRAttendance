using System.Text.Json;
using Microsoft.Extensions.Logging;
using ReportingService.Application;
using ReportingService.Domain;
using ReportingService.Infrastructure;

namespace ReportingService.Application.Sagas;

// ─────────────────────────────────────────
// SAGA ORCHESTRATOR — The Central Brain
//
// A Saga is a sequence of steps that each have a
// corresponding COMPENSATION (undo) action.
//
// WHY Saga and not a single DB transaction?
// Because in microservices, data lives in different
// databases. You CANNOT span a single transaction
// across service boundaries. Saga is the solution.//
// We use ORCHESTRATION style (not choreography):
//   → One class controls the full flow
//   → Easier to read, debug, and reason about
//   → The orchestrator decides what happens on failure
//
// Flow:
//   Step 1: Create report (Pending)
//   Step 2: Collect attendance data
//   Step 3: Calculate hours
//   Step 4: Generate PDF
//   Step 5: Mark Completed
//
// On any failure → CompensateAsync() runs:
//   → Mark report as Failed in DB
//   → Publish ReportFailed event to Kafka  ← NEW
//     so other services (Notification) can react
// ─────────────────────────────────────────
public class ReportSagaOrchestrator
{
    private readonly IReportRepository _repository;
    private readonly ILogger<ReportSagaOrchestrator> _logger;
    private readonly IEventPublisher _eventPublisher;

    // ─────────────────────────────────────────
    // IEventPublisher is injected — NOT KafkaEventPublisher
    // The Saga doesn't know it's Kafka under the hood.
    // Tomorrow you could swap Kafka for Azure Service Bus
    // by registering a different implementation in Program.cs.
    // This class would not change at all. That's the point.
    // ─────────────────────────────────────────
    public ReportSagaOrchestrator(
        IReportRepository repository,
        ILogger<ReportSagaOrchestrator> logger,
        IEventPublisher eventPublisher)
    {
        _repository = repository;
        _logger = logger;
        _eventPublisher = eventPublisher;
    }

    public async Task<Guid> StartAsync(Guid employeeId, int month, int year)
    {
        // ─────────────────────────────────────────
        // Step 1 — Create report (Saga starts)
        // ReportId is the SagaId — ties all steps together
        // Status starts as "Pending"
        // ─────────────────────────────────────────
        var report = Report.Create(employeeId, month, year);
        await _repository.AddReportAsync(report);

        _logger.LogInformation(
            "Saga started for EmployeeId {EmployeeId} | SagaId {SagaId}",
            employeeId, report.Id);

        try
        {
            // ─────────────────────────────────────────
            // Step 2 — Collect attendance data
            // Read from reporting_db (already synced from Kafka)
            // ─────────────────────────────────────────
            var attendanceData = await _repository
                .GetAttendanceDataAsync(employeeId, month, year);

            _logger.LogInformation(
                "SagaId {SagaId} | Step 2 complete. Found {Count} records.",
                report.Id, attendanceData.Count);

            // ─────────────────────────────────────────
            // Step 3 — Calculate hours worked
            // Business logic: each record = 8 hours
            // In production: use CheckOut - CheckIn
            // ─────────────────────────────────────────
            var totalHours = CalculateHours(attendanceData);
            report.AddHours(totalHours);

            _logger.LogInformation(
                "SagaId {SagaId} | Step 3 complete. Total hours: {Hours}",
                report.Id, totalHours);

            // ─────────────────────────────────────────
            // Step 4 — Generate PDF (simulated)
            // This is where failures are most likely.
            // To test compensation: uncomment the throw below
            // ─────────────────────────────────────────
            await GeneratePdfAsync(report);

            _logger.LogInformation(
                "SagaId {SagaId} | Step 4 complete. PDF generated.",
                report.Id);

            // ─────────────────────────────────────────
            // Step 5 — Mark report completed
            // Saga ends successfully
            // ─────────────────────────────────────────
            report.MarkCompleted();
            await _repository.UpdateReportAsync(report);

            _logger.LogInformation(
                "SagaId {SagaId} | Saga completed successfully.",
                report.Id);

            return report.Id;
        }
        catch (Exception ex)
        {
            // ─────────────────────────────────────────
            // ANY step failed → run compensation
            // We pass the exception message so the event
            // carries the actual reason of failure
            // ─────────────────────────────────────────
            _logger.LogError(ex,
                "SagaId {SagaId} | Step failed. Triggering compensation.",
                report.Id);

            await CompensateAsync(report, ex.Message);
            throw;
        }
    }

    // ─────────────────────────────────────────
    // COMPENSATION
    //
    // This is what makes it a Saga.
    // We can't "rollback" Steps 1-3 like a DB transaction,
    // so instead we run forward-compensating actions:
    //
    //   1. Mark the report as Failed in the DB
    //      → UI can show "Report generation failed"
    //
    //   2. Publish ReportFailed event to Kafka   ← NEW
    //      → NotificationService will consume this
    //        and alert the admin or employee
    //      → Any other service can also react to this event
    //        without us knowing about them (open/closed principle)
    //
    // WHY publish to Kafka and not call the service directly?
    // Because direct calls create tight coupling between services.
    // With Kafka: ReportingService doesn't know/care who listens.
    // ─────────────────────────────────────────
    private async Task CompensateAsync(Report report, string reason)
    {
        // Step 1 — Mark failed in DB
        report.MarkFailed();
        await _repository.UpdateReportAsync(report);

        _logger.LogWarning(
            "SagaId {SagaId} | Compensation complete. Report marked as Failed.",
            report.Id);

        // Step 2 — Publish ReportFailed event to Kafka
        // Build the event payload
        var failedEvent = new ReportFailedEvent(
            ReportId:   report.Id,
            EmployeeId: report.EmployeeId,
            Month:      report.Month,
            Year:       report.Year,
            Reason:     reason,
            FailedAt:   DateTime.UtcNow
        );

        // Serialize to JSON — this is what travels over the wire
        var payload = JsonSerializer.Serialize(failedEvent);

        // Publish to Kafka topic "ReportFailed"
        // Key = EmployeeId → guarantees ordering per employee
        // NotificationService (or any other service) can subscribe to this topic
        await _eventPublisher.PublishAsync(
            topic:   "ReportFailed",
            key:     report.EmployeeId.ToString(),
            payload: payload);

        _logger.LogWarning(
            "SagaId {SagaId} | ReportFailed event published to Kafka. Reason: {Reason}",
            report.Id, reason);
    }

    private double CalculateHours(List<Domain.AttendanceData> data)
    {
        // Each check-in counts as 8 hours
        // TODO: calculate from real CheckOut - CheckIn times
        return data.Count * 8.0;
    }

    private async Task GeneratePdfAsync(Report report)
    {
        // Simulate PDF generation async work
        // Uncomment below to simulate a failure and test compensation:
        // throw new Exception("PDF service unavailable.");

        await Task.Delay(100);
        _logger.LogInformation("PDF generated for report {ReportId}", report.Id);
    }
}