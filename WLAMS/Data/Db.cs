using MySql.Data.MySqlClient;

namespace WLAMS.Data
{
    // Runs the SQL commands. Every value goes through a parameter (@name), never inside the SQL text.
    public class Db
    {
        private readonly DbConnectionFactory _factory;

        public Db(DbConnectionFactory factory)
        {
            _factory = factory;
        }

        private static MySqlCommand CreateCommand(string sql, MySqlConnection connection, (string, object)[] args)
        {
            var command = new MySqlCommand(sql, connection);
            foreach (var (name, value) in args)
                command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            return command;
        }

        // SELECT that returns many rows
        public async Task<List<T>> ListAsync<T>(string sql, Func<MySqlDataReader, T> map, params (string, object)[] args)
        {
            var items = new List<T>();
            using var connection = _factory.CreateConnection();
            await connection.OpenAsync();
            using var command = CreateCommand(sql, connection, args);
            using var reader = (MySqlDataReader)await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                items.Add(map(reader));
            return items;
        }

        // SELECT that returns one row, or null when there is none
        public async Task<T> FirstAsync<T>(string sql, Func<MySqlDataReader, T> map, params (string, object)[] args) where T : class
        {
            var items = await ListAsync(sql, map, args);
            return items.FirstOrDefault();
        }

        // SELECT COUNT(*) / SUM(...)
        public async Task<int> CountAsync(string sql, params (string, object)[] args)
        {
            using var connection = _factory.CreateConnection();
            await connection.OpenAsync();
            using var command = CreateCommand(sql, connection, args);
            object result = await command.ExecuteScalarAsync();
            return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
        }

        // INSERT, UPDATE, DELETE
        public async Task<int> ExecuteAsync(string sql, params (string, object)[] args)
        {
            using var connection = _factory.CreateConnection();
            await connection.OpenAsync();
            using var command = CreateCommand(sql, connection, args);
            return await command.ExecuteNonQueryAsync();
        }

        // INSERT that returns the new auto-increment id
        public async Task<int> InsertAsync(string sql, params (string, object)[] args)
        {
            using var connection = _factory.CreateConnection();
            await connection.OpenAsync();
            using var command = CreateCommand(sql, connection, args);
            await command.ExecuteNonQueryAsync();
            return (int)command.LastInsertedId;
        }

        // Several commands saved together: all succeed or none is saved
        public async Task RunTransactionAsync(List<(string sql, (string, object)[] args)> commands)
        {
            using var connection = _factory.CreateConnection();
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();
            try
            {
                foreach (var (sql, args) in commands)
                {
                    using var command = CreateCommand(sql, connection, args);
                    command.Transaction = transaction;
                    await command.ExecuteNonQueryAsync();
                }
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
