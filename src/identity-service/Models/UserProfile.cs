namespace identity_service.Models
{

    public class UserProfile
    {
        public string UserId { get; set; } = default!;
        public string Role { get; set; } = default!;
        public string DisplayName { get; set; } = default!;
    }
}
