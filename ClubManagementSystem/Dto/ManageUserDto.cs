namespace ClubManagementSystem.Dto
{
    public class ManageUserDto
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }

        public RoleEnum Role { get; set; }
    }
}
