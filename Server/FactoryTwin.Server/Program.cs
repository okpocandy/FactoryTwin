using System.Net;
using System.Net.WebSockets;
using System.Text.Json;
using FactoryTwin.Simulation;

var builder = WebApplication.CreateSlimBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, Command.Port));
builder.Logging.SetMinimumLevel(LogLevel.Warning);
var app = builder.Build();
var sync = new object();
var plant = Plant.Create(Mode.Monitor).Forecast(83);
var session = Guid.NewGuid().ToString("N");
var wire = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
int speed = 1;
bool paused = false;
var stopping = app.Lifetime.ApplicationStopping;

bool Execute(Command command)
{
    switch (command.Action)
    {
        case "speed" when command.Value is 1 or 2 or 4:
            speed = command.Value;
            paused = false;
            return true;
        case "pause" when command.Value is 0 or 1:
            paused = command.Value == 1;
            return true;
        case "order" when Enum.IsDefined((Order)command.Value):
            return plant.Issue((Order)command.Value);
        default: return false;
    }
}

async Task RunClock()
{
    using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
    try
    {
        while (await timer.WaitForNextTickAsync(stopping))
        {
            lock (sync) if (!paused) for (int i = 0; i < speed; i++) plant.Step();
        }
    }
    catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
}

app.UseWebSockets();
app.MapGet("/health", () => Results.Ok(new { service = "FactoryTwin", session, protocol = Command.Version }));
app.Map("/plant", async (HttpContext ctx) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest || ctx.Request.Headers.ContainsKey("Origin"))
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }
    using var socket = await ctx.WebSockets.AcceptWebSocketAsync();
    using var client = CancellationTokenSource.CreateLinkedTokenSource(stopping, ctx.RequestAborted);
    var token = client.Token;
    int sequence = 0;
    bool accepted = true;

    async Task Receive()
    {
        var input = new byte[1024];
        while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
        {
            int length = 0;
            WebSocketReceiveResult message;
            do
            {
                if (length == input.Length) return;
                message = await socket.ReceiveAsync(new ArraySegment<byte>(input, length, input.Length - length), token);
                if (message.MessageType != WebSocketMessageType.Text) return;
                length += message.Count;
            }
            while (!message.EndOfMessage);

            var request = JsonSerializer.Deserialize<Command>(input.AsSpan(0, length), wire);
            if (request == null || request.Protocol != Command.Version || request.Sequence <= sequence) return;
            lock (sync)
            {
                sequence = request.Sequence;
                accepted = Execute(request);
            }
        }
    }

    async Task Send()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        do
        {
            Telemetry frame;
            lock (sync)
            {
                frame = new Telemetry
                {
                    Protocol = Command.Version, Session = session, State = plant.Copy(), Speed = speed,
                    Paused = paused, Sequence = sequence, Accepted = accepted
                };
            }
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(frame, wire);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, token);
        } while (await timer.WaitForNextTickAsync(token));
    }

    var read = Receive();
    var write = Send();
    await Task.WhenAny(read, write);
    client.Cancel();
    try { await Task.WhenAll(read, write); }
    catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or JsonException) { }
});

Console.WriteLine($"FactoryTwin  |  SIMULATOR  |  {Command.Endpoint}  |  Ctrl+C to exit");
var clock = RunClock();
await app.RunAsync();
await clock;
