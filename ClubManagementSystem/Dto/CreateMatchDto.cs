namespace ClubManagementSystem.Dto
{
    public class CreateMatchDto
    {
        public int HomeId { get; set; }
        public int AwayId { get; set; }

        public int HomeScore { get; set; }
        public int AwayScore { get; set; }

        public string Location { get; set; }
        public DateTime Date { get; set; }
    }
}
