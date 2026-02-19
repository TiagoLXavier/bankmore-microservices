using Microsoft.Data.Sqlite;

namespace BankMore.Tarifas.Infrastructure.Data;

public class SqliteConnectionFactory
{
    private readonly string _connectionString;

    public SqliteConnectionFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        // Habilita WAL mode para permitir leituras/escritas concorrentes
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA journal_mode = WAL; PRAGMA busy_timeout = 30000;";
            command.ExecuteNonQuery();
        }

        return connection;
    }
}
