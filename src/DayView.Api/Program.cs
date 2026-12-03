using System.Reflection;
using System.Text;
using DayView.Api.Middlewares;
using DayView.Application.Servicos;
using DayView.Infrastructure;
using DayView.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;


// registros de injeção de dependenciass dos servicos nos repositorios, 
//configuramos a autenticação jwt e montamos o pipeline 
//1 tratramento de erro 2 arquivos estaticos da interface

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Serviços da camada Application
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<QuadroService>();
builder.Services.AddScoped<AtividadeService>();

// Banco, repositórios, hash de senha, JWT e e-mail (camada Infrastructure)
builder.Services.AddInfrastructure(builder.Configuration);

// Autenticação por token JWT
var chaveJwt = builder.Configuration["Jwt:Chave"]
               ?? throw new InvalidOperationException("Configure a chave em Jwt:Chave no appsettings.json.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opcoes =>
    {
        opcoes.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Emissor"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audiencia"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chaveJwt)),
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

// Swagger (documentação da API)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Day View API",
        Version = "v1",
        Description = "API do planejador pessoal Day View: login, lista de atividades e quadros Kanban."
    });

    // Mostra no Swagger os comentários /// escritos nos controllers
    var arquivoXml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(arquivoXml))
        c.IncludeXmlComments(arquivoXml);

    // Botão "Authorize" para testar as rotas protegidas
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Faça login em /api/auth/login e cole aqui apenas o token recebido."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Tratamento de erros em um só lugar
app.UseMiddleware<TratamentoErrosMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Day View API v1"));

// Serve as telas (pasta wwwroot): index.html na raiz do site
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Cria as tabelas no banco ao iniciar (tenta de novo se o Docker ainda estiver ligando o banco)
using (var escopo = app.Services.CreateScope())
{
    var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = escopo.ServiceProvider.GetRequiredService<ILogger<Program>>();

    for (var tentativa = 1; tentativa <= 10; tentativa++)
    {
        try
        {
            await banco.Database.EnsureCreatedAsync();
            break;
        }
        catch (Exception) when (tentativa < 10)
        {
            logger.LogWarning("Banco ainda não está pronto (tentativa {Tentativa} de 10). Aguardando...", tentativa);
            await Task.Delay(3000);
        }
    }
}

app.Run();
