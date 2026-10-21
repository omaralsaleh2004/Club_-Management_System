using ClubManagementSystem.Data;
using ClubManagementSystem.Dto;
using ClubManagementSystem.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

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
        public async Task<IActionResult> GetAllTeam(
              int pageSize = 5
            , int pageNumber = 1
            , string? search = null)
        {
            pageSize = Math.Min(pageSize, 5);

            if (pageNumber < 1 || pageSize < 1)
            {
                return BadRequest("Page number and page size must be greater than 0.");
            }

            var query = _context.Teams.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(t => t.TeamName.ToLower().Contains(search.Trim().ToLower())
                 || t.Description.ToLower().Contains(search.Trim().ToLower())
                 );
            }

            int totalCount = await query.CountAsync();

            var teams = await query
                                  .Skip((pageNumber - 1) * pageSize)
                                  .Take(pageSize)
                                  .ToListAsync();

            var teamsDto = teams.Select(t => new TeamsDto
            {
                Id = t.Id,
                TeamName = t.TeamName,
                Description = t.Description,
                TeamStadium = t.TeamStadium
            }).ToList();


            var result = new PagedResponse<TeamsDto>
            {
                Items = teamsDto,
                pageNumber = pageNumber,
                pageSize = pageSize,
                totalCount = totalCount
            };

            return Ok(result);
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

        [HttpGet("my-team")]
        [Authorize(Roles = "Player")]
        public async Task<IActionResult> GetMyTeam()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
            {
                return Unauthorized("Unauthorized");
            }

            var userId = int.Parse(userIdClaim);

            var user = await _context.Users
                .Include(u => u.Team)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NotFound("User not found.");
            }

            if (user.Team == null)
            {
                return NotFound("You are not assigned to a team.");
            }

            var userTeamDto = new TeamsDto
            {
                Id = user.Team.Id,
                Description = user.Team.Description,
                TeamName = user.Team.TeamName,
                TeamStadium = user.Team.TeamStadium
            };

            return Ok(userTeamDto);
        }

        [HttpGet("options")]
        public async Task<IActionResult> GetTeamOptions()
        {
            var teams = await _context.Teams
                            .OrderBy(team => team.TeamName)
                            .Select(team => new TeamOptionsDto
                            {
                                Id = team.Id,
                                TeamName = team.TeamName,
                                TeamStadium = team.TeamStadium
                            }).ToListAsync();

            return Ok(teams);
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
        [Authorize(Roles = "Admin")]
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
        [Authorize(Roles = "Admin")]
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
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteTeam(int teamId)
        {

            var TeamToDelete = await _context.Teams.Include(u => u.Users).FirstOrDefaultAsync(t => t.Id == teamId);

            if (TeamToDelete == null)
            {
                return NotFound("Team Not Found");
            }
            try
            {
                foreach (var member in TeamToDelete.Users)
                {
                    member.Team = null;
                }
                _context.Teams.Remove(TeamToDelete);

                await _context.SaveChangesAsync();

                return Ok("Team Deleted Successfully");
            }
            catch (DbUpdateException)
            {
                return Conflict("Cannot delete this team because it has existing matches.");
            }
        }

        [HttpPost("join/{teamId:int}")]
        [Authorize(Roles = "Player")]
        public async Task<IActionResult> JoinTeam(int teamId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var user = await _context.Users.Include(t => t.Team).Include(p =>p.PlayerProfile).FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NotFound("User not found");
            }

            if (user.Team != null)
            {
                return BadRequest("You already belong to a team.");
            }
            if(user.PlayerProfile == null)
            {
                return BadRequest("You need to create a profile so you can join a team");
            }

            var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == teamId);

            if (team == null)
            {
                return NotFound("Team not found.");
            }

            user.Team = team;

            await _context.SaveChangesAsync();

            return Ok("You joined the team successfully");
        }

        [HttpDelete("leave")]
        [Authorize(Roles = "Player")]
        public async Task<IActionResult> LeaveTeam()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var user = await _context.Users.Include(u => u.Team).FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NotFound("User not found.");
            }

            if (user.Team == null)
            {
                return BadRequest("You are not a member of any team.");
            }

            user.Team = null;
            await _context.SaveChangesAsync();

            return Ok("You have left the team successfully.");
        }
    }
}
