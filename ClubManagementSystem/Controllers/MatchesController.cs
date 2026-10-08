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
    public class MatchesController : ControllerBase
    {
        private readonly DataContext _context;
        public MatchesController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetMatches()
        {
            var matches = await _context.Matches
                .Include(h => h.Home)
                .Include(a => a.Away)
                .ToListAsync();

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

            var match = new Match
            {
                HomeId = dto.HomeId,
                AwayId = dto.AwayId,
                HomeScore = dto.HomeScore,
                AwayScore = dto.AwayScore,
                Location = dto.Location,
                Date = dto.Date
            };

            _context.Matches.Add(match);

            await _context.SaveChangesAsync();

            return Ok("Match created successfully");

        }

        [HttpPut("{matchId}")]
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

            match.HomeId = dto.HomeId;
            match.AwayId = dto.AwayId;
            match.HomeScore = dto.HomeScore;
            match.AwayScore = dto.AwayScore;
            match.Location = dto.Location;
            match.Date = dto.Date;

            _context.Update(match);
            await _context.SaveChangesAsync();

            return Ok("Match Edited successfully");

        }

        [HttpDelete("{id}")]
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
    }
}
