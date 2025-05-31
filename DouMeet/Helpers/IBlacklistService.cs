namespace DouMeet.Helpers
{
    public interface IBlacklistService
    {
        Task<bool> IsTokenBlacklisted(string token); // Token'ın blacklist'te olup olmadığını kontrol eder
        Task AddTokenToBlacklist(string token); // To
    }
}
