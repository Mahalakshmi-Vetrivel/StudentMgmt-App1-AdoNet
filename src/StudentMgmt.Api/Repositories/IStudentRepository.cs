using StudentMgmt.Api.DTOs;

namespace StudentMgmt.Api.Repositories;

/// <summary>
/// Contract for all Student database work.
/// The controller depends on this INTERFACE (not on the ADO.NET class), so unit
/// tests can give the controller a fake (Moq) version that never touches SQL Server.
/// </summary>
public interface IStudentRepository
{
    /// <summary>All students with the creator's name.</summary>
    Task<List<StudentResponse>> GetAllAsync();

    /// <summary>Inserts a student + a CREATE audit row (one transaction). Returns the new student.</summary>
    Task<StudentResponse> CreateAsync(StudentRequest request, int performedBy);

    /// <summary>Updates a student + UPDATE audit row. Returns false if the id does not exist.</summary>
    Task<bool> UpdateAsync(int id, StudentRequest request, int performedBy);

    /// <summary>Deletes a student + DELETE audit row. Returns false if the id does not exist.</summary>
    Task<bool> DeleteAsync(int id, int performedBy);
}
