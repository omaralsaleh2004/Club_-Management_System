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
    public class UsersController : ControllerBase
    {
        private readonly DataContext _context;
        public UsersController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users.ToListAsync();

            var usersDto = users.Select(u => new UsersDto
            {
                Id = u.Id,
                email = u.email,
                password = u.password,
                Role = u.Role,
                UserName = u.UserName,
            });

            return Ok(usersDto);
        }


        [HttpGet("{userId}")]
        public async Task<IActionResult> GetUser(int userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return BadRequest("User Not Found");
            }
            var userDto = new UsersDto
            {
                Id = user.Id,
                email = user.email,
                password = user.password,
                Role = user.Role,
                UserName = user.UserName,

            };

            return Ok(userDto);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
        {
            if (dto == null)
            {
                return BadRequest("All Fields are required");
            }

            User user = new User();

            user.UserName = dto.UserName;
            user.email = dto.email;
            user.password = dto.password;
            user.Role = RoleEnum.Player;

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok("User Created Successfully");
        }

        [HttpPut("userId")]
        public async Task<IActionResult> EditUser([FromBody] CreateUserDto dto, int userId)
        {
            if (dto == null)
            {
                return BadRequest("All Fields are required");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return BadRequest("User Not Found");
            }

            user.UserName = dto.UserName;
            user.email = dto.email;
            user.password = dto.password;
            user.Role = RoleEnum.Player;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return Ok("User Edited Successfully");
        }

        [HttpDelete("{userId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int userId)
        {

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return BadRequest("User Not Found");
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok("User Deleted Successfully");
        }

        [HttpGet("me")]
        [Authorize(Roles = "Player")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return Unauthorized();
            }

            var user = await _context.Users
                .Where(u => u.Id == int.Parse(userId))
                .Select(u => new CurrentUserDto
                {
                    UserId = u.Id,
                    TeamId = u.Team != null ? u.Team.Id : null
                }).FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound("User not found.");
            }

            return Ok(user);
        }
    }
}
