using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using RadarTrainer;
using RadarTrainer.Services;
using RadarTrainer.Services.Simulator;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<LessonService>();
builder.Services.AddScoped<ScenarioService>();
builder.Services.AddScoped<RadarSimulationEngine>();

await builder.Build().RunAsync();
