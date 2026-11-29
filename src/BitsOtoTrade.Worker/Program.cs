using BitsOtoTrade.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<ArkaPlanServisi>();

var host = builder.Build();
host.Run();
