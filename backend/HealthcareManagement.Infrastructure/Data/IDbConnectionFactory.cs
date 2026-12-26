using Microsoft.Data.SqlClient;

namespace HealthcareManagement.Infrastructure.Data;

public interface IDbConnectionFactory
{
    Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}
