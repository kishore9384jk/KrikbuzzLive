using KrikbuzzLive.API.Configuration;
using KrikbuzzLive.API.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSqlServerDatabase(builder.Configuration);
builder.Services.AddAngularCors(builder.Configuration);

// Repository and service registrations are added here as features arrive in later phases.

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors(CorsConfiguration.PolicyName);
app.UseAuthorization();

app.MapControllers();

app.Run();
