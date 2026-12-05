using System;
using Microsoft.AspNetCore.SignalR;

namespace server.Hubs;

public class TestHub: Hub
{
    public async Task Sync(string s)
    {
        await Clients.Others.SendAsync("ReceiveMessage", s);
        
    }
}
