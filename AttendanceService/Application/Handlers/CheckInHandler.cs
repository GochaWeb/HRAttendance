using AttendanceService.Application.Commands;
using AttendanceService.Domain;
using AttendanceService.Infrastructure;
using MediatR;
using System.Text.Json;

namespace AttendanceService.Application.Handlers;

public class CheckInHandler : IRequestHandler<CheckInCommand, Guid>
{
    private readonly IAttendanceRepository _repository;

    public CheckInHandler(IAttendanceRepository repository)
    {
        _repository = repository;
    }

    public async Task<Guid> Handle(CheckInCommand command, CancellationToken cancellationToken)
    {
        // ─────────────────────────────────────────
        // Idempotency check
        // If employee already has open check-in today
        // return silently — do not create duplicate
        // ─────────────────────────────────────────
        var alreadyCheckedIn = await _repository.HasOpenCheckInAsync(command.EmployeeId);
        if (alreadyCheckedIn)
            throw new InvalidOperationException("Employee already checked in.");

        // ─────────────────────────────────────────
        // Create the aggregate
        // ─────────────────────────────────────────
        var record = AttendanceRecord.CheckIn(command.EmployeeId);

        // ─────────────────────────────────────────
        // Outbox Pattern — create event payload
        // This will be saved in the SAME transaction
        // as the AttendanceRecord
        // ─────────────────────────────────────────
        var eventPayload = JsonSerializer.Serialize(new
        {
            EmployeeId = command.EmployeeId,
            CheckInTime = record.CheckInTime,
            RecordId = record.Id
        });

        var outboxEvent = OutboxEvent.Create("EmployeeCheckedIn", eventPayload);

        // ─────────────────────────────────────────
        // Save record + outbox event in ONE transaction
        // If system crashes here — both are rolled back
        // No dual write problem
        // ─────────────────────────────────────────
        await _repository.SaveCheckInWithOutboxAsync(record, outboxEvent);

        return record.Id;
    }
}