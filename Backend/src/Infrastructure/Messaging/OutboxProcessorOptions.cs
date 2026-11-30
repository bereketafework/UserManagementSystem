// =============================================================================
// FILE    : OutboxProcessorOptions.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : Settings of OutboxProcessor, bound from the "OutboxProcessor"
//           configuration section:
//             Enabled         : run the background publisher at all
//             IntervalSeconds : pause between polling cycles
//             BatchSize       : max rows read per database per cycle
//             MaxRetryCount   : rows that failed this often are skipped
//                               (inspect the Error column, then reset
//                               RetryCount to 0 to retry them)
// =============================================================================
namespace Infrastructure.Messaging;

public sealed class OutboxProcessorOptions
{
    public const string SectionName = "OutboxProcessor";

    public bool Enabled { get; set; } = true;

    public int IntervalSeconds { get; set; } = 5;

    public int BatchSize { get; set; } = 200;

    public int MaxRetryCount { get; set; } = 5;
}
