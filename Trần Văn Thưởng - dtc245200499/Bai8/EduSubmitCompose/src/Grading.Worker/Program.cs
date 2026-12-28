var builder=Host.CreateApplicationBuilder(args);builder.Logging.AddJsonConsole();builder.Services.AddHostedService<Worker>();await builder.Build().RunAsync();


