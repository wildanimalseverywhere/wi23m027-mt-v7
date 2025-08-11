using Microsoft.AspNetCore.Mvc;
using wi23m027.v7.shared.Engines;
using wi23m027.v7.shared.Models;

namespace wi23m027.v7.shared.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuditLogsController : ControllerBase
    {
        private readonly IExtraktorEngine _extraktor;

        public AuditLogsController(IExtraktorEngine eng)
        {
            _extraktor = new ExtraktorEngine();
        }

        [HttpPost]
        public async Task<IActionResult> GetAuditLogs([FromBody] AuditLogRequest request)
        {
            if (request.From == default || request.To == default || request.From >= request.To)
                return BadRequest("Bitte gültige 'From' und 'To' Zeitstempel angeben.");

            try
            {
                var logs = await _extraktor.GetAuditLogsAsync(
                    request.From,
                    request.To,
                    request.FromCache,
                    request.UserIds,
                    request.EntityTypes,
                    request.Operations,
                    request.Actions,
                    request.Count,
                    false,
                    request.OrderBy,
                    request.EntityQueryOperator
                );

                return Ok(logs);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Fehler beim Abruf: {ex.Message}");
            }
        }
    }
}
