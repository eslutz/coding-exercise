using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.ComponentModel.DataAnnotations.Schema;

namespace StargateAPI.Business.Data
{
    // Entity model for logging API process operations and exceptions.
    // Added to implement process logging requirement, storing both successful operations
    // and error details for monitoring and debugging purposes.
    [Table("ProcessLog")]
    public class ProcessLog
    {
        public int Id { get; set; }

        // The name of the process/operation being logged (e.g., "CreatePerson", "GetAstronautDutiesByName")
        public string ProcessName { get; set; } = string.Empty;

        // A descriptive message about the operation (e.g., "Created person: John with ID: 5")
        public string Message { get; set; } = string.Empty;

        // The severity level of the log entry (e.g., "Success", "Error")
        public string LogLevel { get; set; } = string.Empty;

        // UTC timestamp when the log entry was created
        public DateTime Timestamp { get; set; }

        // Full exception details including stack trace (populated only for error logs)
        public string? ExceptionDetails { get; set; }
    }

    public class ProcessLogConfiguration : IEntityTypeConfiguration<ProcessLog>
    {
        // Configures the database schema for the ProcessLog entity, setting the primary key
        // and enforcing non-null constraints on required logging fields.
        public void Configure(EntityTypeBuilder<ProcessLog> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedOnAdd();
            builder.Property(x => x.ProcessName).IsRequired();
            builder.Property(x => x.Message).IsRequired();
            builder.Property(x => x.LogLevel).IsRequired();
            builder.Property(x => x.Timestamp).IsRequired();
        }
    }
}
