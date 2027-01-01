using Microsoft.Data.SqlClient;

namespace CareBridge.HrmsService.Infrastructure.Data;

public interface IDbConnectionFactory
{
    Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}
