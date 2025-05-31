namespace DouMeet.Helpers
{
    public class BlacklistService : IBlacklistService
    {
        private static HashSet<string> _blacklist = new HashSet<string>();

        // Token'ın blacklist'te olup olmadığını kontrol eder
        public Task<bool> IsTokenBlacklisted(string token)
        {
            return Task.FromResult(_blacklist.Contains(token));
        }

        // Token'ı blacklist'e ekler
        public Task AddTokenToBlacklist(string token)
        {
            _blacklist.Add(token);
            return Task.CompletedTask;
        }
    }

}
