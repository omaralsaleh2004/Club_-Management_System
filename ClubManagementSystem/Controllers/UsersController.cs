using ClubManagementSystem.Data;
using ClubManagementSystem.Dto;
using ClubManagementSystem.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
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

        [HttpPost("manage-users/{userId}/role")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManageUserRoles(int userId, [FromBody] ManageUserRoleDto request)
        {
            int currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var user = await _context.Users.Include(t => t.Team).FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NotFound("User Not Found");
            }

            if (user.Id == currentUserId)
            {
                return BadRequest("You cannot change your own role.");
            }

            if (!Enum.IsDefined(typeof(RoleEnum), request.NewRole))
            {
                return BadRequest("Invalid role specified.");
            }

            if (user.Role == RoleEnum.Admin)
            {
                return BadRequest("You cannot change the role of an admin user.");
            }

            user.Role = request.NewRole;

            if (request.NewRole == RoleEnum.Admin || request.NewRole == RoleEnum.Coach)
            {
                user.Team = null;
            }

            await _context.SaveChangesAsync();

            return Ok("User Role Updated Successfully");
        }

        [HttpGet("manageable-users")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetManageableUsers(int pageNumber = 1, int pageSize = 5)
        {
            var currentAdminId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            pageSize = Math.Min(pageSize, 5);

            if (pageNumber < 1 || pageSize < 1)
            {
                return BadRequest("Page number and page size must be greater than or equal to 1.");
            }

            var query = _context.Users
                            .Where(u => u.Id != currentAdminId && u.Role != RoleEnum.Admin)
                            .AsQueryable();

            var totalCount = await query.CountAsync();


            var users = await query.
                                Skip((pageNumber - 1) * pageSize)
                                .Take(pageSize)
                                .ToListAsync();
            var usersDto = users.Select(u => new ManageUserDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.email,
                Role = u.Role
            }).ToList();

            var result = new PagedResponse<ManageUserDto>
            {
                Items = usersDto,
                totalCount = totalCount,
                pageNumber = pageNumber,
                pageSize = pageSize
            };

            return Ok(result);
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


            if (user.Role == RoleEnum.Admin)
            {
                return BadRequest("You can not delete admin");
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
