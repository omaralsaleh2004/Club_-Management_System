namespace ClubManagementSystem.Dto
{
    public class TeamsDetailsDto
    {
        public int Id { get; set; }
        public string TeamName { get; set; }

        public string Description { get; set; }

        public string TeamStadium {  get; set; }

        public List<TeamMemberDto> Members { get; set; }
    }
}
