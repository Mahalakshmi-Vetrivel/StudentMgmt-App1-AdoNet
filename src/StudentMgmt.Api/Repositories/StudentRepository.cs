using System.Data;
using Microsoft.Data.SqlClient;
using StudentMgmt.Api.DTOs;

namespace StudentMgmt.Api.Repositories;

/// <summary>
/// Data Access Layer (DAL) for students, written with PLAIN ADO.NET (no ORM).
///   GetAll  -> SqlDataAdapter + DataSet      (disconnected access)
///   Create  -> SqlCommand + SqlDataReader    (connected, forward-only reading)
///   Update  -> SqlCommand.ExecuteScalar
///   Delete  -> SqlCommand.ExecuteScalar
/// Every write runs inside a SqlTransaction together with the audit-log insert.
/// All values are passed as SqlParameters (never string concatenation) -> no SQL injection.
/// </summary>
public class StudentRepository : IStudentRepository
{
    private readonly string _connectionString;

    // IConfiguration gives access to appsettings.json (injected by DI).
    public StudentRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("StudentMgmtDb")
            ?? throw new InvalidOperationException("Connection string 'StudentMgmtDb' is missing in appsettings.json.");
    }

    // ---------------------------------------------------------------- READ
    public Task<List<StudentResponse>> GetAllAsync()
    {
        // "using" = Dispose() is called automatically at the end of the method,
        // which closes the connection and frees resources.
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("dbo.usp_Student_GetAll", connection)
        {
            CommandType = CommandType.StoredProcedure // tell ADO.NET this is a procedure name, not SQL text
        };

        // The adapter OPENS the connection, runs the command, copies all rows into
        // the DataSet (in memory) and CLOSES the connection again = "disconnected" model.
        using var adapter = new SqlDataAdapter(command);
        var dataSet = new DataSet();
        adapter.Fill(dataSet, "Students"); // creates a DataTable called "Students" inside the DataSet

        var students = new List<StudentResponse>();
        foreach (DataRow row in dataSet.Tables["Students"]!.Rows)
        {
            students.Add(new StudentResponse
            {
                Id = (int)row["Id"],
                Name = (string)row["Name"],
                Dob = (DateTime)row["Dob"],
                Email = (string)row["Email"],
                CreatedBy = (int)row["CreatedBy"],
                CreatedByName = (string)row["CreatedByName"],
                CreatedAt = (DateTime)row["CreatedAt"],
                // A NULL column arrives as DBNull.Value, not as C# null.
                UpdatedAt = row["UpdatedAt"] == DBNull.Value ? null : (DateTime)row["UpdatedAt"]
            });
        }

        // SqlDataAdapter.Fill has no async version, so we wrap the finished result in a Task
        // to keep the same async interface as the other methods.
        return Task.FromResult(students);
    }

    // ---------------------------------------------------------------- CREATE
    public async Task<StudentResponse> CreateAsync(StudentRequest request, int performedBy)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        // Start ONE transaction: the student insert and the audit insert succeed together or fail together.
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        try
        {
            StudentResponse created;

            await using (var command = CreateProcedureCommand("dbo.usp_Student_Create", connection, transaction))
            {
                AddStudentParameters(command, request);
                command.Parameters.Add("@CreatedBy", SqlDbType.Int).Value = performedBy;

                // The procedure INSERTs and then SELECTs the new row, so we read it with a SqlDataReader.
                await using var reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    throw new InvalidOperationException("The new student row was not returned by usp_Student_Create.");

                created = MapStudent(reader);
            } // the reader MUST be closed before the next command can run on this connection

            await InsertAuditAsync(connection, transaction, created.Id, "CREATE", performedBy);

            await transaction.CommitAsync(); // make both inserts permanent
            return created;
        }
        catch
        {
            await transaction.RollbackAsync(); // undo everything done inside the transaction
            throw;                             // let the global middleware turn it into a JSON error
        }
    }

    // ---------------------------------------------------------------- UPDATE
    public async Task<bool> UpdateAsync(int id, StudentRequest request, int performedBy)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        try
        {
            await using var command = CreateProcedureCommand("dbo.usp_Student_Update", connection, transaction);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            AddStudentParameters(command, request);

            // ExecuteScalar returns the first column of the first row = RowsAffected.
            var rowsAffected = Convert.ToInt32(await command.ExecuteScalarAsync());
            if (rowsAffected == 0)
            {
                await transaction.RollbackAsync(); // nothing changed, nothing to audit
                return false;                      // controller turns this into 404
            }

            await InsertAuditAsync(connection, transaction, id, "UPDATE", performedBy);
            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // ---------------------------------------------------------------- DELETE
    public async Task<bool> DeleteAsync(int id, int performedBy)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        try
        {
            await using var command = CreateProcedureCommand("dbo.usp_Student_Delete", connection, transaction);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            var rowsAffected = Convert.ToInt32(await command.ExecuteScalarAsync());
            if (rowsAffected == 0)
            {
                await transaction.RollbackAsync();
                return false;
            }

            // The audit row survives because StudentAuditLog.StudentId has no foreign key.
            await InsertAuditAsync(connection, transaction, id, "DELETE", performedBy);
            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>Creates a SqlCommand for a stored procedure that takes part in the given transaction.</summary>
    private static SqlCommand CreateProcedureCommand(string procedureName, SqlConnection connection, SqlTransaction transaction)
    {
        return new SqlCommand(procedureName, connection, transaction)
        {
            CommandType = CommandType.StoredProcedure
        };
    }

    /// <summary>Adds @Name, @Dob, @Email with explicit SQL types and sizes (matching the table columns).</summary>
    private static void AddStudentParameters(SqlCommand command, StudentRequest request)
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = request.Name.Trim();
        command.Parameters.Add("@Dob", SqlDbType.Date).Value = request.Dob!.Value.Date; // [Required] guarantees a value
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 255).Value = request.Email.Trim();
    }

    /// <summary>Writes one row to StudentAuditLog using the SAME connection + transaction.</summary>
    private static async Task InsertAuditAsync(SqlConnection connection, SqlTransaction transaction,
                                               int studentId, string action, int performedBy)
    {
        await using var command = CreateProcedureCommand("dbo.usp_StudentAuditLog_Insert", connection, transaction);
        command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;
        command.Parameters.Add("@Action", SqlDbType.NVarChar, 10).Value = action;
        command.Parameters.Add("@PerformedBy", SqlDbType.Int).Value = performedBy;
        await command.ExecuteNonQueryAsync(); // NonQuery = we don't expect rows back
    }

    /// <summary>Copies the current SqlDataReader row into a StudentResponse.</summary>
    private static StudentResponse MapStudent(SqlDataReader reader)
    {
        // GetOrdinal finds the column index by name, so column order in the SELECT does not matter.
        var updatedAtIndex = reader.GetOrdinal("UpdatedAt");
        return new StudentResponse
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Dob = reader.GetDateTime(reader.GetOrdinal("Dob")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            CreatedBy = reader.GetInt32(reader.GetOrdinal("CreatedBy")),
            CreatedByName = reader.GetString(reader.GetOrdinal("CreatedByName")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            UpdatedAt = reader.IsDBNull(updatedAtIndex) ? null : reader.GetDateTime(updatedAtIndex)
        };
    }
}
