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
    public class PlayerProfilesController : ControllerBase
    {
        private readonly DataContext _context;
        public PlayerProfilesController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetPlayerProfiles(int pageSize = 5, int pageNumber = 1)
        {
            pageSize = Math.Min(pageSize, 5);

            if (pageNumber < 1 || pageSize < 1)
            {
                return BadRequest("Page number and page size must be greater than 0.");
            }

            var query = _context.PlayerProfiles.Include(u => u.User).ThenInclude(t => t.Team).Where(u => u.User.Role == RoleEnum.Player).AsQueryable();

            int totalCount = await query.CountAsync();

            var playerProfiles = await query
                                           .Skip((pageNumber - 1) * pageSize)
                                           .Take(pageSize)
                                           .ToListAsync();

            var playerProfilesDto = playerProfiles.Select(player => new PlayerProfilesDto
            {
                Id = player.Id,
                UserId = player.User.Id,
                JerseyNumber = player.JerseyNumber,
                PlayerPosition = player.PlayerPosition,
                DateOfBirth = player.DateOfBirth,
                UserName = player.User.UserName,
                TeamName = player.User.Team != null
                            ? player.User.Team.TeamName : null
            }).ToList();

            var result = new PagedResponse<PlayerProfilesDto>
            {
                Items = playerProfilesDto,
                pageNumber = pageNumber,
                pageSize = pageSize,
                totalCount = totalCount
            };

            return Ok(result);

        }

        [HttpGet("{userId}")]
        public async Task<IActionResult> GetPlayerProfile(int userId)
        {

            var userExists = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (userExists == null)
            {
                return BadRequest("User Not Found");
            }

            var playerProfile = await _context.PlayerProfiles.Include(u => u.User).ThenInclude(t => t.Team).FirstOrDefaultAsync(p => p.UserId == userId);

            if (playerProfile == null)
            {
                return BadRequest("Player does not have Profile");
            }
            var playerProfilesDto = new PlayerProfilesDto
            {
                Id = playerProfile.Id,
                UserId = playerProfile.User.Id,
                PlayerPosition = playerProfile.PlayerPosition,
                DateOfBirth = playerProfile.DateOfBirth,
                JerseyNumber = playerProfile.JerseyNumber,
                UserName = playerProfile.User.UserName,
                TeamName = playerProfile.User.Team != null ?
                            playerProfile.User.Team.TeamName : null
            };

            return Ok(playerProfilesDto);
        }

        [HttpGet("me")]
        [Authorize(Roles = "Player")]
        public async Task<IActionResult> GetMyProfile()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdClaim);

            var userExists = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (userExists == null)
            {
                return BadRequest("User Not Found");
            }

            var playerProfile = await _context.PlayerProfiles.Include(u => u.User).ThenInclude(t => t.Team).FirstOrDefaultAsync(p => p.UserId == userId);

            if (playerProfile == null)
            {
                return BadRequest("Player does not have Profile");
            }
            var playerProfilesDto = new PlayerProfilesDto
            {
                Id = playerProfile.Id,
                UserId = playerProfile.User.Id,
                PlayerPosition = playerProfile.PlayerPosition,
                DateOfBirth = playerProfile.DateOfBirth,
                JerseyNumber = playerProfile.JerseyNumber,
                UserName = playerProfile.User.UserName,
                TeamName = playerProfile.User.Team != null ?
                            playerProfile.User.Team.TeamName : null
            };

            return Ok(playerProfilesDto);
        }

        [HttpGet("users-without-profile")]
        public async Task<IActionResult> GetUsersWithoutProfile()
        {
            var users = await _context.Users
                .Where(u => u.PlayerProfile == null && u.Role == RoleEnum.Player)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    UserName = u.UserName
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpPost]
        [Authorize(Roles = "Player")]
        public async Task<IActionResult> CreateProfile([FromBody] CreateProfileDto dto)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);


            if (userIdClaim == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdClaim);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return BadRequest("User Not Found");
            }

            if (dto == null)
            {
                return BadRequest("All Fields are required");
            }

            var existingProfile = await _context.PlayerProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId);

            if (existingProfile != null)
            {
                return BadRequest("User already has a profile");
            }

            PlayerProfile p = new PlayerProfile();
            p.PlayerPosition = dto.PlayerPosition;
            p.JerseyNumber = dto.JerseyNumber;
            p.DateOfBirth = dto.DateOfBirth;
            p.UserId = user.Id;

            _context.PlayerProfiles.Add(p);

            await _context.SaveChangesAsync();

            return Ok("Profile Created Successfully");
        }

        [HttpPut]
        [Authorize(Roles = "Player")]
        public async Task<IActionResult> EditProfile([FromBody] CreateProfileDto dto)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdClaim);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return BadRequest("User Not Found");
            }

            if (dto == null)
            {
                return BadRequest("All Fields are required");
            }

            var profileToEdit = await _context.PlayerProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

            if (profileToEdit == null)
            {
                return BadRequest("Player Does not have profile");
            }

            profileToEdit.PlayerPosition = dto.PlayerPosition;
            profileToEdit.JerseyNumber = dto.JerseyNumber;
            profileToEdit.DateOfBirth = dto.DateOfBirth;

            _context.PlayerProfiles.Update(profileToEdit);

            await _context.SaveChangesAsync();

            return Ok("Profile Edited Successfully");
        }

        [HttpDelete]
        [Authorize(Roles = "Player")]
        public async Task<IActionResult> DeleteProfile()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdClaim);

            var user = await _context.Users.Include(t => t.Team).FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return BadRequest("User Not Found");
            }

            var profileToDelete = await _context.PlayerProfiles.FirstOrDefaultAsync(p => p.User.Id == userId);

            if (profileToDelete == null)
            {
                return BadRequest("Player Does not have profile");
            }

            var hasTeam = await _context.PlayerProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (hasTeam != null)
            {
                user.Team = null;
            }

            _context.PlayerProfiles.Remove(profileToDelete);

            await _context.SaveChangesAsync();

            return Ok("Profile Deleted Successfully");
        }
    }
}
