using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace Jiper.Comgate.Sample;

/// <summary>The address the app listens on.</summary>
internal sealed class LocalAddress(IServer server)
{
    public string Url => server.Features.Get<IServerAddressesFeature>()!.Addresses.First();
}
