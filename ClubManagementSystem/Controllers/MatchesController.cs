using ClubManagementSystem.Data;
using ClubManagementSystem.Dto;
using ClubManagementSystem.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
        public async Task<IActionResult> GetMatches([FromQuery] string? search, [FromQuery] string? status, [FromQuery] string? sortOrder)
        {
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

            var matches = await query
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
            });


            return Ok(matchesDto);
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
        public async Task<IActionResult> GetLiveMatches()
        {
            var now = DateTime.Now;
            var matchStart = now.AddMinutes(-90);

            var matches = await _context.Matches
                .Where(m =>
                    m.Date <= now &&
                    m.Date > matchStart &&
                    !(m.HomeScore.HasValue && m.AwayScore.HasValue))
                .Select(m => new MatchesDto
                {
                    Id = m.Id,
                    HomeTeamName = m.Home.TeamName,
                    AwayTeamName = m.Away.TeamName,
                    HomeScore = m.HomeScore,
                    AwayScore = m.AwayScore,
                    Date = m.Date,
                    Location = m.Location
                })
                .ToListAsync();

            return Ok(matches);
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

        [HttpPost]
        [Authorize(Roles ="Admin,Coach")]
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
        [Authorize(Roles ="Admin")]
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
