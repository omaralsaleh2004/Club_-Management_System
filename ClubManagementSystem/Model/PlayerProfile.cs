
namespace ClubManagementSystem.Model
{
    public class PlayerProfile
    {
        public int Id { get; set; }
        public User User { get; set; }

        public int UserId { get; set; }
        public string PlayerPosition { get; set; }
        public int JerseyNumber { get; set; }

        public DateTime DateOfBirth { get; set; }

    }
}
