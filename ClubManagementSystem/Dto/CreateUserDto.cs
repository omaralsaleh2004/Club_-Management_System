namespace ClubManagementSystem.Dto
{
    public class CreateUserDto
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string email { get; set; }
        public string password { get; set; }
        public RoleEnum Role { get; set; }
    }
}
