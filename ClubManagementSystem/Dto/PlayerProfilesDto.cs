using Microsoft.AspNetCore.SignalR;

namespace ClubManagementSystem.Dto
{
    public class PlayerProfilesDto
    {
        public int Id { get; set; }

        public int UserId {  get; set; }
        public string PlayerPosition { get; set; }

        public string UserName { get; set; }

        public string ? TeamName { get; set; }
        public int JerseyNumber { get; set; }

        public DateTime DateOfBirth { get; set; }
    }
}
