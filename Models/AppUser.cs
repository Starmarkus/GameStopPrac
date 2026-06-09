namespace GameStop.Models
{
    public class AppUser
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public DateTime CreatedAt { get; set; }

        public Role? Role { get; set; }
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}