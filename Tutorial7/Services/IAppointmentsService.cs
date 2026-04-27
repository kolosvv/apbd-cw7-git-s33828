using Tutorial7.DTOs;

namespace Tutorial7.Services;

public interface IAppointmentsService
{
    Task<IEnumerable<AppointmentListDto>> GetAppointmentsAsync(string? status, string? patientLastName);
    Task<AppointmentDetailsDto?> GetAppointmentDetailsAsync(int idAppointment);
    Task<int> CreateAppointmentAsync(CreateAppointmentRequestDto request);
    Task UpdateAppointmentAsync(int idAppointment, UpdateAppointmentRequestDto request);
    
    Task DeleteAppointmentAsync(int idAppointment);
}