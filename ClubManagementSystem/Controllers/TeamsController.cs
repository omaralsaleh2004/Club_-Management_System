using ClubManagementSystem.Data;
using ClubManagementSystem.Dto;
using ClubManagementSystem.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClubManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TeamsController : ControllerBase
    {
        private readonly DataContext _context;
        public TeamsController(DataContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> GetAllTeam()
        {
            var teams = await _context.Teams.ToListAsync();

            var teamsDto = teams.Select(t => new TeamsDto
            {
                Id = t.Id,
                TeamName = t.TeamName,
                Description = t.Description,
                TeamStadium = t.TeamStadium
            });
            return Ok(teamsDto);
        }
        [HttpGet("{teamId}")]
        public async Task<IActionResult> GetTeam(int teamId)
        {
            var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == teamId);

            if (team == null)
            {
                return BadRequest("Team Not Found");
            }

            var teamDto = new TeamsDto
            {
                Id = teamId,
                TeamName = team.TeamName,
                Description = team.Description,
                TeamStadium = team.TeamStadium
            };

            return Ok(teamDto);
        }

        [HttpGet("{teamId}/details")]
        public async Task<IActionResult> GetTeamDetails(int teamId)
        {
            var teamDetails = await _context.Teams
                           .Include(u => u.Users)
                           .ThenInclude(p => p.PlayerProfile)
                           .FirstOrDefaultAsync(t => t.Id == teamId);

            if (teamDetails == null)
            {
                return BadRequest("Team Not Found");
            }

            var teamDetailsDto = new TeamsDetailsDto
            {
                Id = teamId,
                TeamName = teamDetails.TeamName,
                Description = teamDetails.Description,
                Members = teamDetails.Users.Select(u => new TeamMemberDto
                {
                    Id = u.Id,
                    Username = u.UserName,
                    JerseyNumber = u.PlayerProfile?.JerseyNumber,
                    PlayerPosition = u.PlayerProfile?.PlayerPosition
                }).ToList()
            };

            return Ok(teamDetailsDto);
        }

        [HttpPost]
        public async Task<IActionResult> CreateTeam([FromBody] CreateTeamDto dto)
        {
            if (dto == null)
            {
                return BadRequest("Title and Description is Required");
            }

            Team team = new Team();
            team.TeamName = dto.TeamName;
            team.Description = dto.Description;
            team.TeamStadium = dto.TeamStadium;

            _context.Teams.Add(team);

            await _context.SaveChangesAsync();

            return Ok("Team Created Successfully");
        }

        [HttpPut("{teamId}")]
        public async Task<IActionResult> EditTeam([FromBody] CreateTeamDto dto, int teamId)
        {
            if (dto == null)
            {
                return BadRequest("Title and Description is Required");
            }

            var TeamToUpdate = await _context.Teams.FirstOrDefaultAsync(t => t.Id == teamId);

            if (TeamToUpdate == null)
            {
                return BadRequest("Team Not Found");
            }

            TeamToUpdate.TeamName = dto.TeamName;
            TeamToUpdate.Description = dto.Description;
            TeamToUpdate.TeamStadium = dto.TeamStadium;
            _context.Teams.Update(TeamToUpdate);

            await _context.SaveChangesAsync();

            return Ok("Team Edited Successfully");
        }

        [HttpDelete("{teamId}")]
        public async Task<IActionResult> DeleteTeam(int teamId)
        {

            var TeamToDelete = await _context.Teams.Include(u => u.Users).FirstOrDefaultAsync(t => t.Id == teamId);

            if (TeamToDelete == null)
            {
                return NotFound("Team Not Found");
            }
            try
            {
                _context.Teams.Remove(TeamToDelete);

                await _context.SaveChangesAsync();

                return Ok("Team Deleted Successfully");
            }
            catch (DbUpdateException)
            {
                return Conflict("Cannot delete this team because it has existing matches.");
            }
        }
    }
}
