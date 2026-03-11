using AttendanceService.Application.Commands;
using AttendanceService.Infrastructure;
using MediatR;

namespace AttendanceService.Application.Handlers;

public class CheckOutHandler : IRequestHandler<CheckOutCommand>
{
    private readonly IAttendanceRepository _repository;

    public CheckOutHandler(IAttendanceRepository repository)
    {
        _repository = repository;
    }

    public async Task Handle(CheckOutCommand command, CancellationToken cancellationToken)
    {
        // Find the open check-in record
        var record = await _repository.GetOpenCheckInAsync(command.EmployeeId);
        if (record == null)
            throw new InvalidOperationException("No open check-in found for this employee.");

        // Call behavior on aggregate — business rule enforced inside
        record.CheckOut();

        // Save updated record
        await _repository.UpdateAsync(record);
    }
}