namespace AttendanceService.Middleware;

// â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
// CORRELATION ID MIDDLEWARE
//
// WHAT it does:
//   Every HTTP request gets a unique ID (Correlation ID).
//   This ID is logged with EVERY log line in this service.
//   If you pass it in the response header, the client
//   can send it back in the next request â€” creating a traceable chain.
//
// HOW it works:
//   1. Check if incoming request has X-Correlation-ID header
//      â†’ If yes: use it (the caller is chaining their trace)
//      â†’ If no: generate a new Guid
//   2. Add it to the Serilog log context
//      â†’ Every log.LogInformation("...") in this request
//        now automatically includes CorrelationId property
//   3. Add it to the response header
//      â†’ Client can see it in browser dev tools
//      â†’ Another service can forward it as a header
//
// WHY this matters in production:
//   Without it: you see 10,000 log lines and can't tell
//               which ones belong to the same request.
//   With it: grep by CorrelationId â†’ see ALL logs for that request.
// â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private const string HeaderName = "X-Correlation-ID";

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Step 1 â€” Get or generate correlation ID
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault()
                            ?? Guid.NewGuid().ToString();

        // Step 2 â€” Push into Serilog's LogContext
        // LogContext.PushProperty is scoped to this async call chain.
        // Every log call within this request will include CorrelationId.
        using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
        {
            // Step 3 â€” Attach to response so client/caller can read it
            context.Response.Headers[HeaderName] = correlationId;

            // Step 4 â€” Continue the pipeline
            await _next(context);
        }
    }
}
