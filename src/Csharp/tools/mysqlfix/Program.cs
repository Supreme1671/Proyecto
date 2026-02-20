using System;
using System.Threading.Tasks;
using MySqlConnector;

class Program
{
	static async Task<int> Main(string[] args)
	{
		var host = "127.0.0.1";
		var user = "root";
		var password = "root";
		var db = "eventosbd";
		var clientHost = Environment.MachineName;

		var connStr = $"Server={host};User={user};Password={password};";

		Console.WriteLine($"Connecting to MySQL at {host} as {user}...");

		try
		{
			await using var conn = new MySqlConnection(connStr);
			await conn.OpenAsync();

			Console.WriteLine("Connected. Creating app_user for host " + clientHost);

			var createUser = $"CREATE USER IF NOT EXISTS 'app_user'@'{clientHost}' IDENTIFIED BY 'StrongPass!';";
			var grantSql = $"GRANT SELECT, INSERT, UPDATE ON {db}.* TO 'app_user'@'{clientHost}';";
			var grantAny = $"CREATE USER IF NOT EXISTS 'app_user'@'%' IDENTIFIED BY 'StrongPass!'; GRANT SELECT, INSERT, UPDATE ON {db}.* TO 'app_user'@'%';";

			await using (var cmd = conn.CreateCommand())
			{
				cmd.CommandText = createUser;
				await cmd.ExecuteNonQueryAsync();

				cmd.CommandText = grantSql;
				await cmd.ExecuteNonQueryAsync();

				cmd.CommandText = grantAny;
				await cmd.ExecuteNonQueryAsync();

				cmd.CommandText = "FLUSH PRIVILEGES;";
				await cmd.ExecuteNonQueryAsync();
			}

			Console.WriteLine("User app_user created for host and '%' with password StrongPass! and granted privileges on " + db);
			return 0;
		}
		catch (Exception ex)
		{
			Console.WriteLine("ERROR: " + ex.Message);
			Console.WriteLine(ex);
			return 2;
		}
	}
}
