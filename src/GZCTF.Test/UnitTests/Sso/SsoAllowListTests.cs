using GZCTF.Services.Sso;
using Xunit;

namespace GZCTF.Test.UnitTests.Sso;

public sealed class SsoAllowListTests
{
    [Fact]
    public void EmptyAllowListAllowsEveryone()
    {
        Assert.True(SsoAccountService.IsContestantAllowed(null, "contestant-1"));
        Assert.True(SsoAccountService.IsContestantAllowed("", "contestant-1"));
        Assert.True(SsoAccountService.IsContestantAllowed("   ", "contestant-1"));
    }

    [Fact]
    public void AllowListMatchesExactIdsAcrossSeparators()
    {
        const string list = "a1, b2;c3\nd4";

        Assert.True(SsoAccountService.IsContestantAllowed(list, "a1"));
        Assert.True(SsoAccountService.IsContestantAllowed(list, "b2"));
        Assert.True(SsoAccountService.IsContestantAllowed(list, "c3"));
        Assert.True(SsoAccountService.IsContestantAllowed(list, "d4"));
    }

    [Fact]
    public void AllowListRejectsUnknownAndPartialIds()
    {
        const string list = "contestant-1,contestant-2";

        Assert.False(SsoAccountService.IsContestantAllowed(list, "contestant-3"));
        Assert.False(SsoAccountService.IsContestantAllowed(list, "contestant-"));
        Assert.False(SsoAccountService.IsContestantAllowed(list, "CONTESTANT-1"));
    }
}
