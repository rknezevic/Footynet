using Footynet.Security;

namespace Footynet.Tests.Services;

public class DevCorsTests
{
    [Theory]
    [InlineData("http://localhost:3000")]
    [InlineData("http://127.0.0.1:3000")]
    [InlineData("http://10.5.0.2:3000")]
    [InlineData("http://192.168.1.20:3000")]
    [InlineData("http://172.20.10.3:3000")]
    public void LocalNetworkOrigins_AreAllowedInDevelopment(string origin)
    {
        Assert.True(DevCors.IsLocalNetworkOrigin(origin));
    }

    [Theory]
    [InlineData("https://evil.example.com")]
    [InlineData("http://8.8.8.8:3000")]
    [InlineData("http://172.32.0.1:3000")]       // just outside 172.16.0.0/12
    [InlineData("http://192.169.1.1:3000")]
    [InlineData("http://10.0.0.1.evil.com")]     // looks private, is a public host name
    [InlineData("file:///etc/passwd")]
    [InlineData("not a url")]
    public void OtherOrigins_AreNot(string origin)
    {
        Assert.False(DevCors.IsLocalNetworkOrigin(origin));
    }
}
