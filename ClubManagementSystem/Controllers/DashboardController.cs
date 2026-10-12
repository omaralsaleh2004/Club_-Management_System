using ClubManagementSystem.Data;
using ClubManagementSystem.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClubManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly DataContext _context;

        public DashboardController(DataContext context)
        {
            _context = context;
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var stats = new DashboardStatsDto
            {
                TeamsCount = await _context.Teams.CountAsync(),
                MatchesCount = await _context.Matches.CountAsync(),
                PlayersCount = await _context.Users.Where(u => u.Role == RoleEnum.Player)
                                    .CountAsync()
            };

            return Ok(stats);
        }

    }
}
