namespace GameStop.Models
{
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;

        public ICollection<AppUser> AppUsers { get; set; } = new List<AppUser>();
    }
}