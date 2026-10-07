using ClubManagementSystem.Dto;

namespace ClubManagementSystem.Model
{
    public class User
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string email { get; set; }
        public string password { get; set; }
        public RoleEnum Role { get; set; }

        public Team Team { get; set; }

        public PlayerProfile PlayerProfile { get; set; }
       
    }
}
