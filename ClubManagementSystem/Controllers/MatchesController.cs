using ClubManagementSystem.Data;
using ClubManagementSystem.Dto;
using ClubManagementSystem.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClubManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MatchesController : ControllerBase
    {
        private readonly DataContext _context;
        public MatchesController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetMatches(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 5,
            [FromQuery] string? search = null,
            [FromQuery] string? status = null,
            [FromQuery] string? sortOrder = null)
        {
            pageSize = Math.Min(pageSize, 5);

            if (pageNumber < 1 || pageSize < 1)
            {
                return BadRequest("Page number and page size must be greater than 0.");
            }

            var query = _context.Matches
                .Include(h => h.Home)
                .Include(a => a.Away)
                .AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(m =>
                m.Home.TeamName.Contains(search) ||
                m.Away.TeamName.Contains(search) ||
                (m.Location != null && m.Location.Contains(search)));
            }

            if (status == "Completed")
            {
                query = query.Where(m =>
                    m.HomeScore.HasValue &&
                    m.AwayScore.HasValue);
            }

            else if (status == "Upcoming")
            {
                query = query.Where(m =>
                    m.Date > DateTime.Now &&
                    !m.HomeScore.HasValue &&
                    !m.AwayScore.HasValue);
            }

            else if (status == "Pending")
            {
                query = query.Where(m =>
                    m.Date <= DateTime.Now &&
                    (!m.HomeScore.HasValue ||
                     !m.AwayScore.HasValue));
            }

            // Sort by date
            if (sortOrder == "Oldest")
            {
                query = query.OrderBy(m => m.Date);
            }
            else
            {
                query = query.OrderByDescending(m => m.Date);
            }

            var totalCount = await query.CountAsync();

            var matches = await query
                            .Skip((pageNumber - 1) * pageSize)
                            .Take(pageSize)
                            .ToListAsync();

            foreach (var match in matches)
            {
                await GenerateScoresIfMatchFinished(match);
            }

            var matchesDto = matches.Select(m => new MatchesDto
            {
                Id = m.Id,
                AwayId = m.AwayId,
                AwayScore = m.AwayScore,
                AwayTeamName = m.Away.TeamName,
                HomeId = m.HomeId,
                HomeScore = m.HomeScore,
                HomeTeamName = m.Home.TeamName,
                Location = m.Location,
                Date = m.Date
            }).ToList();

            var result = new PagedResponse<MatchesDto>
            {
                Items = matchesDto,
                pageNumber = pageNumber,
                pageSize = pageSize,
                totalCount = totalCount
            };

            return Ok(result);
        }

        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcomingMatch()
        {
            var match = await _context.Matches
                .Where(m =>
                    m.Date > DateTime.Now &&
                    !m.HomeScore.HasValue &&
                    !m.AwayScore.HasValue)
                .OrderBy(m => m.Date)
                .Select(m => new MatchesDto
                {
                    Id = m.Id,
                    HomeTeamName = m.Home.TeamName,
                    AwayTeamName = m.Away.TeamName,
                    Date = m.Date,
                    Location = m.Location,
                    HomeScore = m.HomeScore,
                    AwayScore = m.AwayScore
                })
                .FirstOrDefaultAsync();

            if (match == null)
            {
                return NotFound("No upcoming matches found.");
            }

            return Ok(match);
        }

        [HttpGet("completed")]
        public async Task<IActionResult> GetCompletedMatches()
        {
            var matches = await _context.Matches
                .Where(m =>
                    m.HomeScore.HasValue &&
                    m.AwayScore.HasValue)
                .OrderByDescending(m => m.Date)
                .Select(m => new MatchesDto
                {
                    Id = m.Id,
                    HomeTeamName = m.Home.TeamName,
                    AwayTeamName = m.Away.TeamName,
                    Date = m.Date,
                    Location = m.Location,
                    HomeScore = m.HomeScore,
                    AwayScore = m.AwayScore
                })
                .ToListAsync();

            return Ok(matches);
        }

        [HttpGet("live")]
        public async Task<IActionResult> GetLiveMatches(int pageNumber = 1, int pageSize = 3)
        {
            pageSize = Math.Min(pageSize, 3);

            if (pageNumber < 1 || pageSize < 1)
            {
                return BadRequest("Page number and page size must be greater than 0.");
            }


            var now = DateTime.Now;
            var matchStart = now.AddMinutes(-90);

            var query = _context.Matches
                .Where(m =>
                    m.Date <= now &&
                    m.Date > matchStart &&
                    !(m.HomeScore.HasValue && m.AwayScore.HasValue)).AsQueryable();

            var totalCount = await query.CountAsync();

            var mathces = await query
                  .OrderByDescending(m => m.Date)
                  .Skip((pageNumber - 1) * pageSize)
                  .Take(pageSize)
                  .Select(m => new MatchesDto
                  {
                      Id = m.Id,
                      HomeTeamName = m.Home.TeamName,
                      AwayTeamName = m.Away.TeamName,
                      HomeScore = m.HomeScore,
                      AwayScore = m.AwayScore,
                      Date = m.Date,
                      Location = m.Location,
                      AwayId = m.AwayId,
                      HomeId = m.HomeId
                  })
                  .ToListAsync();

            var result = new PagedResponse<MatchesDto>
            {
                Items = mathces,
                pageNumber = pageNumber,
                pageSize = pageSize,
                totalCount = totalCount
            };

            return Ok(result);
        }

        [HttpGet("{matchId}")]
        public async Task<IActionResult> GetMatch(int matchId)
        {
            var match = await _context.Matches
                    .Include(h => h.Home)
                    .Include(a => a.Away)
                    .FirstOrDefaultAsync(m => m.Id == matchId);

            if (match == null)
            {
                return BadRequest("Match Not Found");
            }

            await GenerateScoresIfMatchFinished(match);

            var matchDto = new MatchesDto
            {
                Id = match.Id,
                AwayId = match.AwayId,
                AwayScore = match.AwayScore,
                AwayTeamName = match.Away.TeamName,
                HomeId = match.HomeId,
                HomeScore = match.HomeScore,
                HomeTeamName = match.Home.TeamName,
                Location = match.Location,
                Date = match.Date
            };

            return Ok(matchDto);
        }

        [HttpGet("my-matches")]
        [Authorize(Roles ="Player")]
        public async Task<IActionResult> GetMyMathces(int pageNumber = 1, int pageSize = 5)
        {

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
            {
                return Unauthorized("Unauthorized");
            }

            var userId = int.Parse(userIdClaim);

            var user = await _context.Users.Include(t => t.Team).FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NotFound("User not found.");

            }

            if (user.Team == null)
            {
                return NotFound("You are not assigned to a team.");
            }
            pageSize = Math.Min(5, pageSize);

            if (pageNumber < 1 || pageSize < 1)
            {
                return BadRequest("Page number and Page size must be greater than 1");
            }

            var userMatchesQuery = _context.Matches
                .Include(m => m.Home)
                .Include(m=>m.Away)
                .Where(m => m.HomeId == user.Team.Id || m.AwayId == user.Team.Id)
                .OrderBy(m => m.Date)
                .AsQueryable();

            int totalCount = await userMatchesQuery.CountAsync();

            var userMatchesFetch = await userMatchesQuery
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();


            var userMatchesDto = userMatchesFetch.Select(m => new MatchesDto
            {
                Id = m.Id,
                HomeId = m.HomeId,
                AwayId = m.AwayId,
                HomeScore = m.HomeScore,
                AwayScore = m.AwayScore,
                HomeTeamName = m.Home.TeamName,
                AwayTeamName = m.Away.TeamName,
                Date = m.Date,
                Location = m.Location
            }).ToList();

            var pagedResponse = new PagedResponse<MatchesDto>
            {
                Items = userMatchesDto,
                pageNumber = pageNumber,
                pageSize = pageSize,
                totalCount = totalCount
            };

            return Ok(pagedResponse);
        }


        [HttpPost]
        [Authorize(Roles = "Admin,Coach")]
        public async Task<IActionResult> CreateMatch([FromBody] CreateMatchDto dto)
        {
            var homeTeam = await _context.Teams.FirstOrDefaultAsync(t => t.Id == dto.HomeId);

            if (homeTeam == null)
            {
                return BadRequest("Home team not found");
            }

            var awayteam = await _context.Teams.FirstOrDefaultAsync(t => t.Id == dto.AwayId);

            if (awayteam == null)
            {
                return BadRequest("Away team not found");
            }

            if (dto.HomeId == dto.AwayId)
            {
                return BadRequest("Home team and away team cannot be the same");
            }
            int? homeScore = null;
            int? awayScore = null;

            if (DateTime.Now > dto.Date)
            {
                homeScore = Random.Shared.Next(0, 11);
                awayScore = Random.Shared.Next(0, 11);
            }
            var match = new Match
            {
                HomeId = dto.HomeId,
                AwayId = dto.AwayId,
                HomeScore = homeScore,
                AwayScore = awayScore,
                Location = dto.Location,
                Date = dto.Date
            };

            _context.Matches.Add(match);

            await _context.SaveChangesAsync();

            return Ok("Match created successfully");

        }

        [HttpPut("{matchId}")]
        [Authorize(Roles = "Admin,Coach")]
        public async Task<IActionResult> EditMatch([FromBody] CreateMatchDto dto, int matchId)
        {
            var match = await _context.Matches.FirstOrDefaultAsync(m => m.Id == matchId);

            if (match == null)
            {
                return NotFound("Match not found");

            }

            var homeTeam = await _context.Teams.FirstOrDefaultAsync(t => t.Id == dto.HomeId);

            if (homeTeam == null)
            {
                return BadRequest("Home team not found");
            }

            var awayteam = await _context.Teams.FirstOrDefaultAsync(t => t.Id == dto.AwayId);

            if (awayteam == null)
            {
                return BadRequest("Away team not found");
            }

            if (dto.HomeId == dto.AwayId)
            {
                return BadRequest("Home team and away team cannot be the same");
            }

            int? homeScore = null;
            int? awayScore = null;

            if (DateTime.Now > dto.Date)
            {
                homeScore = Random.Shared.Next(0, 11);
                awayScore = Random.Shared.Next(0, 11);
            }

            match.HomeId = dto.HomeId;
            match.AwayId = dto.AwayId;
            match.HomeScore = homeScore;
            match.AwayScore = awayScore;
            match.Location = dto.Location;
            match.Date = dto.Date;

            _context.Update(match);
            await _context.SaveChangesAsync();

            return Ok("Match Edited successfully");

        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteMatch(int id)
        {
            var match = await _context.Matches
                .FirstOrDefaultAsync(m => m.Id == id);

            if (match == null)
            {
                return NotFound("Match not found");
            }

            _context.Matches.Remove(match);

            await _context.SaveChangesAsync();

            return Ok("Match deleted successfully");
        }

        private async Task GenerateScoresIfMatchFinished(Match match)
        {
            if (DateTime.Now >= match.Date.AddMinutes(90) &&
                match.HomeScore == null &&
                match.AwayScore == null)
            {
                match.HomeScore = Random.Shared.Next(0, 11);
                match.AwayScore = Random.Shared.Next(0, 11);

                await _context.SaveChangesAsync();
            }
        }

    }
}
