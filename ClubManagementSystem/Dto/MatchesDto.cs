namespace ClubManagementSystem.Dto
{
    public class MatchesDto
    {
        public int Id { get; set; }

        public int HomeId { get; set; }
        public string HomeTeamName { get; set; }

        public int AwayId { get; set; }
        public string AwayTeamName { get; set; }

        public int ? HomeScore { get; set; }
        public int ? AwayScore { get; set; }

        public string Location { get; set; }

        public DateTime Date { get; set; }
    }
}
