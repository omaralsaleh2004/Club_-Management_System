namespace ClubManagementSystem.Dto
{
    public class TeamMemberDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;

        public string ? PlayerPosition { get; set; }
        public int ? JerseyNumber { get; set; }
    }
}
