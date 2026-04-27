using Microsoft.AspNetCore.Mvc;
using Tutorial7.DTOs;
using Tutorial7.Services;

namespace Tutorial7.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AppointmentsController(IAppointmentsService appointmentsService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? status, [FromQuery] string? patientLastName)
        => Ok(await appointmentsService.GetAppointmentsAsync(status, patientLastName));

    [HttpGet("{idAppointment:int}")]
    public async Task<IActionResult> GetDetails(int idAppointment)
    {
        var app = await appointmentsService.GetAppointmentDetailsAsync(idAppointment);
        return app == null ? NotFound() : Ok(app);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateAppointmentRequestDto request)
    {
        try {
            var id = await appointmentsService.CreateAppointmentAsync(request);
            return CreatedAtAction(nameof(GetDetails), new { idAppointment = id }, null);
        }
        catch (ArgumentException ex) { return BadRequest(new { Message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { Message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { Message = ex.Message }); }
    }

    [HttpPut("{idAppointment:int}")]
    public async Task<IActionResult> Update(int idAppointment, UpdateAppointmentRequestDto request)
    {
        try {
            await appointmentsService.UpdateAppointmentAsync(idAppointment, request);
            return Ok();
        }
        catch (KeyNotFoundException ex) { return NotFound(ex.Message); }
        catch (InvalidOperationException ex) { return Conflict(ex.Message); }
    }

    [HttpDelete("{idAppointment:int}")]
    public async Task<IActionResult> Delete(int idAppointment)
    {
        try {
            await appointmentsService.DeleteAppointmentAsync(idAppointment);
            return NoContent();
        }
        catch (KeyNotFoundException ex) { return NotFound(ex.Message); }
        catch (InvalidOperationException ex) { return Conflict(ex.Message); }
    }
}