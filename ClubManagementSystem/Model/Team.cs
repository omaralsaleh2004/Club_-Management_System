namespace ClubManagementSystem.Model
{
    public class Team
    {
        public int  Id { get; set; }
        public string TeamName { get; set; }

        public string Description { get; set; }

        public string TeamStadium { get; set; }
        public ICollection<User> Users { get; set; }
        public ICollection<Match> HomeMatches { get; set; }
        public ICollection<Match> AwayMatches { get; set; }

    }
}
