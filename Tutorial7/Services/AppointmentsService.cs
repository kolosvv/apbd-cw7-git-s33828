using Microsoft.Data.SqlClient;
using System.Data;
using Tutorial7.DTOs;

namespace Tutorial7.Services;

public class AppointmentsService : IAppointmentsService
{
    private readonly string _connectionString;

    public AppointmentsService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
                            ?? throw new InvalidOperationException("Connection string not found.");
    }
    
    public async Task<IEnumerable<AppointmentListDto>> GetAppointmentsAsync(string? status, string? patientLastName)
    {
        var result = new List<AppointmentListDto>();
        await using var connection = new SqlConnection(_connectionString);
        var query = "SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, p.FirstName + N' ' + p.LastName AS PatientFullName, p.Email AS PatientEmail FROM dbo.Appointments a JOIN dbo.Patients p ON p.IdPatient = a.IdPatient WHERE (@Status IS NULL OR a.Status = @Status) AND (@PatientLastName IS NULL OR p.LastName = @PatientLastName) ORDER BY a.AppointmentDate;";
        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@Status", SqlDbType.NVarChar).Value = (object?)status ?? DBNull.Value;
        command.Parameters.Add("@PatientLastName", SqlDbType.NVarChar).Value = (object?)patientLastName ?? DBNull.Value;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new AppointmentListDto { IdAppointment = reader.GetInt32(0), AppointmentDate = reader.GetDateTime(1), Status = reader.GetString(2), Reason = reader.GetString(3), PatientFullName = reader.GetString(4), PatientEmail = reader.GetString(5) });
        }
        return result;
    }

    public async Task<AppointmentDetailsDto?> GetAppointmentDetailsAsync(int idAppointment)
    {
        await using var connection = new SqlConnection(_connectionString);
        var query = "SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, a.InternalNotes, a.CreatedAt, p.FirstName, p.LastName, p.Email, p.PhoneNumber, d.FirstName, d.LastName, d.LicenseNumber FROM dbo.Appointments a JOIN dbo.Patients p ON a.IdPatient = p.IdPatient JOIN dbo.Doctors d ON a.IdDoctor = d.IdDoctor WHERE a.IdAppointment = @Id";
        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = idAppointment;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new AppointmentDetailsDto { IdAppointment = reader.GetInt32(0), AppointmentDate = reader.GetDateTime(1), Status = reader.GetString(2), Reason = reader.GetString(3), InternalNotes = reader.IsDBNull(4) ? null : reader.GetString(4), CreatedAt = reader.GetDateTime(5), PatientFirstName = reader.GetString(6), PatientLastName = reader.GetString(7), PatientEmail = reader.GetString(8), PatientPhoneNumber = reader.GetString(9), DoctorFirstName = reader.GetString(10), DoctorLastName = reader.GetString(11), DoctorLicenseNumber = reader.GetString(12) };
        }
        return null;
    }

    public async Task<int> CreateAppointmentAsync(CreateAppointmentRequestDto request)
    {
        if (request.AppointmentDate < DateTime.UtcNow) throw new ArgumentException("Appointment date in past.");
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        var checkP = new SqlCommand("SELECT COUNT(*) FROM Patients WHERE IdPatient = @Id AND IsActive = 1", connection);
        checkP.Parameters.Add("@Id", SqlDbType.Int).Value = request.IdPatient;
        if ((int)await checkP.ExecuteScalarAsync()! == 0) throw new KeyNotFoundException("Patient inactive.");
        var checkD = new SqlCommand("SELECT COUNT(*) FROM Doctors WHERE IdDoctor = @Id AND IsActive = 1", connection);
        checkD.Parameters.Add("@Id", SqlDbType.Int).Value = request.IdDoctor;
        if ((int)await checkD.ExecuteScalarAsync()! == 0) throw new KeyNotFoundException("Doctor inactive.");
        var ins = new SqlCommand("INSERT INTO Appointments (IdPatient, IdDoctor, AppointmentDate, Status, Reason) OUTPUT INSERTED.IdAppointment VALUES (@PId, @DId, @Date, 'Scheduled', @Reason)", connection);
        ins.Parameters.Add("@PId", SqlDbType.Int).Value = request.IdPatient;
        ins.Parameters.Add("@DId", SqlDbType.Int).Value = request.IdDoctor;
        ins.Parameters.Add("@Date", SqlDbType.DateTime2).Value = request.AppointmentDate;
        ins.Parameters.Add("@Reason", SqlDbType.NVarChar).Value = request.Reason;
        return (int)await ins.ExecuteScalarAsync()!;
    }

    public async Task UpdateAppointmentAsync(int id, UpdateAppointmentRequestDto request)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        var check = new SqlCommand("SELECT Status, AppointmentDate FROM Appointments WHERE IdAppointment = @Id", connection);
        check.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await using var reader = await check.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) throw new KeyNotFoundException("Not found.");
        var curS = reader.GetString(0);
        var curD = reader.GetDateTime(1);
        await reader.CloseAsync();
        if (curS == "Completed" && curD != request.AppointmentDate) throw new InvalidOperationException("Cannot change date of completed app.");
        var upd = new SqlCommand("UPDATE Appointments SET IdPatient=@P, IdDoctor=@D, AppointmentDate=@Dt, Status=@S, Reason=@R, InternalNotes=@N WHERE IdAppointment=@Id", connection);
        upd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        upd.Parameters.Add("@P", SqlDbType.Int).Value = request.IdPatient;
        upd.Parameters.Add("@D", SqlDbType.Int).Value = request.IdDoctor;
        upd.Parameters.Add("@Dt", SqlDbType.DateTime2).Value = request.AppointmentDate;
        upd.Parameters.Add("@S", SqlDbType.NVarChar).Value = request.Status;
        upd.Parameters.Add("@R", SqlDbType.NVarChar).Value = request.Reason;
        upd.Parameters.Add("@N", SqlDbType.NVarChar).Value = (object?)request.InternalNotes ?? DBNull.Value;
        await upd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAppointmentAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        
        var checkCmd = new SqlCommand("SELECT Status FROM Appointments WHERE IdAppointment = @Id", connection);
        checkCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        var status = await checkCmd.ExecuteScalarAsync();

        if (status == null) throw new KeyNotFoundException("Appointment not found.");
        if (status.ToString() == "Completed") throw new InvalidOperationException("Cannot delete completed appointments.");

        var deleteCmd = new SqlCommand("DELETE FROM Appointments WHERE IdAppointment = @Id", connection);
        deleteCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await deleteCmd.ExecuteNonQueryAsync();
    }
}